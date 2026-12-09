using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

// Physical cell indices differ from column numbers after a merge.
internal sealed class CellGrid
{
    internal sealed record Slot(TableCell Cell,int Row,int Col)
    {
        internal int Bottom=>Row+Cell.RowSpan-1;
        internal int Right=>Col+Cell.ColumnSpan-1;
    }
    internal readonly List<Slot> Slots=new();
    readonly Dictionary<TableCell,Slot> positions=new();
    internal int Count {get;private set;}
    internal Slot this[TableCell c]=>positions[c];
    internal CellGrid(TableRowGroup group)
    {
        var active=new List<Slot>();
        for(int r=0;r<group.Rows.Count;r++)
        {
            active.RemoveAll(x=>x.Bottom<r);
            int col=0;
            foreach(var c in group.Rows[r].Cells)
            {
                while(active.Find(x=>x.Col<=col && x.Right>=col) is Slot skip)col=skip.Right+1;
                var slot=new Slot(c,r,col);
                Slots.Add(slot);positions[c]=slot;
                if(c.RowSpan>1)active.Add(slot);
                col+=c.ColumnSpan;
            }
            Count=Math.Max(Count,col);
        }
    }
    internal IEnumerable<Slot> Area(int top,int bottom,int left,int right)=>
        Slots.Where(x=>x.Row<=bottom && x.Bottom>=top && x.Col<=right && x.Right>=left);
}

