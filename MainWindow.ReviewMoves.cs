using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace CtrlZed;

public partial class MainWindow
{
    // Capture an actual Cut command, not an arbitrary deletion followed by
    // a matching insertion. The clipboard remains entirely under WPF control.
    [DllImport("user32.dll", EntryPoint="GetClipboardSequenceNumber")]
    static extern uint ReviewClipboardSequence();

    sealed record MoveSelection(FlowDocument Document,int Start,string Text)
    {
        public int End=>Start+Text.Length;
    }
    sealed record CutPassage(FlowDocument Document,string DeletionId,uint ClipboardSequence);

    MoveSelection? markedPassage,cutInProgress;
    CutPassage? lastCut;
    int? pastePosition;
    bool moveHooksInstalled;
    bool CanMoveText=>!Editor.IsReadOnly && !fieldValuesVisible && ReviewData.Tracking;

    void InstallReviewMoves(MenuItem menu)
    {
        if(!moveHooksInstalled)
        {
            moveHooksInstalled=true;
            Editor.AddHandler(CommandManager.PreviewExecutedEvent,new ExecutedRoutedEventHandler(PrepareReviewClipboard));
            Editor.AddHandler(CommandManager.ExecutedEvent,new ExecutedRoutedEventHandler((_,e)=>
            {
                // Even a cancelled or failed clipboard operation must not cause
                // a later typed edit to be classified as part of this move.
                if(e.Command==ApplicationCommands.Cut)cutInProgress=null;
                if(e.Command==ApplicationCommands.Paste)pastePosition=null;
            }),true);
        }

        var mark=new MenuItem{Header="Move Selection",ToolTip="With Track Changes on, choose a passage within one paragraph. Then click its destination and choose Place Here."};
        var place=new MenuItem{Header="Place Here",ToolTip="Move the marked passage to the caret as one tracked change."};
        var cancel=new MenuItem{Header="Cancel Move"};
        menu.Items.Add(new Separator());menu.Items.Add(mark);menu.Items.Add(place);menu.Items.Add(cancel);
        menu.SubmenuOpened+=(_,_)=>{
            mark.IsEnabled=CanMoveText && !Editor.Selection.IsEmpty;
            place.IsEnabled=CanMoveText && markedPassage!=null && Editor.Selection.IsEmpty;
            cancel.IsEnabled=markedPassage!=null;
        };
        mark.Click+=(_,_)=>MarkReviewPassage();
        place.Click+=(_,_)=>{
            try{PlaceReviewPassage();}
            catch(Exception error){MessageBox.Show(this,error.Message,"Move Selection",MessageBoxButton.OK,MessageBoxImage.Warning);}
        };
        cancel.Click+=(_,_)=>{markedPassage=null;Status.Text="Move cancelled.";};
    }

    void ResetReviewMoves()
    {
        cutInProgress=markedPassage=null;
        lastCut=null;
        pastePosition=null;
    }

    bool EligiblePassage(ManuscriptMap map,int a,int b)
    {
        if(a<0 || b<=a || b>map.Text.Length)return false;
        var selected=map.Text[a..b];
        if(string.IsNullOrWhiteSpace(selected) || selected.IndexOfAny(new[]{'\ufffc','\n','\r','\v'})>=0 ||
           char.IsLowSurrogate(selected[0]) || char.IsHighSurrogate(selected[^1]))return false;
        // A point revision at a cut boundary can otherwise be confused with
        // the deletion we are about to create.
        if(ReviewData.Entries.Any(x=>x.Start==x.End ? x.Start>=a && x.Start<=b : x.Start<b && x.End>a))return false;
        foreach(var piece in map.Pieces)
            if(piece.Length>0 && piece.Start<b && piece.Start+piece.Length>a && (!piece.Run || LinkAt(piece.A)!=null))return false;
        return true;
    }

    MoveSelection? SelectedPassage()
    {
        if(!CanMoveText || Editor.Selection.IsEmpty)return null;
        var map=new ManuscriptMap(Editor.Document);
        int a=map.Offset(Editor.Selection.Start),b=map.Offset(Editor.Selection.End);
        if(!EligiblePassage(map,a,b) || Editor.Selection.Text!=map.Text[a..b])return null;
        return new(Editor.Document,a,map.Text[a..b]);
    }

    int? MoveDestination(ManuscriptMap map)
    {
        if(!CanMoveText || !Editor.Selection.IsEmpty || LinkAt(Editor.CaretPosition)!=null)return null;
        int at=map.Offset(Editor.CaretPosition);
        if((at<map.Text.Length && char.IsLowSurrogate(map.Text[at])) || LinkAt(map.At(at))!=null ||
           ReviewData.Entries.Any(x=>x.Start==x.End ? x.Start==at : x.Start<at && x.End>at))return null;
        return at;
    }

