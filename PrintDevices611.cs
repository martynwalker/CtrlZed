using System.ComponentModel;
using System.IO;
using System.Printing;
using System.Printing.Interop;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

internal sealed record Paper611(string Label,PageMediaSize Media)
{
    public override string ToString()=>Label;
}

// Neither PrintQueue nor its ticket can be safely shared between the printer
// worker and the editor. Keep the validated job as XML, including driver options.
internal sealed record Device611(
    string Name,byte[] Ticket,PrinterLayout Layout,Paper611[] Papers,Paper611 Paper,
    PageOrientation[] Orientations,PageOrientation Orientation,int MaxCopies,int Copies,
    Duplexing[] Duplexes,Duplexing? Duplex,OutputColor[] Colours,OutputColor? Colour,string Notice);

internal interface IPrintDevices611
{
    (string[] Printers,string? Default) Discover();
    Device611 Prepare(string name,Size document,Device611? previous=null,Paper611? paper=null,
        PageOrientation? orientation=null,int? copies=null,Duplexing? duplex=null,OutputColor? colour=null);
    Device611? Preferences(IntPtr owner,Size document,Device611 previous);
    void Print(Device611 device,DocumentPaginator paginator,string title);
}

internal sealed class PrintDevices611 : IPrintDevices611
{
    // WPF includes the hosting print server with the name even for a
    // minimal property filter. FullName then identifies UNC connections.
    static PrintQueueCollection Installed(LocalPrintServer server)=>server.GetPrintQueues(
        new[]{"Name"},new[]{EnumeratedPrintQueueTypes.Local,EnumeratedPrintQueueTypes.Connections});

    public (string[] Printers,string? Default) Discover()
    {
        using var server=new LocalPrintServer();
        using var queues=Installed(server);
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(PrintQueue queue in queues)
        using(queue)
        {
            try{if(!string.IsNullOrWhiteSpace(queue.FullName))names.Add(queue.FullName);}
            catch(PrintSystemException){ } // One unavailable connection need not hide local printers.
        }
        string? preferred=null;
        try
        {
            using var current=server.DefaultPrintQueue;
            if(current!=null && !string.IsNullOrWhiteSpace(current.FullName))names.TryGetValue(current.FullName,out preferred);
        }
        catch(PrintSystemException){ } // Windows permits a computer without a default printer.
        return (names.OrderBy(n=>n,StringComparer.CurrentCultureIgnoreCase).ToArray(),preferred);
    }

    // Look up the named queue again at submission. Never fall back to the
    // current Windows default when a printer has disappeared mid-preview.
    static T WithPrinter<T>(string name,Func<PrintQueue,T> action)
    {
        using var server=new LocalPrintServer();
        using var queues=Installed(server);
        foreach(PrintQueue queue in queues)
        using(queue)
        {
            string candidate;
            try{candidate=queue.FullName;}
            catch(PrintSystemException){continue;}
            if(string.Equals(candidate,name,StringComparison.OrdinalIgnoreCase))return action(queue);
        }
        throw new InvalidOperationException("The selected printer is no longer installed. Refresh the printer list and choose a printer.");
    }

    static PrintTicket ReadTicket(Device611 device)
    {
        using var stream=new MemoryStream(device.Ticket,false);
        return new PrintTicket(stream);
    }

    static bool SameSheet(PageMediaSize media,Size paper)=>media.Width is double w && media.Height is double h &&
        Math.Abs(Math.Min(w,h)-Math.Min(paper.Width,paper.Height))<1.5 &&
        Math.Abs(Math.Max(w,h)-Math.Max(paper.Width,paper.Height))<1.5;

    static bool SameMedia(PageMediaSize a,PageMediaSize b)
    {
        if(a.PageMediaSizeName is {} name && name!=PageMediaSizeName.Unknown)
            return name==b.PageMediaSizeName;
        return a.Width is >0 && a.Height is >0 && SameSheet(b,new Size(a.Width.Value,a.Height.Value));
    }

