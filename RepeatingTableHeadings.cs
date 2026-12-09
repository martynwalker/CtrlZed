using System.IO;
using System.Windows;
using System.Windows.Documents;

namespace CtrlZed;

// Work exclusively on the disposable print document. The editor, review
// offsets and saved text must contain each heading exactly once.
internal static class RepeatingTableHeadings
{
    static TableRow CopyRow(TableRow source)
    {
        var row=new TableRow{Background=source.Background};
        foreach(var c in source.Cells)
        {
            var copy=new TableCell{ColumnSpan=c.ColumnSpan,RowSpan=c.RowSpan,Background=c.Background,
                BorderBrush=c.BorderBrush,BorderThickness=c.BorderThickness,Padding=c.Padding};
            foreach(var block in c.Blocks)
            {
                if(block is not Paragraph p)throw new InvalidOperationException("Use paragraphs in repeating heading cells. Nested tables and lists cannot repeat.");
                var q=new Paragraph{Margin=p.Margin,Padding=p.Padding,TextAlignment=p.TextAlignment,TextIndent=p.TextIndent,
                    FontFamily=p.FontFamily,FontSize=p.FontSize,FontWeight=p.FontWeight,FontStyle=p.FontStyle,
                    LineHeight=p.LineHeight,LineStackingStrategy=p.LineStackingStrategy,Foreground=p.Foreground,Background=p.Background};
                copy.Blocks.Add(q);
                // The package never leaves memory and is generated solely from
                // the live paragraph. Preserve inline formatting and pictures.
                using var stream=new MemoryStream();
                new TextRange(p.ContentStart,p.ContentEnd).Save(stream,DataFormats.XamlPackage);
                stream.Position=0;
                new TextRange(q.ContentStart,q.ContentEnd).Load(stream,DataFormats.XamlPackage);
            }
            row.Cells.Add(copy);
        }
        return row;
    }

    internal static void Apply(FlowDocument doc,DocumentPaginator paginator)
    {
        if(paginator is not DynamicDocumentPaginator pages)return;
        int Page(TableRow row)
        {
            var p=row.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            return p==null?-1:pages.GetPageNumber(p);
        }
        foreach(var original in doc.Blocks.OfType<Table>().ToArray())
        {
            int n=TableDetails.HeadingCount(original);
            if(n==0 || original.RowGroups.Count!=1)continue;
            var table=original;
            while(table.RowGroups[0].Rows.Count>n)
            {
                var rows=table.RowGroups[0].Rows;
                paginator.ComputePageCount();
                int first=Page(rows[0]);
                int split=n;
                while(split<rows.Count && Page(rows[split])<=first)split++;
                if(split==rows.Count)break;
                if(split==n)
                {
                    if(table.BreakPageBefore)throw new InvalidOperationException("The repeating headings and first body row cannot fit on one page. Reduce the heading height or turn off repetition.");
                    table.BreakPageBefore=true;continue;
                }
                // Keep vertically joined cells together at a page boundary.
                var grid=new CellGrid(table.RowGroups[0]);
                while(grid.Slots.FirstOrDefault(x=>x.Row<split && x.Bottom>=split) is {} cross)split=cross.Row;
                if(split<=n)throw new InvalidOperationException("A vertically merged group is too tall to repeat the headings. Split the group or turn off repetition.");
                var next=new Table{BreakPageBefore=true,Margin=table.Margin,Padding=table.Padding,CellSpacing=table.CellSpacing,
                    BorderThickness=table.BorderThickness,BorderBrush=table.BorderBrush,Background=table.Background};
                foreach(var col in table.Columns)next.Columns.Add(new TableColumn{Width=col.Width});
                var group=new TableRowGroup();next.RowGroups.Add(group);
                for(int i=0;i<n;i++)group.Rows.Add(CopyRow(rows[i]));
                while(rows.Count>split){var row=rows[split];rows.RemoveAt(split);group.Rows.Add(row);}
                doc.Blocks.InsertAfter(table,next);
                table=next;
            }
        }
    }
}
