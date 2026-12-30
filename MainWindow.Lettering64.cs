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
            if(string.IsNullOrWhiteSpace(text) || text.Length>2048 || text.Contains('\t'))
                throw new InvalidOperationException("Select up to 2,048 characters without tabs.");
            T Read<T>(DependencyProperty key)=>selection.GetPropertyValue(key) is T value?value:
                throw new InvalidOperationException("Use one font, size, style and solid colour throughout the selection.");
            var face=new Typeface(Read<FontFamily>(TextElement.FontFamilyProperty),Read<FontStyle>(TextElement.FontStyleProperty),
                Read<FontWeight>(TextElement.FontWeightProperty),Read<FontStretch>(TextElement.FontStretchProperty));
            var brush=Read<SolidColorBrush>(TextElement.ForegroundProperty);
            var line=new FormattedText(text.ReplaceLineEndings("\n"),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,face,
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
    internal static XElement Alphabet65(FontFamily family,int design,string letters)
    {
        XNamespace ns="http://www.w3.org/2000/svg";
        int columns=Math.Min(6,letters.Length);
        var svg=new XElement(ns+"svg",new XAttribute("viewBox",$"0 0 {columns*120} {((letters.Length+5)/6)*120}"));
        var ink=new[]{"#153957","#782638","#145147"}[design];
        var trim=new[]{"#d5a849","#f9e8bf","#e1c782"}[design];
        var face=new Typeface(family,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        for(int i=0;i<letters.Length;i++)
        {
            var g=new XElement(ns+"g",new XAttribute("id","letter-"+letters[i]),
                new XAttribute("transform",$"translate({i%6*120} {i/6*120})"));
            svg.Add(g);
            string edge=design switch
            {
                0=>"M60 5 A55 55 0 1 1 60 115 A55 55 0 1 1 60 5Z",
                1=>"M16 8 H104 L112 16 V104 L104 112 H16 L8 104 V16Z",
                _=>"M60 4 L111 23 V62 Q111 94 60 116 Q9 94 9 62 V23Z"
            };
            g.Add(new XElement(ns+"path",new XAttribute("d",edge),new XAttribute("fill",ink),
                new XAttribute("stroke",trim),new XAttribute("stroke-width",3)));
            g.Add(new XElement(ns+"path",new XAttribute("d",edge),new XAttribute("fill","none"),
                new XAttribute("stroke",trim),new XAttribute("transform","translate(6 6) scale(0.9)")));
            var line=new FormattedText(letters[i].ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                face,72,Brushes.Black,1);
            var glyph=line.BuildGeometry(new Point());
            var b=glyph.Bounds;
            var scale=Math.Min(64/b.Width,56/b.Height);
            var transform=FormattableString.Invariant($"translate(60 {(design==2?55:60)}) scale({scale}) translate({-b.X-b.Width/2} {-b.Y-b.Height/2})");
            g.Add(new XElement(ns+"path",new XAttribute("d",SignatureImages.Outline64(glyph)),
                new XAttribute("transform",transform),new XAttribute("fill","#fff8e6")));
        }
        return svg;
    }

    void Decorative65(object sender,RoutedEventArgs e)
    {
        try
        {
            var family=Editor.Selection.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily??Editor.FontFamily;
            var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(16)};
            var window=new Window{Owner=this,Title="Decorative alphabet — "+family.Source,
                Width=490,Height=620,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new System.Windows.Controls.ScrollViewer{Content=panel}};
            var styles=new System.Windows.Controls.ComboBox{ItemsSource=new[]{"Navy roundels","Burgundy enamel plates","Green shields"},SelectedIndex=0};
            var chars=new System.Windows.Controls.ComboBox{ItemsSource=new[]{"ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789","ABCDEFGHIJKLMNOPQRSTUVWXYZ","abcdefghijklmnopqrstuvwxyz","0123456789"},SelectedIndex=0,Margin=new Thickness(0,8,0,8)};
            var preview=new System.Windows.Controls.Image{Height=402};
            var save=new System.Windows.Controls.Button{Content="Save SVG…",Padding=new Thickness(8),Margin=new Thickness(0,10,0,0)};
            panel.Children.Add(styles);panel.Children.Add(chars);panel.Children.Add(preview);panel.Children.Add(save);
            XElement? artwork=null;
            void Refresh()
            {
                try
                {
                    artwork=Alphabet65(family,styles.SelectedIndex,(string)chars.SelectedItem);
                    preview.Source=SignatureImages.FromSvg(artwork.ToString()).Vector;
                    save.IsEnabled=true;
                }
                catch(Exception error){preview.Source=null;save.IsEnabled=false;MessageBox.Show(error.Message,"Alphabet preview");}
            }
            styles.SelectionChanged+=(_,_)=>Refresh();
            chars.SelectionChanged+=(_,_)=>Refresh();
            save.Click+=(_,_)=>{
                var file=new Microsoft.Win32.SaveFileDialog{Filter="SVG artwork|*.svg",FileName="Alphabet.svg"};
                try{if(file.ShowDialog(window)==true){artwork!.Save(file.FileName);window.Close();}}
                catch(Exception error){MessageBox.Show(window,error.Message,"Save alphabet");}
            };
            Refresh();
            window.ShowDialog();
        }
        catch(Exception error){MessageBox.Show(this,error.Message,"Decorative alphabet");}
    }
}
