using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

public partial class MainWindow
{
    void CheckAdvancedTables()
    {
        static void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("Beta 58 tables: "+why);}
        Editor.Document=new FlowDocument(new Paragraph());ApplyPage();
        Editor.CaretPosition=Editor.Document.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        InsertTable(9,3);
        var t=Editor.Document.Blocks.OfType<Table>().Single();var g=t.RowGroups[0];
        TableCell C(int r,int c)=>g.Rows[r].Cells[c];
        void Put(int r,int c,string s)=>new TextRange(C(r,c).Blocks.FirstBlock!.ContentStart,C(r,c).Blocks.FirstBlock!.ContentEnd).Text=s;
        TableRange At(int r,int c)=>new(t,g,r,r,c,c);
        void Change(Action action){Editor.BeginChange();try{action();}finally{Editor.EndChange();}Editor.UpdateLayout();PumpInput();}
        void Reopen()
        {
            using var stream=new MemoryStream();WriteCzdArchive(stream);stream.Position=0;
            var package=ReadCzdArchive(stream);Editor.Document=package.Document;ApplyRecoveredSettings(package.Settings!);
            t=Editor.Document.Blocks.OfType<Table>().Single();g=t.RowGroups[0];Editor.UpdateLayout();PumpInput();
        }
        Put(0,0,"Quarterly accounts");Put(0,2,"Amount");
        Put(1,0,"North");Put(1,1,"Sales");Put(2,0,"South");Put(2,1,"Returns");
        Put(1,2,"£1,250.50");Put(2,2,"(£50.50)");Put(3,2,"£300.00");
        Put(5,1,"Total");Put(6,1,"Average");Put(7,1,"Minimum");Put(8,1,"Maximum");
        TableDetails.Headings(t,1);
        EditTable(At(1,2),"Number");
        Change(()=>SetMargins(g.Rows.Select(r=>r.Cells[2]),new double?[]{12,9,4,4}));
        Change(()=>SetBorders(At(0,0) with {Right=2},new("All borders",2,Brushes.Navy)));
        foreach(var c in g.Rows[0].Cells)c.Background=Brushes.LightBlue;
        for(int i=0;i<4;i++)Change(()=>CalculateColumn(At(i+5,2),ColumnMath.Operations[i]));
        Check(ColumnMath.Text(C(5,2))=="£1,500.00" && ColumnMath.Text(C(6,2))=="£500.00" &&
            ColumnMath.Text(C(7,2))=="-£50.50" && ColumnMath.Text(C(8,2))=="£1,250.50","currency, negatives or double counting");
        Put(3,2,"£330.00");UpdateCalculations();
        Check(ColumnMath.Text(C(5,2))=="£1,530.00" && ColumnMath.Text(C(6,2))=="£510.00","refresh");
        Change(()=>TableDetails.Merge(g,new CellGrid(g).Area(1,2,0,1).ToArray(),1,2,0,1));
        Check(C(1,0).ColumnSpan==2 && C(1,0).RowSpan==2 && ColumnMath.Text(C(1,0)).Contains("Returns"),"merge content");
        Editor.Undo();PumpInput();Check(g.Rows[1].Cells.Count==3 && ColumnMath.Text(C(2,1))=="Returns","undo merge");
        Editor.Redo();PumpInput();Check(C(1,0).RowSpan==2,"redo merge");
        Reopen();
        Check(C(1,0).ColumnSpan==2 && C(1,0).RowSpan==2 && g.Rows[2].Cells.Count==1,"native merged geometry");
        Check(TableDetails.HeadingCount(t)==1 && TableDetails.Hex(C(0,0).Background)==Brushes.LightBlue.Color.ToString() &&
            C(0,0).BorderThickness.Top==2 && TableLayout.Read(C(0,2)).Left==12,"native margins, shading, headings or borders");
        Check(TableDetails.GetFormula(C(5,2))?.Operation=="Sum","native formula");
        Put(3,2,"£360.00");UpdateCalculations();Check(ColumnMath.Text(C(5,2))=="£1,560.00","reopened formula");
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");
        try
        {
            DocxInterop.Save(path,Editor.Document);
            using(var file=DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(path,false))
            {
                var errors=new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(file).Take(4).ToArray();
                Check(errors.Length==0,string.Join(", ",errors.Select(x=>x.Description)));
            }
            var word=DocxInterop.Load(path).Blocks.OfType<Table>().Single();
            Check(TableDetails.HeadingCount(word)==1 && word.RowGroups[0].Rows[1].Cells[0].RowSpan==2 &&
                Math.Abs(word.RowGroups[0].Rows[0].Cells[2].Padding.Left-12)<0.1,"Word exchange");
        }
        finally {File.Delete(path);}
        Change(()=>{var grid=new CellGrid(g);TableDetails.Split(g,grid,grid[C(1,0)]);});
        Check(ColumnMath.Text(C(1,1))=="Sales" && ColumnMath.Text(C(2,1))=="Returns","split distribution");
        Change(()=>TableDetails.Merge(g,new CellGrid(g).Area(0,0,0,1).ToArray(),0,0,0,1));
        Editor.CaretPosition=C(0,0).ContentStart.GetInsertionPosition(LogicalDirection.Forward);
        TableLayout.Refresh(t);Editor.UpdateLayout();PumpInput();
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(ActualWidth),(int)Math.Ceiling(ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(this);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var image=File.Create(Path.Combine(Path.GetTempPath(),"CtrlZed58Tables.png")))png.Save(image);
        Put(3,2,"£390.00");
        for(int i=0;i<45;i++)
        {
            var row=new TableRow();
            for(int j=0;j<3;j++)row.Cells.Add(new TableCell(new Paragraph(new Run($"Line {i+1}"))){Padding=new Thickness(5)});
            g.Rows.Add(row);
        }
        var preview=CreatePreviewPaginator(new Size(794,600));
        Check(ColumnMath.Text(C(5,2))=="£1,590.00","automatic preview refresh");
        var printed=(FlowDocument)preview.Source;
        var sections=printed.Blocks.OfType<Table>().ToArray();
        Check(preview.PageCount>=3 && sections.Length==preview.PageCount,$"headings on {sections.Length} of {preview.PageCount} pages");
        Check(sections.All(x=>ColumnMath.Text(x.RowGroups[0].Rows[0].Cells[0]).Contains("Quarterly accounts")),"heading text");
        Check(sections.Sum(x=>x.RowGroups[0].Rows.Count-1)==53 && g.Rows.Count==54,"lost or duplicated body rows");
        var pages=(DynamicDocumentPaginator)((IDocumentPaginatorSource)printed).DocumentPaginator;
        for(int i=0;i<sections.Length;i++)
        {
            var rows=sections[i].RowGroups[0].Rows;
            Check(pages.GetPageNumber(rows[0].Cells[0].Blocks.FirstBlock!.ContentStart)==i &&
                pages.GetPageNumber(rows[rows.Count-1].Cells[0].Blocks.LastBlock!.ContentEnd)==i,"heading and body placement on page "+(i+1));
        }
        Put(1,1,"12.5%");Put(2,1,"7.5%");
        Change(()=>CalculateColumn(At(1,1),"Sum"));
        Check(g.Rows.Count==55 && ColumnMath.Text(C(54,1))=="20.0%" && ColumnMath.Text(C(1,1))=="12.5%","append percentage result");
        Put(2,1,"£7.50");UpdateCalculations();
        Check(ColumnMath.Text(C(54,1))=="#MIXED UNITS","mixed units");
        Put(54,1,"Manual edit");
        bool protectedEdit=false;
        try {UpdateCalculations();}catch(InvalidOperationException){protectedEdit=true;}
        Check(protectedEdit && ColumnMath.Text(C(54,1))=="Manual edit","protect edited result");
    }
}