    void PrepareReviewClipboard(object sender,ExecutedRoutedEventArgs e)
    {
        if(e.Command==ApplicationCommands.Cut)
        {
            ResetReviewMoves();
            cutInProgress=SelectedPassage();
        }
        else if(e.Command==ApplicationCommands.Paste)
        {
            pastePosition=null;
            if(lastCut is {} cut && cut.Document==Editor.Document && cut.ClipboardSequence==ReviewClipboardSequence())
                pastePosition=MoveDestination(new ManuscriptMap(Editor.Document));
            else lastCut=null;
        }
        else if(e.Command==ApplicationCommands.Copy)lastCut=null;
    }

    bool TryTrackReviewMove(string before,string after,ReviewSpan[] oldStyles)
    {
        var cutting=cutInProgress;
        var cut=lastCut;
        var paste=pastePosition;
        ResetReviewMoves();
        if(!CanMoveText)return false;
        if(cutting!=null && cutting.Document==Editor.Document && cutting.End<=before.Length &&
            before[cutting.Start..cutting.End]==cutting.Text && before.Remove(cutting.Start,cutting.Text.Length)==after)
        {
            var removed=CutReviewPassage(cutting,before,after,oldStyles);
            uint sequence=ReviewClipboardSequence();
            if(sequence!=0)lastCut=new(Editor.Document,removed.Id,sequence);
            return true;
        }
        if(cut==null || paste is not int at || cut.Document!=Editor.Document ||
           cut.ClipboardSequence!=ReviewClipboardSequence())return false;
        var from=ReviewData.Entries.FirstOrDefault(x=>x.Id==cut.DeletionId && x.Kind==ReviewKind.Delete && x.MoveId==null);
        if(from==null || from.Start==at || at>before.Length || before.Insert(at,from.Text)!=after)return false;
        InsertReviewPassage(from,before,after,at);
        return true;
    }

    ReviewEntry CutReviewPassage(MoveSelection source,string before,string after,ReviewSpan[] styles)
    {
        ReviewData.Splice(before,after,source.Start,source.End,source.Start,Reviewer,true,styles,separate:true);
        return ReviewData.Entries.Single(x=>x.Kind==ReviewKind.Delete && x.Start==source.Start && x.Text==source.Text);
    }

    void InsertReviewPassage(ReviewEntry from,string before,string after,int at)
    {
        ReviewData.Splice(before,after,at,at,at+from.Text.Length,Reviewer,true,separate:true);
        string pair=Guid.NewGuid().ToString("N");
        var entries=ReviewData.Entries;
        int old=entries.FindIndex(x=>x.Id==from.Id);
        int added=entries.FindIndex(x=>x.Kind==ReviewKind.Insert && x.Start==at && x.Text==from.Text);
        entries[old]=entries[old] with {MoveId=pair};
        entries[added]=entries[added] with {MoveId=pair,Utc=from.Utc};
    }

    void MarkReviewPassage()
    {
        ResetReviewMoves();
        markedPassage=SelectedPassage();
        Status.Text=markedPassage==null
            ?"Select ordinary text in one paragraph, clear of links, comments and other changes."
            :"Click where the passage should go, then choose Review → Place Here.";
    }

    void PlaceReviewPassage()
    {
        var source=markedPassage;
        if(source==null || source.Document!=Editor.Document || !CanMoveText)return;
        var map=new ManuscriptMap(Editor.Document);
        if(!EligiblePassage(map,source.Start,source.End) || map.Text[source.Start..source.End]!=source.Text)
        {
            markedPassage=null;
            Status.Text="The passage has changed. Select it again.";
            return;
        }
        if(MoveDestination(map) is not int dest || dest>=source.Start && dest<=source.End)
        {
            Status.Text="Click outside the passage, away from links and other changes, and choose Place Here.";
            return;
        }
        var styles=ReviewFormatting.Capture(Editor.Document,map);
        int at=dest<source.Start?dest:dest-source.Text.Length;
        var remaining=map.Text.Remove(source.Start,source.Text.Length);
        string expected=remaining.Insert(at,source.Text);
        ResetReviewMoves();
        CommitReviewEdit(()=>
        {
            new TextRange(map.At(source.Start),map.At(source.End,true)).Text="";
            var shortened=new ManuscriptMap(Editor.Document);
            if(shortened.Text!=remaining)throw new InvalidOperationException("The paragraph layout prevents this move.");
            var from=CutReviewPassage(source,map.Text,remaining,styles);
            var p=shortened.At(at);
            new TextRange(p,p).Text=source.Text;
            var placed=new ManuscriptMap(Editor.Document);
            if(placed.Text!=expected)throw new InvalidOperationException("This destination cannot retain the exact passage.");
            ReviewFormatting.Apply(placed,at,from.Before);
            InsertReviewPassage(from,remaining,expected,at);
        },"Passage moved. Accept or reject either end to decide the whole move.");
        var final=new ManuscriptMap(Editor.Document);
        Editor.Focus();
        Editor.Selection.Select(final.At(at),final.At(at+source.Text.Length,true));
    }
}
