using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    static bool AdvancedAction(string action)=>action is "Merge" or "Split" or "Margins" or "Borders" or "Shade" or
        "ClearShade" or "Headings" or "NoHeadings" or "Unlink" or "Update" || ColumnMath.Operations.Contains(action);

    void AdvancedTableCommand(TableRange area,string action)
    {
        var (table,group,top,bottom,left,right)=area;
        var grid=new CellGrid(group);
        var slots=grid.Area(top,bottom,left,right).ToArray();
        if(slots.Length==0)return;
        try
        {
            Action apply;
            string message="Table updated.";
            switch(action)
            {
                case "Margins":
                    var cells=table.RowGroups.SelectMany(g=>new CellGrid(g).Area(0,g.Rows.Count-1,left,right))
                        .Where(x=>x.Col>=left && x.Right<=right).Select(x=>x.Cell).ToArray();
                    if(cells.Length==0)throw new InvalidOperationException("Select all columns covered by the merged cell.");
                    if(MarginDialog(cells) is not {} margins)return;
                    apply=()=>SetMargins(cells,margins);break;
                case "Borders":
                    if(BorderDialog(slots[0].Cell) is not {} border)return;
                    apply=()=>SetBorders(area,border);break;
                case "Shade":
                    var hex=PickColour(this,TableDetails.Hex(slots[0].Cell.Background) is {Length:9} colour?"#"+colour[3..]:"#E1EAF4");
                    if(hex==null)return;
                    apply=()=>{foreach(var x in slots)x.Cell.Background=TableDetails.Paint(hex);};break;
                case "ClearShade":apply=()=>{foreach(var x in slots)x.Cell.Background=null;};break;
                case "Headings":
                    if(table.RowGroups.IndexOf(group)!=0 || bottom+1>=group.Rows.Count)
                        throw new InvalidOperationException("Select the first heading row or the last of several heading rows. Leave at least one body row.");
                    if(grid.Slots.Any(x=>x.Row<=bottom && x.Bottom>bottom))
                        throw new InvalidOperationException("A merged cell crosses the proposed heading boundary.");
                    message=$"The first {bottom+1} row(s) will repeat in Print Preview, print and Word.";
                    apply=()=>TableDetails.Headings(table,bottom+1);break;
                case "NoHeadings":apply=()=>TableDetails.Headings(table,0);break;
                case "Merge":apply=()=>{
                    var c=TableDetails.Merge(group,slots,top,bottom,left,right);
                    Editor.CaretPosition=c.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                };break;
                case "Split":apply=()=>{
                    if(slots.Length!=1)throw new InvalidOperationException("Select one merged cell.");
                    var c=TableDetails.Split(group,grid,slots[0]);
                    Editor.CaretPosition=c.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
                };break;
                case "Unlink":apply=()=>{foreach(var x in slots)TableDetails.SetFormula(x.Cell,null);};break;
                case "Update":UpdateCalculations();Status.Text="Document calculations updated.";return;
                default:apply=()=>CalculateColumn(area,action);break;
            }
            formattedTables.GetOrCreateValue(Editor.Document);
            Editor.BeginChange();
            try {apply();TableLayout.Refresh(table);}
            finally {Editor.EndChange();}
            if(action is "Margins" or "Borders" or "Merge" or "Split")FitEditorPictures61();
            Editor.Focus();MarkDirty(ColumnMath.Operations.Contains(action)?null:message);
        }
        catch(InvalidOperationException ex){MessageBox.Show(this,ex.Message,"Table",MessageBoxButton.OK,MessageBoxImage.Information);}
    }

    internal static void SetMargins(IEnumerable<TableCell> cells,double?[] v)
    {
        foreach(var c in cells)
        {
            var f=TableLayout.Read(c);
            TableDetails.Padding(c,f with {Left=v[0]??f.Left,Right=v[1]??f.Right,Top=v[2]??f.Top,Bottom=v[3]??f.Bottom});
        }
    }
    Window TableDialog(string title,StackPanel panel,Func<bool> accept)
    {
        var w=new Window{Title=title,Owner=this,SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
        panel.Width=326;panel.Margin=new Thickness(18);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};
        var ok=new Button{Content="OK",IsDefault=true,Width=80};
        ok.Click+=(_,__)=>{if(accept())w.DialogResult=true;};
        buttons.Children.Add(ok);buttons.Children.Add(new Button{Content="Cancel",IsCancel=true,Width=80,Margin=new Thickness(8,0,0,0)});
        panel.Children.Add(buttons);return w;
    }
    double?[]? MarginDialog(TableCell[] cells)
    {
        var panel=new StackPanel();
        panel.Children.Add(new TextBlock{Text="Space inside every cell in the selected columns, in millimetres. Leave a box blank to keep its current values.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
        var inputs=new List<TextBox>();
        var labels=new[]{"_Left","_Right","_Top","_Bottom"};
        for(int i=0;i<4;i++)
        {
            var values=cells.Select(c=>TableLayout.Read(c).Base).Select(b=>new[]{b.Left,b.Right,b.Top,b.Bottom}[i]).Distinct().Take(2).ToArray();
            var box=new TextBox{Text=values.Length==1?(values[0]/TableLayout.Mm).ToString("0.###"):"",MinWidth=100};
            var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
            row.Children.Add(new Label{Content=labels[i],Target=box,Width=110});row.Children.Add(box);
            panel.Children.Add(row);inputs.Add(box);
        }
        var result=new double?[4];
        var w=TableDialog("Column Margins",panel,()=>{
            for(int i=0;i<4;i++)
            {
                result[i]=null;
                if(string.IsNullOrWhiteSpace(inputs[i].Text))continue;
                if(!double.TryParse(inputs[i].Text,NumberStyles.Float,CultureInfo.CurrentCulture,out var n) || !(n>=0 && n<=500))
                {MessageBox.Show("Enter a margin from 0 to 500 mm, or leave it blank.");inputs[i].Focus();return false;}
                result[i]=n*TableLayout.Mm;
            }
            return true;
        });
        w.Loaded+=(_,__)=>{inputs[0].Focus();inputs[0].SelectAll();};
        return w.ShowDialog()==true?result:null;
    }

    sealed record BorderChoice(string Mode,double Width,Brush Colour);
    BorderChoice? BorderDialog(TableCell c)
    {
        var panel=new StackPanel();
        var mode=new ComboBox{ItemsSource=new[]{"All borders","Outside only","No borders","Top only","Bottom only","Top and bottom"},SelectedIndex=0};
        var weight=new ComboBox{ItemsSource=new[]{"0.25","0.5","0.75","1","1.5","2","3"},SelectedIndex=2};
        panel.Children.Add(new Label{Content="_Borders for selected cells",Target=mode});panel.Children.Add(mode);
        panel.Children.Add(new Label{Content="_Line width (points)",Target=weight});panel.Children.Add(weight);
        string colour=TableDetails.Hex(c.BorderBrush) is {Length:9} hex?"#"+hex[3..]:"#404040";
        var pick=new Button{Content="Line colour…   "+colour,Margin=new Thickness(0,12,0,0)};
        panel.Children.Add(pick);
        var w=TableDialog("Cell Borders",panel,()=>true);
        pick.Click+=(_,__)=>{colour=PickColour(w,colour)??colour;pick.Content="Line colour…   "+colour;};
        if(w.ShowDialog()!=true)return null;
        return new((string)mode.SelectedItem,double.Parse((string)weight.SelectedItem,CultureInfo.InvariantCulture)*96/72,TableDetails.Paint(colour)!);
    }

    static void SetBorders(TableRange area,BorderChoice choice)
    {
        var (t,g,top,bottom,left,right)=area;
        var grid=new CellGrid(g);
        // Draw each internal rule in two halves. Clear the adjoining side of
        // neighbours so a removed line cannot show through from the next cell.
        foreach(var x in grid.Slots)
        {
            var c=x.Cell;var b=c.BorderThickness;
            bool across=x.Right>=left && x.Col<=right,down=x.Bottom>=top && x.Row<=bottom;
            if(across && down)
            {
                bool all=choice.Mode=="All borders",sides=all || choice.Mode=="Outside only";
                bool above=sides || choice.Mode is "Top only" or "Top and bottom";
                bool below=sides || choice.Mode is "Bottom only" or "Top and bottom";
                double w=choice.Width,inside=all?w/2:0;
                c.BorderBrush=choice.Colour;
                c.BorderThickness=new Thickness(x.Col<=left?(sides?w:0):inside,x.Row<=top?(above?w:0):inside,
                    x.Right>=right?(sides?w:0):inside,x.Bottom>=bottom?(below?w:0):inside);
            }
            else if(across || down)c.BorderThickness=new Thickness(down && x.Col==right+1?0:b.Left,
                across && x.Row==bottom+1?0:b.Top,down && x.Right==left-1?0:b.Right,across && x.Bottom==top-1?0:b.Bottom);
        }
        var frame=t.BorderThickness;
        t.BorderThickness=new Thickness(left==0?0:frame.Left,top==0?0:frame.Top,right==grid.Count-1?0:frame.Right,
            bottom==g.Rows.Count-1?0:frame.Bottom);
    }
}
