using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    ManuscriptReview ReviewData=>ManuscriptReview.For(Editor.Document);
    FlowDocument? reviewedDocument;
    string? reviewText,reviewAuthor;
    string Reviewer=>reviewAuthor??=GetPreferredAuthor();
    MenuItem? trackingItem,reviewItem;
    CheckBox? trackingBox;
    ListBox? marks;
    TextBox? detail;
    TextBlock? summary;
    Button? acceptOne,rejectOne,editNote,deleteNote,resolveNote,acceptAll,rejectAll;
    bool reviewing,refreshingMarks;
    readonly List<(string Text,ManuscriptReview State)> reviewUndo=new(),reviewRedo=new();

    void InstallReviewCommands(MenuItem menu)
    {
        trackingItem=new MenuItem{Header="_Track Changes",IsCheckable=true};
        trackingItem.Click+=(_,_)=>SetTracking(trackingItem.IsChecked);
        reviewItem=new MenuItem();
        reviewItem.Click+=(_,_)=>ShowReview();
        var add=new MenuItem{Header="New Comment…"};
        add.Click+=Comment_Click;
        menu.Items.Add(trackingItem);menu.Items.Add(reviewItem);menu.Items.Add(add);menu.Items.Add(new Separator());
        DisplayReview();
    }
    void ResetReview()
    {
        reviewUndo.Clear();reviewRedo.Clear();
        reviewedDocument=Editor.Document;
        reviewText=ReviewData.Active?new ManuscriptMap(Editor.Document).Text:null;
        DisplayReview();
    }
    void SetTracking(bool enabled)
    {
        ReviewData.Tracking=enabled;
        ResetReview();UpdateTitle();
        MarkDirty(enabled?"Tracking text changes.":"Tracking stopped. Existing changes remain available for review.");
    }
    void RememberReview(List<(string Text,ManuscriptReview State)> history,string text)
    {
        history.Add((text,ReviewData.Copy()));
        while(history.Count>128 || (history.Count>1 && history.Sum(x=>(long)x.Text.Length)>4000000))history.RemoveAt(0);
    }
    void TrackEdit(TextChangedEventArgs e)
    {
        if(reviewing || suppressDirty || !ReferenceEquals(reviewedDocument,Editor.Document) || !ReferenceEquals(e.OriginalSource,Editor) ||
            (!ReviewData.Active && reviewText==null))return;
        var map=new ManuscriptMap(Editor.Document);
        var old=reviewText;
        reviewText=map.Text;
        if(old==null || old==map.Text)return;
        bool undo=e.UndoAction==UndoAction.Undo,redo=e.UndoAction==UndoAction.Redo;
        var history=undo?reviewUndo:reviewRedo;
        int match=undo || redo?history.FindLastIndex(x=>x.Text==map.Text):-1;
        if(match>=0)
        {
            RememberReview(undo?reviewRedo:reviewUndo,old);
            ManuscriptReview.Set(Editor.Document,history[match].State);
            history.RemoveRange(match,history.Count-match);
        }
        else
        {
            RememberReview(reviewUndo,old);reviewRedo.Clear();
            var change=e.Changes.OrderBy(x=>x.Offset).FirstOrDefault();
            var anchor=change==null?null:Editor.Document.ContentStart.GetPositionAtOffset(change.Offset);
            ReviewData.Edit(old,map.Text,anchor==null?int.MaxValue:map.Offset(anchor),Reviewer,ReviewData.Tracking);
        }
        DisplayReview();
    }
    void ReadReview(CzdSettings settings)
    {
        var state=settings.Review??new ManuscriptReview();
        var map=new ManuscriptMap(Editor.Document);
        // Earlier notes used WPF symbol offsets, including preceding inline controls.
        int removed=0;
        foreach(var note in (settings.Comments??new()).OrderBy(x=>x.Offset))
        {
            var p=Editor.Document.ContentStart.GetPositionAtOffset(Math.Max(0,note.Offset-removed-1));
            int at=p==null?map.Text.Length:map.Offset(p);
            state.Entries.Add(new(ReviewKind.Comment,at,at,note.Text,"Earlier comment",DateTime.MinValue));
            removed+=3;
        }
        state.Check(map.Text);
        ManuscriptReview.Set(Editor.Document,state);
    }
    ManuscriptReview? CaptureReview()
    {
        if(!ReviewData.Active)return null;
        ReviewData.Check(new ManuscriptMap(Editor.Document).Text);
        return ReviewData.Copy();
    }
    void Comment_Click(object sender,RoutedEventArgs e)
    {
        string? note=NoteDialog("");
        if(note==null)return;
        var map=new ManuscriptMap(Editor.Document);
        var entry=new ReviewEntry(ReviewKind.Comment,map.Offset(Editor.Selection.Start),map.Offset(Editor.Selection.End),note,Reviewer,DateTime.UtcNow);
        ReviewData.Entries.Add(entry);
        ResetReview();MarkDirty("Comment added.");ShowReview();
        marks!.SelectedItem=entry;LocateMark();
    }
    string? NoteDialog(string original)
    {
        var w=new Window{Owner=this,Title="Comment",Width=460,Height=255,MinWidth=320,MinHeight=190,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new DockPanel{Margin=new Thickness(14)};
        var box=new TextBox{Text=original,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Brushes.LightYellow,Padding=new Thickness(8)};
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var ok=new Button{Content="Save comment",Padding=new Thickness(12,4,12,4),Margin=new Thickness(5)};
        ok.Click+=(_,_)=>{if(!string.IsNullOrWhiteSpace(box.Text))w.DialogResult=true;};
        buttons.Children.Add(ok);buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Margin=new Thickness(5),Padding=ok.Padding});
        DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);panel.Children.Add(box);w.Content=panel;
        w.Loaded+=(_,_)=>{box.Focus();box.CaretIndex=box.Text.Length;};
        return w.ShowDialog()==true?box.Text:null;
    }
    void ShowReview()
    {
        if(marks!=null){LocateMark();return;}
        var root=new DockPanel{Margin=new Thickness(16)};
        void Docked(UIElement item,Dock dock){DockPanel.SetDock(item,dock);root.Children.Add(item);}
        Button Add(Panel row,string label,Action action)
        {
            var b=new Button{Content=label,Margin=new Thickness(0,4,6,4),Padding=new Thickness(9,5,9,5)};
            b.Click+=(_,_)=>action();row.Children.Add(b);return b;
        }
        var heading=new DockPanel{Margin=new Thickness(0,0,0,10)};
        var close=new Button{Content="Close",Padding=new Thickness(8,3,8,3)};
        close.Click+=(_,_)=>CloseReview();
        DockPanel.SetDock(close,Dock.Right);heading.Children.Add(close);
        heading.Children.Add(new TextBlock{Text="Comments and changes",FontSize=17,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});
        Docked(heading,Dock.Top);
        trackingBox=new CheckBox{Content="Track changes",Margin=new Thickness(0,0,0,8)};
        trackingBox.Click+=(_,_)=>SetTracking(trackingBox.IsChecked==true);
        Docked(trackingBox,Dock.Top);
        Docked(summary=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)},Dock.Top);
        var nav=new WrapPanel();Docked(nav,Dock.Top);
        Add(nav,"Previous",()=>MoveMark(-1));Add(nav,"Next",()=>MoveMark(1));Add(nav,"Go to text",LocateMark);
        Add(nav,"New comment…",()=>Comment_Click(this,new RoutedEventArgs()));
        var decisions=new WrapPanel();Docked(decisions,Dock.Bottom);
        acceptOne=Add(decisions,"Accept",()=>Decide(false,false));rejectOne=Add(decisions,"Reject",()=>Decide(true,false));
        acceptAll=Add(decisions,"Accept all…",()=>Decide(false,true));rejectAll=Add(decisions,"Reject all…",()=>Decide(true,true));
        var notes=new WrapPanel();Docked(notes,Dock.Bottom);
        editNote=Add(notes,"Edit comment…",()=>ChangeNote("edit"));resolveNote=Add(notes,"Resolve",()=>ChangeNote("resolve"));deleteNote=Add(notes,"Delete comment…",()=>ChangeNote("delete"));
        Docked(detail=new TextBox{Height=122,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(8),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,8,0,4)},Dock.Bottom);
        marks=new ListBox{MinHeight=42,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        ScrollViewer.SetHorizontalScrollBarVisibility(marks,ScrollBarVisibility.Disabled);
        var row=new FrameworkElementFactory(typeof(TextBlock));
        row.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("."));
        row.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);
        row.SetValue(TextBlock.MarginProperty,new Thickness(4,5,4,5));
        marks.ItemTemplate=new DataTemplate{VisualTree=row};
        root.Children.Add(marks);
        marks.SelectionChanged+=(_,_)=>{if(!refreshingMarks){DescribeMark();LocateMark();}};
        marks.PreviewMouseLeftButtonUp+=(_,e)=>
        {
            if(e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(marks,source) is ListBoxItem)LocateMark();
        };
        ReviewPane.Child=root;ReviewPane.Visibility=Visibility.Visible;
        DisplayReview();
        var caret=new ManuscriptMap(Editor.Document).Offset(Editor.Selection.Start);
        var comments=marks.Items.OfType<ReviewEntry>().Where(x=>x.Kind==ReviewKind.Comment).ToArray();
        var first=comments.FirstOrDefault(x=>x.Start<=caret && caret<=x.End)??comments.FirstOrDefault();
        if(first!=null)marks.SelectedItem=first;
        LocateMark();
    }
    void CloseReview()
    {
        ReviewPane.Visibility=Visibility.Collapsed;ReviewPane.Child=null;
        marks=null;detail=null;trackingBox=null;pendingReveal?.Abort();QueueCommentMarkers();
        Editor.Focus();
    }
    void MoveMark(int delta)
    {
        if(marks==null || marks.Items.Count==0)return;
        marks.SelectedIndex=(marks.SelectedIndex+delta+marks.Items.Count)%marks.Items.Count;
        LocateMark();
    }
    void LocateMark()
    {
        if(marks?.SelectedItem is not ReviewEntry x)return;
        var map=new ManuscriptMap(Editor.Document);
        var p=map.At(x.Start);
        Editor.Selection.Select(x.Start==x.End?p:map.At(x.End,true),p);
        Editor.IsInactiveSelectionHighlightEnabled=false;
        RevealReviewLine(x,p);
    }
    void DisplayReview()
    {
        highlightedReview=null;commentAnchors=null;QueueCommentMarkers();
        int notes=ReviewData.Entries.Count(x=>x.Kind==ReviewKind.Comment),changes=ReviewData.Entries.Count-notes;
        if(trackingItem!=null)trackingItem.IsChecked=ReviewData.Tracking;
        if(reviewItem!=null)reviewItem.Header=$"Comments and Changes… ({notes+changes})";
        CommentGutter.Visibility=notes>0?Visibility.Visible:Visibility.Collapsed;
        if(marks==null)return;
        trackingBox!.IsChecked=ReviewData.Tracking;
        summary!.Text=$"{changes} pending {(changes==1?"change":"changes")}   ·   {notes} {(notes==1?"comment":"comments")}   ·   Reviewing as {Reviewer}";
        string? id=(marks.SelectedItem as ReviewEntry)?.Id;
        int index=Math.Max(0,marks.SelectedIndex);
        refreshingMarks=true;
        try
        {
            var rows=ReviewData.Entries.OrderBy(x=>x.Start).ToList();
            marks.ItemsSource=rows;
            int found=rows.FindIndex(x=>x.Id==id);
            marks.SelectedIndex=found>=0?found:Math.Min(index,rows.Count-1);
        }
        finally{refreshingMarks=false;}
        acceptAll!.IsEnabled=rejectAll!.IsEnabled=changes>0 && !Editor.IsReadOnly;
        DescribeMark();
    }
    void DescribeMark()
    {
        var x=marks!.SelectedItem as ReviewEntry;
        bool note=x?.Kind==ReviewKind.Comment;
        editNote!.IsEnabled=resolveNote!.IsEnabled=deleteNote!.IsEnabled=note;
        resolveNote.Content=x?.Resolved==true?"Reopen":"Resolve";
        acceptOne!.IsEnabled=rejectOne!.IsEnabled=x!=null && !note && !Editor.IsReadOnly;
        detail!.Background=note?Brushes.LightYellow:Brushes.White;
        detail.Foreground=x?.Kind==ReviewKind.Delete?Brushes.DarkRed:x?.Kind==ReviewKind.Insert?Brushes.DarkGreen:Brushes.Black;
        if(x==null){detail.Text="Select text to comment on, or turn on tracking and edit the manuscript.";return;}
        marks.ScrollIntoView(x);
        var date=x.Utc==DateTime.MinValue?"":x.Utc.ToLocalTime().ToString("   d MMM yyyy HH:mm");
        detail.Text=x.Author+date+(x.EarlierAuthor==null?"":Environment.NewLine+"Originally inserted by "+x.EarlierAuthor)+Environment.NewLine+x.Text.Replace("\v"," ↵ ");
    }
    void ChangeNote(string action)
    {
        if(marks?.SelectedItem is not ReviewEntry x || x.Kind!=ReviewKind.Comment)return;
        int i=ReviewData.Entries.IndexOf(x);
        if(action=="delete")
        {
            if(!ConfirmReview("Delete this comment?"))return;
            ReviewData.Entries.RemoveAt(i);
        }
        else if(action=="edit")
        {
            var text=NoteDialog(x.Text);if(text==null)return;
            ReviewData.Entries[i]=x with {Text=text};
        }
        else ReviewData.Entries[i]=x with {Resolved=!x.Resolved};
        ResetReview();MarkDirty("Comment updated.");
    }
    bool ConfirmReview(string message)=>MessageBox.Show(this,message,"Review",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    void Decide(bool reject,bool all)
    {
        if(all && !ConfirmReview((reject?"Reject":"Accept")+" every pending text change? Comments will remain. Save a copy first if you need the review history."))return;
        try{ApplyDecision(reject,all?null:marks?.SelectedItem as ReviewEntry);LocateMark();}
        catch(Exception error){MessageBox.Show(this,error.Message,"Review",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void ApplyDecision(bool reject,ReviewEntry? only)
    {
        if(Editor.IsReadOnly)return;
        if(reject && fieldValuesVisible && !SetFieldValuesVisible(false))return;
        var map=new ManuscriptMap(Editor.Document);
        ReviewData.Check(map.Text);
        var ids=ReviewData.Entries.Where(x=>x.Kind!=ReviewKind.Comment && (only==null || only==x))
            .OrderBy(x=>x.Start).ThenBy(x=>x.Kind==ReviewKind.Insert?1:0).Reverse().Select(x=>x.Id).ToArray();
        if(ids.Length==0)return;
        reviewRedo.Clear();reviewUndo.Clear();
        if(reject)RememberReview(reviewUndo,map.Text);
        var saved=ReviewData.Copy();
        string original=map.Text;
        bool complete=false;
        reviewing=true;
        Editor.BeginChange();
        try
        {
            foreach(var id in ids)
            {
                var x=ReviewData.Entries.Single(t=>t.Id==id);
                // Rejecting both stages of a deleted insertion leaves no original text.
                if(!reject || (only==null && x.EarlierAuthor!=null)){ReviewData.Entries.Remove(x);continue;}
                var p=map.At(x.Start);
                var q=x.Start==x.End?p:map.At(x.End,true);
                if(p.Paragraph?.Parent!=q.Paragraph?.Parent || map.Text[x.Start..x.End].Contains('\ufffc'))
                    throw new InvalidOperationException("Review this structural change in the original document.");
                var value=x.Kind==ReviewKind.Delete?x.Text:"";
                var range=new TextRange(p,q);
                range.Text=value.Replace("\n",Environment.NewLine);
                var after=new ManuscriptMap(Editor.Document);
                if(after.Text!=map.Text[..x.Start]+value+map.Text[x.End..])
                    throw new InvalidOperationException("The layout prevented an exact reversal. Check the original document before continuing.");
                ReviewData.Entries.Remove(x);
                ReviewData.Splice(map.Text,after.Text,x.Start,x.End,x.Start+value.Length,Reviewer,false);
                if(x.EarlierAuthor!=null)ReviewData.Entries.Add(x.EarlierInsertion());
                map=after;
            }
            complete=true;
        }
        finally
        {
            try
            {
                Editor.EndChange();
                if(!complete)
                {
                    if(new ManuscriptMap(Editor.Document).Text!=original && Editor.CanUndo)Editor.Undo();
                    if(new ManuscriptMap(Editor.Document).Text==original)ManuscriptReview.Set(Editor.Document,saved);
                    reviewUndo.Clear();
                }
            }
            finally{reviewing=false;}
            reviewText=ReviewData.Active || reviewUndo.Count>0?new ManuscriptMap(Editor.Document).Text:null;
            DisplayReview();MarkDirty(complete?"Review updated.":"Review interrupted. Check the manuscript.");
        }
    }
}
