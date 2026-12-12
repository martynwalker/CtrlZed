using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Fit=CtrlZed.TableSizing.Fit;

namespace CtrlZed;

public partial class MainWindow
{
    double TextWidth=>Math.Max(120,pageWidth-pageMargins.Left-pageMargins.Right);
    Fit TableFit(Table t)=>TableSizing.Current(t)??TableSizing.Read(t,t.RowGroups.Max(g=>new CellGrid(g).Count),TextWidth);
    void SizeTable(Table t,Fit fit)
    {
        Editor.BeginChange();
        try {TableSizing.Set(t,fit,TextWidth);}
        finally {Editor.EndChange();}
        FitEditorPictures61();
        QueueTableRefresh();
        ScheduleBeta35PaginationMap();
        Editor.Focus();
        MarkDirty($"Table width {fit.Percent:0.##}% ({TextWidth*fit.Percent/100/TableLayout.Mm:0.##} mm), {fit.Alignment.ToLowerInvariant()}.");
    }

    const double MinimumColumn=4*TableLayout.Mm;
    Fit? SetColumnWidth(TableRange area,Fit f,double width)
    {
        var t=area.Table;
        var widths=TableSizing.Widths(t,f,TextWidth);
        int selected=area.Right-area.Left+1;
        if(width<MinimumColumn)return null;
        if(selected==widths.Length)
        {
            double percent=100*(width*selected+TableSizing.Frame(t,selected))/TextWidth;
            return percent>100.01?null:new(Math.Min(100,percent),f.Alignment,Enumerable.Repeat(1d,selected).ToArray());
        }
        // Reserve the minimum for each unselected column and distribute the
        // balance in proportion to its previous spare width.
        var others=Enumerable.Range(0,widths.Length).Where(i=>i<area.Left || i>area.Right).ToArray();
        double spare=widths.Sum()-selected*width-others.Length*MinimumColumn;
        if(spare<0)return null;
        double sum=others.Sum(i=>Math.Max(0,widths[i]-MinimumColumn));
        foreach(int i in others)widths[i]=MinimumColumn+spare*(sum==0?1d/others.Length:Math.Max(0,widths[i]-MinimumColumn)/sum);
        for(int i=area.Left;i<=area.Right;i++)widths[i]=width;
        return f with {Shares=widths};
    }

