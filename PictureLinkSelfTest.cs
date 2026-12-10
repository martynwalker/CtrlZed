using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

public partial class MainWindow
{
    void CheckPicturesAndLinks(string temporary)
    {
        static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("Pictures and links — "+why);}
        void Move(Point point)
        {
            var screen=InlineHandles.PointToScreen(point);
            SetPagedCursorPosition((int)Math.Round(screen.X),(int)Math.Round(screen.Y));
            PumpInput();
        }
        void ButtonEvent(uint flags)=>SendKeys(new[]{new NativeInput{Type=0,Data=new InputUnion{Mouse=new MouseInput{Flags=flags}}}});
        CheckLinkExchange(temporary);
        var previous=Clipboard.GetDataObject();
        try
        {
            Editor.Document=new FlowDocument(new Paragraph());
            ApplyPage();
            Editor.Focus();
            Editor.CaretPosition=Editor.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            Clipboard.SetImage(BitmapSource.Create(1800,540,96,96,PixelFormats.Bgr32,null,new byte[1800*540*4],7200));
            PressPasteKeyChord();PumpInput();Editor.UpdateLayout();
            Check(EnumeratePictures().Any(),"Ctrl+V inserted no inline picture. Clipboard "+string.Join(",",Clipboard.GetDataObject()!.GetFormats())+
                " blocks "+string.Join(",",Editor.Document.Blocks.Select(b=>b.GetType().Name))+" focus "+Editor.IsKeyboardFocusWithin);
            var picture=EnumeratePictures().Single();
            Check(picture.ActualWidth<=pageWidth-pageMargins.Left-pageMargins.Right && picture.ActualWidth>100 &&
                Math.Abs(picture.ActualHeight/picture.ActualWidth-.3)<.01,"wide bitmap paste");
            foreach(var mode in new[]{EditorViewMode.Continuous,EditorViewMode.Paged})
            {
                ApplyBeta35ViewMode(mode,false);
                if(mode==EditorViewMode.Paged)FreshPagedLayout();
                ManuscriptScroll.ScrollToTop();PumpInput();Editor.UpdateLayout();
                var before=picture.ActualWidth;
                Move(picture.TranslatePoint(new Point(30,30),InlineHandles));
                ButtonEvent(2);ButtonEvent(4);
                Check(selectedInline==picture && !inlineBounds.IsEmpty && InlineHandles.Children.Count==5,"click "+mode);
                var corner=inlineBounds.BottomRight-new Vector(3,3);
                Move(corner);ButtonEvent(2);
                try{Check(dragCorner==3,"capture "+mode);Move(corner-new Vector(60,18));}
                finally{ButtonEvent(4);}
                PumpInput();Editor.UpdateLayout();
                Check(picture.ActualWidth<before-30 && Math.Abs(picture.ActualHeight/picture.ActualWidth-.3)<.01,"drag "+mode);
            }
            SizeInlinePicture(picture,200,3000);
            Check(picture.Height<=pageHeight-pageMargins.Top-pageMargins.Bottom,"portrait fit");
            SizeInlinePicture(picture,70,21);
            Check(picture.Width==70,"small image enlarged");
            SelectInlinePicture(null);
        }
        finally
        {
            if(previous==null)Clipboard.Clear();else Clipboard.SetDataObject(previous,true);
        }

    }

    void CheckLinkExchange(string temporary)
    {
        static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("Links — "+why);}
        var run=new Run("Read the guide today");
        Editor.Document=new FlowDocument(new Paragraph(run));ApplyPage();
        var uri=DocumentAddress.Parse("example.org/guide?a=1&b=2")!;
        Check(uri.Scheme=="https" && DocumentAddress.Parse("reader@example.org")?.Scheme=="mailto" &&
            DocumentAddress.Parse("file:///C:/example.exe")==null,"address validation");
        Editor.Selection.Select(run.ContentStart.GetPositionAtOffset(5),run.ContentStart.GetPositionAtOffset(14));
        SetDocumentLink(Editor.Selection.Start,Editor.Selection.End,null,"the guide",uri);
        Hyperlink Verify(FlowDocument doc,string source)
        {
            for(var p=doc.ContentStart;p!=null;p=p.GetNextContextPosition(LogicalDirection.Forward))
                if(LinkAt(p) is {} link)
                {
                    Check(link.NavigateUri==uri && new TextRange(link.ContentStart,link.ContentEnd).Text=="the guide",source+" address or label "+link.NavigateUri);
                    return link;
                }
            throw new InvalidOperationException(source+" lost hyperlink");
        }
        var current=Verify(Editor.Document,"selection");
        using var stream=new MemoryStream();
        WriteCzdArchive(stream);stream.Position=0;
        Verify(ReadCzdArchive(stream).Document,"CZD");
        var path=Path.Combine(temporary,"links.docx");
        DocxInterop.Save(path,Editor.Document);
        Verify(DocxInterop.Load(path),"DOCX");
        SetDocumentLink(current.ContentStart,current.ContentEnd,current,"the guide",new Uri("https://example.org/new"));
        Check(current.NavigateUri.AbsolutePath=="/new","edit");
        RemoveDocumentLink(current);
        Check(new TextRange(Editor.Document.ContentStart,Editor.Document.ContentEnd).Text.Trim()=="Read the guide today","unlink");
    }
}
