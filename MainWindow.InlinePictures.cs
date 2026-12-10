using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;

namespace CtrlZed;

public partial class MainWindow
{
    Image? selectedInline;
    Rect inlineBounds=Rect.Empty;
    int dragCorner=-1;
    Point resizeStart;
    Size resizeSize;

    void InitialiseInlinePictures()
    {
        Editor.AddHandler(CommandManager.PreviewCanExecuteEvent,new CanExecuteRoutedEventHandler((_,e)=>{
            if(e.Command!=ApplicationCommands.Paste || Editor.IsReadOnly)return;
            try
            {
                if(Clipboard.ContainsData("PNG") || Clipboard.ContainsData("image/png"))
                {
                    e.CanExecute=true;
                    e.Handled=true;
                }
            }
            catch(ExternalException){ }
        }));
        Editor.AddHandler(CommandManager.PreviewExecutedEvent,new ExecutedRoutedEventHandler(PasteStandalonePicture));
        DataObject.AddPastingHandler(Editor,(_,args)=>
        {
            if(args.CommandCancelled || Editor.IsReadOnly)return;
            // Let WPF negotiate bitmap, RTF and mixed clipboard fragments. Only
            // size new pictures, never another illustration already on the page.
            var document=Editor.Document;
            var before=EnumeratePictures().Concat(BlockPictures().Select(b=>(Image)b.Child)).ToHashSet();
            Dispatcher.BeginInvoke(DispatcherPriority.DataBind,new Action(()=>
            {
                if(Editor.Document!=document)return;
                foreach(var block in BlockPictures().Where(b=>!before.Contains((Image)b.Child)).ToArray())
                    MakePictureInline(block);
                var added=EnumeratePictures().Where(i=>!before.Contains(i)).ToArray();
                foreach(var image in added)
                {
                    FitNewPicture(image);
                    if(FindContainer(image) is {} container)WirePictureContainer(container,image);
                }
                if(added.Length>0)ScheduleBeta35PaginationMap();
            }));
        });
        Editor.AddHandler(Mouse.QueryCursorEvent,new QueryCursorEventHandler((_,e)=>{
            if(selectedInline==null)return;
            int corner=dragCorner>=0?dragCorner:HitInlineCorner(Mouse.GetPosition(InlineHandles));
            if(corner<0)return;
            e.Cursor=corner is 0 or 3?Cursors.SizeNWSE:Cursors.SizeNESW;
            e.Handled=true;
        }),true);
        Editor.PreviewMouseMove+=MoveInlineHandle;
        Editor.PreviewMouseLeftButtonUp+=(_,e)=>
        {
            if(dragCorner<0)return;
            dragCorner=-1;
            Editor.ReleaseMouseCapture();
            e.Handled=true;
        };
        Editor.LostMouseCapture+=(_,_)=>dragCorner=-1;
        Editor.PreviewKeyDown+=(_,_)=>SelectInlinePicture(null);
    }

    void PasteStandalonePicture(object sender,ExecutedRoutedEventArgs e)
    {
        if(e.Handled || e.Command!=ApplicationCommands.Paste || Editor.IsReadOnly)return;
        BitmapSource? bitmap;
        try
        {
            var data=Clipboard.GetDataObject();
            if(data==null || data.GetDataPresent(DataFormats.XamlPackage,false) ||
               data.GetDataPresent(DataFormats.Xaml,false) || data.GetDataPresent(DataFormats.Rtf,false))return;
            if(data.GetDataPresent(DataFormats.Html,false) &&
               data.GetData(DataFormats.UnicodeText,true) is string text && !string.IsNullOrWhiteSpace(text))return;
            bitmap=ClipboardPicture.Read(data);
        }
        catch(Exception ex) when(ex is ExternalException or System.IO.IOException or NotSupportedException or ArgumentException)
        {
            return;
        }
        if(bitmap==null)return;
        e.Handled=true;
        Editor.BeginChange();
        try
        {
            if(!Editor.Selection.IsEmpty)Editor.Selection.Text="";
            var image=new Image{Source=bitmap,Margin=new Thickness(4)};
            var container=new InlineUIContainer(image,Editor.CaretPosition);
            FitNewPicture(image);
            WirePictureContainer(container,image);
            Editor.CaretPosition=container.ElementEnd;
        }
        finally{Editor.EndChange();}
        MarkDirty("Picture pasted. Click it to resize.");
        ScheduleBeta35PaginationMap();
    }

    IEnumerable<BlockUIContainer> BlockPictures()
    {
        for(var p=Editor.Document.ContentStart;p!=null;p=p.GetNextContextPosition(LogicalDirection.Forward))
            if(p.GetPointerContext(LogicalDirection.Forward)==TextPointerContext.ElementStart &&
               p.GetAdjacentElement(LogicalDirection.Forward) is BlockUIContainer {Child:Image} block)
                yield return block;
    }

    static void MakePictureInline(BlockUIContainer block)
    {
        var siblings=block.SiblingBlocks!;
        var image=block.Child;
        block.Child=null;
        siblings.InsertBefore(block,new Paragraph(new InlineUIContainer(image)){TextAlignment=block.TextAlignment});
        siblings.Remove(block);
    }

