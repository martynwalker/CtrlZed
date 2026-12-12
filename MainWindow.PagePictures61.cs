using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

public partial class MainWindow
{
    void FitEditorPictures61()=>FitPagePictures61(Editor.Document,new Size(pageWidth,pageHeight),pageMargins);

    // Use the same limits at insertion, after editing page settings and on
    // the print copy. Column widths must already have been resolved.
    static void FitPagePictures61(FlowDocument doc,Size paper,Thickness margins)
    {
        var grids=new Dictionary<TableRowGroup,CellGrid>();
        foreach(var (container,image) in EnumerateImageContainers(doc))
        {
            if(image.Visibility!=Visibility.Visible || container.Child is Canvas)continue;
            PictureDimensions.Refit(image,PictureLimit61(container,image,paper,margins,grids));
        }
    }

    static Size PictureLimit61(InlineUIContainer? container,Image image,Size paper,Thickness margins,
        Dictionary<TableRowGroup,CellGrid> grids)
    {
        static double Sides(Thickness t)=>TableSizing.Gap(t.Left)+TableSizing.Gap(t.Right);
        static double Ends(Thickness t)=>TableSizing.Gap(t.Top)+TableSizing.Gap(t.Bottom);
        double width=paper.Width-Sides(margins),height=paper.Height-Ends(margins);
        var ancestors=new Stack<TextElement>();
        for(var parent=container?.Parent;parent is TextElement text;parent=text.Parent)
            ancestors.Push(text);
        // Work from the outermost block inwards so nested tables use their
        // parent cell's available width, including horizontal and row merges.
        foreach(var element in ancestors)
        {
            if(element is Block block)
            {
                width-=Sides(block.Margin);
                height-=Ends(block.Margin)+Ends(block.Padding)+Ends(block.BorderThickness);
                if(block is not Table)width-=Sides(block.Padding)+Sides(block.BorderThickness);
                if(block is Paragraph p)width-=Math.Max(0,p.TextIndent);
                if(block is System.Windows.Documents.List && !double.IsFinite(block.Padding.Left))
                    width-=2*block.FontSize;
            }
            else if(element is TableCell cell && cell.Parent is TableRow row &&
                row.Parent is TableRowGroup group && group.Parent is Table table)
            {
                if(!grids.TryGetValue(group,out var grid))grids[group]=grid=new CellGrid(group);
                int count=Math.Max(grid.Count,table.Columns.Count);
                double room=Math.Max(1,width-TableSizing.Frame(table,count));
                int flexible=count;
                double unused=room;
                foreach(var column in table.Columns)
                    if(column.Width.IsAbsolute){unused-=column.Width.Value;flexible--;}
                double automatic=Math.Max(1,unused/Math.Max(1,flexible));
                width=Math.Min(room,TableSizing.CellWidthForPrint(table,grid[cell],automatic));
                height-=Ends(cell.Padding)+Ends(cell.BorderThickness)+TableSizing.Gap(table.CellSpacing);
            }
            else if(element is ListItem item)
            {
                width-=Sides(item.Margin)+Sides(item.Padding)+Sides(item.BorderThickness);
                height-=Ends(item.Margin)+Ends(item.Padding)+Ends(item.BorderThickness);
            }
        }
        // Reserve the editor inset and the descender below an inline object.
        return new Size(Math.Max(1,width-Sides(image.Margin)-12),
            Math.Max(1,height-Ends(image.Margin)-Math.Max(16,container?.FontSize??16)));
    }
}
