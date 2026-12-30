using System.IO;
using System.Windows;
using System.Windows.Documents;

namespace CtrlZed;

// Work exclusively on the disposable print document. The editor, review
// offsets and saved text must contain each heading exactly once.
internal static class RepeatingTableHeadings
{
    static T Formatted<T>(T source,T copy) where T:TextElement
    {
        copy.Background=source.Background;
        copy.Foreground=source.Foreground;
        copy.FontFamily=source.FontFamily;
        copy.FontSize=source.FontSize;
        copy.FontWeight=source.FontWeight;
        copy.FontStyle=source.FontStyle;
        copy.FontStretch=source.FontStretch;
        copy.Language=source.Language;
        return copy;
    }

    internal static TableRow CopyRow(TableRow source)
    {
        var row=Formatted(source,new TableRow());
        foreach(var c in source.Cells)
        {
            var copy=Formatted(c,new TableCell{ColumnSpan=c.ColumnSpan,RowSpan=c.RowSpan,
                BorderBrush=c.BorderBrush,BorderThickness=c.BorderThickness,Padding=c.Padding,
                TextAlignment=c.TextAlignment,FlowDirection=c.FlowDirection});
            CopyBlocks64(c.Blocks,copy.Blocks);
            row.Cells.Add(copy);
        }
        return row;
    }

    static bool Supported64(Block block)=>block switch
    {
        Paragraph=>true,
        List list=>list.ListItems.All(item=>item.Blocks.All(Supported64)),
        Table nested=>nested.RowGroups.All(group=>group.Rows.All(row=>
            row.Cells.All(cell=>cell.Blocks.All(Supported64)))),
        _=>false
    };

    static void CopyBlocks64(BlockCollection source,BlockCollection target)
    {
        foreach(var block in source)
        {
            if(block is List list)
            {
                var clone=Formatted(list,new List{MarkerStyle=list.MarkerStyle,MarkerOffset=list.MarkerOffset,
                    StartIndex=list.StartIndex,Margin=list.Margin,Padding=list.Padding,FlowDirection=list.FlowDirection,
                    BorderBrush=list.BorderBrush,BorderThickness=list.BorderThickness,TextAlignment=list.TextAlignment});
                target.Add(clone);
                foreach(var item in list.ListItems)
                {
                    var child=Formatted(item,new ListItem{Margin=item.Margin,Padding=item.Padding,
                        BorderThickness=item.BorderThickness,BorderBrush=item.BorderBrush});
                    clone.ListItems.Add(child);
                    CopyBlocks64(item.Blocks,child.Blocks);
                }
                continue;
            }
            if(block is Table nested)
            {
                var clone=Shell64(nested);
                target.Add(clone);
                foreach(var group in nested.RowGroups)
                {
                    var child=Formatted(group,new TableRowGroup());
                    clone.RowGroups.Add(child);
                    foreach(var row in group.Rows)child.Rows.Add(CopyRow(row));
                }
                continue;
            }
            if(block is Paragraph p)
            {
                var q=Formatted(p,new Paragraph{Margin=p.Margin,Padding=p.Padding,
                    BorderThickness=p.BorderThickness,BorderBrush=p.BorderBrush,
                    TextAlignment=p.TextAlignment,TextIndent=p.TextIndent,FlowDirection=p.FlowDirection,
                    LineHeight=p.LineHeight,LineStackingStrategy=p.LineStackingStrategy,
                    IsHyphenationEnabled=p.IsHyphenationEnabled,KeepTogether=p.KeepTogether,
                    KeepWithNext=p.KeepWithNext,MinOrphanLines=p.MinOrphanLines,MinWidowLines=p.MinWidowLines});
                target.Add(q);
                // Preserve rich runs and inline pictures. Page-dependent
                // fields need fresh markers in each repeated paragraph.
                using var stream=new MemoryStream();
                new TextRange(p.ContentStart,p.ContentEnd).Save(stream,DataFormats.XamlPackage);
                stream.Position=0;
                new TextRange(q.ContentStart,q.ContentEnd).Load(stream,DataFormats.XamlPackage);
                MainWindow.CopyHeadingFields61(p,q);
            }
        }
    }

    // A row and every subsequent row linked by a vertical merge must
    // travel together. The last physical cell may be the shortest one.
    readonly record struct Band(int Start,int FirstPage,int LastPage);
    static IEnumerable<Band> Bands(TableRowGroup group,int start,DynamicDocumentPaginator pages)
    {
        var rows=group.Rows;
        for(int r=start;r<rows.Count;)
        {
            int top=r,limit=r+1,first=int.MaxValue,last=-1;
            for(;r<limit;r++)
            foreach(var cell in rows[r].Cells)
            {
                limit=Math.Max(limit,Math.Min(rows.Count,r+cell.RowSpan));
                var a=cell.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                var b=cell.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
                if(a==null || b==null || a.CompareTo(b)>0)continue;
                int page=pages.GetPageNumber(a);
                if(page>=0)first=Math.Min(first,page);
                last=Math.Max(last,Math.Max(page,pages.GetPageNumber(b)));
            }
            if(first!=int.MaxValue)yield return new Band(top,first,last);
        }
    }