    static Paper611 Describe(PageMediaSize media)
    {
        var title=media.PageMediaSizeName?.ToString() switch
        {
            null or "Unknown" => "Custom",
            "NorthAmericaLetter" => "US Letter",
            "NorthAmericaLegal" => "US Legal",
            var value when value.StartsWith("ISO",StringComparison.OrdinalIgnoreCase)=>value[3..],
            var value=>value
        };
        if(media.Width is >0 && media.Height is >0)
            title+=$"  ({media.Width.Value*25.4/96:0.#} × {media.Height.Value*25.4/96:0.#} mm)";
        return new Paper611(title,media);
    }

    static PrintCapabilities? Capabilities(PrintQueue queue,PrintTicket ticket)
    {
        try{return queue.GetPrintCapabilities(ticket);}
        catch(Exception error) when(error is PrintSystemException or InvalidOperationException or ArgumentException
            or System.Xml.XmlException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            return null; // A valid job ticket can still carry a usable paper size.
        }
    }

    public Device611 Prepare(string name,Size document,Device611? previous=null,Paper611? paper=null,
        PageOrientation? orientation=null,int? copies=null,Duplexing? duplex=null,OutputColor? colour=null)
        =>WithPrinter(name,queue=>
        {
            if(!string.Equals(name,previous?.Name,StringComparison.OrdinalIgnoreCase))previous=null;
            var basis=previous==null ? (queue.UserPrintTicket??queue.DefaultPrintTicket??new PrintTicket()) : ReadTicket(previous);
            var delta=new PrintTicket();
            if(previous==null)
            {
                var available=Capabilities(queue,basis);
                var match=available?.PageMediaSizeCapability?.FirstOrDefault(m=>SameSheet(m,document));
                if(match!=null && paper==null)paper=Describe(match);
                var direction=document.Width>document.Height?PageOrientation.Landscape:PageOrientation.Portrait;
                if(available?.PageOrientationCapability?.Contains(direction)==true)orientation??=direction;
                copies??=1;
            }
            if(paper!=null)delta.PageMediaSize=paper.Media;
            if(orientation.HasValue && orientation!=PageOrientation.Unknown)delta.PageOrientation=orientation.Value;
            if(copies.HasValue)delta.CopyCount=copies.Value;
            if(duplex.HasValue && duplex!=Duplexing.Unknown)delta.Duplexing=duplex.Value;
            if(colour.HasValue && colour!=OutputColor.Unknown)delta.OutputColor=colour.Value;
            return Validate(queue,document,basis,delta);
        });

    static Device611 Validate(PrintQueue queue,Size document,PrintTicket basis,PrintTicket delta)
    {
        var result=queue.MergeAndValidatePrintTicket(basis,delta);
        var ticket=result.ValidatedPrintTicket;
        var caps=Capabilities(queue,ticket);
        var media=ticket.PageMediaSize;
        var direction=ticket.PageOrientation;
        var size=PrinterLayout.Orient(caps?.OrientedPageMediaWidth,caps?.OrientedPageMediaHeight,direction)??
            PrinterLayout.Orient(media?.Width,media?.Height,direction);
        Thickness? insets=null;
        if(size.HasValue && caps?.PageImageableArea is {} area)
            insets=PrinterLayout.PrintableInsets(size.Value,area.OriginWidth,area.OriginHeight,area.ExtentWidth,area.ExtentHeight);
        var layout=new PrinterLayout(size??document,insets,size.HasValue);
        var papers=caps?.PageMediaSizeCapability?.Select(Describe).DistinctBy(p=>p.Label).ToList()??new List<Paper611>();
        var current=media==null?null:papers.FirstOrDefault(p=>SameMedia(media,p.Media));
        if(current==null)
        {
            current=media==null?new Paper611("Printer default",new PageMediaSize(layout.Paper.Width,layout.Paper.Height)):Describe(media);
            papers.Insert(0,current);
        }

        var orientation=direction is null or PageOrientation.Unknown?
            (layout.Paper.Width>layout.Paper.Height?PageOrientation.Landscape:PageOrientation.Portrait):direction.Value;
        var orientations=caps?.PageOrientationCapability?.Where(v=>v!=PageOrientation.Unknown).ToList()??new List<PageOrientation>();
        if(!orientations.Contains(orientation))orientations.Insert(0,orientation);
        var colours=caps?.OutputColorCapability?.Where(v=>v!=OutputColor.Unknown).Distinct().ToArray()??Array.Empty<OutputColor>();
        var duplexes=caps?.DuplexingCapability?.Where(v=>v!=Duplexing.Unknown).Distinct().ToArray()??Array.Empty<Duplexing>();
        var count=ticket.CopyCount??1;
        var limit=Math.Max(count,caps?.MaxCopyCount??999);
        var notice=new List<string>();
        if(result.ConflictStatus==ConflictStatus.ConflictResolved)
            notice.Add("The printer adjusted the settings. Check the options before printing.");
        if(delta.CopyCount.HasValue && delta.CopyCount!=count)
            notice.Add($"The driver changed the number of copies to {count}.");
        if(ticket.PagesPerSheet is >1 || ticket.PageScalingFactor is int scale && scale!=100)
            notice.Add("The preview shows document pages before the driver applies its sheet layout or scaling.");
        using var xml=ticket.GetXmlStream();
        return new Device611(queue.FullName,xml.ToArray(),layout,papers.ToArray(),current,
            orientations.ToArray(),orientation,limit,count,duplexes,ticket.Duplexing,colours,ticket.OutputColor,string.Join(" ",notice));
    }

