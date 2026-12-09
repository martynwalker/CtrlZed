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

    // WPF retains native layout objects for rows once pagination starts.
    // Plan breaks on a measured copy and replay them on a fresh document.
    // Never detach a row from a table that has already been paginated.
    internal static DocumentPaginator Paginate(Func<FlowDocument> create,Size size)
    {
        var breaks=new Dictionary<int,List<int>>();
        var move=new HashSet<int>();
        var forceBreak=new HashSet<(int Index,int End)>();
        while(true)
        {
            var doc=create();
            var tables=doc.Blocks.OfType<Table>().ToArray();
            var joins=new List<(int Index,int End,Table Before,Table After)>();
            var tails=new List<(int Index,Table Table,int Headings,int Offset)>();
            for(int i=0;i<tables.Length;i++)
            {
                var table=tables[i];
                int n=TableDetails.HeadingCount(table);
                if(n==0 || table.RowGroups.Count!=1)continue;
                if(move.Contains(i))StartPage(doc,table);
                int offset=0;
                if(breaks.TryGetValue(i,out var ends))
                foreach(int end in ends)
                {
                    var previous=table;
                    table=Continue(doc,previous,n,end-offset+n);
                    if(forceBreak.Contains((i,end)))StartPage(doc,table);
                    joins.Add((i,end,previous,table));
                    offset=end;
                }
                tails.Add((i,table,n,offset));
            }
            var paginator=(DynamicDocumentPaginator)((IDocumentPaginatorSource)doc).DocumentPaginator;
            paginator.IsBackgroundPaginationEnabled=false;
            paginator.PageSize=size;
            paginator.ComputePageCount();
            int Page(TableRow row,bool end=false)
            {
                if(row.Cells.Count==0)return -1;
                var p=end?row.Cells[row.Cells.Count-1].ContentEnd.GetInsertionPosition(LogicalDirection.Backward):
                    row.Cells[0].ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                return p==null?-1:paginator.GetPageNumber(p);
            }
            bool changed=false;
            // Normally the continuation already starts on the next page.
            // An unconditional hard break can then add an empty page. Only
            // insert one if a short heading actually fits below the last row.
            foreach(var (i,end,before,after) in joins)
            {
                var rows=before.RowGroups[0].Rows;
                var last=rows.Last(r=>r.Cells.Count>0);
                if(Page(last,true)!=Page(after.RowGroups[0].Rows[0]))continue;
                if(!forceBreak.Add((i,end)))
                    throw new InvalidOperationException("The heading could not be placed on the following page. Check the row heights.");
                changed=true;
                break;
            }
            if(changed)continue;
            foreach(var (i,table,n,offset) in tails)
            {
                var rows=table.RowGroups[0].Rows;
                int first=Page(rows[0]),split=n;
                while(split<rows.Count && Page(rows[split],true)<=first)split++;
                if(split==rows.Count)continue;
                var grid=new CellGrid(table.RowGroups[0]);
                while(grid.Slots.FirstOrDefault(x=>x.Row<split && x.Bottom>=split) is {} cross)split=cross.Row;
                if(split<=n)
                {
                    if(offset!=0 || !move.Add(i))
                        throw new InvalidOperationException("The headings and first group of rows cannot fit together. Reduce their height or turn off repetition.");
                }
                else
                {
                    if(!breaks.TryGetValue(i,out var ends))breaks[i]=ends=new();
                    ends.Add(offset+split-n);
                }
                changed=true;
                break;
            }
            if(!changed)return paginator;
        }
    }

    // WPF ignores BreakPageBefore on Table. A print-only paragraph
    // provides a reliable hard break with a single device-independent pixel.
    static void StartPage(FlowDocument doc,Table table)
    {
        doc.Blocks.InsertBefore(table,new Paragraph{BreakPageBefore=true,KeepWithNext=true,
            FontSize=1,LineHeight=1,LineStackingStrategy=LineStackingStrategy.BlockLineHeight,
            Margin=new Thickness(0),Padding=new Thickness(0)});
    }

    static Table Continue(FlowDocument doc,Table table,int n,int split)
    {
        var rows=table.RowGroups[0].Rows;
        var next=new Table{Margin=table.Margin,Padding=table.Padding,CellSpacing=table.CellSpacing,
            BorderThickness=table.BorderThickness,BorderBrush=table.BorderBrush,Background=table.Background};
        foreach(var col in table.Columns)next.Columns.Add(new TableColumn{Width=col.Width});
        var group=new TableRowGroup();next.RowGroups.Add(group);
        for(int i=0;i<n;i++)group.Rows.Add(CopyRow(rows[i]));
        var rest=rows.Skip(split).ToArray();
        for(int i=rows.Count-1;i>=split;i--)rows.RemoveAt(i);
        foreach(var row in rest)group.Rows.Add(row);
        doc.Blocks.InsertAfter(table,next);
        return next;
    }
}
