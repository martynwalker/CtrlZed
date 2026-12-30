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
        var ink=new[]{"#153957","#782638","#145147","#634032","#284758","#b44925"}[design];
        var trim=new[]{"#d5a849","#f9e8bf","#e1c782","#f2bb67","#80c7c2","#ffc578"}[design];
        var face=new Typeface(family,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        for(int i=0;i<letters.Length;i++)
        {
            var g=new XElement(ns+"g",new XAttribute("id","letter-"+letters[i]+"-"+i),
                new XAttribute("transform",$"translate({i%6*120} {i/6*120})"));
            svg.Add(g);
            if(design>=3)
            {
                void Path68(string path,string fill)=>g.Add(new XElement(ns+"path",new XAttribute("d",path),new XAttribute("fill",fill)));
                const string cream="#fff3d9",dark="#202431";
                Path68("M29 108 Q34 101 48 106 L49 115 H25 Z M71 106 Q86 101 91 108 L95 115 H70 Z",trim);
                if(design==4)Path68("M81 92 Q114 98 103 62 C97 45 118 46 116 77 Q115 106 80 104Z",ink);
                Path68(design switch {
                    3=>"M16 8 L38 17 Q60 9 82 17 L104 8 L99 39 Q118 111 60 111 Q2 111 21 39 Z",
                    4=>"M24 38 L22 5 L44 19 Q60 14 76 19 L98 5 L96 38 Q85 55 98 94 Q98 111 60 111 Q22 111 22 94 Q35 55 24 38Z",
                    _=>"M19 7 L44 18 Q60 14 76 18 L101 7 L97 31 L110 42 L91 49 Q111 112 60 111 Q9 112 29 49 L10 42 L23 31Z"
                },ink);
                if(design!=3)Path68("M27 13 L39 20 L29 25 Z M93 13 L81 20 L91 25 Z",trim);
                if(design==5)Path68("M10 42 Q32 32 60 48 Q88 32 110 42 L91 49 L60 56 L29 49Z",cream);
                foreach(int eye in new[]{44,76})
                {
                    void Dot68(int x,int y,int radius,string fill)=>g.Add(new XElement(ns+"circle",
                        new XAttribute("cx",x),new XAttribute("cy",y),new XAttribute("r",radius),new XAttribute("fill",fill)));
                    Dot68(eye,32,design==3?14:8,design==3?cream:trim);
                    Dot68(eye,32,design==3?8:5,dark);Dot68(eye-2,30,2,"#ffffff");
                }
                Path68("M54 41 H66 L60 48 Z",design==3?trim:dark);
                if(design==4)Path68("M46 42 L9 37 L9 39 Z M46 44 L8 48 L8 50 Z M74 42 L111 37 L111 39 Z M74 44 L112 48 L112 50 Z",dark);
                Path68("M31 79 Q31 54 60 54 Q89 54 89 79 Q89 105 60 105 Q31 105 31 79Z",cream);
            }
            else
            {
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
            }
            var line=new FormattedText(letters[i].ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                face,72,Brushes.Black,1);
            var glyph=line.BuildGeometry(new Point());
            var b=glyph.Bounds;
            var scale=design>=3?Math.Min(39/b.Width,36/b.Height):Math.Min(64/b.Width,56/b.Height);
            var transform=FormattableString.Invariant($"translate(60 {(design>=3?79:design==2?55:60)}) scale({scale}) translate({-b.X-b.Width/2} {-b.Y-b.Height/2})");
            g.Add(new XElement(ns+"path",new XAttribute("d",SignatureImages.Outline64(glyph)),
                new XAttribute("transform",transform),new XAttribute("fill",design>=3?"#202431":"#fff8e6")));
        }
        return svg;
    }

    void Strike681(object sender,RoutedEventArgs e)
    {
        if(Editor.IsReadOnly)return;
        var sel=Editor.Selection;
        if(sel.IsEmpty){Status.Text="Select text to apply or remove strikeout.";Editor.Focus();return;}
        var ranges=new List<(TextRange Range,TextDecorationCollection Marks)>();
        for(var pos=sel.Start;pos!=null && pos.CompareTo(sel.End)<0;pos=pos.GetNextContextPosition(LogicalDirection.Forward))
        {
            if(pos.GetPointerContext(LogicalDirection.Forward)!=TextPointerContext.Text)continue;
            var end=pos.GetNextContextPosition(LogicalDirection.Forward);
            var range=new TextRange(pos,end==null||end.CompareTo(sel.End)>0?sel.End:end);
            var marks=(range.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection)?.Clone()??new TextDecorationCollection();
            ranges.Add((range,marks));
        }
        bool remove=ranges.All(x=>x.Marks.Any(m=>m.Location==TextDecorationLocation.Strikethrough));
        Editor.BeginChange();
        try
        {
            foreach(var (range,marks) in ranges.AsEnumerable().Reverse())
            {
                var old=marks.FirstOrDefault(m=>m.Location==TextDecorationLocation.Strikethrough);
                if(remove && old!=null)marks.Remove(old);
                else if(!remove && old==null)marks.Add(TextDecorations.Strikethrough[0]);
                else continue;
                range.ApplyPropertyValue(Inline.TextDecorationsProperty,marks);
            }
        }
        finally{Editor.EndChange();}
        Editor.Focus();
    }

    internal static void Mono681(XElement sheet)
    {
        foreach(var group in sheet.Elements())
        {
            Geometry ink=Geometry.Empty;
            foreach(var node in group.Elements())
            {
                Geometry shape=node.Name.LocalName=="circle"
                    ?new EllipseGeometry(new Point((double)node.Attribute("cx")!,(double)node.Attribute("cy")!),
                        (double)node.Attribute("r")!,(double)node.Attribute("r")!)
                    :Geometry.Parse((string)node.Attribute("d")!).Clone();
                if(node.Attribute("transform") is {} transform)
                    shape.Transform=new MatrixTransform(SignatureImages.ParseTransform(transform.Value));
                var colour=(string?)node.Attribute("fill");
                if(colour=="none")
                {
                    shape=shape.GetWidenedPathGeometry(new Pen(Brushes.Black,1.6));
                    colour="#ffffff";
                }
                bool cut=colour is "#ffffff" or "#fff8e6" or "#fff3d9" or "#f2bb67" or "#80c7c2" or "#ffc578";
                ink=Geometry.Combine(ink,shape,cut?GeometryCombineMode.Exclude:GeometryCombineMode.Union,null,0.04,ToleranceType.Absolute);
            }
            group.ReplaceNodes(new XElement(group.Name.Namespace+"path",new XAttribute("fill","#000000"),
                new XAttribute("fill-rule","evenodd"),new XAttribute("d",SignatureImages.Outline64(ink))));
        }
    }

    void Decorative65(object sender,RoutedEventArgs e)
    {
        try
        {
            var family=Editor.Selection.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily??Editor.FontFamily;
            var panel=new System.Windows.Controls.StackPanel{Margin=new Thickness(16)};
            var window=new Window{Owner=this,Title="Decorative alphabet — "+family.Source,
                Width=510,Height=690,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=new System.Windows.Controls.ScrollViewer{Content=panel}};
            var styles=new System.Windows.Controls.ComboBox{ItemsSource=new[]{"Navy roundels","Burgundy enamel plates","Green shields","Woodland owls","Tuxedo cats","Red foxes"},SelectedIndex=0};
            var chars=new System.Windows.Controls.ComboBox{ItemsSource=new[]{"ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789","ABCDEFGHIJKLMNOPQRSTUVWXYZ","abcdefghijklmnopqrstuvwxyz","0123456789"},SelectedIndex=0,Margin=new Thickness(0,8,0,8)};
            var custom=new System.Windows.Controls.TextBox{MaxLength=36,Padding=new Thickness(4),ToolTip="Optional letters and digits, including repeats"};
            panel.Children.Add(new System.Windows.Controls.TextBlock{Text="Custom lettering (optional, up to 36 letters or digits)"});
            var preview=new System.Windows.Controls.Image{Height=335};
            var mono=new System.Windows.Controls.CheckBox{Content="Black and white — cut-out SVG",Margin=new Thickness(0,6,0,6)};
            var insert=new System.Windows.Controls.Button{Content="Insert into document",Padding=new Thickness(8),Margin=new Thickness(0,6,0,0)};
            var save=new System.Windows.Controls.Button{Content="Save SVG…",Padding=new Thickness(8),Margin=new Thickness(0,10,0,0)};
            panel.Children.Add(custom);panel.Children.Add(styles);panel.Children.Add(chars);panel.Children.Add(mono);panel.Children.Add(preview);panel.Children.Add(insert);panel.Children.Add(save);
            XElement? artwork=null;
            void Refresh()
            {
                try
                {
                    var chosen=string.Concat(custom.Text.Where(char.IsLetterOrDigit));
                    chars.IsEnabled=chosen.Length==0;
                    artwork=Alphabet65(family,styles.SelectedIndex,chosen.Length==0?(string)chars.SelectedItem:chosen);
                    if(mono.IsChecked==true)Mono681(artwork);
                    preview.Source=SignatureImages.FromSvg(artwork.ToString()).Vector;
                    save.IsEnabled=true;insert.IsEnabled=!Editor.IsReadOnly;
                }
                catch(Exception error){preview.Source=null;insert.IsEnabled=save.IsEnabled=false;MessageBox.Show(error.Message,"Alphabet preview");}
            }
            mono.Click+=(_,_)=>Refresh();
            insert.Click+=(_,_)=>window.DialogResult=true;
            custom.TextChanged+=(_,_)=>Refresh();
            styles.SelectionChanged+=(_,_)=>Refresh();
            chars.SelectionChanged+=(_,_)=>Refresh();
            save.Click+=(_,_)=>{
                var file=new Microsoft.Win32.SaveFileDialog{Filter="SVG artwork|*.svg",FileName="Alphabet.svg"};
                try{if(file.ShowDialog(window)==true){artwork!.Save(file.FileName);window.Close();}}
                catch(Exception error){MessageBox.Show(window,error.Message,"Save alphabet");}
            };
            Refresh();
            if(window.ShowDialog()==true && artwork!=null && !Editor.IsReadOnly)
            {
                var asset=SignatureImages.FromSvg(artwork.ToString());
                var picture=new System.Windows.Controls.Image{Stretch=Stretch.Uniform,Margin=new Thickness(4),
                    Width=Math.Min(asset.Width*.65,Math.Max(30,Editor.Document.PageWidth-12))};
                VectorImageSupport.SetAsset(picture,asset);
                Editor.BeginChange();
                try
                {
                    var ui=new InlineUIContainer(picture,Editor.CaretPosition);
                    FitNewPicture(picture);
                    WirePictureContainer(ui,picture);
                    Editor.CaretPosition=ui.ElementEnd;
                }
                finally{Editor.EndChange();}
                Editor.Focus();
                MarkDirty("Decorative lettering inserted.");
            }
        }
        catch(Exception error){MessageBox.Show(this,error.Message,"Decorative alphabet");}
    }
}
