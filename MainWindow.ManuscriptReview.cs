using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Input;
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
    Button? otherEnd;

    void InstallReviewCommands(MenuItem menu)
    {
        trackingItem=new MenuItem{Header="_Track Changes",IsCheckable=true};
        trackingItem.Click+=(_,_)=>SetTracking(trackingItem.IsChecked);
        reviewItem=new MenuItem();
        reviewItem.Click+=(_,_)=>ShowReview();
        var add=new MenuItem{Header="New Comment…"};
        add.Click+=Comment_Click;
        menu.Items.Add(trackingItem);menu.Items.Add(reviewItem);menu.Items.Add(add);
        var find66=new MenuItem{Header="Find Comments and Mentions…"};
        find66.Click+=(_,_)=>FindNotes66();
        menu.Items.Add(find66);
        var revisions73=new MenuItem{Header="Review Word Revisions…"};
        revisions73.Click+=(_,_)=>WordDecisions73.Show(this);
        menu.Items.Add(revisions73);InstallReviewMoves(menu);menu.Items.Add(new Separator());
        var consistency=new MenuItem{Header="Check Consistenc_y…",Tag="CtrlZedConsistency62"};
        consistency.Click+=(_,_)=>ShowConsistency62();
        menu.Items.Add(consistency);
        DisplayReview();
    }
    void ResetReview()
    {
        reviewUndo.Clear();reviewRedo.Clear();
        reviewedDocument=Editor.Document;
        pendingReview=null;ResetReviewMoves();RefreshReviewSnapshot();
        DisplayReview();
    }
    void SetTracking(bool enabled)
    {
        ReviewData.Tracking=enabled;
        ResetReview();UpdateTitle();
        MarkDirty(enabled?"Tracking text and formatting changes.":"Tracking stopped. Existing changes remain available for review.");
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
        if(Editor.IsReadOnly)return;
        string? note=NoteDialog("",out var style67,out var picture70);
        if(note==null)return;
        var map=new ManuscriptMap(Editor.Document);
        var entry=new ReviewEntry(ReviewKind.Comment,map.Offset(Editor.Selection.Start),map.Offset(Editor.Selection.End),note,Reviewer,DateTime.UtcNow){NoteStyle=style67,Picture70=picture70};
        CommitReviewEdit(()=>ReviewData.Entries.Add(entry),"Comment added.");
        ShowReview();
        marks!.SelectedItem=entry;LocateMark();
    }
    string? NoteDialog(string original,out string style67,out string? picture70,string? replyingTo=null,string initial="",string? attachment=null)
    {
        var w=new Window{Owner=this,Title=replyingTo??"Comment",Width=650,Height=600,MinWidth=440,MinHeight=480,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new DockPanel{Margin=new Thickness(14)};
        var doc=new FlowDocument{PagePadding=new Thickness(0)};
        int offset=0;
        foreach(var line in original.Split('\n'))
        {
            var para=new Paragraph{Margin=new Thickness(0)};
            CommentStyle67.Populate(para.Inlines,line,initial?.Length==original.Length?initial.Substring(offset,line.Length):"");
            doc.Blocks.Add(para);offset+=line.Length+1;
        }
        var box=new RichTextBox(doc){AllowDrop=false,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Brushes.LightYellow,Padding=new Thickness(8)};
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var ok=new Button{Content=replyingTo==null?"Save comment":"Save reply",Padding=new Thickness(12,4,12,4),Margin=new Thickness(5)};
        DataObject.AddPastingHandler(box,(_,e)=>{
            if(e.DataObject.GetDataPresent(DataFormats.UnicodeText))e.FormatToApply=DataFormats.UnicodeText;
            else e.CancelCommand();
        });
        (string Text,string Mask) saved=("","");
        ok.Click+=(_,_)=>{
            try{saved=CommentStyle67.Read(doc);if(!string.IsNullOrWhiteSpace(saved.Text))w.DialogResult=true;else MessageBox.Show(w,"Enter a comment or caption before saving.");}
            catch(InvalidOperationException ex){MessageBox.Show(w,ex.Message);}
        };
        buttons.Children.Add(ok);buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Margin=new Thickness(5),Padding=ok.Padding});
        DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
        var bar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,8)};
        var names=new ComboBox{IsEditable=true,Width=180,ToolTip="Type a name or choose a reviewer"};
        names.ItemsSource=Notes66().SelectMany(n=>n.Tags.Append(n.Author)).Where(n=>!string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n=>n).ToArray();
        var insert=new Button{Content="Insert @mention",Padding=new Thickness(8,3,8,3)};
        insert.Click+=(_,_)=>{
            var name=names.Text.Trim().TrimStart('@').Trim();
            if(name.Length==0 || name.Length>100 || name.IndexOfAny(new[]{'[',']','\r','\n'})>=0)
            {MessageBox.Show(w,"Enter a name of up to 100 characters without square brackets.");return;}
            box.Selection.Text=" @["+name+"] ";
            box.CaretPosition=box.Selection.End;box.Focus();
        };
        bar.Children.Add(names);bar.Children.Add(insert);
        DockPanel.SetDock(bar,Dock.Top);panel.Children.Add(bar);
        var tools=new WrapPanel{Margin=new Thickness(0,0,0,6)};
        void Tool(string label,ICommand command)=>tools.Children.Add(new Button{Content=label,Command=command,CommandTarget=box,Focusable=false,Padding=new Thickness(9,3,9,3)});
        Tool("Bold",EditingCommands.ToggleBold);Tool("Italic",EditingCommands.ToggleItalic);
        Tool("Underline",EditingCommands.ToggleUnderline);
        void Apply68(string caption,Action apply)
        {
            var button=new Button{Content=caption,Focusable=false,Padding=new Thickness(8,3,8,3)};
            button.Click+=(_,_)=>{if(!box.Selection.IsEmpty)apply();box.Focus();};
            tools.Children.Add(button);
        }
        Apply68("Strikeout",()=>{
            var selection=box.Selection;
            var decorations=(selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection)?.Clone()??new TextDecorationCollection();
            var strike=decorations.FirstOrDefault(t=>t.Location==TextDecorationLocation.Strikethrough);
            if(strike==null)decorations.Add(TextDecorations.Strikethrough[0]);else decorations.Remove(strike);
            selection.ApplyPropertyValue(Inline.TextDecorationsProperty,decorations);
        });
        void Script68(BaselineAlignment mode)=>box.Selection.ApplyPropertyValue(Inline.BaselineAlignmentProperty,
            Equals(box.Selection.GetPropertyValue(Inline.BaselineAlignmentProperty),mode)?BaselineAlignment.Baseline:mode);
        Apply68("x²",()=>Script68(BaselineAlignment.Superscript));
        Apply68("x₂",()=>Script68(BaselineAlignment.Subscript));
        var web69=new Button{Content="Web link…",Padding=new Thickness(8,3,8,3),Focusable=false};
        web69.Click+=(_,_)=>{
            var prompt=new Window{Owner=w,Title="Insert web link",Width=460,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var body=new StackPanel{Margin=new Thickness(14)};
            var address=new TextBox{Text="https://",Padding=new Thickness(5)};
            var add69=new Button{Content="Insert link",IsDefault=true,Padding=new Thickness(6)};
            var label71=new TextBox{Text=box.Selection.Text.Trim(),MaxLength=160,Padding=new Thickness(5)};
            body.Children.Add(new TextBlock{Text="Display text (optional)"});
            body.Children.Add(label71);
            body.Children.Add(new TextBlock{Text="Web address"});
            body.Children.Add(address);body.Children.Add(add69);prompt.Content=body;
            prompt.Loaded+=(_,_)=>{address.Focus();address.SelectAll();};
            add69.Click+=(_,_)=>{
                if(!ReviewLinks69.Split(address.Text.Trim(),null).Any(x=>x.Url!=null && x.Value==address.Text.Trim()))
                {MessageBox.Show(prompt,"Enter a complete HTTP or HTTPS address without login details.");return;}
                var name71=label71.Text.Trim();
                if(name71.Length>0 && (!ReviewLinks69.Label71(name71) ||
                    !ReviewLinks69.Split("["+name71+"]("+address.Text.Trim()+")",null).Any(x=>x.Value==name71 && x.Url!=null)))
                {MessageBox.Show(prompt,"Use one line of up to 160 characters without square brackets.");return;}
                prompt.DialogResult=true;
            };
            if(prompt.ShowDialog()==true)
            {
                var name71=label71.Text.Trim();
                var range=new TextRange(box.Selection.Start,box.Selection.End);
                range.Text=name71.Length==0?" "+address.Text.Trim()+" ":"["+name71+"]("+address.Text.Trim()+")";
                box.CaretPosition=range.End;
                box.Focus();
            }
        };
        tools.Children.Add(web69);
        void Picker72(string title,string[] options,Action<int> set)
        {
            var picker=new ComboBox{ItemsSource=options.Prepend(title).ToArray(),SelectedIndex=0,ToolTip=title,MinWidth=92,Margin=new Thickness(2)};
            picker.SelectionChanged+=(_,_)=>{
                if(picker.SelectedIndex<=0)return;
                int index=picker.SelectedIndex;
                picker.SelectedIndex=0;
                if(box.Selection.IsEmpty){MessageBox.Show(w,"Select the words to format first.");return;}
                set(index);box.Focus();
            };
            tools.Children.Add(picker);
        }
        Picker72("Text colour",new[]{"Red","Blue","Green","Purple","Orange","Navy","Grey"},i=>
            box.Selection.ApplyPropertyValue(TextElement.ForegroundProperty,CommentStyle67.Paint(CommentStyle67.Ink[i])));
        Picker72("Highlight",new[]{"Yellow","Cyan","Green","Remove"},i=>
            box.Selection.ApplyPropertyValue(TextElement.BackgroundProperty,i==4?Brushes.Transparent:CommentStyle67.Paint(CommentStyle67.Paper[i])));
        Picker72("Font size",CommentStyle67.Points.Skip(1).Select(v=>v+" pt").ToArray(),i=>
            box.Selection.ApplyPropertyValue(TextElement.FontSizeProperty,CommentStyle67.Points[i]*96d/72));
        Apply68("Clear styles",()=>box.Selection.ClearAllProperties());
        Tool("Undo",ApplicationCommands.Undo);Tool("Redo",ApplicationCommands.Redo);
        DockPanel.SetDock(tools,Dock.Top);panel.Children.Add(tools);
        var readPicture70=ReviewPicture70.Editor(w,panel,attachment);
        panel.Children.Add(box);w.Content=panel;
        w.Loaded+=(_,_)=>{box.Focus();box.CaretPosition=doc.ContentEnd;};
        bool accepted=w.ShowDialog()==true;style67=saved.Mask;picture70=readPicture70();return accepted?saved.Text:null;
    }
    void ShowReview()
    {
        CloseConsistency62();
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
        var history=new WrapPanel();Docked(history,Dock.Bottom);
        void HistoryButton(string label,RoutedCommand command)
        {
            var b=Add(history,label,()=>{});
            b.Command=command;b.CommandTarget=Editor;
        }
        HistoryButton("Undo",ApplicationCommands.Undo);HistoryButton("Redo",ApplicationCommands.Redo);
        otherEnd=Add(history,"Other end of move",()=>{
            if(marks?.SelectedItem is ReviewEntry {MoveId:not null} x)
                marks.SelectedItem=ReviewData.Entries.FirstOrDefault(y=>y.MoveId==x.MoveId && y.Id!=x.Id);
        });
        var decisions=new WrapPanel();Docked(decisions,Dock.Bottom);
        acceptOne=Add(decisions,"Accept",()=>Decide(false,false));rejectOne=Add(decisions,"Reject",()=>Decide(true,false));
        acceptAll=Add(decisions,"Accept all…",()=>Decide(false,true));rejectAll=Add(decisions,"Reject all…",()=>Decide(true,true));
        var notes=new WrapPanel();Docked(notes,Dock.Bottom);
        replyNote=Add(notes,"Reply…",()=>ChangeNote("reply"));
        editNote=Add(notes,"Edit…",()=>ChangeNote("edit"));
        resolveNote=Add(notes,"Resolve",()=>ChangeNote("resolve"));
        deleteNote=Add(notes,"Delete…",()=>ChangeNote("delete"));
        Docked(CreateThreadView(),Dock.Bottom);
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
        int notes=ReviewData.Entries.Count(x=>x.Kind==ReviewKind.Comment),changes=ReviewData.Entries.Count-notes-ReviewData.Entries.Count(x=>x.MoveId!=null && x.Kind==ReviewKind.Delete);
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
        DisplayThread(note?x:null);
        otherEnd!.Visibility=x?.MoveId==null?Visibility.Collapsed:Visibility.Visible;
        acceptOne!.Content=x?.MoveId==null?"Accept":"Accept move";
        rejectOne!.Content=x?.MoveId==null?"Reject":"Reject move";
        acceptOne!.IsEnabled=rejectOne!.IsEnabled=x!=null && !note && !Editor.IsReadOnly;
        detail!.Background=note?Brushes.LightYellow:Brushes.White;
        detail.Foreground=x?.Kind==ReviewKind.Delete?Brushes.DarkRed:x?.Kind==ReviewKind.Insert?Brushes.DarkGreen:Brushes.Black;
        if(x==null){detail.Text="Select text to comment on, or turn on tracking and edit the manuscript.";return;}
        marks.ScrollIntoView(x);
        var date=x.Utc==DateTime.MinValue?"":x.Utc.ToLocalTime().ToString("   d MMM yyyy HH:mm");
        detail.Text=x.Author+date+(x.EarlierAuthor==null?"":Environment.NewLine+"Originally inserted by "+x.EarlierAuthor)+Environment.NewLine+x.Text.Replace("\v"," ↵ ");
        if(x.Kind==ReviewKind.Format)detail.Text=x.Author+date+Environment.NewLine+ReviewFormatting.Describe(x)+Environment.NewLine+x.Text;
        if(x.MoveId!=null)detail.Text+="\nAccept or reject applies to both ends of this move.";
    }
    void ChangeNote(string action)
    {
        if(Editor.IsReadOnly || marks?.SelectedItem is not ReviewEntry x || x.Kind!=ReviewKind.Comment)return;
        EditThread(x,action);
    }
    bool ConfirmReview(string message)=>MessageBox.Show(this,message,"Review",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    void Decide(bool reject,bool all)
    {
        if(all && !ConfirmReview((reject?"Reject":"Accept")+" all pending text, formatting and move changes? Comments will remain."))return;
        try{ApplyDecision(reject,all?null:marks?.SelectedItem as ReviewEntry);LocateMark();}
        catch(Exception error){MessageBox.Show(this,error.Message,"Review",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void ApplyDecision(bool reject,ReviewEntry? only)
    {
        if(Editor.IsReadOnly)return;
        if(reject && fieldValuesVisible && !SetFieldValuesVisible(false))return;
        var map=new ManuscriptMap(Editor.Document);
        ReviewData.Check(map.Text);
        // First undo formatting on the current text. Then reverse body edits
        // right to left. Undoing an insertion can remove overlapping format
        // proposals, and one move decision always includes the other end.
        var ids=ReviewData.Entries.Where(x=>x.Kind!=ReviewKind.Comment &&
                (only==null || only.Id==x.Id || only.MoveId!=null && only.MoveId==x.MoveId))
            .OrderBy(x=>x.Kind==ReviewKind.Format?1:0).ThenBy(x=>x.Start)
            .ThenBy(x=>x.Kind==ReviewKind.Insert?1:0).Reverse().Select(x=>x.Id).ToArray();
        if(ids.Length==0)return;
        CommitReviewEdit(()=>
        {
            if(!reject)
            {
                var selected=ids.ToHashSet();
                ReviewData.Entries.RemoveAll(x=>selected.Contains(x.Id));
                return;
            }
            foreach(var id in ids)
            {
                var x=ReviewData.Entries.Single(t=>t.Id==id);
                ReviewData.Entries.Remove(x);
                if(only==null && x.EarlierAuthor!=null)continue;
                if(x.Kind==ReviewKind.Format)
                {
                    ReviewFormatting.Apply(map,x.Start,x.Before);
                    map=new ManuscriptMap(Editor.Document);
                    continue;
                }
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
                ReviewData.Splice(map.Text,after.Text,x.Start,x.End,x.Start+value.Length,Reviewer,false);
                if(x.EarlierAuthor!=null)ReviewData.Entries.Add(x.EarlierInsertion());
                if(x.Before.Length!=0)
                {
                    ReviewFormatting.Apply(after,x.Start,x.Before);
                    after=new ManuscriptMap(Editor.Document);
                }
                map=after;
            }
        },reject?"Changes rejected.":"Changes accepted.");
    }
}
