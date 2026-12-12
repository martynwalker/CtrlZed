using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public sealed record FloatingPageImage(int PageNumber,ImageSource Source,Rect Bounds,PicturePlacementMode Mode);

public sealed class HeaderFooterPaginator : DocumentPaginator
{
    readonly DocumentPaginator inner;
    readonly Thickness margins,edges;
    readonly string header;
    readonly string footer;
    readonly Func<string,int,int,string> expand;
    readonly IReadOnlyList<FloatingPageImage> floatingImages;

    public HeaderFooterPaginator(
        DocumentPaginator inner,string header,string footer,
        Func<string,int,int,string> expand,
        IEnumerable<FloatingPageImage>? floatingImages=null,Thickness? margins=null,Thickness? printerInsets=null)
    {
        this.inner=inner;
        this.margins=margins??new Thickness(72);
        edges=printerInsets??default;
        this.header=header??"";
        this.footer=footer;
        this.expand=expand;
        this.floatingImages=(floatingImages??Array.Empty<FloatingPageImage>()).ToList();
    }

    public override bool IsPageCountValid => inner.IsPageCountValid;
    public override int PageCount => inner.PageCount;
    public override Size PageSize { get => inner.PageSize; set => inner.PageSize=value; }
    public override IDocumentPaginatorSource Source => inner.Source;

    public override void ComputePageCount() => inner.ComputePageCount();

    public override DocumentPage GetPage(int pageNumber)
    {
        var page=inner.GetPage(pageNumber);
        if(page==DocumentPage.Missing)return page;

        var visual=new DrawingVisual();
        using var dc=visual.RenderOpen();

        var sheet=new Rect(new Point(),page.Size);
        dc.DrawRectangle(Brushes.Transparent,null,sheet);
        dc.PushClip(new RectangleGeometry(new Rect(edges.Left,edges.Top,
            Math.Max(0,page.Size.Width-edges.Left-edges.Right),Math.Max(0,page.Size.Height-edges.Top-edges.Bottom))));
        foreach(var image in floatingImages.Where(x=>x.PageNumber==pageNumber&&x.Mode==PicturePlacementMode.BehindText))
            dc.DrawImage(image.Source,image.Bounds);

        if(page.Visual!=null)
            dc.DrawRectangle(PageDrawing.PaperBrush(page),null,sheet);

        foreach(var image in floatingImages.Where(x=>x.PageNumber==pageNumber&&x.Mode==PicturePlacementMode.InFrontOfText))
            dc.DrawImage(image.Source,image.Bounds);

        var total=Math.Max(1,PageCount);
        PageDrawing.DrawBands(dc,sheet,margins,edges,expand(header,pageNumber+1,total),expand(footer,pageNumber+1,total));
        dc.Pop();
        return new DocumentPage(visual,page.Size,page.BleedBox,page.ContentBox);
    }
}

internal static class PageDrawing
{
    // A brush with a relative viewbox expands sparse ink to the size of the sheet.
    internal static VisualBrush PaperBrush(DocumentPage page)=>new(page.Visual)
    {
        ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(new Point(),page.Size),
        Stretch=Stretch.Fill,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top
    };

    internal static void DrawBands(DrawingContext dc,Rect sheet,Thickness margins,Thickness edges,string? header,string? footer)
    {
        double width=sheet.Width-margins.Left-margins.Right;
        if(width<=0)return;
        Band(header,sheet.Top+edges.Top,margins.Top-edges.Top);
        Band(footer,sheet.Bottom-margins.Bottom,margins.Bottom-edges.Bottom);

        void Band(string? text,double top,double height)
        {
            if(string.IsNullOrWhiteSpace(text) || height<1)return;
            var parts=text.Split('\t');
            var count=parts.Length==1?1:3;
            double column=width/count;
            for(int i=0;i<Math.Min(count,parts.Length);i++)
            {
                if(string.IsNullOrWhiteSpace(parts[i]))continue;
                var span=new Rect(sheet.Left+margins.Left+i*column,top,column,height);
                var formatted=new FormattedText(parts[i],CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                    new Typeface("Calibri"),10.0*96/72,Brushes.DimGray,1.0)
                {
                    MaxTextWidth=column,MaxTextHeight=height,
                    TextAlignment=count==1 || i==1?TextAlignment.Center:i==0?TextAlignment.Left:TextAlignment.Right,
                    Trimming=TextTrimming.CharacterEllipsis
                };
                dc.PushClip(new RectangleGeometry(span));
                dc.DrawText(formatted,new Point(span.Left,top+Math.Max(0,(height-formatted.Height)/2)));
                dc.Pop();
            }
        }
    }
}