    public void Print(Device611 device,DocumentPaginator paginator,string title)
    {
        WithPrinter(device.Name,queue=>
        {
            var ticket=ReadTicket(device);
            if((ticket.CopyCount??1)!=device.Copies)
                throw new InvalidOperationException("The copy count changed. Check the printer settings and try again.");
            var printer=new PrintDialog{PrintQueue=queue,PrintTicket=ticket};
            printer.PrintDocument(paginator,title);
            return true;
        });
    }

    // Feed only this job's DEVMODE to the driver's modal preferences sheet.
    // No DM_UPDATE, SetPrinter, queue.Commit or system default changes.
    public Device611? Preferences(IntPtr owner,Size document,Device611 previous)
        =>WithPrinter<Device611?>(previous.Name,queue=>
        {
            const int dmOutBuffer=2,dmInPrompt=4,dmInBuffer=8,idOk=1,idCancel=2;
            using var converter=new PrintTicketConverter(queue.FullName,PrintTicketConverter.MaxPrintSchemaVersion);
            var basis=ReadTicket(previous);
            var input=converter.ConvertPrintTicketToDevMode(basis,BaseDevModeType.UserDefault);
            if(!OpenPrinterW(queue.FullName,out var handle,IntPtr.Zero))throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                int bytes=DocumentPropertiesW(owner,handle,queue.FullName,null,null,0);
                if(bytes<=0)throw new InvalidOperationException("The printer cannot display its preferences.");
                if(input.Length<bytes)Array.Resize(ref input,bytes);
                var output=new byte[input.Length];
                int selected=DocumentPropertiesW(owner,handle,queue.FullName,output,input,dmOutBuffer|dmInPrompt|dmInBuffer);
                if(selected==idCancel)return null;
                if(selected!=idOk)throw new InvalidOperationException("The printer could not read the selected preferences.");
                var selectedTicket=converter.ConvertDevModeToPrintTicket(output);
                return Validate(queue,document,basis,selectedTicket);
            }
            finally{ClosePrinter(handle);}
        });

    [DllImport("winspool.drv",ExactSpelling=true,CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool OpenPrinterW(string printer,out IntPtr handle,IntPtr defaults);

    [DllImport("winspool.drv",ExactSpelling=true)]
    static extern bool ClosePrinter(IntPtr handle);

    [DllImport("winspool.drv",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int DocumentPropertiesW(IntPtr owner,IntPtr printer,string name,[Out]byte[]? output,[In]byte[]? input,int flags);
}