internal static class TableDetails
{
    internal sealed record Formula(string Operation,string Last);
    internal sealed record Piece(int Blocks,TableLayout.Cell Format,string? Fill,string? Ink,double[] Lines);
    internal sealed record CellData(int Row,int Index,Piece Look,Piece[]? Parts,Formula? Calculation);
    internal sealed record Saved(int Index,int Headings,string? Frame,double[] Lines,List<CellData> Cells);
    static DependencyProperty Property(string name,Type type,object? initial=null)=>DependencyProperty.RegisterAttached(
        name,type,typeof(TableDetails),new FrameworkPropertyMetadata(initial,FrameworkPropertyMetadataOptions.AffectsMeasure));
    static readonly DependencyProperty Headers=Property("HeadingCount",typeof(int),0);
    static readonly DependencyProperty Parts=Property("MergedParts",typeof(Piece[]));
    static readonly DependencyProperty Calculation=Property("Calculation",typeof(Formula));
    internal static int HeadingCount(Table t)=>(int)t.GetValue(Headers);
    internal static void Headings(Table t,int n)=>t.SetValue(Headers,n);
    internal static Formula? GetFormula(TableCell c)=>(Formula?)c.GetValue(Calculation);
    internal static void SetFormula(TableCell c,Formula? f)=>c.SetValue(Calculation,f);
    internal static string? Hex(Brush? brush)=>brush is SolidColorBrush b?b.Color.ToString():null;
    internal static Brush? Paint(string? hex)=>hex is {Length:7 or 9} && hex[0]=='#' && hex.Skip(1).All(Uri.IsHexDigit)
        ?new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)):null;
    static double[] Lines(Thickness b)=>new[]{b.Left,b.Top,b.Right,b.Bottom}.Select(TableSizing.Gap).ToArray();
    static Thickness ThicknessOf(double[]? a)=>a is {Length:4} && a.All(x=>x>=0 && x<=16000)
        ?new Thickness(a[0],a[1],a[2],a[3]):new Thickness(0);
    static Piece Describe(TableCell c)=>new(c.Blocks.Count,TableLayout.Read(c),Hex(c.Background),Hex(c.BorderBrush),Lines(c.BorderThickness));
    internal static void Padding(TableCell c,TableLayout.Cell f)
    {
        if(f.Number || f.Height>0 || TableLayout.Stored(c)!=null)TableLayout.Set(c,f);
        else c.Padding=f.Base;
    }
    static void Apply(TableCell c,Piece p,bool format)
    {
        c.Background=Paint(p.Fill);c.BorderBrush=Paint(p.Ink);c.BorderThickness=ThicknessOf(p.Lines);
        if(format && p.Format is {} f && f.Height>=0 && f.Height<=4000 &&
            new[]{f.Left,f.Top,f.Right,f.Bottom}.All(x=>x>=0 && x<=32000))Padding(c,f);
    }
    internal static List<Saved> Capture(FlowDocument doc)
    {
        var result=new List<Saved>();
        int index=0;
        foreach(var t in TableLayout.Tables(doc.Blocks))
        {
            var cells=new List<CellData>();int r=0;
            foreach(var row in TableLayout.Rows(t))
            {
                for(int i=0;i<row.Cells.Count;i++)
                {
                    var c=row.Cells[i];
                    cells.Add(new(r,i,Describe(c),(Piece[]?)c.GetValue(Parts),GetFormula(c)));
                }
                r++;
            }
            result.Add(new(index++,HeadingCount(t),Hex(t.BorderBrush),Lines(t.BorderThickness),cells));
        }
        return result;
    }
    internal static void Restore(FlowDocument doc,List<Saved>? saved,bool native)
    {
        if(saved==null || saved.Count==0)return;
        var tables=TableLayout.Tables(doc.Blocks).ToArray();
        foreach(var data in saved)
        {
            if(data==null || (uint)data.Index>=tables.Length)continue;
            var t=tables[data.Index];var rows=TableLayout.Rows(t);
            t.BorderBrush=Paint(data.Frame);t.BorderThickness=ThicknessOf(data.Lines);
            if(data.Headings>0 && data.Headings<=rows.Length)Headings(t,data.Headings);
            foreach(var entry in data.Cells??new())
            {
                if(entry?.Look==null || (uint)entry.Row>=rows.Length || (uint)entry.Index>=rows[entry.Row].Cells.Count)continue;
                var c=rows[entry.Row].Cells[entry.Index];
                Apply(c,entry.Look,native);
                if(!native)continue;
                if(entry.Parts is {Length:>0} parts && parts.All(p=>p!=null && p.Blocks>=0))c.SetValue(Parts,parts);
                if(entry.Calculation is {} f && ColumnMath.Operations.Contains(f.Operation))SetFormula(c,f);
            }
        }
    }

    internal static TableCell Merge(TableRowGroup group,CellGrid.Slot[] slots,int top,int bottom,int left,int right)
    {
        if(slots.Length<2 || slots.Any(x=>x.Cell.RowSpan!=1 || x.Cell.ColumnSpan!=1 || GetFormula(x.Cell)!=null) ||
           slots.Length!=(bottom-top+1)*(right-left+1))
            throw new InvalidOperationException("Select a rectangle of ordinary cells. Split existing merges or convert calculated results to text first.");
        var t=(Table)group.Parent;
        if(top<HeadingCount(t) && bottom>=HeadingCount(t))throw new InvalidOperationException("A merge cannot cross the repeating heading boundary.");
        var first=slots[0].Cell;
        var pieces=slots.Select(x=>Describe(x.Cell)).ToArray();
        // Omit empty placeholders, keeping enough information to put them back.
        var empty=slots.Select(x=>x.Cell.Blocks.Count==1 && x.Cell.Blocks.FirstBlock is Paragraph p &&
            (p.Inlines.Count==0 || p.Inlines.All(i=>i is Run run && run.Text.Length==0))).ToArray();
        if(empty.All(x=>x))empty[0]=false;
        for(int i=0;i<slots.Length;i++)
        {
            var c=slots[i].Cell;
            if(empty[i]){c.Blocks.Clear();pieces[i]=pieces[i] with {Blocks=0};}
            if(i==0)continue;
            while(c.Blocks.FirstBlock is Block block){c.Blocks.Remove(block);first.Blocks.Add(block);}
            group.Rows[slots[i].Row].Cells.Remove(c);
        }
        first.ColumnSpan=right-left+1;first.RowSpan=bottom-top+1;
        first.SetValue(Parts,pieces);
        return first;
    }

    internal static TableCell Split(TableRowGroup group,CellGrid grid,CellGrid.Slot slot)
    {
        var first=slot.Cell;
        int nr=first.RowSpan,nc=first.ColumnSpan;
        if(nr*nc<=1)throw new InvalidOperationException("Place the caret in a merged cell to split it.");
        var parts=(Piece[]?)first.GetValue(Parts);
        bool redistribute=parts?.Length==nr*nc && parts.Sum(p=>(long)p.Blocks)==first.Blocks.Count;
        var blocks=first.Blocks.ToArray();
        var fallback=Describe(first);
        first.RowSpan=1;first.ColumnSpan=1;first.ClearValue(Parts);
        int offset=0;
        for(int r=0;r<nr;r++)
        {
            var row=group.Rows[slot.Row+r];
            int index=grid.Slots.Count(x=>x.Row==slot.Row+r && x.Col<slot.Col);
            for(int j=0;j<nc;j++)
            {
                int k=r*nc+j;
                var c=k==0?first:new TableCell();
                if(k!=0)row.Cells.Insert(index+j,c);
                var part=parts?.Length==nr*nc?parts[k]:fallback;
                Apply(c,part,true);
                if(redistribute)
                {
                    for(int b=0;b<part.Blocks;b++)
                    {
                        var block=blocks[offset++];
                        if(k!=0){first.Blocks.Remove(block);c.Blocks.Add(block);}
                    }
                }
                if(k!=0 && c.Blocks.Count==0)c.Blocks.Add(new Paragraph());
            }
        }
        if(first.Blocks.Count==0)first.Blocks.Add(new Paragraph());
        return first;
    }
}
