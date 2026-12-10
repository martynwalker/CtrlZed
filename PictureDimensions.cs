using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

// Store display dimensions separately from the bitmap resolution. RTF
// conversions can otherwise substitute the source size for a layout limit.
internal sealed record PictureDimensions(double Width,double Height)
{
    internal static PictureDimensions? Measure(Image image)
    {
        if(image.Source is not {} source || source.Width<=0 || source.Height<=0)return null;
        double ratio=source.Width/source.Height;
        double w=double.IsFinite(image.Width)?image.Width:double.IsFinite(image.Height)?image.Height*ratio:source.Width;
        double h=double.IsFinite(image.Height)?image.Height:w/ratio;
        double scale=Math.Min(1,Math.Min(image.MaxWidth/w,image.MaxHeight/h));
        return w>0 && h>0 && double.IsFinite(w+h)?new(w*scale,h*scale):null;
    }

    internal static PictureDimensions?[] Capture(FlowDocument document)=>
        MainWindow.EnumerateImageContainers(document).Select(item=>Measure(item.Image)).ToArray();

    internal static void Restore(FlowDocument document,PictureDimensions?[]? sizes)
    {
        if(sizes==null || sizes.Length==0)return;
        var images=MainWindow.EnumerateImageContainers(document).ToArray();
        if(images.Length!=sizes.Length)return;
        for(int i=0;i<images.Length;i++)
        {
            if(sizes[i] is not {Width:>0 and <=100000,Height:>0 and <=100000} size)continue;
            var image=images[i].Image;
            image.Width=size.Width;
            image.Height=size.Height;
        }
    }
}
