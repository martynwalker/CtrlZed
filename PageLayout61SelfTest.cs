using System.Printing;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyPageLayout61(StringBuilder report)
    {
        var failures=new List<Exception>();
        void Test(string name,Action test)
        {
            try{test();report.AppendLine("PASS: "+name);}
            catch(Exception error){report.AppendLine("FAIL: "+name+" — "+error);failures.Add(error);}
        }
        Test("Page Setup, custom paper, margins and precision",VerifyPageSetup61);
        Test("Printer limits, sparse page scale and preview controls",VerifyPrintPreview61);
        Test("Picture fitting, document round trip and floating bounds",VerifyPagePictures61);
        Test("Field values, print copy, new pagination and original codes",VerifyPageFields61);
        Test("Table widths, merged headings, oversized rows and continuation page fields",VerifyTablePagination61);
        Test("Print selection with original pagination",PrintPages611.Verify);
        Test("Live preview, printer selection and explicit print only",VerifyLivePrint611);
        try{CheckPrinterSetup611(report);}
        catch(Exception error){report.AppendLine("FAIL: Printer setup — "+error);failures.Add(error);}
        if(failures.Count>0)throw new AggregateException(failures);
    }

    sealed class SparseSheet61 : DocumentPaginator
    {
        public override int PageCount=>1;
        public override bool IsPageCountValid=>true;
        public override Size PageSize {get;set;}=new Size(500,700);
        public override IDocumentPaginatorSource Source {get;}=new FlowDocument();
        public override DocumentPage GetPage(int pageNumber)
        {
            if(pageNumber!=0)return DocumentPage.Missing;
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())dc.DrawRectangle(Brushes.Black,null,new Rect(120,160,20,30));
            var sheet=new Rect(new Point(),PageSize);
            return new DocumentPage(visual,PageSize,sheet,sheet);
        }
    }

    void VerifyPrintPreview61()
    {
        var landscape=new Size(1123,794);
        RequireReliability(PrinterLayout.Orient(794,1123,PageOrientation.ReverseLandscape)==landscape &&
            PrinterLayout.Orient(1123,794,PageOrientation.Landscape)==landscape &&
            PrinterLayout.Orient(1123,794,PageOrientation.ReversePortrait)==new Size(794,1123) &&
            PrinterLayout.Orient(double.NaN,800,null)==null,"Invalid printer orientation or paper dimensions.");
        var edges=PrinterLayout.PrintableInsets(landscape,25,35,1048,719);
        RequireReliability(edges==new Thickness(25,35,50,40) &&
            PrinterLayout.PrintableInsets(landscape,0,0,794,1123)==null &&
            PrinterLayout.BodyMargins(new Thickness(40,32,30,60),edges!.Value,true,true)==new Thickness(40,55,50,60),
            "Incorrect asymmetric printer margins or header space.");

        var sparse=new HeaderFooterPaginator(new SparseSheet61(),"","",(s,_,_)=>s);
        var page=sparse.GetPage(0);
        foreach(int factor in new[]{1,2})
        {
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen())dc.DrawRectangle(PageDrawing.PaperBrush(page),null,new Rect(0,0,500/factor,700/factor));
            var bitmap=new RenderTargetBitmap(500/factor,700/factor,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var pixels=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];
            bitmap.CopyPixels(pixels,bitmap.PixelWidth*4,0);
            bool Ink(int x,int y)=>pixels[((y/factor)*bitmap.PixelWidth+x/factor)*4+3]>128;
            RequireReliability(Ink(130,170) && !Ink(100,170) && !Ink(145,170) && !Ink(130,200) && !Ink(430,600),
                "A sparse mark moved or stretched at scale 1/"+factor);
        }

        var original=Editor.Document;
        var settings=(pageWidth,pageHeight,pageMargins,headerText,footerText,dirty);
        try
        {
            pageWidth=794;pageHeight=1123;pageMargins=new Thickness(72);
            headerText="CtrlZed\t\tPage layout";
            footerText="Page {page} of {pages}";
            var doc=new FlowDocument();
            for(int i=0;i<2;i++)
            {
                doc.Blocks.Add(new Paragraph(new Run(i==0?"Passage plan":"Harbour notes"))
                    {FontSize=30,Foreground=Brushes.Teal,Margin=new Thickness(0,0,0,18),BreakPageBefore=i==1});
                doc.Blocks.Add(new Paragraph(new Run("Sheet {page} of {pages}     •     South coast"))
                    {FontSize=15,FontWeight=FontWeights.Bold});
                doc.Blocks.Add(new Paragraph(new Run(i==0?"Allow time to check the tide before departure.":
                    "At first light the wind dropped. From the quay we could hear the halyards tapping against the masts.")){FontSize=18});
            }
            Editor.Document=doc;ApplyPage();
            var layout=new PrinterLayout(landscape,edges,true);
            var paginator=CreatePreviewPaginator(landscape,edges);
            RequireReliability(paginator.PageCount==2 && paginator.GetPage(0).Size==landscape &&
                pageWidth==794 && pageHeight==1123 && pageMargins==new Thickness(72),
                "Printer paper changed the document or did not match preview.");
            var dialog=new PagePreviewWindow(paginator){Owner=this,Width=920,Height=690};
            try
            {
                dialog.Show();PumpInput();dialog.UpdateLayout();dialog.VerifyNavigation61();PumpInput();
                CaptureReliabilityWindow(dialog,"CtrlZed61Preview.png");
            }
            finally{dialog.Close();}
        }
        finally
        {
            Editor.Document=original;
            (pageWidth,pageHeight,pageMargins,headerText,footerText,dirty)=settings;
            ApplyPage();
        }
    }
}
