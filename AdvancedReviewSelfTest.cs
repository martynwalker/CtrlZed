using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyAdvancedReview(StringBuilder report)
    {
        var failures=new List<Exception>();
        void Check(string label,Action run)
        {
            try
            {
                run();
                report.AppendLine("PASS: "+label);
            }
            catch(Exception error)
            {
                report.AppendLine("FAIL: "+label+" "+error);
                failures.Add(error);
            }
            finally{if(marks!=null)CloseReview();}
        }
        Check("Mixed styles, partial deletions and overlapping format changes",ReviewFormattingSelfTest.Run);
        Check("Independent DOCX moves, deleted runs, format history, links and Open XML validation",WordAdvancedReviewSelfTest.Run);
        Check("Word comment parentage, resolution and invalid threads",ReviewThreadsSelfTest.Run);
        Check("Review decisions and interleaved editor Undo and Redo",VerifyReviewHistory);
        Check("Reply editor, nested comments and native reopening",VerifyThreadUI);
        Check("Selection moves, Cut and Paste, single decisions and native reopening",VerifyTrackedMoves);
        if(failures.Count>0)throw new AggregateException("Advanced review regressions",failures);
    }

    void VerifyReviewHistory()
    {
        string Text()=>new ManuscriptMap(Editor.Document).Text;
        ReviewSpan[] Styles()=>ReviewFormatting.Capture(Editor.Document,new ManuscriptMap(Editor.Document));
        TextRange Range(int a,int b)
        {
            var map=new ManuscriptMap(Editor.Document);
            return new TextRange(map.At(a),map.At(b,true));
        }
        void Require(bool valid,string message)=>RequireReliability(valid,message+" | "+Text()+" | "+string.Join(" / ",ReviewData.Entries));

        if(marks!=null)CloseReview();
        ApplyBeta35ViewMode(EditorViewMode.Continuous,false);
        var p=new Paragraph(new Run("Look "));
        p.Inlines.Add(new Run("out"){FontWeight=FontWeights.Bold,Foreground=Brushes.DarkBlue});
        p.Inlines.Add(new Run("side"){FontStyle=FontStyles.Italic});
        p.Inlines.Add(new Run(" today."));
        Editor.Document=new FlowDocument(p);
        ResetReview();SetTracking(true);
        var original=Styles();
        Range(5,12).Text="in";
        Require(ReviewData.Entries.Count==2 && ReviewData.Entries.Single(x=>x.Kind==ReviewKind.Delete).Before.Length==2,"Lost the original mixed formatting");
        ApplyDecision(false,null);
        Require(!ReviewData.Entries.Any() && Text()=="Look in today.","Accept all failed");
        Editor.Undo();
        Require(ReviewData.Entries.Count==2 && Text()=="Look in today.","Undo of Accept all changed text or lost markup");
        Editor.Undo();
        Require(!ReviewData.Entries.Any() && Text()=="Look outside today." && Styles().SequenceEqual(original),"Undo of the earlier replacement failed");
        Editor.Redo();Editor.Redo();
        Require(!ReviewData.Entries.Any() && Text()=="Look in today.","Redo of text then decision failed");
        Editor.Undo();
        ApplyDecision(true,null);
        Require(!ReviewData.Entries.Any() && Text()=="Look outside today." && Styles().SequenceEqual(original),"Reject all did not restore mixed styles");
        Editor.Undo();
        Require(ReviewData.Entries.Count==2 && Text()=="Look in today.","Undo of Reject all did not restore pending proposals");
        Editor.Redo();
        Require(!ReviewData.Entries.Any() && Styles().SequenceEqual(original),"Redo of Reject all failed");

        Range(13,18).ApplyPropertyValue(TextElement.FontWeightProperty,FontWeights.Bold);
        var format=ReviewData.Entries.Single(x=>x.Kind==ReviewKind.Format);
        Require(format.Text=="today" && format.After.Single().Style.Bold,"A real formatting command was not tracked");
        Editor.Undo();
        Require(ReviewData.Entries.Count==0 && Styles().SequenceEqual(original),"Formatting Undo failed");
        Editor.Redo();
        Require(ReviewData.Entries.Single().Id==format.Id,"Formatting Redo recreated the revision");
        ApplyDecision(true,format);
        Require(ReviewData.Entries.Count==0 && Styles().SequenceEqual(original),"Individual formatting rejection failed");
        Editor.Undo();
        Require(ReviewData.Entries.Single().Id==format.Id,"Undo lost the formatting revision");
        ApplyDecision(false,format);
        Require(ReviewData.Entries.Count==0 && ReviewFormatting.Slice(Styles(),13,5).Single().Style.Bold,"Individual formatting acceptance failed");
        Editor.Undo();
        using var native=new MemoryStream();
        WriteCzdArchive(native);native.Position=0;
        var package=ReadCzdArchive(native);
        Editor.Document=package.Document;ApplyRecoveredSettings(package.Settings!);ResetReview();
        Require(ReviewData.Entries.Single().Before.SequenceEqual(format.Before),"CZD discarded the earlier formatting");
        ApplyDecision(true,null);
        Require(!ReviewFormatting.Slice(Styles(),13,5).Single().Style.Bold,"Rejected formatting persisted after reopening");
    }
}
