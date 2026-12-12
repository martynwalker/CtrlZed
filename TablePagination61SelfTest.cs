using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyTablePagination61()
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException("Beta 61 print tables: "+why);
        }
        var paper=new Size(480,340);
        static Paragraph Line(string text,double height=20)=>new(new Run(text))
        {
            Margin=new Thickness(0),LineHeight=height,LineStackingStrategy=LineStackingStrategy.BlockLineHeight
        };
        static TableCell Cell(string text)=>new(Line(text)){Padding=new Thickness(3)};
        FlowDocument Make(bool tall=false)
        {
            var doc=new FlowDocument{PageWidth=paper.Width,PageHeight=paper.Height,PagePadding=new Thickness(20),
                ColumnWidth=double.PositiveInfinity,FontSize=12};
            // Space for the headings alone at the bottom of the first page.
            if(!tall)doc.Blocks.Add(Line("Before the table",238));
            var t=new Table{CellSpacing=0,Margin=new Thickness(0),Padding=new Thickness(0),FontSize=13};
            doc.Blocks.Add(t);
            foreach(int width in new[]{300,200,300})t.Columns.Add(new TableColumn{Width=new GridLength(width)});
            var g=new TableRowGroup();t.RowGroups.Add(g);
            var h=new TableRow{Background=Brushes.LightBlue,FontWeight=FontWeights.Bold};
            var title=Cell("Region");title.RowSpan=2;
            title.BorderBrush=Brushes.Navy;title.BorderThickness=new Thickness(1);
            h.Cells.Add(title);
            var merged=Cell("Quarterly figures");merged.ColumnSpan=2;
            h.Cells.Add(merged);g.Rows.Add(h);
            var sub=new TableRow();sub.Cells.Add(Cell("Sales"));
            var folio=Cell("Page {page} of {pages}");
            ExpandFieldsInInlineCollection(((Paragraph)folio.Blocks.FirstBlock!).Inlines,null);
            sub.Cells.Add(folio);g.Rows.Add(sub);
            TableDetails.Headings(t,2);
            for(int i=0;i<(tall?6:30);i++)
            {
                var row=new TableRow();
                if(i%2==0)
                {
                    var region=Cell("Pair "+(i/2));region.RowSpan=2;
                    row.Cells.Add(region);
                }
                var sales=Cell("Amount");
                // The middle cell, not the last, determines this row's height.
                if(i==(tall?0:8))
                    for(int j=0;j<(tall?21:3);j++)sales.Blocks.Add(Line("Line "+j));
                row.Cells.Add(sales);row.Cells.Add(Cell("Body "+i));g.Rows.Add(row);
            }
            TableSizing.FitForPrint(doc,paper.Width);
            return doc;
        }

        var pages=(DynamicDocumentPaginator)PaginateFields61(()=>Make(),paper);
        var printed=(FlowDocument)pages.Source;
        var parts=printed.Blocks.OfType<Table>().ToArray();
        Check(parts.Length>=3 && pages.PageCount==parts.Length+1,"orphan heading, missing heading or extra page");
        int body=0;
        for(int i=0;i<parts.Length;i++)
        {
            var t=parts[i];
            var rows=t.RowGroups[0].Rows;
            Check(rows.Count>2 && rows.Count%2==0,"split a vertically merged pair");
            Check(Math.Abs(t.Columns.Sum(c=>c.Width.Value)-440)<0.01 &&
                Math.Abs(t.Columns[0].Width.Value/t.Columns[1].Width.Value-1.5)<0.01,"paper width or proportions");
            var title=rows[0].Cells[0];
            Check(title.RowSpan==2 && rows[0].Cells[1].ColumnSpan==2 && ColumnMath.Text(title)=="Region" &&
                ColumnMath.Text(rows[0].Cells[1])=="Quarterly figures" && ColumnMath.Text(rows[1].Cells[0])=="Sales",
                "merged heading structure or text");
            Check(ColumnMath.Text(rows[1].Cells[1])==$"Page {i+2} of {pages.PageCount}","field in repeated heading");
            Check(rows[0].FontWeight==FontWeights.Bold && TableDetails.Hex(rows[0].Background)==Brushes.LightBlue.Color.ToString()
                && title.BorderThickness.Left==1 && TableDetails.Hex(title.BorderBrush)==Brushes.Navy.Color.ToString() &&
                title.Padding.Top==3 && t.FontSize==13,"heading or table formatting");
            foreach(var cell in rows.SelectMany(r=>r.Cells))
                Check(pages.GetPageNumber(cell.Blocks.FirstBlock!.ContentStart)==i+1 &&
                    pages.GetPageNumber(cell.Blocks.LastBlock!.ContentEnd)==i+1,"cell on the wrong page in part "+(i+1));
            foreach(var row in rows.Skip(2))
                Check(ColumnMath.Text(row.Cells.Last())=="Body "+body++,"body order or duplicate");
        }
        Check(body==30,"lost body rows");
        var oversized=PaginateFields61(()=>Make(true),paper);
        var cells=((FlowDocument)oversized.Source).Blocks.OfType<Table>().SelectMany(TableLayout.Rows)
            .SelectMany(r=>r.Cells).Select(ColumnMath.Text).ToArray();
        Check(oversized.PageCount>=2 && cells.Count(s=>s.Contains("Line 20"))==1 &&
            cells.Count(s=>s.StartsWith("Body ",StringComparison.Ordinal))==6,"oversize group lost content");
    }
}
