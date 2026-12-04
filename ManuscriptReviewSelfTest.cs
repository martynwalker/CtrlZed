using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Documents;
using DocumentFormat.OpenXml.Packaging;
using W=DocumentFormat.OpenXml.Wordprocessing;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyManuscriptReview(StringBuilder report)
    {
        const string initial="The red boat sailed.";
        const string final="The blue boat sailed.";
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");
        try
        {
            Editor.Document=new FlowDocument(new Paragraph(new Run(initial)));
            reviewAuthor="Alex Morgan";
            ResetReview();SetTracking(true);
            var map=new ManuscriptMap(Editor.Document);
            var range=new TextRange(map.At(4),map.At(7,true));
            range.Text="blue";
            RequireReliability(ReviewData.Entries.Any(x=>x.Kind==ReviewKind.Delete && x.Text=="red") &&
                ReviewData.Entries.Any(x=>x.Kind==ReviewKind.Insert && x.Text=="blue"),"Replacement was not recorded: "+string.Join(" / ",ReviewData.Entries));
            Editor.Undo();
            RequireReliability(ReviewData.Entries.Count==0 && new ManuscriptMap(Editor.Document).Text==initial,"Undo retained revision marks.");
            Editor.Redo();
            RequireReliability(ReviewData.Entries.Count==2,"Redo lost review marks.");
            ReviewData.Entries.Add(new ReviewEntry(ReviewKind.Comment,4,13,"Check the colour against the previous chapter.\nWas this the harbour launch?","Jo Ellis",DateTime.UtcNow){Resolved=true});
            ResetReview();ShowReview();PumpInput();
            marks!.SelectedItem=ReviewData.Entries.Last();LocateMark();
            RequireReliability(Editor.Selection.Text=="blue boat","Comment navigation selected the wrong text.");
            CaptureReliabilityWindow(reviewWindow!,"CtrlZed56Review.png");
            reviewWindow!.Close();
            using var native=new MemoryStream();WriteCzdArchive(native);native.Position=0;
            var package=ReadCzdArchive(native);Editor.Document=package.Document;ApplyRecoveredSettings(package.Settings!);ResetReview();
            RequireReliability(ReviewData.Tracking && ReviewData.Entries.Count==3,"Native round trip lost review data.");
            RequireReliability(new ManuscriptMap(CloneDocument(true)).Text==final,"Print clone included review material.");
            DocxInterop.Save(file,Editor.Document);
            using(var word=WordprocessingDocument.Open(file,false))
            {
                var main=word.MainDocumentPart!;
                RequireReliability(main.Document!.Descendants<W.InsertedRun>().Any() && main.Document.Descendants<W.DeletedText>().Any(x=>x.Text=="red"),"Missing Word revision XML.");
                RequireReliability(main.WordprocessingCommentsPart!.Comments!.Elements<W.Comment>().Single().Author=="Jo Ellis","Missing Word author.");
                RequireReliability(main.DocumentSettingsPart!.Settings!.GetFirstChild<W.TrackRevisions>()!=null,"Missing Word tracking setting.");
            }
            Editor.Document=DocxInterop.Load(file);ResetReview();
            RequireReliability(ReviewData.Tracking && ReviewData.Entries.Any(x=>x.Resolved && x.Start==4 && x.End==13 && x.Text.Contains("launch?")),"Word comment range, text or resolution lost.");
            ApplyDecision(true,null);
            RequireReliability(new ManuscriptMap(Editor.Document).Text==initial && ReviewData.Entries.Single().Kind==ReviewKind.Comment,"Reject all failed.");
            Editor.Document=DocxInterop.Load(file);ResetReview();ApplyDecision(false,null);
            RequireReliability(new ManuscriptMap(Editor.Document).Text==final && ReviewData.Entries.Single().Kind==ReviewKind.Comment,"Accept all failed.");
            Editor.Document=new FlowDocument(new Paragraph(new Run("One two")));
            ReadReview(new CzdSettings{Comments=new(){new DocumentCommentData{Offset=5,Text="Legacy note"}}});
            RequireReliability(ReviewData.Entries.Single().Text=="Legacy note","Earlier note was lost.");
            ResetReview();SetTracking(true);
            Editor.Document.Blocks.Add(new Paragraph(new Run("Three")));
            DocxInterop.Save(file,Editor.Document);
            Editor.Document=DocxInterop.Load(file);ResetReview();
            RequireReliability(new ManuscriptMap(Editor.Document).Text=="One two\nThree" && ReviewData.Entries.Any(x=>x.Kind==ReviewKind.Insert && x.Text.Contains('\n')),"Word paragraph insertion lost.");
            VerifyIndependentWordReview(file);
            var mixed=new Paragraph(new Run("Before "));
            mixed.Inlines.Add(new Bold(new Run("different formatting")));
            mixed.Inlines.Add(new Run("4 December 2026"){Tag=FieldTagPrefix+"{date}"});
            var mapped=new ManuscriptMap(new FlowDocument(mixed));
            RequireReliability(mapped.Text=="Before different formatting{date}" &&
                new TextRange(mapped.At(9),mapped.At(16,true)).Text=="fferent","Mixed formatting and displayed fields shifted the review range.");
            VerifyReviewSplices();
            report.AppendLine("PASS: Beta 56 review navigation, replacement, Undo/Redo, CZD, print, DOCX, accept/reject, legacy comment, paragraph insertion and repeated edits.");
        }
        finally{if(File.Exists(file))File.Delete(file);}
    }
    // This fixture bypasses the CtrlZed writer and uses independent Word run boundaries.
    void VerifyIndependentWordReview(string path)
    {
        using(var package=WordprocessingDocument.Create(path,DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
        {
            var main=package.AddMainDocumentPart();
            main.Document=new W.Document("""
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p>
                <w:commentRangeStart w:id="42"/><w:r><w:t xml:space="preserve">A </w:t></w:r>
                <w:del w:id="6" w:author="Jane"><w:r><w:delText>short</w:delText></w:r></w:del>
                <w:ins w:id="7" w:author="Sam"><w:r><w:rPr><w:b/></w:rPr><w:t>long</w:t></w:r></w:ins>
                <w:commentRangeEnd w:id="42"/><w:r><w:commentReference w:id="42"/></w:r>
                <w:r><w:t xml:space="preserve"> story</w:t></w:r></w:p></w:body></w:document>
                """);
            main.AddNewPart<WordprocessingCommentsPart>().Comments=new W.Comments(
                new W.Comment(new W.Paragraph(new W.Run(new W.Text("Check length")))){Id="42",Author="Robin"});
        }
        Editor.Document=DocxInterop.Load(path);ResetReview();
        RequireReliability(new ManuscriptMap(Editor.Document).Text=="A long story" &&
            ReviewData.Entries.Any(x=>x.Author=="Robin" && x.Start==0 && x.End==6) &&
            ReviewData.Entries.Any(x=>x.Author=="Jane" && x.Text=="short"),"Independent Word markup lost its range or author. Body = "+new ManuscriptMap(Editor.Document).Text+" | "+string.Join(" / ",ReviewData.Entries.Select(x=>$"{x.Start}-{x.End} {x}")));
        ApplyDecision(true,ReviewData.Entries.Single(x=>x.Author=="Sam"));
        ApplyDecision(true,ReviewData.Entries.Single(x=>x.Author=="Jane"));
        RequireReliability(new ManuscriptMap(Editor.Document).Text=="A short story","Individual Word rejections failed.");
    }
    static void VerifyReviewSplices()
    {
        var random=new Random(763);
        for(int test=0;test<80;test++)
        {
            const string original="the quick brown fox";
            var state=new ManuscriptReview();string text=original;
            for(int i=0;i<40;i++)
            {
                int a=random.Next(text.Length+1),b=random.Next(a,text.Length+1);
                string value="XYZ"[..random.Next(4)],next=text[..a]+value+text[b..];
                state.Splice(text,next,a,b,a+value.Length,"Reviewer",true);state.Check(next);text=next;
                var copy=state.Copy();var restored=text;
                foreach(var id in copy.Entries.OrderBy(x=>x.Start).ThenBy(x=>x.Kind==ReviewKind.Insert?1:0).Reverse().Select(x=>x.Id).ToArray())
                {
                    var x=copy.Entries.Single(y=>y.Id==id);copy.Entries.Remove(x);
                    var prior=x.Kind==ReviewKind.Delete?x.Text:"";
                    var changed=restored[..x.Start]+prior+restored[x.End..];
                    copy.Splice(restored,changed,x.Start,x.End,x.Start+prior.Length,"Reviewer",false);restored=changed;
                }
                RequireReliability(restored==original,"Repeated edits failed to restore the original text.");
            }
        }
    }
}
