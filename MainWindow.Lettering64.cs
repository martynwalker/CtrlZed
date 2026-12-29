using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Xml.Linq;

namespace CtrlZed;

public partial class MainWindow
{
    void ExportLetters64(object sender,RoutedEventArgs e)
    {
        try
        {
            var selection=Editor.Selection;
            var text=selection.Text.TrimEnd('\r','\n');
            if(string.IsNullOrWhiteSpace(text) || text.Length>2048 || text.IndexOfAny(new[]{'\r','\n','\t'})>=0)
                throw new InvalidOperationException("Select one line of lettering, up to 2,048 characters.");
            T Read<T>(DependencyProperty key)=>selection.GetPropertyValue(key) is T value?value:
                throw new InvalidOperationException("Use one font, size, style and solid colour throughout the selection.");
            var face=new Typeface(Read<FontFamily>(TextElement.FontFamilyProperty),Read<FontStyle>(TextElement.FontStyleProperty),
                Read<FontWeight>(TextElement.FontWeightProperty),Read<FontStretch>(TextElement.FontStretchProperty));
            var brush=Read<SolidColorBrush>(TextElement.ForegroundProperty);
            var line=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,face,
                Read<double>(TextElement.FontSizeProperty),brush,1);
            var shape=line.BuildGeometry(new Point());
            var bounds=shape.Bounds;
            var data=SignatureImages.Outline64(shape);
            bounds.Inflate(1,1);
            XNamespace ns="http://www.w3.org/2000/svg";
            var svg=new XElement(ns+"svg",new XAttribute("viewBox",FormattableString.Invariant($"{bounds.X} {bounds.Y} {bounds.Width} {bounds.Height}")),
                new XElement(ns+"path",new XAttribute("d",data),new XAttribute("fill",$"#{brush.Color.R:X2}{brush.Color.G:X2}{brush.Color.B:X2}"),
                    new XAttribute("fill-opacity",brush.Opacity*brush.Color.A/255)));
            var dialog=new Microsoft.Win32.SaveFileDialog{Filter="SVG artwork|*.svg",DefaultExt=".svg",FileName="Lettering.svg"};
            if(dialog.ShowDialog(this)==true)svg.Save(dialog.FileName);
        }
        catch(Exception ex){MessageBox.Show(this,ex.Message,"Export lettering");}
    }
}