using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyFocusedReviewHighlight(StringBuilder report)
    {
        foreach(var mode in new[]{EditorViewMode.Continuous,EditorViewMode.Paged})
        {
            ApplyBeta35ViewMode(mode,false);
            zoomPercent=125;ApplyZoom();
            var doc=new FlowDocument();
            for(int i=0;i<40;i++)doc.Blocks.Add(new Paragraph(new Run($"Harbour survey, entry {i+1}. The crew returned to the quay.")));
            var target=new Paragraph(new Run("The survey team was "));
            target.Inlines.Add(new Run("ba"));
            target.Inlines.Add(new Bold(new Run("sed")));
            target.Inlines.Add(new Run(" at the old harbour office."));
            doc.Blocks.Add(target);
            string longText=string.Concat(Enumerable.Repeat("The next survey will cover the outer harbour and both approaches to the river. ",4));
            doc.Blocks.Add(new Paragraph(new Run(longText)));
            for(int i=0;i<30;i++)doc.Blocks.Add(new Paragraph(new Run("The afternoon crew checked the soundings against the chart.")));
            Editor.Document=doc;ApplyPage();
            var map=new ManuscriptMap(doc);
            int at=map.Text.IndexOf("based",StringComparison.Ordinal);
            int beyond=map.Text.IndexOf(longText,StringComparison.Ordinal);
            var inserted=new ReviewEntry(ReviewKind.Insert,at,at+5,"based","Alex Morgan",DateTime.UtcNow);
            var deleted=new ReviewEntry(ReviewKind.Delete,at+5,at+5," temporarily","Jo Ellis",DateTime.UtcNow);
            var wrapped=new ReviewEntry(ReviewKind.Insert,beyond,beyond+longText.Length,longText,"Jo Ellis",DateTime.UtcNow);
            ReviewData.Tracking=true;
            ReviewData.Entries.Add(new(ReviewKind.Insert,0,7,"Harbour","Jo Ellis",DateTime.UtcNow));
            ReviewData.Entries.AddRange(new[]{inserted,deleted,wrapped});
            ReviewData.Check(map.Text);
            ResetReview();RefreshBeta46PagedEditingLayout();PumpInput();
            if(mode==EditorViewMode.Paged)FreshPagedLayout();
            dirty=false;
            ShowReview();Activate();SetForegroundWindow(new WindowInteropHelper(this).Handle);PumpInput();
            var row=(ListBoxItem)marks!.ItemContainerGenerator.ContainerFromItem(inserted);
            var click=row.PointToScreen(new Point(row.ActualWidth/2,row.ActualHeight/2));
            SetPagedCursor((int)Math.Round(click.X),(int)Math.Round(click.Y));
            SendKeys(new[]{
                new NativeInput{Type=0,Data=new InputUnion{Mouse=new MouseInput{Flags=2}}},
                new NativeInput{Type=0,Data=new InputUnion{Mouse=new MouseInput{Flags=4}}}
            });
            PumpInput();PumpInput();
            RequireReliability(marks.IsKeyboardFocusWithin && Equals(marks.SelectedItem,inserted) && Editor.Selection.Text=="based",
                $"{mode} did not select the insertion with keyboard focus in the review list.");
            RequireReliability(CommentGutter.Visibility==Visibility.Collapsed && !ReviewHighlight.IsHitTestVisible,
                "The revision highlight depends on a comment gutter or intercepts editing.");
            var start=PagedEditor.TranslatePoint(PagedEditor.GetProjectedCharacterRect(map.At(at)).TopLeft,ReviewHighlight);
            var end=PagedEditor.TranslatePoint(PagedEditor.GetProjectedCharacterRect(map.At(at+5)).TopLeft,ReviewHighlight);
            var band=ReviewHighlight.Children.OfType<Rectangle>().Single();
            RequireReliability(Math.Abs(Canvas.GetLeft(band)-start.X)<4 && Math.Abs(Canvas.GetLeft(band)+band.Width-end.X)<5 &&
                Math.Abs(Canvas.GetTop(band)-start.Y)<4,"The review highlight did not match the word boundaries.");
            // Check rendered pixels on the actual window, not just the selection or brush.
            var bitmap=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth),(int)Math.Ceiling(ActualHeight),96,96,PixelFormats.Pbgra32);
            bitmap.Render(this);
            var corner=band.TranslatePoint(new Point(0,0),this);
            int width=(int)band.Width,height=(int)band.Height;
            var bytes=new byte[4*width*height];
            bitmap.CopyPixels(new Int32Rect((int)corner.X,(int)corner.Y,width,height),bytes,width*4,0);
            int green=0;
            for(int i=0;i<bytes.Length;i+=4)
                if(bytes[i+1]>bytes[i]+16 && bytes[i+1]>bytes[i+2]+16)green++;
            RequireReliability(green>width*height/5,$"{mode} did not paint a visible green highlight while the list had focus.");
            CaptureReliabilityWindow(this,mode==EditorViewMode.Paged?"CtrlZed562Paged.png":"CtrlZed562Continuous.png");
            ManuscriptScroll.ScrollToTop();PumpInput();PumpInput();
            RequireReliability(ReviewHighlight.Children.Count==0,"A stale highlight remained after scrolling away.");
            LocateMark();PumpInput();PumpInput();
            RequireReliability(ReviewHighlight.Children.Count==1,"Go to text did not restore the highlight.");
            marks.SelectedItem=deleted;PumpInput();PumpInput();
            RequireReliability(ReviewHighlight.Children.OfType<Rectangle>().Single().Width==4,"A deletion needs a visible position marker.");
            marks.SelectedItem=wrapped;PumpInput();PumpInput();
            RequireReliability(ReviewHighlight.Children.Count>=2 && ReviewHighlight.Children.OfType<Rectangle>().All(r=>r.Height<60),
                "Wrapped text must highlight individual lines.");
            CloseReview();PumpInput();
            RequireReliability(ReviewHighlight.Children.Count==0 && !dirty && new ManuscriptMap(CloneDocument(true)).Text==map.Text,
                "Review highlighting survived closing, dirtied the manuscript or changed print text.");
            report.AppendLine($"PASS: {mode} at 125% with no comments, real mouse selection, list focus, {green} green pixels, scroll, deletion and wrapped text.");
        }
    }
}
