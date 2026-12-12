using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;

namespace CtrlZed;

// Keep proportions in the document. Resolve them in device-independent units
// against the current paper, including when the printer uses a different sheet.
internal static class TableSizing
{
    internal sealed record Fit(double Percent,string Alignment,double[] Shares);
    internal sealed record Saved(int Index,Fit Layout,double[] Box);
    sealed record Change(GridLength[] Before,GridLength[] After,Fit? Layout);
    static readonly DependencyProperty Available=DependencyProperty.RegisterAttached("AvailableWidth",typeof(double),typeof(TableSizing),new PropertyMetadata(650d));
    static readonly DependencyProperty Insets=DependencyProperty.RegisterAttached("TableInsets",typeof(Thickness),typeof(TableSizing),new PropertyMetadata(new Thickness(0)));
    // TableColumn is outside WPF's text history. One undoable property on the
    // table restores the grid together with its percentage and alignment.
    static readonly DependencyProperty Grid=DependencyProperty.RegisterAttached("WidthChange",typeof(Change),typeof(TableSizing),
        new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsMeasure,(d,e)=>{
            var t=(Table)d;
            if(e.NewValue is Change next && next.Layout!=null)Resolve(t,next.Layout);
            else SetColumns(t,(e.NewValue as Change)?.After??((Change)e.OldValue).Before);
        }));

    internal static Fit? Current(Table t)=>(t.GetValue(Grid) as Change)?.Layout;
    internal static double Gap(double value)=>double.IsFinite(value)?value:0;
    internal static double Frame(Table t,int n)=>Gap(t.BorderThickness.Left)+Gap(t.BorderThickness.Right)+
        Gap(t.Padding.Left)+Gap(t.Padding.Right)+n*Gap(t.CellSpacing);
    internal static double Inner(Table t,Fit f,double available)=>Math.Max(1,available*f.Percent/100-Frame(t,f.Shares.Length));
    internal static double[] Widths(Table t,Fit f,double available)
    {
        double scale=Inner(t,f,available)/f.Shares.Sum();
        return f.Shares.Select(x=>x*scale).ToArray();
    }
    static GridLength[] Columns(Table t)=>t.Columns.Select(c=>c.Width).ToArray();
    static void SetColumns(Table t,GridLength[] widths)
    {
        while(t.Columns.Count>widths.Length)t.Columns.RemoveAt(t.Columns.Count-1);
        while(t.Columns.Count<widths.Length)t.Columns.Add(new TableColumn());
        for(int i=0;i<widths.Length;i++)
            if(t.Columns[i].Width!=widths[i])t.Columns[i].Width=widths[i];
    }
    internal static Fit Read(Table t,int n,double available)
    {
        if(Current(t) is Fit f && f.Shares.Length==n)return f;
        var widths=Enumerable.Range(0,n).Select(i=>i<t.Columns.Count && t.Columns[i].Width.IsAbsolute?
            Math.Max(1,t.Columns[i].Width.Value):0).ToArray();
        var free=widths.Count(w=>w==0);
        var outer=free==0?widths.Sum()+Frame(t,n):available-Gap(t.Margin.Left)-Gap(t.Margin.Right);
        var remainder=Math.Max(1,(outer-Frame(t,n)-widths.Sum())/Math.Max(1,free));
        var alignment=Gap(t.Margin.Left)>0?(Gap(t.Margin.Right)>0?"Centre":"Right"):"Left";
        return new(Math.Clamp(100*outer/available,0.01,100),alignment,widths.Select(w=>w==0?remainder:w).ToArray());
    }
    static void Resolve(Table t,Fit f)
    {
        double available=(double)t.GetValue(Available);
        double unused=available*(1-f.Percent/100);
        double left=f.Alignment=="Centre"?unused/2:f.Alignment=="Right"?unused:0;
        var old=(Thickness)t.GetValue(Insets);
        t.SetValue(Insets,new Thickness(left,old.Top,unused-left,old.Bottom));
        SetColumns(t,Widths(t,f,available).Select(w=>new GridLength(w)).ToArray());
    }
    internal static void Set(Table t,Fit f,double available)
    {
        t.SetValue(Available,available);
        if(Current(t)==null)
        {
            // Bind once so changing paper size does not create spurious Undo steps.
            t.SetValue(Insets,t.Margin);
            var style=new Style(typeof(Table),t.Style);
            style.Setters.Add(new Setter(Block.MarginProperty,new Binding{
                RelativeSource=RelativeSource.Self,Path=new PropertyPath(Insets),Mode=BindingMode.OneWay}));
            t.Style=style;
            t.ClearValue(Block.MarginProperty);
        }
        t.SetValue(Grid,new Change(Columns(t),Array.Empty<GridLength>(),f));
    }
    internal static void Structure(Table t,List<GridLength> widths,double available)
    {
        if(Current(t) is Fit f)
        {
            double currentMean=t.Columns.Select(c=>c.Width.Value).DefaultIfEmpty(1).Average();
            var weights=widths.Select(w=>w.IsAbsolute?Math.Max(0.001,w.Value):currentMean).ToArray();
            Set(t,f with {Shares=weights},available);
        }
        else t.SetValue(Grid,new Change(Columns(t),widths.ToArray(),null));
    }
    internal static void Reflow(FlowDocument doc,double available)
    {
        foreach(var t in TableLayout.Tables(doc.Blocks))
        {
            t.SetValue(Available,Math.Max(1,available));
            if(Current(t) is Fit f)Resolve(t,f);
        }
    }
    internal static double CellWidthForPrint(Table table,CellGrid.Slot slot,double automaticColumnWidth)
    {
        var cell=slot.Cell;
        double width=(cell.ColumnSpan-1)*Gap(table.CellSpacing);
        for(int i=slot.Col;i<=slot.Right;i++)
            width+=i<table.Columns.Count && table.Columns[i].Width.IsAbsolute?
                table.Columns[i].Width.Value:automaticColumnWidth;
        return Math.Max(1,width-Gap(cell.Padding.Left)-Gap(cell.Padding.Right)
            -Gap(cell.BorderThickness.Left)-Gap(cell.BorderThickness.Right));
    }

    // Only call on the disposable print document. Imported tables often
    // have absolute column widths and no CtrlZed width setting. Reduce them
    // proportionally on smaller paper, leaving spare room for automatic
    // columns. Never enlarge an imported table to fill a wider sheet.
    internal static void FitForPrint(FlowDocument document,double paperWidth)
    {
        static double Sides(Thickness t)=>Gap(t.Left)+Gap(t.Right);
        static void FitBlocks(IEnumerable<Block> blocks,double available)
        {
            available=Math.Max(1,available);
            foreach(var b in blocks)
            {
                if(b is Section section)
                    FitBlocks(section.Blocks,available-Sides(b.Margin)-Sides(b.Padding)-Sides(b.BorderThickness));
                if(b is System.Windows.Documents.List list)
                {
                    double indent=Sides(b.Margin)+Sides(b.Padding)+Sides(b.BorderThickness);
                    if(!double.IsFinite(b.Padding.Left))indent+=2*b.FontSize;
                    foreach(var item in list.ListItems)
                        FitBlocks(item.Blocks,available-indent-Sides(item.Margin)-Sides(item.Padding)-Sides(item.BorderThickness));
                }
                if(b is not Table t)continue;
                if(Current(t) is Fit f)
                {
                    t.SetValue(Available,available);
                    Resolve(t,f);
                }
                var grids=t.RowGroups.Select(g=>new CellGrid(g)).ToArray();
                int count=Math.Max(t.Columns.Count,grids.Select(g=>g.Count).DefaultIfEmpty().Max());
                if(count==0)continue;
                double room=Math.Max(1,available-Sides(t.Margin)-Frame(t,count));
                var fixedColumns=t.Columns.Where(c=>c.Width.IsAbsolute).ToArray();
                double total=fixedColumns.Sum(c=>c.Width.Value);
                int flexible=count-fixedColumns.Length;
                if(total>room || (total==room && flexible>0))
                {
                    double ratio=room*fixedColumns.Length/count/total;
                    foreach(var c in fixedColumns)c.Width=new GridLength(c.Width.Value*ratio);
                    total*=ratio;
                }
                // A nested percentage refers to the enclosing cell, including
                // all columns covered by a horizontal merge.
                double auto=Math.Max(1,(room-total)/Math.Max(1,flexible));
                foreach(var slot in grids.SelectMany(g=>g.Slots))
                {
                    var cell=slot.Cell;
                    if(!cell.Blocks.Any(x=>x is Table or Section or System.Windows.Documents.List))continue;
                    FitBlocks(cell.Blocks,CellWidthForPrint(t,slot,auto));
                }
            }
        }
        FitBlocks(document.Blocks,paperWidth-Sides(document.PagePadding));
    }
    internal static List<Saved> Capture(FlowDocument doc)=>TableLayout.Tables(doc.Blocks)
        .Select((t,i)=>Current(t) is Fit f?new Saved(i,f,new[]{
            Gap(t.Margin.Top),Gap(t.Margin.Bottom),Gap(t.CellSpacing),
            Gap(t.BorderThickness.Left),Gap(t.BorderThickness.Top),Gap(t.BorderThickness.Right),Gap(t.BorderThickness.Bottom),
            Gap(t.Padding.Left),Gap(t.Padding.Top),Gap(t.Padding.Right),Gap(t.Padding.Bottom)}):null).OfType<Saved>().ToList();
    internal static void Restore(FlowDocument doc,IEnumerable<Saved>? data,double available)
    {
        if(data==null)return;
        var tables=TableLayout.Tables(doc.Blocks).ToArray();
        foreach(var item in data)
        {
            if(item?.Layout is not Fit f || (uint)item.Index>=tables.Length ||
                !(f.Percent>0 && f.Percent<=100) || f.Alignment is not ("Left" or "Centre" or "Right") ||
                f.Shares is not {Length:>0} || f.Shares.Any(x=>!(x>0 && x<=1000000)))continue;
            var t=tables[item.Index];
            if(t.RowGroups.Any(g=>new CellGrid(g).Count!=f.Shares.Length))continue;
            if(item.Box is {Length:11} b && b.All(v=>double.IsFinite(v) && v>=0 && v<=32000))
            {
                t.Margin=new Thickness(0,b[0],0,b[1]);
                t.CellSpacing=b[2];
                t.BorderThickness=new Thickness(b[3],b[4],b[5],b[6]);
                t.Padding=new Thickness(b[7],b[8],b[9],b[10]);
            }
            Set(t,f,Math.Max(1,available));
        }
    }
}