    // Only called on the new print copy, before WPF measures its rows.
    internal static void JoinGroups66(Table table)
    {
        if(table.RowGroups.Count<2 || TableDetails.HeadingCount(table)<=0)return;
        foreach(var group in table.RowGroups)
            for(int i=0;i<group.Rows.Count;i++)
                if(group.Rows[i].Cells.Any(c=>c.RowSpan>group.Rows.Count-i))return;
        var joined=new TableRowGroup();
        foreach(var group in table.RowGroups)
        {
            var rows=group.Rows.ToArray();
            foreach(var row in rows)
            {
                Formatted(row,row);
                row.Background??=group.Background;
            }
            group.Rows.Clear();
            foreach(var row in rows)joined.Rows.Add(row);
        }
        table.RowGroups.Clear();
        table.RowGroups.Add(joined);
    }

    static int RepeatableRows(Table table)
    {
        int n=TableDetails.HeadingCount(table);
        var rows=table.RowGroups[0].Rows;
        if(n<=0 || n>=rows.Count)return 0;
        // Some imported headings contain unsupported blocks or merges
        // extending into the body. Leave these intact rather than copying
        // body text into a heading or preventing the document from printing.
        for(int i=0;i<n;i++)
            if(rows[i].Cells.Any(c=>i+c.RowSpan>n || c.Blocks.Any(b=>!Supported64(b))))return 0;
        return n;
    }

    // WPF retains native layout objects for rows once pagination starts.
    // Plan breaks on a measured copy and replay them on a fresh document.
    // Never detach a row from a table that has already been paginated.
    internal static DocumentPaginator Paginate(Func<FlowDocument> create,Size size,
        Action<FlowDocument,DynamicDocumentPaginator>? refreshFields=null)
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
                JoinGroups66(table);
                if(table.RowGroups.Count!=1 || table.RowGroups[0].Rows.Count==0)continue;
                int n=RepeatableRows(table);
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
            refreshFields?.Invoke(doc,paginator);
            bool changed=false;
            // A hard break is needed only if the next heading or first
            // lines still fit below the preceding table. Otherwise WPF
            // already started the continuation on a fresh page.
            foreach(var (i,end,before,after) in joins)
            {
                if(forceBreak.Contains((i,end)))continue;
                var last=Bands(before.RowGroups[0],0,paginator).LastOrDefault();
                var next=Bands(after.RowGroups[0],0,paginator).FirstOrDefault();
                if(last.LastPage<next.FirstPage)continue;
                forceBreak.Add((i,end));
                changed=true;
                break;
            }
            if(changed)continue;
            foreach(var (i,table,n,offset) in tails)
            {
                var group=table.RowGroups[0];
                var first=Bands(group,0,paginator).FirstOrDefault();
                int page=first.FirstPage;
                foreach(var band in Bands(group,n,paginator))
                {
                    // Without repeated headings a natural break *between*
                    // groups is fine. Intervene only if a group straddles it.
                    if(n==0 && band.FirstPage>page)page=band.FirstPage;
                    if(band.LastPage<=page)continue;
                    if(band.Start==n)
                    {
                        if(offset==0 && table.PreviousBlock is Block previous && !move.Contains(i) &&
                            previous.ContentEnd.GetInsertionPosition(LogicalDirection.Backward) is TextPointer p &&
                            paginator.GetPageNumber(p)==page)
                        {
                            move.Add(i);
                            changed=true;
                            break;
                        }
                        // Already at the top of a page. A group taller than
                        // the available paper has to flow natively. Keep all
                        // its content and resume repetition at the next break.
                        page=band.LastPage;
                        continue;
                    }
                    if(!breaks.TryGetValue(i,out var ends))breaks[i]=ends=new();
                    ends.Add(offset+band.Start-n);
                    changed=true;
                    break;
                }
                if(changed)break;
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

    static Table Shell64(Table table)
    {
        var next=Formatted(table,new Table{Margin=table.Margin,Padding=table.Padding,
            CellSpacing=table.CellSpacing,BorderThickness=table.BorderThickness,BorderBrush=table.BorderBrush,
            TextAlignment=table.TextAlignment,FlowDirection=table.FlowDirection,LineHeight=table.LineHeight,
            LineStackingStrategy=table.LineStackingStrategy,IsHyphenationEnabled=table.IsHyphenationEnabled});
        foreach(var col in table.Columns)next.Columns.Add(new TableColumn{Width=col.Width,Background=col.Background});
        return next;
    }

    static Table Continue(FlowDocument doc,Table table,int n,int split)
    {
        var rows=table.RowGroups[0].Rows;
        var next=Shell64(table);
        var group=Formatted(table.RowGroups[0],new TableRowGroup());
        next.RowGroups.Add(group);
        for(int i=0;i<n;i++)group.Rows.Add(CopyRow(rows[i]));
        var rest=rows.Skip(split).ToArray();
        for(int i=rows.Count-1;i>=split;i--)rows.RemoveAt(i);
        foreach(var row in rest)group.Rows.Add(row);
        doc.Blocks.InsertAfter(table,next);
        return next;
    }
}
