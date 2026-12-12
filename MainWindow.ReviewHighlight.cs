using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CtrlZed;

public partial class MainWindow
{
    // The review list owns keyboard focus while browsing. Draw the selected
    // entry independently of WPF's focus-dependent RichTextBox selection.
    (ReviewEntry Entry, TextPointer Start, TextPointer End)? highlightedReview;

    void DrawReviewHighlight()
    {
        ReviewHighlight.Children.Clear();
        if(!IsLoaded || !ReferenceEquals(Editor.Document,reviewedDocument) ||
           marks?.SelectedItem is not ReviewEntry entry)
        {
            highlightedReview=null;
            return;
        }
        if(highlightedReview is not {} cached || !ReferenceEquals(cached.Entry,entry))
        {
            var map=new ManuscriptMap(Editor.Document);
            if(entry.Start<0 || entry.End<entry.Start || entry.End>map.Text.Length)return;
            var start=map.At(entry.Start);
            highlightedReview=(entry,start,entry.End==entry.Start?start:map.At(entry.End,true));
        }
        var (_,first,end)=highlightedReview.Value;
        var viewport=new Rect(0,0,ManuscriptScroll.ViewportWidth,ManuscriptScroll.ViewportHeight);
        if(viewport.Width<=0 || viewport.Height<=0)return;
        ReviewHighlight.Clip=new RectangleGeometry(viewport);
        var (fill,edge)=entry.Kind switch
        {
            ReviewKind.Format=>(Color.FromArgb(92,113,181,255),Color.FromRgb(36,86,159)),
            ReviewKind.Insert=>(Color.FromArgb(96,78,213,126),Color.FromRgb(12,117,62)),
            ReviewKind.Delete=>(Color.FromArgb(210,202,46,48),Color.FromRgb(151,23,27)),
            _=>(Color.FromArgb(116,255,208,34),Color.FromRgb(173,111,0))
        };
        var tint=new SolidColorBrush(fill);
        var outline=new SolidColorBrush(edge);
        tint.Freeze();outline.Freeze();

        void Paint(Rect area,bool point)
        {
            if(!area.IntersectsWith(viewport))return;
            var band=new Rectangle
            {
                Width=area.Width,Height=area.Height,Fill=point?outline:tint,
                Stroke=outline,StrokeThickness=1.25,RadiusX=1.5,RadiusY=1.5
            };
            Canvas.SetLeft(band,area.X);Canvas.SetTop(band,area.Y);
            ReviewHighlight.Children.Add(band);
        }

        // Project each visual line separately so wrapping, zoom and the gaps
        // between sheets never turn a selection into one large rectangle.
        TextPointer line=first;
        var top=ReviewHighlight.TranslatePoint(new Point(0,0),PagedEditor);
        if(top.Y>0 && PagedEditor.GetProjectedCharacterRect(first).Bottom<top.Y)
        {
            var source=PagedEditor.ProjectedToSource(new Point(pageMargins.Left,Math.Max(0,top.Y-40)));
            var nearby=Editor.GetPositionFromPoint(EditorSurfaceGrid.TranslatePoint(source,Editor),true)?.GetLineStartPosition(0);
            if(nearby!=null && nearby.CompareTo(first)>0 && nearby.CompareTo(end)<0)line=nearby;
        }
        while(true)
        {
            var a=PagedEditor.GetProjectedCharacterRect(line);
            if(a.IsEmpty)break;
            var start=PagedEditor.TranslatePoint(a.TopLeft,ReviewHighlight);
            if(start.Y>viewport.Bottom)break;
            var bottom=PagedEditor.TranslatePoint(a.BottomRight,ReviewHighlight);
            var next=line.GetLineStartPosition(1);
            var stop=next!=null && next.CompareTo(end)<0?next:end;
            if(line.Paragraph is {} paragraph && paragraph.ContentEnd.CompareTo(stop)<0)
                stop=paragraph.ContentEnd;
            double right=start.X;
            if(stop.CompareTo(line)>0)
            {
                var b=PagedEditor.GetProjectedCharacterRect(stop,LogicalDirection.Backward);
                if(!b.IsEmpty)
                {
                    var tail=PagedEditor.TranslatePoint(b.BottomRight,ReviewHighlight);
                    right=tail.X;
                    bottom.Y=Math.Max(bottom.Y,tail.Y);
                }
            }
            bool point=Math.Abs(right-start.X)<1;
            Paint(new Rect(Math.Min(start.X,right)-(point?2:1),start.Y-1,
                point?4:Math.Abs(right-start.X)+2,Math.Max(10,bottom.Y-start.Y+2)),point);
            if(next==null || next.CompareTo(line)<=0 || next.CompareTo(end)>=0)break;
            line=next;
        }
    }
}
