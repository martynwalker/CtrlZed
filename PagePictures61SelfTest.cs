using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyPagePictures61()
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException("Beta 61 pictures — "+why);
        }
        static Image Picture(int width,int height)
        {
            var source=BitmapSource.Create(width,height,96,96,PixelFormats.Bgr32,null,
                new byte[width*height*4],width*4);
            source.Freeze();
            return new Image{Source=source,Width=width,Height=height,Margin=new Thickness(4)};
        }

        var original=Editor.Document;
        var layout=(pageWidth,pageHeight,pageMargins);
        try
        {
            var picture=Picture(640,320);
            var paragraph=new Paragraph(new InlineUIContainer(picture))
                {TextIndent=14,Margin=new Thickness(6),Padding=new Thickness(2)};
            Editor.Document=new FlowDocument(paragraph);
            pageWidth=820;pageHeight=860;pageMargins=new Thickness(40);
            ApplyPage();
            Check(picture.Width==640 && picture.Height==320,"the larger sheet changed an existing picture");
            pageWidth=460;pageMargins=new Thickness(65);
            ApplyPage();
            Check(picture.Width>200 && picture.Width<=460-130-16-14-8 && picture.Height*2==picture.Width,
                "a change of paper or margins cropped or stretched the original");
            double reduced=picture.Width;
            using var archive=new MemoryStream();
            WriteCzdArchive(archive);archive.Position=0;
            var loaded=ReadCzdArchive(archive);
            PictureDimensions.Restore(loaded.Document,loaded.Settings!.PictureSizes);
            var reopened=EnumerateImageContainers(loaded.Document).Single().Image;
            Check(reopened.Width==reduced && reopened.Margin==picture.Margin,"native display dimensions or margins changed");
            pageWidth=820;pageMargins=new Thickness(40);ApplyPage();
            FitPagePictures61(loaded.Document,new Size(pageWidth,pageHeight),pageMargins);
            Check(picture.Width==640 && reopened.Width==640,"a temporary limit became permanent after resizing or reopening");

            var target=new Size(380,420);
            var hardware=new Thickness(70,50,60,40);
            var preview=CreatePreviewPaginator(target,hardware);
            preview.ComputePageCount();
            var printed=EnumerateImageContainers((FlowDocument)preview.Source).Single().Image;
            Check(preview.PageCount>0 && preview.GetPage(0)!=DocumentPage.Missing &&
                printed.Width>100 && printed.Width<=target.Width-hardware.Left-hardware.Right-8 &&
                printed.Width==printed.Height*2 && picture.Width==640,"printer fit altered the editor or ignored the imageable area");

            pageWidth=460;ApplyPage();
            SizeInlinePicture(picture,74,37);
            pageWidth=820;ApplyPage();
            Check(picture.Width==74 && picture.Height==37,"a manual resize was overwritten by a stale page fit");

            var table=new Table{CellSpacing=0,Padding=new Thickness(0),Margin=new Thickness(0)};
            foreach(int width in new[]{100,90,130})table.Columns.Add(new TableColumn{Width=new GridLength(width)});
            var group=new TableRowGroup();table.RowGroups.Add(group);
            var first=new TableRow();group.Rows.Add(first);
            first.Cells.Add(new TableCell(new Paragraph()){RowSpan=2});
            first.Cells.Add(new TableCell(new Paragraph()){ColumnSpan=2});
            var second=new TableRow();group.Rows.Add(second);
            var inset=Picture(640,320);
            var cell=new TableCell(new Paragraph(new Span(new InlineUIContainer(inset))){Margin=new Thickness(0)})
                {ColumnSpan=2,Padding=new Thickness(8),BorderThickness=new Thickness(1)};
            second.Cells.Add(cell);
            Editor.Document=new FlowDocument(table);
            FitNewPicture(inset);
            Check(inset.Width>160 && inset.Width<=220-18-8 && inset.Width==2*inset.Height,
                "insertion missed the merged cell, its padding or its border");
            table.Columns[2].Width=new GridLength(60);
            FitEditorPictures61();
            Check(inset.Width<=150-18-8,"the picture overflowed a narrower column");

            var tall=Picture(60,600);
            var hidden=Picture(600,60);hidden.Visibility=Visibility.Collapsed;
            var doc=new FlowDocument(new Paragraph(new InlineUIContainer(tall)));
            doc.Blocks.Add(new Paragraph(new InlineUIContainer(hidden)));
            FitPagePictures61(doc,new Size(600,320),new Thickness(40));
            Check(tall.Height>100 && tall.Height<=240-8 && Math.Abs(tall.Height/tall.Width-10)<.001 &&
                hidden.Width==600,"portrait fit or hidden floating anchor");

            var bounds=FloatingOutputBounds61(new Rect(-30,350,640,320),target,hardware);
            Check(bounds.Left>=70 && bounds.Top>=50 && bounds.Right<=320 && bounds.Bottom<=380 &&
                bounds.Width==250 && bounds.Height==125,"floating output clipped or distorted the image");
            var small=new Rect(86,76,36,48);
            Check(FloatingOutputBounds61(small,target,hardware)==small,"an in-bounds floating image moved or grew");
        }
        finally
        {
            (pageWidth,pageHeight,pageMargins)=layout;
            Editor.Document=original;
            ApplyPage();
        }
    }
}
