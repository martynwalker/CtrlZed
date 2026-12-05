using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    DispatcherOperation? pendingReveal,markerRefresh;
    List<(ReviewEntry Note,TextPointer Anchor)>? commentAnchors;

    void InstallCommentMarkers()
    {
        ManuscriptScroll.ScrollChanged+=(_,_)=>QueueCommentMarkers();
        CommentOverlay.SizeChanged+=(_,_)=>QueueCommentMarkers();
        PagedEditor.ActivePageChanged+=(_,_)=>QueueCommentMarkers();
        PagedEditor.SizeChanged+=(_,_)=>QueueCommentMarkers();
        Editor.TextChanged+=(_,_)=>{highlightedReview=null;commentAnchors=null;QueueCommentMarkers();};
        Loaded+=(_,_)=>QueueCommentMarkers();
    }

    // Use the projected line in both views. A paragraph can span several sheets.
    // Wait for the docked pane, zoom and page layout before moving the outer scroll viewer.
    void RevealReviewLine(ReviewEntry entry,TextPointer anchor)
    {
        pendingReveal?.Abort();
        var document=Editor.Document;
        void Reveal(int attempts)
        {
            if(!ReferenceEquals(document,Editor.Document) || (marks?.SelectedItem as ReviewEntry)?.Id!=entry.Id)return;
            if(!PagedEditor.IsPaged)PagedEditor.InvalidateMeasure();
            UpdateLayout();
            if(beta46PagedGeometryDirty)UpdateBeta46PagedGeometry();
            PagedEditor.ActivatePageForCaret();
            UpdateLayout();
            var rect=PagedEditor.GetProjectedCharacterRect(anchor);
            if(!rect.IsEmpty)
            {
                var pt=PagedEditor.TranslatePoint(rect.TopLeft,ManuscriptScroll);
                var scroll=ManuscriptScroll;
                scroll.ScrollToVerticalOffset(Math.Max(0,scroll.VerticalOffset+pt.Y-scroll.ViewportHeight*0.35));
                if(pt.X<12 || pt.X>scroll.ViewportWidth-32)
                    scroll.ScrollToHorizontalOffset(Math.Max(0,scroll.HorizontalOffset+pt.X-scroll.ViewportWidth*0.25));
            }
            QueueCommentMarkers();
            if(attempts>0)pendingReveal=Dispatcher.InvokeAsync(()=>Reveal(attempts-1),DispatcherPriority.ContextIdle);
        }
        pendingReveal=Dispatcher.InvokeAsync(()=>Reveal(1),DispatcherPriority.Loaded);
    }

    void QueueCommentMarkers()
    {
        if(CommentOverlay==null || !IsLoaded || markerRefresh?.Status==DispatcherOperationStatus.Pending)return;
        markerRefresh=Dispatcher.InvokeAsync(DrawCommentMarkers,DispatcherPriority.Background);
    }

    void DrawCommentMarkers()
    {
        DrawReviewHighlight();
        CommentOverlay.Children.Clear();
        if(!IsLoaded || CommentGutter.Visibility!=Visibility.Visible || !ReferenceEquals(Editor.Document,reviewedDocument))return;
        if(commentAnchors==null)
        {
            var map=new ManuscriptMap(Editor.Document);
            commentAnchors=ReviewData.Entries.Where(x=>x.Kind==ReviewKind.Comment && x.Start<=map.Text.Length)
                .OrderBy(x=>x.Start).Select(x=>(x,map.At(x.Start))).ToList();
        }
        // Use the paper margin when visible, otherwise keep a narrow strip beside
        // the scroll viewer. No marker is part of the printable FlowDocument.
        double right=PagedEditor.TranslatePoint(new Point(pageWidth,0),CommentOverlay).X;
        double body=PagedEditor.TranslatePoint(new Point(pageWidth-pageMargins.Right,0),CommentOverlay).X;
        double x=right-36>=body && right<=ManuscriptScroll.ViewportWidth?right-36:CommentOverlay.ActualWidth-30;
        var groups=new List<(double Y,List<ReviewEntry> Notes)>();
        foreach(var (note,anchor) in commentAnchors)
        {
            var rect=PagedEditor.GetProjectedCharacterRect(anchor);
            if(rect.IsEmpty)continue;
            double y=PagedEditor.TranslatePoint(new Point(rect.Left,rect.Top+rect.Height/2),CommentOverlay).Y;
            if(y<0 || y>ManuscriptScroll.ViewportHeight)continue;
            if(groups.Count==0 || y-groups[^1].Y>=23)groups.Add((y,new()));
            groups[^1].Notes.Add(note);
        }
        var selected=(marks?.SelectedItem as ReviewEntry)?.Id;
        foreach(var group in groups)
        {
            var notes=group.Notes;
            bool active=notes.Any(n=>n.Id==selected),resolved=notes.All(n=>n.Resolved);
            var label=string.Join(Environment.NewLine,notes.Select(n=>$"{n.Author} — {n.Text}"));
            var icon=new TextBlock{FontFamily=new FontFamily("Segoe MDL2 Assets"),Text="\uE90A",FontSize=15,VerticalAlignment=VerticalAlignment.Center};
            var content=new StackPanel{Orientation=Orientation.Horizontal};
            content.Children.Add(icon);
            if(notes.Count>1)content.Children.Add(new TextBlock{Text=notes.Count.ToString(),FontSize=10,VerticalAlignment=VerticalAlignment.Center});
            var button=new Button{Width=29,Height=22,Content=content,Padding=new Thickness(0),Focusable=false,
                Background=active?Brushes.Gold:resolved?Brushes.Gainsboro:Brushes.LemonChiffon,
                BorderBrush=active?Brushes.DarkGoldenrod:Brushes.Gray,Tag=notes[0].Id,
                ToolTip=new TextBlock{Text=label,MaxWidth=350,TextWrapping=TextWrapping.Wrap}};
            AutomationProperties.SetName(button,"Open comment. "+label);
            button.Click+=(_,_)=>
            {
                int previous=notes.FindIndex(n=>n.Id==(marks?.SelectedItem as ReviewEntry)?.Id);
                var target=notes[(previous+1)%notes.Count];
                ShowReview();
                marks!.SelectedItem=ReviewData.Entries.FirstOrDefault(n=>n.Id==target.Id);
                LocateMark();
            };
            Canvas.SetLeft(button,Math.Max(0,x));Canvas.SetTop(button,Math.Max(0,group.Y-11));
            CommentOverlay.Children.Add(button);
        }
    }
}
