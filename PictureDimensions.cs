using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

// Store display dimensions separately from the bitmap resolution. RTF
// conversions can otherwise substitute the source size for a layout limit.
internal sealed record PictureDimensions(double Width,double Height)
{
    // Width and Height remain the rendered size for old readers. Remember a
    // larger requested size only while the page or cell is constraining it.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public double[]? RequestedSize {get;init;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public double[]? Margin {get;init;}
    static readonly ConditionalWeakTable<Image,PictureDimensions> fitted=new();

    internal static PictureDimensions? Measure(Image image)
    {
        if(image.Source is not {} source || source.Width<=0 || source.Height<=0)return null;
        double ratio=source.Width/source.Height;
        double w=double.IsFinite(image.Width)?image.Width:double.IsFinite(image.Height)?image.Height*ratio:source.Width;
        double h=double.IsFinite(image.Height)?image.Height:w/ratio;
        double scale=Math.Min(1,Math.Min(image.MaxWidth/w,image.MaxHeight/h));
        if(!(w>0 && h>0 && scale>0 && double.IsFinite(w+h)))return null;
        w*=scale;h*=scale;
        if(fitted.TryGetValue(image,out var prior))
        {
            // A manual resize supersedes a previous automatic reduction.
            if(prior.Width==w && prior.Height==h)return prior;
            fitted.Remove(image);
        }
        return new(w,h);
    }

    internal static void Refit(Image image,Size limit)
    {
        if(Measure(image) is not {} size)return;
        if(size.RequestedSize!=null || size.Width>limit.Width || size.Height>limit.Height)
            size.Fit(image,limit);
    }

    internal void Fit(Image image,Size limit)
    {
        double width=Width,height=Height;
        if(RequestedSize is [>0 and <=100000,>0 and <=100000] requested)
        {
            width=requested[0];
            height=requested[1];
        }
        double scale=Math.Min(1,Math.Min(limit.Width/width,limit.Height/height));
        double w=width*scale,h=height*scale;
        if(!(w>0 && h>0 && double.IsFinite(w+h)))return;
        image.MaxWidth=image.MaxHeight=double.PositiveInfinity;
        image.Width=w;
        image.Height=h;
        fitted.Remove(image);
        if(scale<1)fitted.Add(image,new(w,h){RequestedSize=new[]{width,height}});
    }

    internal static PictureDimensions?[] Capture(FlowDocument document)=>
        MainWindow.EnumerateImageContainers(document).Select(item=>
        {
            var size=Measure(item.Image);
            var m=item.Image.Margin;
            return size==null || m==default?size:size with {Margin=new[]{m.Left,m.Top,m.Right,m.Bottom}};
        }).ToArray();

    internal static void Restore(FlowDocument document,PictureDimensions?[]? sizes)
    {
        if(sizes==null || sizes.Length==0)return;
        var images=MainWindow.EnumerateImageContainers(document).ToArray();
        if(images.Length!=sizes.Length)return;
        for(int i=0;i<images.Length;i++)
        {
            if(sizes[i] is not {Width:>0 and <=100000,Height:>0 and <=100000} size)continue;
            var image=images[i].Image;
            image.MaxWidth=image.MaxHeight=double.PositiveInfinity;
            image.Width=size.Width;
            image.Height=size.Height;
            if(size.Margin is {Length:4} m && m.All(n=>n>=0 && n<=32000))
                image.Margin=new Thickness(m[0],m[1],m[2],m[3]);
            fitted.Remove(image);
            if(size.RequestedSize is [>0 and <=100000,>0 and <=100000])fitted.Add(image,size with {Margin=null});
        }
    }
}
