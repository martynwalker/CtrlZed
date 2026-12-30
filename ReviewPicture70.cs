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

    // A single PNG retains the Beta 70 representation. A full stop cannot occur in base64.
    internal static string[] Pictures(string? value)
    {
        if(string.IsNullOrEmpty(value))return Array.Empty<string>();
        var parts=value.Split('.',9);
        if(parts.Length>8 || parts.Any(s=>s.Length==0))throw new InvalidDataException("Use up to eight pictures per message.");
        return parts;
    }

    internal static FrameworkElement Tile(string data)
    {
        var pictures=Pictures(data);
        if(pictures.Length==1)return Single71(pictures[0]);
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        int index=0;
        var preview=new ContentControl();
        var previous=new Button{Content="‹",ToolTip="Previous picture",MinWidth=22};
        var next=new Button{Content="›",ToolTip="Next picture",MinWidth=22};
        var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
        void Refresh(){
            preview.Content=Single71(pictures[index]);
            previous.IsEnabled=index>0;next.IsEnabled=index+1<pictures.Length;
            count.Text=$" {index+1}/{pictures.Length} ";
        }
        previous.Click+=(_,_)=>{index--;Refresh();};
        next.Click+=(_,_)=>{index++;Refresh();};
        row.Children.Add(previous);row.Children.Add(preview);row.Children.Add(next);row.Children.Add(count);
        Refresh();return row;
    }
    static FrameworkElement Single71(string data)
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
        var items=Pictures(initial).ToList();
        int selected=0;
        var choose=new ComboBox{MinWidth=96};
        var back=new Button{Content="Earlier",Padding=new Thickness(5)};
        var forward=new Button{Content="Later",Padding=new Thickness(5)};
        var replace=new Button{Content="Replace…",Padding=new Thickness(5)};
        var row=new WrapPanel{Margin=new Thickness(0,4,0,4)};
        var holder=new ContentControl();
        var remove=new Button{Content="Remove picture",Padding=new Thickness(6)};
        void Refresh()
        {
            selected=Math.Clamp(selected,0,Math.Max(0,items.Count-1));
            choose.ItemsSource=Enumerable.Range(1,items.Count).Select(i=>$"{i} of {items.Count}").ToArray();
            choose.SelectedIndex=items.Count>0?selected:-1;
            holder.Content=items.Count>0?Single71(items[selected]):null;
            back.IsEnabled=selected>0;forward.IsEnabled=selected+1<items.Count;
            replace.IsEnabled=remove.IsEnabled=items.Count>0;
        }
        choose.SelectionChanged+=(_,_)=>{
            if(choose.SelectedIndex<0 || choose.SelectedIndex==selected)return;
            selected=choose.SelectedIndex;Refresh();
        };
        void Move(int delta)
        {
            var dest=selected+delta;
            (items[selected],items[dest])=(items[dest],items[selected]);selected=dest;Refresh();
        }
        back.Click+=(_,_)=>Move(-1);forward.Click+=(_,_)=>Move(1);
        void Add(string label,Func<string?> get)
        {
            var button=new Button{Content=label,Padding=new Thickness(6)};
            button.Click+=(_,_)=>{
                try{if(items.Count>=8)throw new InvalidDataException("Use up to eight pictures per message.");
                    var data=get();if(data!=null){
                    items.Add(data);selected=items.Count-1;Refresh();}}
                catch(Exception ex){MessageBox.Show(owner,ex.Message,"Comment picture");}
            };
            row.Children.Add(button);
        }
        string? Pick(){
            var file=new OpenFileDialog{Filter="Pictures|*.png;*.jpg;*.jpeg"};
            if(file.ShowDialog(owner)!=true)return null;
            using var stream=File.OpenRead(file.FileName);
            return Import(stream);
        }
        Add("Add picture…",Pick);
        replace.Click+=(_,_)=>{
            try{var data=Pick();if(data!=null){items[selected]=data;Refresh();}}
            catch(Exception ex){MessageBox.Show(owner,ex.Message,"Comment picture");}
        };
        Add("Paste picture",()=>Encode(Clipboard.GetImage()??throw new InvalidDataException("Copy a picture to the clipboard first.")));
        remove.Click+=(_,_)=>{items.RemoveAt(selected);Refresh();};
        row.Children.Add(choose);row.Children.Add(back);row.Children.Add(forward);row.Children.Add(replace);row.Children.Add(remove);
        DockPanel.SetDock(row,Dock.Top);panel.Children.Add(row);
        DockPanel.SetDock(holder,Dock.Bottom);panel.Children.Add(holder);
        Refresh();return ()=>items.Count==0?null:string.Join(".",items);
    }
}