using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyOccurrences62()
    {
        var original=Editor.Document;
        var settings=(dirty,Editor.IsReadOnly,Editor.IsInactiveSelectionHighlightEnabled);
        static void Check(bool ok,string why)=>RequireReliability(ok,"Consistency occurrences — "+why);
        static void Blocked(Action edit,string why)
        {
            try{edit();}
            catch(InvalidOperationException){return;}
            throw new InvalidOperationException("Consistency occurrences — "+why);
        }
        static ConsistencyHit62 Find(ConsistencySnapshot62 view,int paragraph,string text)
        {
            int start=view.Paragraphs[paragraph].IndexOf(text,StringComparison.Ordinal);
            Check(start>=0,"missing "+text);
            return new(paragraph,start,text.Length,text);
        }
        try
        {
            Editor.IsReadOnly=false;
            var open=new Run("col"){FontWeight=FontWeights.Bold};
            var end=new Run("or"){FontStyle=FontStyles.Italic};
            var first=new Paragraph(new Run("⚓  "));
            first.Inlines.Add(open);first.Inlines.Add(new Span(end));
            var link=new Hyperlink(new Run("London")){NavigateUri=new Uri("https://example.com/")};
            var displayed=new Run("Bristol"){Tag=FieldTagPrefix+"{user:port}"};
            first.Inlines.Add(new Run(" {user:"));
            first.Inlines.Add(new Span(new Run("harbour}")));
            first.Inlines.Add(displayed);
            first.Inlines.Add(link);
            first.Inlines.Add(new InlineUIContainer(new System.Windows.Controls.Border()));
            first.Inlines.Add(new Run(" after"));
            var document=new FlowDocument(new Section(first));
            document.Blocks.Add(new System.Windows.Documents.List(new ListItem(new Paragraph(new Run("A list entry.")))));
            var table=new Table();
            var group=new TableRowGroup();
            var row=new TableRow();
            row.Cells.Add(new TableCell(new Paragraph(new Run("cell color and color"))));
            group.Rows.Add(row);table.RowGroups.Add(group);document.Blocks.Add(table);
            Editor.Document=document;ResetReview();ApplyPage();PumpInput();
            var view=CaptureConsistency62();
            Check(view.Paragraphs.Count==3 && view.Paragraphs[1]=="A list entry." &&
                !view.Paragraphs[0].Contains("Bristol") && !view.Paragraphs[0].Contains("London") &&
                !view.Paragraphs[0].Contains("harbour"),"protected content was analysed or paragraph structure changed");
            var opening=Find(view,0,"color");
            var trailing=Find(view,2,"color");
            var other=trailing with {Start=view.Paragraphs[2].LastIndexOf("color",StringComparison.Ordinal)};
            NavigateConsistency62(view,Find(view,0,"after"));
            Check(Editor.Selection.Text=="after","navigation after protected content missed the occurrence");
            NavigateConsistency62(view,opening);
            Check(Editor.Selection.Text=="color","navigation across formatted runs selected the wrong text");
            var originalText=new ManuscriptMap(document).Text;
            var masked=new ConsistencyHit62(0,view.Paragraphs[0].IndexOf('\uFFFC'),1,"\uFFFC");
            Blocked(()=>ReplaceConsistency62(view,new[]{(masked,"other"),(trailing,"colour")}),"accepted a protected destination");
            Blocked(()=>ReplaceConsistency62(view,new[]{(opening,"colour"),(opening,"other")}),"accepted overlapping destinations");
            Editor.IsReadOnly=true;
            Blocked(()=>ReplaceConsistency62(view,new[]{(opening,"colour")}),"edited read-only text");
            Editor.IsReadOnly=false;
            Check(new ManuscriptMap(document).Text==originalText,"an invalid batch was partially applied");
            ReplaceConsistency62(view,new[]{(opening,"colour"),(trailing,"colour"),(other,"colour")});
            var changed=CaptureConsistency62();
            Check(changed.Paragraphs[0].Contains("colour") && changed.Paragraphs[2]=="cell colour and colour" &&
                open.Text=="col" && end.Text=="our" && open.FontWeight==FontWeights.Bold && end.FontStyle==FontStyles.Italic &&
                displayed.Text=="Bristol" && link.NavigateUri!.Host=="example.com","text, formatting or protected neighbours changed");
            Blocked(()=>NavigateConsistency62(view,trailing),"stale selection accepted");
            Editor.Undo();
            Check(new ManuscriptMap(document).Text==originalText,"a multi-occurrence edit required more than one Undo");

            Editor.Document=new FlowDocument(new Paragraph(new Run("color and color.")));
            ResetReview();SetTracking(true);
            var tracked=CaptureConsistency62();
            var one=Find(tracked,0,"color");
            ReplaceConsistency62(tracked,new[]{(one,"colour"),(one with {Start=10},"colour")});
            var state=ReviewData;
            state.Check("colour and colour.");
            Check(state.Entries.Count==4 && state.Entries.Count(x=>x.Kind==ReviewKind.Insert && x.Text=="colour")==2 &&
                state.Entries.Count(x=>x.Kind==ReviewKind.Delete && x.Text=="color")==2,
                "an unselected interval became part of a tracked edit");
            var pending=CaptureConsistency62();
            Blocked(()=>ReplaceConsistency62(pending,new[]{(Find(pending,0,"colour"),"color")}),"a pending change was overwritten");
            Editor.Undo();
            Check(ReviewData.Tracking && ReviewData.Entries.Count==0 &&
                new ManuscriptMap(Editor.Document).Text=="color and color.","tracked undo failed");
            Editor.Redo();
            Check(ReviewData.Entries.Count==4 && new ManuscriptMap(Editor.Document).Text=="colour and colour.","tracked redo failed");
        }
        finally
        {
            Editor.Document=original;
            ResetReview();ApplyPage();
            (dirty,Editor.IsReadOnly,Editor.IsInactiveSelectionHighlightEnabled)=settings;
            UpdateTitle();
        }
    }
}
