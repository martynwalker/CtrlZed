using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Data;
using System.Windows.Media;

namespace CtrlZed;

// Only explicit choices belong in the undo history. Derived padding is a style
// setter so recalculating a decimal position never consumes a writer's Undo.
internal static class TableLayout
{
    internal const double Mm=96.0/25.4;
    internal sealed record Cell(bool Number,double Height,double Left,double Top,double Right,double Bottom,
        TextAlignment? OriginalAlignment=null)
    {
        internal Thickness Base=>new(Left,Top,Right,Bottom);
    }
    internal sealed record Saved(int Table,int Row,int Column,Cell Format);
    static readonly DependencyProperty FormatProperty=DependencyProperty.RegisterAttached(
        "CellFormat",typeof(Cell),typeof(TableLayout),new FrameworkPropertyMetadata(null,
            FrameworkPropertyMetadataOptions.AffectsMeasure));

    // Setting Style itself is undoable in WPF. Install it once, in the
    // explicit command, then update only this non-typographic input. A
    // setter binding supplies Padding without a local formatting change.
    static readonly DependencyProperty DisplayPaddingProperty=DependencyProperty.RegisterAttached(
        "DisplayPadding",typeof(Thickness),typeof(TableLayout),new PropertyMetadata(new Thickness(0)));
    static Style PaddingStyle(Style? original)
    {
        var style=new Style(typeof(TableCell),original);
        var binding=new Binding{RelativeSource=RelativeSource.Self,Path=new PropertyPath(DisplayPaddingProperty),Mode=BindingMode.OneWay};
        style.Setters.Add(new Setter(TableCell.PaddingProperty,binding));
        return style;
    }
    static double Finite(double n)=>double.IsFinite(n)?n:0;
    internal static Cell? Stored(TableCell c)=>(Cell?)c.GetValue(FormatProperty);
    internal static Cell Read(TableCell c)=>Stored(c)??new(false,0,Finite(c.Padding.Left),Finite(c.Padding.Top),
        Finite(c.Padding.Right),Finite(c.Padding.Bottom));

    internal static void Set(TableCell c,Cell f)
    {
        if(!f.Number && f.Height==0)
        {
            if(Stored(c)==null)return;
            c.Style=c.Style?.BasedOn;
            c.ClearValue(FormatProperty);
            c.Padding=f.Base;
            return;
        }
        if(Stored(c)==null)
        {
            c.SetValue(DisplayPaddingProperty,f.Base);
            c.Style=PaddingStyle(c.Style);
        }
        c.SetValue(FormatProperty,f);
        c.ClearValue(TableCell.PaddingProperty);
    }

    internal static void Number(TableCell c,bool number)
    {
        var f=Read(c);
        if(f.Number==number)return;
        var p=c.Blocks.FirstBlock as Paragraph;
        var alignment=p?.TextAlignment;
        if(p!=null)
        {
            if(number && (Prefix(p)!=null || string.IsNullOrWhiteSpace(new TextRange(p.ContentStart,p.ContentEnd).Text)))
                p.TextAlignment=TextAlignment.Left;
            else if(!number && f.OriginalAlignment is TextAlignment original)p.TextAlignment=original;
        }
        Set(c,f with {Number=number,OriginalAlignment=number?alignment:null});
    }

    internal static IEnumerable<Table> Tables(IEnumerable<Block> blocks)
    {
        foreach(var b in blocks)
        {
            if(b is Table t)yield return t;
            IEnumerable<Block> children=b switch
            {
                Section s=>s.Blocks,
                System.Windows.Documents.List l=>l.ListItems.SelectMany(i=>i.Blocks),
                Table table=>Rows(table).SelectMany(r=>r.Cells).SelectMany(c=>c.Blocks),
                _=>Array.Empty<Block>()
            };
            foreach(var nested in Tables(children))yield return nested;
        }
    }
    internal static TableRow[] Rows(Table t)=>t.RowGroups.SelectMany(g=>g.Rows).ToArray();
    internal static List<Saved> Capture(FlowDocument doc)
    {
        var result=new List<Saved>();
        int ti=0;
        foreach(var t in Tables(doc.Blocks))
        {
            var rows=Rows(t);
            for(int r=0;r<rows.Length;r++)
                for(int c=0;c<rows[r].Cells.Count;c++)
                    if(Stored(rows[r].Cells[c]) is Cell f)result.Add(new(ti,r,c,f));
            ti++;
        }
        return result;
    }
    internal static void Restore(FlowDocument doc,List<Saved>? data)
    {
        if(data==null || data.Count==0)return;
        var tables=Tables(doc.Blocks).Select(Rows).ToArray();
        foreach(var item in data)
        {
            if(item?.Format is not Cell f || (uint)item.Table>=tables.Length ||
                (uint)item.Row>=tables[item.Table].Length || !double.IsFinite(f.Height) || f.Height<0 || f.Height>1000*Mm ||
                new[]{f.Left,f.Top,f.Right,f.Bottom}.Any(v=>!double.IsFinite(v)||v<0||v>32000))continue;
            var row=tables[item.Table][item.Row];
            if((uint)item.Column<row.Cells.Count)Set(row.Cells[item.Column],f);
        }
        Refresh(doc);
    }

