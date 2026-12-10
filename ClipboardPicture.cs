using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

internal static class ClipboardPicture
{
    internal static BitmapSource? Read(IDataObject data)
    {
        // Many applications offer both PNG and a Windows bitmap. Only the
        // encoded image reliably distinguishes transparency from unused bytes.
        foreach(var format in new[]{"PNG","image/png"})
        {
            try
            {
                if(!data.GetDataPresent(format,false))continue;
                var bytes=data.GetData(format,false) switch
                {
                    MemoryStream stream=>stream.ToArray(),
                    byte[] buffer=>buffer,
                    _=>null
                };
                if(bytes==null)continue;
                using var input=new MemoryStream(bytes,false);
                var frame=new PngBitmapDecoder(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
                var image=new WriteableBitmap(frame);
                image.Freeze();
                return image;
            }
            catch(Exception ex) when(ex is IOException or NotSupportedException or ArgumentException or ExternalException or InvalidOperationException or FormatException)
            {
                // A malformed optional PNG must not suppress the bitmap.
            }
        }
        var bitmap=Clipboard.GetImage();
        if(bitmap==null)return null;
        var result=CopyBitmap(bitmap);
        result.Freeze();
        return result;
    }

    static BitmapSource CopyBitmap(BitmapSource bitmap)
    {
        int width=bitmap.PixelWidth,height=bitmap.PixelHeight,stride=checked(width*4);
        if(bitmap.Format!=PixelFormats.Bgra32 && bitmap.Format!=PixelFormats.Pbgra32)
            return new WriteableBitmap(bitmap);
        var pixels=new byte[checked(height*stride)];
        bitmap.CopyPixels(pixels,stride,0);
        // A legacy 32-bit Windows bitmap can have zero in every unused
        // fourth byte. WPF interprets those bytes as fully transparent.
        for(int i=3;i<pixels.Length;i+=4)
            if(pixels[i]!=0)return new WriteableBitmap(bitmap);
        // A premultiplied copy may already have lost its colour channels.
        TryReadOriginalColours(pixels,width,height,stride);
        return BitmapSource.Create(width,height,bitmap.DpiX,bitmap.DpiY,PixelFormats.Bgr32,null,pixels,stride);
    }

    [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint format);
    [DllImport("kernel32.dll")] static extern nuint GlobalSize(IntPtr handle);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr handle);

    static void TryReadOriginalColours(byte[] pixels,int width,int height,int stride)
    {
        if(!OpenClipboard(IntPtr.Zero))return;
        try
        {
            var handle=GetClipboardData(8); // CF_DIB
            if(handle==IntPtr.Zero)return;
            long length=(long)GlobalSize(handle);
            if(length<40)return;
            var ptr=GlobalLock(handle);
            if(ptr==IntPtr.Zero)return;
            try
            {
                int header=Marshal.ReadInt32(ptr),rows=Marshal.ReadInt32(ptr,8);
                if(header is not (40 or 108 or 124) || Marshal.ReadInt32(ptr,4)!=width ||
                   (rows!=height && rows!=-height) || Marshal.ReadInt16(ptr,12)!=1 ||
                   Marshal.ReadInt16(ptr,14)!=32 || Marshal.ReadInt32(ptr,16)!=0 ||
                   Marshal.ReadInt32(ptr,32)!=0 || length-header<pixels.Length)return;
                var start=IntPtr.Add(ptr,header);
                for(int y=0;y<height;y++)
                    Marshal.Copy(IntPtr.Add(start,(rows>0?height-1-y:y)*stride),pixels,y*stride,stride);
            }
            finally{GlobalUnlock(handle);}
        }
        finally{CloseClipboard();}
    }
}