    Size PictureLimit(Image image)
    {
        var m=image.Margin;
        var p=GetPictureParagraph(FindContainer(image));
        var indent=p==null?0:TableSizing.Gap(p.Margin.Left)+TableSizing.Gap(p.Margin.Right)+
            TableSizing.Gap(p.Padding.Left)+TableSizing.Gap(p.Padding.Right)+Math.Max(0,p.TextIndent);
        // Allow for the editor inset and the descender below an inline object.
        return new Size(Math.Max(1,pageWidth-pageMargins.Left-pageMargins.Right-m.Left-m.Right-indent-12),
            Math.Max(1,pageHeight-pageMargins.Top-pageMargins.Bottom-m.Top-m.Bottom-Math.Max(16,Editor.FontSize)));
    }

    void SizeInlinePicture(Image image,double width,double height)
    {
        if(!double.IsFinite(width+height) || width<=0 || height<=0)return;
        var limit=PictureLimit(image);
        var scale=Math.Min(1,Math.Min(limit.Width/width,limit.Height/height));
        image.Stretch=Stretch.Uniform;
        image.MaxWidth=image.MaxHeight=double.PositiveInfinity;
        image.Width=width*scale;
        image.Height=height*scale;
    }

    void FitNewPicture(Image image)
    {
        if(image.Source is not {} source || source.Width<=0 || source.Height<=0)return;
        var ratio=source.Width/source.Height;
        var width=double.IsFinite(image.Width)?image.Width:
            double.IsFinite(image.Height)?image.Height*ratio:source.Width;
        width=Math.Min(width,Math.Min(image.MaxWidth,image.MaxHeight*ratio));
        SizeInlinePicture(image,width,width/ratio);
    }

    void SelectInlinePicture(Image? image)
    {
        InlineHandles.LayoutUpdated-=PositionInlineHandles;
        InlineHandles.Children.Clear();
        inlineBounds=Rect.Empty;
        selectedInline=image;
        if(image==null)return;
        for(int i=0;i<5;i++)
            InlineHandles.Children.Add(new Rectangle{Stroke=Brushes.DodgerBlue,StrokeThickness=1.4,
                Fill=i==0?null:Brushes.White});
        InlineHandles.LayoutUpdated+=PositionInlineHandles;
        PositionInlineHandles(null,EventArgs.Empty);
        Status.Text="Drag a corner to resize the picture. Double-click for Picture Properties.";
    }

    static Point InlineCorner(Rect r,int index)=>new(
        (index&1)==0?r.Left:r.Right,(index&2)==0?r.Top:r.Bottom);

    void PositionInlineHandles(object? sender,EventArgs args)
    {
        if(selectedInline is not {} image)return;
        if(!image.IsVisible || !Editor.IsAncestorOf(image))
        {
            SelectInlinePicture(null);
            return;
        }
        var r=new Rect(image.TranslatePoint(new Point(),InlineHandles),image.RenderSize);
        if(r==inlineBounds)return;
        inlineBounds=r;
        for(int i=0;i<5;i++)
        {
            var box=(Rectangle)InlineHandles.Children[i];
            var corner=InlineCorner(r,i-1);
            box.Width=i==0?r.Width:10;
            box.Height=i==0?r.Height:10;
            Canvas.SetLeft(box,i==0?r.Left:corner.X-5);
            Canvas.SetTop(box,i==0?r.Top:corner.Y-5);
        }
    }

    int HitInlineCorner(Point point)
    {
        if(inlineBounds.IsEmpty || Editor.IsReadOnly)return -1;
        for(int i=0;i<4;i++)
        {
            var d=point-InlineCorner(inlineBounds,i);
            if(Math.Abs(d.X)<=9 && Math.Abs(d.Y)<=9)return i;
        }
        return -1;
    }

    bool BeginInlineResize(MouseButtonEventArgs e)
    {
        var corner=HitInlineCorner(e.GetPosition(InlineHandles));
        if(corner<0 || !Editor.CaptureMouse())return false;
        dragCorner=corner;
        resizeStart=e.GetPosition(PagedEditor);
        resizeSize=inlineBounds.Size;
        e.Handled=true;
        return true;
    }

    void MoveInlineHandle(object sender,MouseEventArgs e)
    {
        if(selectedInline is not {} image)return;
        if(dragCorner<0 || e.LeftButton!=MouseButtonState.Pressed)return;
        ResizeFromCorner(image,e.GetPosition(PagedEditor)-resizeStart);
        e.Handled=true;
    }

    void ResizeFromCorner(Image image,Vector delta)
    {
        double w=resizeSize.Width,h=resizeSize.Height;
        if(w<=0 || h<=0)return;
        double dx=(dragCorner&1)==0?-delta.X:delta.X,dy=(dragCorner&2)==0?-delta.Y:delta.Y;
        double scale=Math.Max(12/Math.Max(w,h),1+(dx*w+dy*h)/(w*w+h*h));
        SizeInlinePicture(image,w*scale,h*scale);
        MarkDirty("Picture resized.");
        ScheduleBeta35PaginationMap();
    }
}