    // Measure the printed prefix, including signs, currency and grouping, in
    // the actual run fonts. An integer has an implied point after its units.
    static readonly Regex value=new(@"^\s*\(?\s*[+−-]?\s*[£$€]?\s*[+−-]?(?:[0-9][0-9, ]*(?:\.[0-9]*)?|\.[0-9]+)\s*%?\)?\s*$",
        RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    internal static double? Prefix(Paragraph p)
    {
        var text=new TextRange(p.ContentStart,p.ContentEnd).Text;
        if(!value.IsMatch(text))return null;
        int count=text.IndexOf('.');
        if(count<0)count=text.LastIndexOfAny("0123456789".ToCharArray())+1;
        double width=Finite(p.Margin.Left)+Finite(p.Padding.Left)+p.TextIndent;
        for(var pos=p.ContentStart;count>0 && pos!=null && pos.CompareTo(p.ContentEnd)<0;
            pos=pos.GetNextContextPosition(LogicalDirection.Forward))
        {
            if(pos.GetPointerContext(LogicalDirection.Forward)!=TextPointerContext.Text || pos.Parent is not Run run)continue;
            var part=pos.GetTextInRun(LogicalDirection.Forward);
            part=part[..Math.Min(part.Length,count)];
            width+=new FormattedText(part,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                new Typeface(run.FontFamily,run.FontStyle,run.FontWeight,run.FontStretch),run.FontSize,Brushes.Black,1)
                .WidthIncludingTrailingWhitespace;
            count-=part.Length;
        }
        return width;
    }

    internal static double ContentHeight(TableCell c)
    {
        var a=c.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        var b=c.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
        if(a!=null && b!=null && a.HasValidLayout && b.HasValidLayout)
        {
            var first=a.GetCharacterRect(LogicalDirection.Forward);
            var last=b.GetCharacterRect(LogicalDirection.Backward);
            if(!first.IsEmpty && !last.IsEmpty && last.Bottom>first.Top)return last.Bottom-first.Top;
        }
        return c.Blocks.OfType<Paragraph>().Sum(p=>double.IsFinite(p.LineHeight)?p.LineHeight:p.FontFamily.LineSpacing*p.FontSize);
    }
    // WPF exposes a caret at the end of each row. Its rectangle spans the
    // actual row, including wrapped lines, borders and paragraph spacing.
    internal static Rect RowRect(TableRow row)=>row.ContentEnd.HasValidLayout
        ?row.ContentEnd.GetCharacterRect(LogicalDirection.Forward):Rect.Empty;
    internal static double Height(TableRow row)=>RowRect(row) is {Height:>0} bounds?bounds.Height:row.Cells.Select(c=>ContentHeight(c)+Finite(c.Padding.Top)+
        Finite(c.Padding.Bottom)+Finite(c.BorderThickness.Top)+Finite(c.BorderThickness.Bottom)).DefaultIfEmpty().Max();

    internal static void Refresh(FlowDocument doc)
    {
        foreach(var t in Tables(doc.Blocks))Refresh(t);
    }
    internal static void Refresh(Table t)
    {
        var rows=Rows(t);
        var logical=t.RowGroups.SelectMany(g=>new CellGrid(g).Slots).ToDictionary(x=>x.Cell,x=>x.Col);
        var widths=new Dictionary<int,double>();
        var pending=new List<(TableCell cell,Cell f,int col,double? prefix,double extra)>();
        foreach(var row in rows)
        {
            double extra=0;
            if(row.Cells.FirstOrDefault() is TableCell first && Stored(first) is {Height:>0} firstFormat)
            {
                double previous=Math.Max(0,Finite(first.Padding.Bottom)-firstFormat.Bottom);
                var rect=RowRect(row);
                double natural=rect.Height>0?rect.Height-previous:row.Cells.Max(cell=>{
                    var f=Read(cell);
                    return ContentHeight(cell)+f.Top+f.Bottom+Finite(cell.BorderThickness.Top)+Finite(cell.BorderThickness.Bottom);
                });
                extra=Math.Max(0,firstFormat.Height-natural);
                // WPF rounds to 1/300 inch. Avoid chasing sub-pixel differences.
                if(Math.Abs(extra-previous)<0.34)extra=previous;
            }
            for(int i=0;i<row.Cells.Count;i++)
            {
                var c=row.Cells[i];
                if(Stored(c) is not Cell f)continue;
                int col=logical[c];
                double? prefix=f.Number && c.ColumnSpan==1 && c.Blocks.FirstBlock is Paragraph p?Prefix(p):null;
                if(prefix!=null)
                {
                    prefix+=f.Left+Finite(c.BorderThickness.Left);
                    widths[col]=Math.Max(widths.GetValueOrDefault(col),prefix.Value);
                }
                pending.Add((c,f,col,prefix,extra));
            }
        }
        foreach(var (c,f,i,prefix,extra) in pending)
        {
            var pad=new Thickness(Math.Min(32000,f.Left+(prefix.HasValue?widths[i]-prefix.Value:0)),
                f.Top,f.Right,Math.Min(32000,f.Bottom+extra));
            if((Thickness)c.GetValue(DisplayPaddingProperty)!=pad)c.SetValue(DisplayPaddingProperty,pad);
        }
    }
}
