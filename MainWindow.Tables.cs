using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    sealed record TableRange(Table Table,TableRowGroup Group,int Top,int Bottom,int Left,int Right);
    static TableCell? CellAt(TextPointer? pos)
    {
        for(var n=pos?.Parent as FrameworkContentElement;n!=null;n=n.Parent as FrameworkContentElement)
            if(n is TableCell cell)return cell;
        return null;
    }
    TableRange? SelectedCells()
    {
        var a=CellAt(Editor.Selection.Start)??CellAt(Editor.Selection.Start.GetInsertionPosition(LogicalDirection.Forward));
        // WPF ends a rectangular selection at the first insertion point
        // *after* the final cell (possibly at the row end). Step back once
        // so deletion cannot take the neighbouring column with it.
        var b=Editor.Selection.IsEmpty?a:CellAt(Editor.Selection.End.GetNextInsertionPosition(LogicalDirection.Backward));
        if(a?.Parent is not TableRow first || b?.Parent is not TableRow last ||
            first.Parent is not TableRowGroup group || last.Parent!=group || group.Parent is not Table t)return null;
        var grid=new CellGrid(group);
        var x=grid[a];var y=grid[b];
        return new(t,group,Math.Min(x.Row,y.Row),Math.Max(x.Bottom,y.Bottom),Math.Min(x.Col,y.Col),Math.Max(x.Right,y.Right));
    }
    static bool Regular(Table t)
    {
        var rows=TableLayout.Rows(t);
        return rows.Length>0 && rows.All(r=>r.Cells.Count==rows[0].Cells.Count &&
            r.Cells.All(c=>c.RowSpan==1 && c.ColumnSpan==1));
    }

    static TableCell BlankCell(TableCell source,bool copyNumber,double height)
    {
        var f=TableLayout.Read(source);
        var cell=new TableCell(new Paragraph()){Padding=f.Base,BorderBrush=source.BorderBrush,
            BorderThickness=source.BorderThickness,Background=source.Background};
        if(copyNumber && f.Number || height>0)
            TableLayout.Set(cell,f with {Number=copyNumber && f.Number,Height=height,OriginalAlignment=null});
        return cell;
    }
    void EditTable(TableRange area,string action,double height=0)
    {
        var (table,group,top,bottom,left,right)=area;
        var rows=group.Rows;
        var grid=new CellGrid(group);
        int count=grid.Count;
        if(action is "Left" or "Right" or "DeleteColumns" && !Regular(table))
        {Status.Text="Split merged cells before inserting or deleting columns.";return;}
        int headings=TableDetails.HeadingCount(table);
        if((action=="DeleteRows" && bottom-top+1==rows.Count) ||
           (action=="DeleteColumns" && right-left+1==count))
        {Status.Text="Keep at least one row and one column.";return;}
        formattedTables.GetOrCreateValue(Editor.Document);
        Editor.BeginChange();
        try
        {
            int r=top,col=left;
            switch(action)
            {
                case "Above":case "Below":
                    r=action=="Above"?top:bottom+1;
                    var row=new TableRow();
                    if(grid.Slots.Any(x=>x.Row<r && x.Bottom>=r)){Status.Text="Split the vertical merge before inserting here.";return;}
                    for(int j=0;j<count;j++)
                    {
                        var source=grid.Slots.Where(x=>x.Col==j && x.Cell.ColumnSpan==1)
                            .OrderBy(x=>x.Row<headings).ThenBy(x=>Math.Abs(x.Row-r)).FirstOrDefault()?.Cell;
                        row.Cells.Add(source==null?new TableCell(new Paragraph()){Padding=new Thickness(5),BorderBrush=Brushes.LightGray,BorderThickness=new Thickness(.5)}:BlankCell(source,true,0));
                    }
                    if(r<headings)TableDetails.Headings(table,headings+1);
                    rows.Insert(r,row);
                    break;
                case "DeleteRows":
                    if(grid.Slots.Any(x=>x.Row<=bottom && x.Bottom>=top && (x.Row<top || x.Bottom>bottom)))
                    {Status.Text="Select the complete vertical merge before deleting these rows.";return;}
                    if(top<headings)TableDetails.Headings(table,headings-Math.Min(headings-top,bottom-top+1));
                    for(int i=bottom;i>=top;i--)rows.RemoveAt(i);
                    r=Math.Min(top,rows.Count-1);
                    break;
                case "Left":case "Right":case "DeleteColumns":
                    var before=table.Columns.Select(c=>c.Width).ToArray();
                    var widths=Enumerable.Range(0,count).Select(i=>i<before.Length?before[i]:GridLength.Auto).ToList();
                    col=action=="Right"?right+1:left;
                    foreach(var tr in TableLayout.Rows(table))
                    {
                        if(action=="DeleteColumns")
                            for(int i=right;i>=left;i--)tr.Cells.RemoveAt(i);
                        else
                        {
                            var source=tr.Cells[action=="Right"?right:left];
                            tr.Cells.Insert(col,BlankCell(source,false,TableLayout.Read(source).Height));
                        }
                    }
                    if(action=="DeleteColumns"){widths.RemoveRange(left,right-left+1);col=Math.Min(left,widths.Count-1);}
                    else widths.Insert(col,GridLength.Auto);
                    TableSizing.Structure(table,widths,TextWidth);
                    break;
                case "Number":case "Text":
                    foreach(var rg in table.RowGroups)
                        foreach(var x in new CellGrid(rg).Slots.Where(x=>x.Col>=left && x.Right<=right && x.Cell.ColumnSpan==1))
                            TableLayout.Number(x.Cell,action=="Number");
                    break;
                case "Height":case "Auto":
                    for(int i=top;i<=bottom;i++)
                        foreach(var c in rows[i].Cells)TableLayout.Set(c,TableLayout.Read(c) with {Height=height});
                    break;
                default:throw new ArgumentOutOfRangeException(nameof(action));
            }
            TableLayout.Refresh(table);
            if(action is "Above" or "Below" or "Left" or "Right" or "DeleteRows" or "DeleteColumns")
            {
                var target=new CellGrid(group).Area(r,r,col,col).FirstOrDefault()?.Cell;
                if(target!=null)Editor.CaretPosition=target.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            }
        }
        finally {Editor.EndChange();}
        if(action is "Left" or "Right" or "DeleteColumns")FitEditorPictures61();
        Editor.Focus();
        MarkDirty("Table updated.");
    }

    void TableMenuOpened(object sender,RoutedEventArgs e)
    {
        if(e.OriginalSource!=sender)return;
        var area=SelectedCells();
        bool enabled=area!=null && !Editor.IsReadOnly;
        bool regular=enabled && Regular(area!.Table);
        foreach(var item in ((MenuItem)sender).Items.OfType<MenuItem>())
        {
            string tag=item.Tag as string??"";
            item.IsEnabled=tag=="Update"?!Editor.IsReadOnly:enabled && (regular || tag is not ("Left" or "Right" or "DeleteColumns"));
            if(item.IsEnabled && tag=="Split")item.IsEnabled=CellAt(Editor.Selection.Start) is TableCell c && (c.ColumnSpan>1 || c.RowSpan>1);
            if(item.IsEnabled && tag=="Merge")item.IsEnabled=area!.Left!=area.Right || area.Top!=area.Bottom;
            if(item.IsEnabled && tag=="NoHeadings")item.IsEnabled=TableDetails.HeadingCount(area!.Table)>0;
        }
        var types=enabled?new CellGrid(area!.Group).Slots.Where(x=>x.Col>=area.Left && x.Right<=area.Right && x.Cell.ColumnSpan==1)
            .Select(x=>TableLayout.Read(x.Cell).Number).Distinct().ToArray():Array.Empty<bool>();
        NumberColumnMenu.IsChecked=types.Length==1 && types[0];
        TextColumnMenu.IsChecked=types.Length==1 && !types[0];
    }
    void TableCommand(object sender,RoutedEventArgs e)
    {
        if(Editor.IsReadOnly || sender is not MenuItem {Tag:string action})return;
        if(action=="Update")
        {
            try {UpdateCalculations();Status.Text="Document calculations updated.";}
            catch(InvalidOperationException ex){MessageBox.Show(this,ex.Message,"Update Calculations");}
            return;
        }
        if(SelectedCells() is not TableRange area)return;
        if(AdvancedAction(action)){AdvancedTableCommand(area,action);return;}
        if(action is "TableWidth" or "ColumnWidth" or "Equal"){WidthDialog(area,action);return;}
        double height=0;
        if(action=="Height")
        {
            var row=area.Group.Rows[area.Top];
            height=row.Cells.Count==0?0:TableLayout.Read(row.Cells[0]).Height;
            if(height==0)height=TableLayout.Height(row);
            var dialog=new Window{Title="Row Height",Owner=this,SizeToContent=SizeToContent.WidthAndHeight,
                ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var panel=new StackPanel{Margin=new Thickness(18),Width=295};
            var input=new TextBox{Text=(height/TableLayout.Mm).ToString("0.##"),Margin=new Thickness(0,6,0,8)};
            panel.Children.Add(new Label{Content="_Height in millimetres",Target=input,Padding=new Thickness(0)});
            panel.Children.Add(input);
            panel.Children.Add(new TextBlock{Text="Rows grow if the contents need more space. Choose Automatic Row Height to fit the contents again.",TextWrapping=TextWrapping.Wrap});
            var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};
            var ok=new Button{Content="OK",IsDefault=true,Width=80};
            ok.Click+=(_,__)=>{
                if(double.TryParse(input.Text,NumberStyles.Float,CultureInfo.CurrentCulture,out double mm) && mm>0 && mm<=1000)
                {height=mm*TableLayout.Mm;dialog.DialogResult=true;}
                else {MessageBox.Show(dialog,"Enter a height greater than zero and up to 1,000 mm.","Row Height");input.SelectAll();input.Focus();}
            };
            buttons.Children.Add(ok);
            buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Width=80,Margin=new Thickness(8,0,0,0)});
            panel.Children.Add(buttons);dialog.Content=panel;
            dialog.Loaded+=(_,__)=>{input.Focus();input.SelectAll();};
            if(dialog.ShowDialog()!=true)return;
        }
        EditTable(area,action,height);
    }

    // Ordinary manuscripts never need a full table scan after each keystroke.
    readonly ConditionalWeakTable<FlowDocument,object> formattedTables=new();
    bool tableRefreshPending;
    void QueueTableRefresh()
    {
        if(tableRefreshPending || Editor==null || !formattedTables.TryGetValue(Editor.Document,out _))return;
        tableRefreshPending=true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
            try {TableLayout.Refresh(Editor.Document);}
            finally {tableRefreshPending=false;}
        }));
    }

    // Character rectangles and pointer coordinates are both relative to Editor,
    // so dragging works at different zoom settings without a second scale factor.
    TableRange? RowEdge(Point point)
    {
        if(Editor.IsReadOnly)return null;
        foreach(double offset in new[]{-4d,0d,4d})
        {
            var pos=Editor.GetPositionFromPoint(new Point(point.X,point.Y+offset),true);
            if(CellAt(pos)?.Parent is not TableRow row || row.Parent is not TableRowGroup group ||
                group.Parent is not Table t)continue;
            int index=group.Rows.IndexOf(row);
            for(int i=index;i>=Math.Max(0,index-1);i--)
            {
                var tr=group.Rows[i];
                var edge=TableLayout.RowRect(tr);
                if(edge.Height>0)
                {
                    if(point.X<=edge.Right+2 && Math.Abs(point.Y-edge.Bottom)<=4 && tr.Cells.Count>0)return new(t,group,i,i,0,0);
                    continue;
                }
                var c=tr.Cells.FirstOrDefault();
                var a=c?.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                if(c==null || a==null || !a.HasValidLayout)continue;
                var rect=a.GetCharacterRect(LogicalDirection.Forward);
                double y=rect.Top-(double.IsFinite(c.Padding.Top)?c.Padding.Top:0)-c.BorderThickness.Top+TableLayout.Height(tr);
                if(Math.Abs(point.Y-y)<=4 && tr.Cells.Count>0)return new(t,group,i,i,0,0);
            }
        }
        return null;
    }
    (TableRange Area,double Y,double Height)? rowDrag;
    void InstallTableEditing()
    {
        InstallColumnEditing();
        Editor.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(e.Handled || columnDrag!=null)return;
            var point=e.GetPosition(Editor);
            if(RowEdge(point) is not TableRange area || !Editor.CaptureMouse())return;
            double initial=TableLayout.Height(area.Group.Rows[area.Top]);
            if(SelectedCells() is TableRange selected && selected.Group==area.Group &&
               selected.Top<=area.Top && selected.Bottom>=area.Top)area=area with {Top=selected.Top,Bottom=selected.Bottom};
            rowDrag=(area,point.Y,initial);
            e.Handled=true;
        };
        Editor.AddHandler(Mouse.QueryCursorEvent,new QueryCursorEventHandler((_,e)=>{
            if(rowDrag!=null || RowEdge(Mouse.GetPosition(Editor))!=null){e.Cursor=Cursors.SizeNS;e.Handled=true;}
        }),true);
        Editor.PreviewMouseMove+=(_,e)=>{
            if(rowDrag is not {} drag)return;
            double mm=Math.Clamp((drag.Height+e.GetPosition(Editor).Y-drag.Y)/TableLayout.Mm,0.1,1000);
            Status.Text=$"Row height {mm:0.0} mm. Release to apply or press Esc to cancel.";
            e.Handled=true;
        };
        Editor.PreviewMouseLeftButtonUp+=(_,e)=>{
            if(rowDrag is not {} drag)return;
            double delta=e.GetPosition(Editor).Y-drag.Y;
            Editor.ReleaseMouseCapture();e.Handled=true;
            if(Math.Abs(delta)>=1)EditTable(drag.Area,"Height",Math.Clamp(drag.Height+delta,0.1*TableLayout.Mm,1000*TableLayout.Mm));
        };
        Editor.LostMouseCapture+=(_,__)=>rowDrag=null;
        Editor.PreviewKeyDown+=(_,e)=>{
            if(rowDrag!=null && e.Key==Key.Escape){Editor.ReleaseMouseCapture();Status.Text="Row sizing cancelled.";e.Handled=true;}
        };
    }
}
