using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyPageFields61()
    {
        static string Text(FlowDocument doc)=>new TextRange(doc.ContentStart,doc.ContentEnd).Text;
        static void Check(bool ok,string message)=>RequireReliability(ok,"Page fields: "+message);
        var original=Editor.Document;
        var oldPaper=(pageWidth,pageHeight,pageMargins);
        var oldDirty=dirty;
        var oldUser=new Dictionary<string,string>(userFields);
        var wasVisible=fieldValuesVisible;
        if(wasVisible)SetFieldValuesVisible(false,false);
        try
        {
            userFields["Folio61"]="sheet {user:Number61} of {pages}";
            userFields["Number61"]="{page}";
            var doc=new FlowDocument(new Paragraph(new Run("First {page}/{pages}")));
            var second=new Paragraph(new Run("Second ")){BreakPageBefore=true};
            var opening=new Run("{pa"){FontWeight=FontWeights.Bold,Background=Brushes.Yellow};
            var closing=new Run("ge}"){FontStyle=FontStyles.Italic};
            second.Inlines.Add(opening);
            second.Inlines.Add(new Span(closing));
            second.Inlines.Add(new Run("/{PAGES} {user:Folio61}"));
            doc.Blocks.Add(second);
            var last=new Paragraph(new Run("Last {field:Folio61} {UnknownField61}")){BreakPageBefore=true};
            doc.Blocks.Add(last);
            (pageWidth,pageHeight,pageMargins)=(794d,1123d,new Thickness(72));
            Editor.Document=doc;
            ApplyPage();
            ResetReview();
            dirty=false;
            var codes=Text(doc);
            void CheckValues(string values)
            {
                Check(values.Contains("First 1/3") && values.Contains("Second 2/3 sheet 2 of 3") &&
                    values.Contains("Last sheet 3 of 3 {UnknownField61}"),"wrong values in "+values);
            }

            var preview=CreatePreviewPaginator();
            Check(preview.PageCount==3,"manual page breaks did not survive the print copy.");
            CheckValues(Text((FlowDocument)preview.Source));
            Check(!dirty && Text(doc)==codes && opening.Text=="{pa" && closing.Text=="ge}",
                "preview changed the editor's text, formatting runs or saved state.");

            Check(SetFieldValuesVisible(true,false),"Values could not be enabled.");
            CheckValues(Text(doc));
            Check(!dirty && opening.FontWeight==FontWeights.Bold && opening.Background==Brushes.Yellow,
                "Values changed opening formatting or dirtied the document.");
            var before=Text(doc);
            CheckValues(Text((FlowDocument)CreatePreviewPaginator().Source));
            Check(Text(doc)==before && !dirty,"preview changed live field values.");

            // Force a different layout while the editor still has the previous
            // map. The clone must recompute its own values before the editor
            // receives a replacement map.
            last.BreakPageBefore=false;
            var adjusted=CreatePreviewPaginator();
            var printed=Text((FlowDocument)adjusted.Source);
            Check(adjusted.PageCount==2 && printed.Contains("First 1/2") && printed.Contains("Last sheet 2 of 2"),
                "the print copy reused a stale Values display.");
            Check(Text(doc)==before,"preview overwrote the live display.");
            dirty=false;
            var map=PaginationMapBuilder.BuildCore(SnapshotEditorRtf(),pageWidth,pageHeight,pageMargins,
                "page-fields-test",System.Threading.CancellationToken.None,false,PaginationLayoutSnapshot.Capture(doc));
            CompleteBeta35PaginationMap(map,doc);
            Check(Text(doc).Contains("Last sheet 2 of 2") && !dirty,"the replacement page map did not update Values cleanly.");
            Check(SetFieldValuesVisible(false,false) && Text(doc)==codes,"field codes were not restored.");
            Check(opening.Text=="{pa" && closing.Text=="ge}" && opening.Background==Brushes.Yellow &&
                closing.FontStyle==FontStyles.Italic,"the split field failed to recover its run formatting.");
        }
        finally
        {
            if(fieldValuesVisible)SetFieldValuesVisible(false,false);
            userFields.Clear();
            foreach(var pair in oldUser)userFields[pair.Key]=pair.Value;
            (pageWidth,pageHeight,pageMargins)=oldPaper;
            Editor.Document=original;
            ApplyPage();
            ResetReview();
            if(wasVisible)SetFieldValuesVisible(true,false);
            dirty=oldDirty;
            UpdateTitle();
        }
    }
}
