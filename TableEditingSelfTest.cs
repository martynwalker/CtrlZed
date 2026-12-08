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
        ApplyPage();Settle();
        double StartX(int column)
        {
            var cell=g.Rows[0].Cells[column];
            var pos=cell.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            return pos.GetCharacterRect(LogicalDirection.Forward).Left-cell.Padding.Left-cell.BorderThickness.Left;
        }
        void DragDivider(int distance)
        {
            var row=TableLayout.RowRect(g.Rows[0]);
            var point=new Point(StartX(1),row.Top+row.Height/2);
            Check(ColumnEdge(point)?.Index==0,$"divider missed at {point}, row end {row}, margins {t.Margin}, grid {t.Columns[0].Width}/{t.Columns[1].Width}");
            var start=Editor.PointToScreen(point);
            double before=t.Columns[0].Width.Value,total=before+t.Columns[1].Width.Value;
            SetPagedCursorPosition((int)Math.Round(start.X),(int)Math.Round(start.Y));PumpInput();
            SendKeys(new[]{new NativeInput{Type=0,Data=new InputUnion{Mouse=new MouseInput{Flags=2}}}});
            try
            {
                Check(columnDrag!=null,"Windows mouse press did not capture column divider");
                var end=Editor.PointToScreen(new Point(point.X+distance,point.Y));
                SetPagedCursorPosition((int)Math.Round(end.X),(int)Math.Round(end.Y));PumpInput();
            }
            finally {SendKeys(new[]{new NativeInput{Type=0,Data=new InputUnion{Mouse=new MouseInput{Flags=4}}}});}
            Settle();
            Check(Math.Abs(t.Columns[0].Width.Value-before-distance)<2 &&
                Math.Abs(t.Columns[0].Width.Value+t.Columns[1].Width.Value-total)<1,"drag changed the wrong width");
        }
        SizeTable(t,new(100,"Left",new[]{1d,1d}));Settle();
        double leftEdge=StartX(0);
        Check(Math.Abs(StartX(1)-leftEdge-TextWidth/2)<2,"full width");
        SizeTable(t,new(80,"Centre",new[]{1d,1d}));Settle();
        Check(Math.Abs(StartX(0)-leftEdge-TextWidth*0.1)<2 && Math.Abs(StartX(1)-leftEdge-TextWidth/2)<2,
            $"centred 80% geometry: {StartX(0)}, {StartX(1)}, origin {leftEdge}, available {TextWidth}");
        DragDivider(25);
        var resized=t.Columns[0].Width.Value;
        Editor.Undo();Settle();Check(Math.Abs(t.Columns[0].Width.Value-resized+25)<2,"Undo divider");
        Editor.Redo();Settle();Check(Math.Abs(t.Columns[0].Width.Value-resized)<1,"Redo divider");
        ApplyBeta35ViewMode(EditorViewMode.Paged,false);FreshPagedLayout();Settle();
        DragDivider(-12);
        ApplyBeta35ViewMode(EditorViewMode.Continuous,false);Settle();
        SizeTable(t,SetColumnWidth(At(1,0),TableFit(t),52*TableLayout.Mm)!);Settle();
        Check(Math.Abs(StartX(1)-StartX(0)-52*TableLayout.Mm)<2,"measured column");
        var oldMargins=pageMargins;
        pageMargins=new Thickness(100,72,100,72);ApplyPage();Settle();
        Check(Math.Abs(t.Margin.Left-TextWidth/10)<1 && Math.Abs(t.Columns.Sum(c=>c.Width.Value)-TextWidth*.8)<1,"changed page margins");
        pageMargins=oldMargins;ApplyPage();Settle();
        EditTable(At(1,1),"Right");Settle();
        Check(t.Columns.Count==3 && Math.Abs(t.Columns.Sum(c=>c.Width.Value)-TextWidth*.8)<1,"insert inside fitted table");
        Editor.Undo();Settle();Check(t.Columns.Count==2,"Undo fitted column insertion");
        VerifyNumbers();
        using var stream=new MemoryStream();
        WriteCzdArchive(stream);stream.Position=0;
        var package=ReadCzdArchive(stream);
        Editor.Document=package.Document;ApplyRecoveredSettings(package.Settings!);
        t=TableLayout.Tables(Editor.Document.Blocks).Single();g=t.RowGroups[0];
        VerifyNumbers();
        Check(Math.Abs(TableLayout.Read(g.Rows[1].Cells[0]).Height-15*TableLayout.Mm)<0.01,"native row height");
        Check(TableSizing.Current(t) is {Percent:80,Alignment:"Centre"} && Math.Abs(t.Columns[0].Width.Value-52*TableLayout.Mm)<1,"native width settings");
        var wordPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");
        try
        {
            DocxInterop.Save(wordPath,Editor.Document);
            using(var file=DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(wordPath,false))
            {
                var errors=new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(file).Take(3).ToArray();
                Check(errors.Length==0,"Word table markup "+string.Join(", ",errors.Select(e=>e.Description)));
            }
            var wordTable=TableLayout.Tables(DocxInterop.Load(wordPath).Blocks).Single();
            Check(TableSizing.Current(wordTable) is {Percent:80,Alignment:"Centre"},"Word width and alignment");
        }
        finally {File.Delete(wordPath);}
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth),(int)Math.Ceiling(ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(this);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var image=File.Create(Path.Combine(Path.GetTempPath(),"CtrlZed57Tables.png")))png.Save(image);
        var printed=TableLayout.Tables(CloneDocument(forPrint:true).Blocks).Single();
        Check(TableSizing.Current(printed) is {Percent:80,Alignment:"Centre"} && Math.Abs(printed.Margin.Left-TextWidth/10)<1,"print table width");
        Check(printed.RowGroups[0].Rows[2].Cells[1].Padding==g.Rows[2].Cells[1].Padding,"print padding");
        Check(CreatePreviewPaginator().PageCount>0,"empty preview");
        EditTable(At(1,1),"Auto");EditTable(At(1,1),"Text");Settle();
        Check(!TableLayout.Read(g.Rows[1].Cells[1]).Number && Math.Abs(g.Rows[1].Cells[1].Padding.Bottom-5)<0.01,"restore text and auto");
        var id=g.Rows[1].Cells[0].Blocks.FirstBlock!;
        Check(new TextRange(id.ContentStart,id.ContentEnd).Text=="0012","leading zeroes lost");

        Editor.Document=new FlowDocument(new Paragraph());
        ApplyPage();Editor.CaretPosition=Editor.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        InsertTable(2,2);Settle();
        t=TableLayout.Tables(Editor.Document.Blocks).Single();g=t.RowGroups[0];
        Check(TableSizing.Current(t) is {Percent:100},"new table default");
        DragDivider(20);
        WidthDialog(At(0,0),"Equal");Settle();
        Check(Math.Abs(t.Columns[0].Width.Value-t.Columns[1].Width.Value)<0.01,"equal columns");
        SizeTable(t,TableFit(t) with {Percent=80,Alignment="Right"});Settle();
        Check(Math.Abs(t.Margin.Left-TextWidth*.2)<1 && t.Margin.Right<1,"right alignment");
        DragDivider(-15);
    }
}
