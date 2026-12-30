using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace CtrlZed;

internal static class ReviewPicture70
{
    internal static string Encode(BitmapSource source)
    {
        int side=Math.Max(source.PixelWidth,source.PixelHeight);
        if(side<1 || (long)source.PixelWidth*source.PixelHeight>32000000)
            throw new InvalidDataException("Choose a picture up to 32 megapixels.");
        if(side>1200)source=new TransformedBitmap(source,new ScaleTransform(1200d/side,1200d/side));
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0)));
        using var output=new MemoryStream();
        encoder.Save(output);
        return Convert.ToBase64String(output.ToArray());
    }

    internal static string Import(Stream input)
    {
        using var data=new MemoryStream();
        var block=new byte[65536];
        int size;
        while((size=input.Read(block,0,block.Length))>0)
        {
            if(data.Length+size>20*1024*1024)throw new InvalidDataException("Choose a PNG or JPEG up to 20 MB.");
            data.Write(block,0,size);
        }
        data.Position=0;
        var decoder=BitmapDecoder.Create(data,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
        if(decoder is not PngBitmapDecoder and not JpegBitmapDecoder)throw new InvalidDataException("Choose a PNG or JPEG.");
        return Encode(decoder.Frames[0]);
    }

    internal static BitmapSource Read(string data)
    {
        if(data.Length>9000000)throw new InvalidDataException("Oversized comment picture.");
        using var stream=new MemoryStream(Convert.FromBase64String(data));
        var frame=new PngBitmapDecoder(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None).Frames[0];
        if(frame.PixelWidth>1200||frame.PixelHeight>1200)throw new InvalidDataException("Oversized comment picture.");
        var pixels=new CachedBitmap(frame,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        pixels.Freeze();
        return pixels;
    }

    internal static FrameworkElement Tile(string data)
    {
        try
        {
            var image=Read(data);
            var button=new Button{Content=new Image{Source=image,MaxHeight=84,MaxWidth=180},ToolTip="Enlarge or save picture",
                HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,0)};
            button.Click+=(_,e)=>{
                e.Handled=true;
                var popup=new Window{Title="Comment picture",Width=760,Height=560,Owner=Window.GetWindow(button),
                    WindowStartupLocation=WindowStartupLocation.CenterOwner};
                var panel=new DockPanel{Margin=new Thickness(10)};
                var save=new Button{Content="Save PNG…",Padding=new Thickness(12,5,12,5),HorizontalAlignment=HorizontalAlignment.Right};
                save.Click+=(_,_)=>{
                    var file=new SaveFileDialog{FileName="Comment.png",Filter="PNG picture|*.png"};
                    try{if(file.ShowDialog(popup)==true)File.WriteAllBytes(file.FileName,Convert.FromBase64String(data));}
                    catch(Exception ex){MessageBox.Show(popup,ex.Message);}
                };
                DockPanel.SetDock(save,Dock.Bottom);panel.Children.Add(save);
                panel.Children.Add(new Image{Source=image,Stretch=Stretch.Uniform});
                popup.Content=panel;popup.ShowDialog();
            };
            return button;
        }
        catch(Exception){return new TextBlock{Text="Picture unavailable"};}
    }

    internal static Func<string?> Editor(Window owner,DockPanel panel,string? initial)
    {
        string? current=initial;
        var row=new WrapPanel{Margin=new Thickness(0,4,0,4)};
        var holder=new ContentControl();
        var remove=new Button{Content="Remove picture",Padding=new Thickness(6)};
        void Refresh(){holder.Content=current==null?null:Tile(current);remove.IsEnabled=current!=null;}
        void Add(string label,Func<string?> get)
        {
            var button=new Button{Content=label,Padding=new Thickness(6)};
            button.Click+=(_,_)=>{
                try{var data=get();if(data!=null){current=data;Refresh();}}
                catch(Exception ex){MessageBox.Show(owner,ex.Message,"Comment picture");}
            };
            row.Children.Add(button);
        }
        Add("Picture…",()=>{
            var file=new OpenFileDialog{Filter="Pictures|*.png;*.jpg;*.jpeg"};
            if(file.ShowDialog(owner)!=true)return null;
            using var stream=File.OpenRead(file.FileName);
            return Import(stream);
        });
        Add("Paste picture",()=>Encode(Clipboard.GetImage()??throw new InvalidDataException("Copy a picture to the clipboard first.")));
        remove.Click+=(_,_)=>{current=null;Refresh();};
        row.Children.Add(remove);
        DockPanel.SetDock(row,Dock.Top);panel.Children.Add(row);
        DockPanel.SetDock(holder,Dock.Bottom);panel.Children.Add(holder);
        Refresh();return ()=>current;
    }
}