using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

public partial class MainWindow
{
    void CheckTableEditing()
    {
        static void Check(bool pass,string why){if(!pass)throw new InvalidOperationException("Table editing: "+why);}
        var values=new[]{"Amount","1,234.50","−7.2","0.005","42"};
        var t=new Table{CellSpacing=0};
        t.Columns.Add(new TableColumn{Width=new GridLength(140)});
        t.Columns.Add(new TableColumn{Width=new GridLength(200)});
        var g=new TableRowGroup();t.RowGroups.Add(g);
        foreach(var text in values)
        {
            var tr=new TableRow();g.Rows.Add(tr);
            foreach(var s in new[]{"0012",text})
                tr.Cells.Add(new TableCell(new Paragraph(new Run(s)){Margin=new Thickness(0)}){Padding=new Thickness(5),BorderBrush=Brushes.Gray,BorderThickness=new Thickness(0.5)});
        }
        Editor.Document=new FlowDocument(t);
        Editor.Document.Blocks.Add(new Paragraph());
        Editor.Focus();PumpInput();
        TableRange At(int r,int col)=>new(t,g,r,r,col,col);
        void Settle(){Editor.UpdateLayout();PumpInput();Editor.UpdateLayout();}
        void VerifyNumbers()
        {
            Settle();
            var xs=new List<double>();
            for(int i=0;i<values.Length;i++)
            {
                var c=g.Rows[i].Cells[1];
                var p=(Paragraph)c.Blocks.FirstBlock!;
                Check(TableLayout.Read(c).Number && new TextRange(p.ContentStart,p.ContentEnd).Text==values[i],"value or type lost");
                if(i==0)continue;
                int index=values[i].IndexOf('.');
                var point=p.ContentStart;
                int remaining=index<0?values[i].Length:index;
                while(remaining>0)
                {
                    int count=Math.Min(remaining,point.GetTextRunLength(LogicalDirection.Forward));
                    point=count>0?point.GetPositionAtOffset(count)!:point.GetNextContextPosition(LogicalDirection.Forward)!;
                    remaining-=count;
                }
                var rect=point.GetCharacterRect(index<0?LogicalDirection.Backward:LogicalDirection.Forward);
                Check(!rect.IsEmpty,"missing rendered caret position");
                xs.Add(rect.X);
            }
            Check(xs.Max()-xs.Min()<2,"decimal positions differ: "+string.Join(", ",xs));
        }
        Editor.Selection.Select(g.Rows[1].Cells[0].ContentStart.GetInsertionPosition(LogicalDirection.Forward),
            g.Rows[2].Cells[0].ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Check(SelectedCells() is {Top:1,Bottom:2,Left:0,Right:0},"selection included the neighbouring column");
        Editor.Selection.Select(g.Rows[1].Cells[0].ContentStart.GetInsertionPosition(LogicalDirection.Forward),
            g.Rows[2].Cells[1].ContentEnd.GetInsertionPosition(LogicalDirection.Backward));
        Check(SelectedCells() is {Top:1,Bottom:2,Left:0,Right:1},"selection ending at row boundary");
        Editor.CaretPosition=g.Rows[1].Cells[1].ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        EditTable(At(1,1),"Number");VerifyNumbers();
        Editor.Undo();Settle();
        Check(!TableLayout.Read(g.Rows[1].Cells[1]).Number,"Undo column type");
        Editor.Redo();VerifyNumbers();
        var typed=((Paragraph)g.Rows[1].Cells[1].Blocks.FirstBlock!).Inlines.OfType<Run>().First();
        Editor.Selection.Select(typed.ContentStart,typed.ContentEnd);
        Editor.Selection.Text=values[1]="123,456.50";
        VerifyNumbers();
        values[1]="1,234.50";
        Editor.Undo();
        VerifyNumbers();
        Editor.Redo();values[1]="123,456.50";
        VerifyNumbers();
        Editor.Undo();values[1]="1,234.50";
        VerifyNumbers();
        EditTable(At(1,1) with {Bottom=2},"Height",15*TableLayout.Mm);
        Settle();
        Check(g.Rows[1].Cells[0].Padding.Bottom>10 && g.Rows[2].Cells[1].Padding.Bottom>10,"multi-row height");
        var bounds=TableLayout.RowRect(g.Rows[1]);
        Check(Math.Abs(bounds.Height-15*TableLayout.Mm)<1,$"15 mm row rendered at {bounds.Height} pixels");
        Check(RowEdge(new Point(bounds.Left-80,bounds.Bottom))?.Top==1,"row divider hit test");
        EditTable(At(1,1),"Above");
        Check(g.Rows.Count==6 && TableLayout.Read(g.Rows[1].Cells[1]).Number,"new row type");
        EditTable(At(1,1),"DeleteRows");
        EditTable(At(1,1),"Left");
        Check(t.Columns.Count==3 && g.Rows.All(r=>r.Cells.Count==3),"insert column");
        EditTable(At(1,1),"DeleteColumns");
        Editor.Undo();Settle();
        Check(t.Columns.Count==3 && g.Rows.All(r=>r.Cells.Count==3),"Undo column deletion");
        Editor.Redo();Settle();
        Check(t.Columns.Count==2 && t.Columns[1].Width.Value==200,"Redo grid widths");
        using var stream=new MemoryStream();
        WriteCzdArchive(stream);stream.Position=0;
        var package=ReadCzdArchive(stream);
        Editor.Document=package.Document;ApplyRecoveredSettings(package.Settings!);
        t=TableLayout.Tables(Editor.Document.Blocks).Single();g=t.RowGroups[0];
        VerifyNumbers();
        Check(Math.Abs(TableLayout.Read(g.Rows[1].Cells[0]).Height-15*TableLayout.Mm)<0.01,"native row height");
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth),(int)Math.Ceiling(ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(this);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var image=File.Create(Path.Combine(Path.GetTempPath(),"CtrlZed57Tables.png")))png.Save(image);
        var printed=TableLayout.Tables(CloneDocument(forPrint:true).Blocks).Single();
        Check(printed.RowGroups[0].Rows[2].Cells[1].Padding==g.Rows[2].Cells[1].Padding,"print padding");
        Check(CreatePreviewPaginator().PageCount>0,"empty preview");
        EditTable(At(1,1),"Auto");EditTable(At(1,1),"Text");Settle();
        Check(!TableLayout.Read(g.Rows[1].Cells[1]).Number && Math.Abs(g.Rows[1].Cells[1].Padding.Bottom-5)<0.01,"restore text and auto");
        var id=g.Rows[1].Cells[0].Blocks.FirstBlock!;
        Check(new TextRange(id.ContentStart,id.ContentEnd).Text=="0012","leading zeroes lost");
    }
}
