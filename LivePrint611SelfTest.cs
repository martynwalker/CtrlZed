using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using System.Windows.Xps.Packaging;
using System.Diagnostics;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    // Use the real document and preview pipeline. Only the spooler and the
    // manufacturer's preferences dialogue are replaced by the test device.
    sealed class PreviewProbe611(DocumentPaginator inner) : DocumentPaginator
    {
        public int LastPage {get;private set;}=-1;
        public Size LastSheet {get;private set;}
        public override bool IsPageCountValid=>inner.IsPageCountValid;
        public override int PageCount=>inner.PageCount;
        public override Size PageSize {get=>inner.PageSize;set=>inner.PageSize=value;}
        public override IDocumentPaginatorSource Source=>inner.Source;
        public override void ComputePageCount()=>inner.ComputePageCount();
        public override DocumentPage GetPage(int pageNumber)
        {
            var page=inner.GetPage(pageNumber);
            LastPage=pageNumber;
            LastSheet=page.Size;
            return page;
        }
    }

    sealed class OfficePrinters611(bool empty=false) : IPrintDevices611
    {
        internal int Jobs,PreferenceVisits;
        internal Device611? Sent;
        internal DocumentPaginator? Output;
        public (string[] Printers,string? Default) Discover() => empty
            ? (Array.Empty<string>(),null)
            : (new[]{"Office laser","Studio printer","Disconnected printer"},"Office laser");

        public Device611 Prepare(string name,Size document,Device611? previous=null,Paper611? paper=null,
            PageOrientation? orientation=null,int? copies=null,Duplexing? duplex=null,OutputColor? colour=null)
        {
            if(name=="Disconnected printer")throw new InvalidOperationException("Printer unavailable.");
            if(previous?.Name!=name)previous=null;
            var papers=new[]{new Paper611("A4",new PageMediaSize(794,1123)),new Paper611("A5",new PageMediaSize(559,794))};
            var selected=papers.First(p=>p.Label==(paper??previous?.Paper??papers[name=="Office laser"?0:1]).Label);
            var direction=orientation??previous?.Orientation??PageOrientation.Portrait;
            var sheet=PrinterLayout.Orient(selected.Media.Width,selected.Media.Height,direction)!.Value;
            var layout=new PrinterLayout(sheet,new Thickness(20,24,22,28),true);
            return new Device611(name,new byte[]{61},layout,papers,selected,
                new[]{PageOrientation.Portrait,PageOrientation.Landscape},direction,9,copies??previous?.Copies??1,
                new[]{Duplexing.OneSided,Duplexing.TwoSidedLongEdge},duplex??previous?.Duplex??Duplexing.OneSided,
                new[]{OutputColor.Color,OutputColor.Monochrome},colour??previous?.Colour??OutputColor.Color,"");
        }

        public Device611? Preferences(IntPtr owner,Size document,Device611 previous)
        {
            PreferenceVisits++;
            return null;
        }

        public void Print(Device611 device,DocumentPaginator paginator,string title)
        {
            Jobs++;
            Sent=device;
            Output=paginator;
        }
    }

    // Exercise the WPF print writer without contacting a physical device.
    // A selected page should produce one landscape sheet with visible ink.
    static void VerifyPrintWriter611(DocumentPaginator output)
    {
        string path=Path.Combine(Path.GetTempPath(),"CtrlZed-"+Guid.NewGuid().ToString("N")+".xps");
        try
        {
            using(var package=new XpsDocument(path,FileAccess.ReadWrite))
                XpsDocument.CreateXpsDocumentWriter(package).Write(output);
            using var zip=ZipFile.OpenRead(path);
            var pages=zip.Entries.Where(x=>x.FullName.EndsWith(".fpage",StringComparison.OrdinalIgnoreCase)).ToArray();
            RequireReliability(pages.Length==1,"The print writer ignored the selected page range.");
            using var stream=pages[0].Open();
            var page=XElement.Load(stream);
            RequireReliability((double?)page.Attribute("Width")==1123 && (double?)page.Attribute("Height")==794 &&
                page.Descendants().Any(x=>x.Name.LocalName is "Glyphs" or "Path" or "ImageBrush"),
                "The print writer lost the landscape page or its content.");
        }
        finally{if(File.Exists(path))File.Delete(path);}
    }

    static void CheckPrinterSetup611(System.Text.StringBuilder report)
    {
        var windows=new PrintDevices611();
        string? pdf;
        try{pdf=windows.Discover().Printers.FirstOrDefault(n=>n=="Microsoft Print to PDF");}
        catch(PrintSystemException){report.AppendLine("SKIP: Windows spooler unavailable.");return;}
        if(pdf==null){report.AppendLine("SKIP: Microsoft Print to PDF is not installed.");return;}
        var size=new Size(794,1123);
        var device=windows.Prepare(pdf,size);
        var rotated=windows.Prepare(pdf,size,device,orientation:PageOrientation.Landscape);
        RequireReliability(rotated.Name==pdf && rotated.Ticket.Length>0 && rotated.Layout.Paper.Width>rotated.Layout.Paper.Height &&
            rotated.Copies==1,"Windows PDF printer did not validate the landscape print ticket.");
        report.AppendLine("PASS: Microsoft Print to PDF queue discovery and ticket validation without submitting a job.");
    }

    void VerifyLivePrint611()
    {
        static void Check(bool valid,string description)=>RequireReliability(valid,"Print window — "+description);
        static void Click(Button button)
        {
            Check(button.IsEnabled,button.Name+" was unexpectedly disabled.");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        static void Settle(PrintWindow611 dialog)
        {
            var watch=Stopwatch.StartNew();
            do{PumpInput();}while(dialog.IsVisible && dialog.Busy && watch.ElapsedMilliseconds<8000);
            Check(!dialog.IsVisible || !dialog.Busy,"printer setup did not finish.");
            if(dialog.IsVisible)dialog.UpdateLayout();
        }
        static string TextOf(FlowDocument document)=>new TextRange(document.ContentStart,document.ContentEnd).Text;
        var original=Editor.Document;
        var settings=(pageWidth,pageHeight,pageMargins,headerText,footerText,dirty);
        var doc=new FlowDocument();
        void Line(string text,double size=17,bool heading=false,bool pageBreak=false)
        {
            doc.Blocks.Add(new Paragraph(new Run(text))
            {
                Margin=new Thickness(0,0,0,12),BreakPageBefore=pageBreak,FontFamily=new FontFamily("Calibri"),
                FontSize=size,FontWeight=heading?FontWeights.Bold:FontWeights.Normal,
                Foreground=heading?Brushes.Teal:Brushes.DarkSlateGray
            });
        }
        Line("A morning on the river",30,true);
        Line("From the harbour log    •    Sheet {page} of {pages}",16);
        Line("The quay at first light",21,true);
        Line("A light mist hung over the water. Two fishing boats lay against the stone steps, their reflections broken by the wash of the first ferry.");
        Line("Beyond the bridge",21,true);
        Line("At the bend we lost sight of the town. A pair of oystercatchers lifted from the shingle and flew ahead of us towards the estuary.");
        Line("The return passage",30,true,true);
        Line("From the harbour log    •    Sheet {page} of {pages}",16);
        Line("By evening the tide had turned. The ferry was tying up as we came alongside.");
        try
        {
            pageWidth=794;pageHeight=1123;pageMargins=new Thickness(64);
            headerText="River journal\t\tField notes";
            footerText="Page {page} of {pages}";
            Editor.Document=doc;
            ApplyPage();
            PumpInput();
            dirty=false;
            var saved=TextOf(doc);
            PrintWindow611 WindowFor(OfficePrinters611 printers)=>new(
                layout=>new PreviewProbe611(CreatePreviewPaginator(layout.Paper,layout.Insets)),
                new Size(pageWidth,pageHeight),pageMargins,true,true,printers){Owner=this,Width=1100,Height=760};
            var devices=new OfficePrinters611();
            var window=WindowFor(devices);
            try
            {
                window.Show();Settle(window);
                T Get<T>(string id) where T:FrameworkElement=>ReliabilityControl<T>(window,id);
                var print=Get<Button>("PrintButton");
                var queues=Get<ComboBox>("Printers");
                var orientation=Get<ComboBox>("Orientation");
                var paper=Get<ComboBox>("Paper");
                var copies=Get<TextBox>("Copies");
                var pages=Get<ComboBox>("PageChoice");
                var range=Get<TextBox>("Range");
                void Sheet(Size expected)
                {
                    Settle(window);
                    // Observe the page fetched by the live viewer. Fetching it
                    // here would let an empty preview pass the test.
                    Check(window.PreviewSource is PreviewProbe611 {PageCount:2,LastPage:0} shown &&
                        shown.LastSheet==expected && TextOf((FlowDocument)shown.Source).Contains("Sheet 2 of 2"),
                        "the preview did not display the document at "+expected+".");
                    Check(devices.Jobs==0,"changing a setting submitted a job.");
                }
                Sheet(new Size(794,1123));
                Check((string?)queues.SelectedItem=="Office laser" && print.IsEnabled,"default printer or preview unavailable.");
                queues.SelectedItem="Disconnected printer";Settle(window);
                Check(!print.IsEnabled && devices.Jobs==0,"a failed printer change could still send to the previous queue.");
                queues.SelectedItem="Studio printer";
                Sheet(new Size(559,794));
                paper.SelectedIndex=0;
                Sheet(new Size(794,1123));
                orientation.SelectedItem=PageOrientation.Landscape;
                Sheet(new Size(1123,794));
                Click(Get<Button>("PreferencesButton"));
                Sheet(new Size(1123,794));
                Check(devices.PreferenceVisits==1 && print.IsEnabled,"cancelling preferences lost the print settings.");
                CaptureReliabilityWindow(window,"CtrlZed611Live.png");
                copies.Text="0";Settle(window);
                Check(!print.IsEnabled,"zero copies were accepted.");
                copies.Text="2";Settle(window);
                pages.SelectedIndex=2;
                range.Text="1-3";Settle(window);
                Check(!print.IsEnabled,"an out-of-bounds page was accepted.");
                range.Text="2";Settle(window);
                Check(devices.Jobs==0,"printing started before the Print button was pressed.");
                var preview=(PreviewProbe611)window.PreviewSource;
                Click(print);Settle(window);
                Check(devices.Jobs==1 && devices.Sent?.Name=="Studio printer" && devices.Sent.Copies==2 &&
                    devices.Sent.Orientation==PageOrientation.Landscape && devices.Output?.PageCount==1,
                    "incorrect job, copies, paper orientation or page count.");
                Check(ReferenceEquals(devices.Output!.Source,preview.Source) &&
                    devices.Output.GetPage(0).Size==new Size(1123,794) && preview.LastPage==1,
                    "the job did not use the second page of the visible preview.");
                VerifyPrintWriter611(devices.Output);
            }
            finally{if(window.IsVisible)window.Close();}

            var absent=new OfficePrinters611(true);
            var noPrinter=WindowFor(absent);
            try
            {
                noPrinter.Show();Settle(noPrinter);
                Check(noPrinter.PreviewSource is PreviewProbe611 {PageCount:2,LastPage:0} &&
                    !ReliabilityControl<Button>(noPrinter,"PrintButton").IsEnabled,
                    "a missing printer prevented preview or allowed printing.");
                Click(ReliabilityControl<Button>(noPrinter,"CancelButton"));Settle(noPrinter);
                Check(!noPrinter.IsVisible && absent.Jobs==0,"Cancel did not dismiss the window cleanly.");
            }
            finally{if(noPrinter.IsVisible)noPrinter.Close();}
            Check(ReferenceEquals(Editor.Document,doc) && TextOf(doc)==saved && !dirty &&
                pageWidth==794 && pageHeight==1123 && pageMargins==new Thickness(64),
                "preview modified the manuscript or page settings.");
        }
        finally
        {
            Editor.Document=original;
            (pageWidth,pageHeight,pageMargins,headerText,footerText,dirty)=settings;
            ApplyPage();
        }
    }
}