    void WidthDialog(TableRange area,string command)
    {
        var t=area.Table;
        var f=TableFit(t);
        if(command=="Equal")
        {
            SizeTable(t,f with {Shares=Enumerable.Repeat(1d,f.Shares.Length).ToArray()});
            return;
        }
        bool whole=command=="TableWidth";
        var window=new Window{Title=whole?"Table Width and Alignment":"Column Width",Owner=this,
            SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var panel=new StackPanel{Width=342,Margin=new Thickness(18)};
        var input=new TextBox{Margin=new Thickness(0,4,0,10),Text=(whole?f.Percent:
            TableSizing.Widths(t,f,TextWidth)[area.Left]/TableLayout.Mm).ToString("0.##")};
        panel.Children.Add(new Label{Content=whole?"_Width between page margins (%)":"_Width of each selected column (mm)",Target=input,Padding=new Thickness(0)});
        panel.Children.Add(input);
        var align=new ComboBox{ItemsSource=new[]{"Left","Centre","Right"},SelectedItem=f.Alignment,Margin=new Thickness(0,4,0,10)};
        if(whole)
        {
            var presets=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,14)};
            foreach(int n in new[]{50,75,80,100})
            {
                var b=new Button{Content=n+"%",Width=70,Margin=new Thickness(0,0,8,0)};
                b.Click+=(_,__)=>input.Text=n.ToString();presets.Children.Add(b);
            }
            panel.Children.Add(presets);
            panel.Children.Add(new Label{Content="_Alignment",Target=align,Padding=new Thickness(0)});
            panel.Children.Add(align);
        }
        var hint=new TextBlock{TextWrapping=TextWrapping.Wrap,MinHeight=42};
        panel.Children.Add(hint);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        var ok=new Button{Content="OK",Width=80,IsDefault=true};
        buttons.Children.Add(ok);
        buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Width=80,Margin=new Thickness(8,0,0,0)});
        panel.Children.Add(buttons);
        Fit? result=null;
        void Preview()
        {
            result=null;
            if(double.TryParse(input.Text.Trim().TrimEnd('%'),NumberStyles.Float,CultureInfo.CurrentCulture,out double n) && double.IsFinite(n) && n>0)
            {
                if(whole && n<=100 && TextWidth*n/100>=TableSizing.Frame(t,f.Shares.Length)+MinimumColumn*f.Shares.Length)
                    result=f with {Percent=n,Alignment=(string)align.SelectedItem};
                if(!whole)result=SetColumnWidth(area,f,n*TableLayout.Mm);
            }
            ok.IsEnabled=result!=null;
            if(result==null)
            {
                hint.Text=whole?$"Allow at least {Math.Ceiling(100*(TableSizing.Frame(t,f.Shares.Length)+MinimumColumn*f.Shares.Length)/TextWidth)}% for these columns, up to 100%.":
                    "Choose a width that fits, allowing at least 4 mm per column.";
                return;
            }
            double width=TextWidth*result.Percent/100;
            double free=TextWidth-width;
            double left=result.Alignment=="Right"?free:result.Alignment=="Centre"?free/2:0;
            hint.Text=whole?$"Table {width/TableLayout.Mm:0.##} mm of {TextWidth/TableLayout.Mm:0.##} mm available.\nSpace on the left {left/TableLayout.Mm:0.##} mm, right {(free-left)/TableLayout.Mm:0.##} mm.":
                $"Table width {width/TableLayout.Mm:0.##} mm. "+(area.Right-area.Left+1==f.Shares.Length?
                "Sizing every column changes the overall table width.":"The remaining columns share the space left over.");
        }
        input.TextChanged+=(_,__)=>Preview();align.SelectionChanged+=(_,__)=>Preview();
        ok.Click+=(_,__)=>window.DialogResult=true;
        window.Content=panel;window.Loaded+=(_,__)=>{input.Focus();input.SelectAll();};Preview();
        if(window.ShowDialog()==true && result!=null)SizeTable(t,result);
    }

    sealed class DividerGuide(UIElement owner):Adorner(owner)
    {
        internal double X;
        protected override void OnRender(DrawingContext dc)=>dc.DrawLine(new Pen(SystemColors.HighlightBrush,1.5),
            new Point(X,0),new Point(X,AdornedElement.RenderSize.Height));
    }
    sealed record Divider(Table Table,Fit Layout,int Index,double X,double[] Widths);
    Divider? columnDrag;
    DividerGuide? dividerGuide;
    Divider? ColumnEdge(Point point)
    {
        if(Editor.IsReadOnly)return null;
        var pos=Editor.GetPositionFromPoint(point,true);
        var row=CellAt(pos)?.Parent as TableRow ?? pos?.Parent as TableRow;
        if(row?.Parent is not TableRowGroup group || group.Parent is not Table t || row.Cells.Count<2)return null;
        var bounds=TableLayout.RowRect(row);
        if(bounds.IsEmpty || point.Y<bounds.Top || point.Y>bounds.Bottom)return null;
        var fit=TableFit(t);
        var widths=TableSizing.Widths(t,fit,TextWidth);
        // WPF's row-end caret includes the table's right margin.
        double x=bounds.Left-TableSizing.Gap(t.Margin.Right)-TableSizing.Gap(t.BorderThickness.Right)-TableSizing.Gap(t.Padding.Right);
        for(int i=widths.Length-1;i>0;i--)
        {
            x-=widths[i]+TableSizing.Gap(t.CellSpacing);
            if(Math.Abs(point.X-x)<=4)
            {
                int r=group.Rows.IndexOf(row);
                if(new CellGrid(group).Area(r,r,i,i).Any(s=>s.Col==i))return new(t,fit,i-1,x,widths);
            }
        }
        return null;
    }
    bool BeginColumnDrag(MouseButtonEventArgs e)
    {
        if(columnDrag!=null || ColumnEdge(e.GetPosition(Editor)) is not Divider edge)return false;
        Editor.Focus();
        if(!Editor.CaptureMouse())return false;
        columnDrag=edge;
        if(AdornerLayer.GetAdornerLayer(Editor) is {} layer)
        {
            dividerGuide=new DividerGuide(Editor){IsHitTestVisible=false,X=edge.X};
            layer.Add(dividerGuide);
        }
        e.Handled=true;return true;
    }
    static double DividerDelta(Divider edge,double x)
    {
        double a=edge.Widths[edge.Index],b=edge.Widths[edge.Index+1];
        double min=Math.Min(MinimumColumn,(a+b)/2);
        return Math.Clamp(x-edge.X,min-a,b-min);
    }
    void InstallColumnEditing()
    {
        Editor.PreviewMouseLeftButtonDown+=(_,e)=>BeginColumnDrag(e);
        Editor.AddHandler(Mouse.QueryCursorEvent,new QueryCursorEventHandler((_,e)=>{
            if(columnDrag!=null || ColumnEdge(Mouse.GetPosition(Editor))!=null){e.Cursor=Cursors.SizeWE;e.Handled=true;}
        }),true);
        Editor.PreviewMouseMove+=(_,e)=>{
            if(columnDrag is not Divider edge)return;
            double delta=DividerDelta(edge,e.GetPosition(Editor).X);
            if(dividerGuide!=null){dividerGuide.X=edge.X+delta;dividerGuide.InvalidateVisual();}
            Status.Text=$"Column {edge.Index+1}   {(edge.Widths[edge.Index]+delta)/TableLayout.Mm:0.##} mm     Column {edge.Index+2}   {(edge.Widths[edge.Index+1]-delta)/TableLayout.Mm:0.##} mm     Esc cancels";
            e.Handled=true;
        };
        Editor.PreviewMouseLeftButtonUp+=(_,e)=>{
            if(columnDrag is not Divider edge)return;
            double delta=DividerDelta(edge,e.GetPosition(Editor).X);
            Editor.ReleaseMouseCapture();e.Handled=true;
            if(Math.Abs(delta)<1)return;
            var widths=edge.Widths.ToArray();
            widths[edge.Index]+=delta;widths[edge.Index+1]-=delta;
            SizeTable(edge.Table,edge.Layout with {Shares=widths});
        };
        Editor.LostMouseCapture+=(_,__)=>{
            columnDrag=null;
            if(dividerGuide!=null)AdornerLayer.GetAdornerLayer(Editor)?.Remove(dividerGuide);
            dividerGuide=null;
        };
        Editor.PreviewKeyDown+=(_,e)=>{
            if(columnDrag!=null && e.Key==Key.Escape){Editor.ReleaseMouseCapture();Status.Text="Column sizing cancelled.";e.Handled=true;}
        };
    }
}
