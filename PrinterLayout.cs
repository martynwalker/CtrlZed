using System.Printing;
using System.Windows;
using System.Windows.Controls;

namespace CtrlZed;

// All measurements are WPF units (96 per inch) in the orientation of the sheet.
internal readonly record struct PrinterLayout(Size Paper,Thickness? Insets,bool KnownPaper)
{
    public static PrinterLayout Read(PrintDialog dialog,Size document)
    {
        var ticket=dialog.PrintTicket;
        var media=ticket?.PageMediaSize;
        Size? requested=Orient(media?.Width,media?.Height,ticket?.PageOrientation);
        try
        {
            var caps=dialog.PrintQueue?.GetPrintCapabilities(ticket);
            var paper=Orient(caps?.OrientedPageMediaWidth,caps?.OrientedPageMediaHeight,ticket?.PageOrientation)??requested;
            if(paper.HasValue && caps?.PageImageableArea is {} area)
                return new(paper.Value,PrintableInsets(paper.Value,area.OriginWidth,area.OriginHeight,area.ExtentWidth,area.ExtentHeight),true);
            requested=paper;
        }
        catch(Exception error) when(error is PrintSystemException or InvalidOperationException or ArgumentException
            or System.Xml.XmlException or System.IO.IOException or NotSupportedException or UnauthorizedAccessException)
        {
            // Some drivers provide a paper ticket without printable bounds.
        }
        return new(requested??document,null,requested.HasValue);
    }

    internal static Size? Orient(double? width,double? height,PageOrientation? orientation)
    {
        if(width is not double w || height is not double h || !double.IsFinite(w) || !double.IsFinite(h) || w<=0 || h<=0)
            return null;
        if((orientation is PageOrientation.Landscape or PageOrientation.ReverseLandscape && h>w) ||
           (orientation is PageOrientation.Portrait or PageOrientation.ReversePortrait && w>h))
            (w,h)=(h,w);
        return new Size(w,h);
    }

    internal static Thickness? PrintableInsets(Size size,double x,double y,double width,double height)
    {
        if(!double.IsFinite(x+y+width+height) || width<=0 || height<=0 ||
           x< -1 || y< -1 || x+width>size.Width+1 || y+height>size.Height+1)return null;
        return new Thickness(Math.Max(0,x),Math.Max(0,y),Math.Max(0,size.Width-x-width),Math.Max(0,size.Height-y-height));
    }

    public static Thickness BodyMargins(Thickness margins,Thickness edges,bool header=false,bool footer=false)
        =>new(Math.Max(margins.Left,edges.Left),Math.Max(margins.Top,edges.Top+(header?20:0)),
            Math.Max(margins.Right,edges.Right),Math.Max(margins.Bottom,edges.Bottom+(footer?20:0)));

    public string Describe(Size document,Thickness margins,bool header,bool footer)
    {
        var notes=new List<string>();
        if(!KnownPaper)notes.Add("The printer did not report its paper size. This preview uses the document size.");
        else if(Math.Abs(Paper.Width-document.Width)>1 || Math.Abs(Paper.Height-document.Height)>1)
            notes.Add("Text has been laid out on the printer’s paper size.");
        if(Insets==null)notes.Add("The printer did not report its printable area. Check the edges before printing.");
        if(BodyMargins(margins,Insets??default,header,footer)!=margins)
            notes.Add("Margins have been increased for this print only.");
        return string.Join(" ",notes);
    }
}
