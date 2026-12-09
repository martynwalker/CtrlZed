using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;

namespace CtrlZed;

internal static class ColumnMath
{
    internal static readonly string[] Operations={"Sum","Average","Minimum","Maximum"};
    static readonly CultureInfo UK=CultureInfo.GetCultureInfo("en-GB");
    static readonly Regex number=new(@"^(?<sign>[+-]?)\s*(?<unit>[£$€]?)\s*(?<second>[+-]?)(?<value>(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d*)?|\.\d+)(?<pct>%?)$",
        RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    internal static string Text(TableCell c)=>new TextRange(c.ContentStart,c.ContentEnd).Text.Trim();
    internal static string Calculate(TableRowGroup group,int column,int stop,string operation)
    {
        var list=new List<decimal>();var grid=new CellGrid(group);
        string unit="";int precision=0;bool plain=false;
        int headings=TableDetails.HeadingCount((Table)group.Parent);
        foreach(var slot in grid.Area(headings,stop-1,column,column))
        {
            var c=slot.Cell;
            if(slot.Row>=stop || slot.Row<headings || TableDetails.GetFormula(c)!=null || c.ColumnSpan>1)continue;
            string s=Text(c).Replace('−','-');
            if(s.Length==0 || s is "-" or "–" or "—")continue;
            bool brackets=s.StartsWith('(') && s.EndsWith(')');
            if(brackets)s=s[1..^1].Trim();
            var m=number.Match(s);
            if(!m.Success)
            {
                if(s.Any(char.IsDigit) && !s.Any(char.IsLetter))return "#CHECK ROW "+(slot.Row+1);
                continue;
            }
            var sign=m.Groups["sign"].Value+m.Groups["second"].Value;
            string digits=m.Groups["value"].Value;
            if(sign.Length>1 || brackets && sign.Length!=0 ||
               !decimal.TryParse(digits,NumberStyles.Number,UK,out var amount))return "#CHECK ROW "+(slot.Row+1);
            string suffix=m.Groups["unit"].Value+m.Groups["pct"].Value;
            if(suffix.Length>1 || suffix!="" && unit!="" && suffix!=unit)return "#MIXED UNITS";
            if(suffix=="")plain=true;else unit=suffix;
            if(unit=="%" && plain)return "#MIXED UNITS";
            int dot=digits.IndexOf('.');
            if(dot>=0)precision=Math.Max(precision,digits.Length-dot-1);
            list.Add(brackets || sign=="-"?-amount:amount);
        }
        if(list.Count==0)return "#NO FIGURES";
        try
        {
            decimal result=operation switch {"Sum"=>list.Sum(),"Average"=>list.Average(),"Minimum"=>list.Min(),"Maximum"=>list.Max(),
                _=>throw new ArgumentException("Unknown calculation.")};
            bool money=unit is "£" or "$" or "€";
            precision=Math.Min(28,Math.Max(precision,money?2:0));
            int optional=operation=="Average" && !money?Math.Max(0,6-precision):0;
            result=Math.Round(result,precision+optional,MidpointRounding.AwayFromZero);
            var format="#,0"+(precision+optional>0?"."+new string('0',precision)+new string('#',optional):"");
            return (result<0?"-":"")+(money?unit:"")+Math.Abs(result).ToString(format,UK)+(unit=="%"?"%":"");
        }
        catch(OverflowException){return "#OVERFLOW";}
    }
    internal static void Write(TableCell c,string operation,string value)
    {
        if(c.Blocks.FirstBlock is not Paragraph p)throw new InvalidOperationException("Choose an empty paragraph in the result cell.");
        var range=new TextRange(p.ContentStart,p.ContentEnd);
        if(range.Text!=value)range.Text=value;
        TableDetails.SetFormula(c,new(operation,value));
    }
    internal static bool PlainResult(TableCell c)=>c.Blocks.Count==1 && c.Blocks.FirstBlock is Paragraph p &&
        p.Inlines.All(Simple);
    static bool Simple(Inline i)=>i is Run || i is Span s && s.Inlines.All(Simple);
}

public partial class MainWindow
{
    void CalculateColumn(TableRange a,string operation)
    {
        if(a.Left!=a.Right)throw new InvalidOperationException("Choose one column for the result.");
        var grid=new CellGrid(a.Group);
        var target=grid.Area(a.Bottom,a.Bottom,a.Left,a.Left).SingleOrDefault()?.Cell;
        if(target==null || target.ColumnSpan!=1 || target.RowSpan!=1)
            throw new InvalidOperationException("Choose an unmerged result cell.");
        bool append=TableDetails.GetFormula(target)==null && (!ColumnMath.PlainResult(target) || ColumnMath.Text(target)!="");
        int stop=append?a.Group.Rows.Count:a.Bottom;
        var value=ColumnMath.Calculate(a.Group,a.Left,stop,operation);
        if(value.StartsWith('#'))throw new InvalidOperationException(value+" — check the figures above the result cell.");
        if(append)
        {
            var row=new TableRow();
            for(int j=0;j<grid.Count;j++)
            {
                var source=grid.Area(0,stop-1,j,j).LastOrDefault(x=>x.Cell.ColumnSpan==1)?.Cell??target;
                row.Cells.Add(BlankCell(source,true,0));
            }
            a.Group.Rows.Add(row);target=row.Cells[a.Left];
        }
        if(!ColumnMath.PlainResult(target))throw new InvalidOperationException("Use a single paragraph for a calculated result.");
        ColumnMath.Write(target,operation,value);
        Editor.CaretPosition=target.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        Status.Text=$"{operation} = {value}. Use Table → Update Calculations after editing. Saving and printing also update results.";
    }

    void UpdateCalculations()
    {
        var changes=new List<(TableCell Cell,string Op,string Value)>();
        foreach(var t in TableLayout.Tables(Editor.Document.Blocks))
        foreach(var group in t.RowGroups)
        {
            if(!group.Rows.Any(r=>r.Cells.Any(c=>TableDetails.GetFormula(c)!=null)))continue;
            var grid=new CellGrid(group);
            foreach(var slot in grid.Slots)
            {
                var c=slot.Cell;
                if(TableDetails.GetFormula(c) is not {} f)continue;
                if(!ColumnMath.PlainResult(c) || ColumnMath.Text(c)!=f.Last)
                    throw new InvalidOperationException($"The {f.Operation} result in row {slot.Row+1} was edited. Choose Table → Column Calculation → Keep as Text to keep your edit, or select the calculation again.");
                var value=ColumnMath.Calculate(group,slot.Col,slot.Row,f.Operation);
                if(value!=f.Last)changes.Add((c,f.Operation,value));
            }
        }
        if(changes.Count==0)return;
        Editor.BeginChange();
        try {foreach(var x in changes)ColumnMath.Write(x.Cell,x.Op,x.Value);}
        finally {Editor.EndChange();}
        TableLayout.Refresh(Editor.Document);
        MarkDirty();
    }
}
