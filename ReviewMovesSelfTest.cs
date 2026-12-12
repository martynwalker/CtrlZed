using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyTrackedMoves()
    {
        void Select(int start,int length=0)
        {
            var map=new ManuscriptMap(Editor.Document);
            var p=map.At(start);
            Editor.Selection.Select(p,length==0?p:map.At(start+length,true));
        }
        void CheckPair(string expected)
        {
            var map=new ManuscriptMap(Editor.Document);
            ReviewData.Check(map.Text);
            var pair=ReviewData.Entries.Where(e=>e.MoveId!=null).ToArray();
            RequireReliability(map.Text==expected && pair.Length==2 && pair[0].MoveId==pair[1].MoveId,
                $"Incorrect tracked move. Body '{map.Text}', expected '{expected}', marks {string.Join(" / ",ReviewData.Entries)}");
        }
        void CheckStyle(int at)
        {
            var map=new ManuscriptMap(Editor.Document);
            var pieces=ReviewFormatting.Slice(ReviewFormatting.Capture(Editor.Document,map),at,4);
            RequireReliability(pieces.Length==2 && pieces[0].Length==2 && pieces[0].Style.Bold &&
                pieces[1].Length==2 && pieces[1].Style.Italic,"Moving the passage lost its mixed character formatting.");
        }

        var first=new Paragraph(new Run("Bl"){FontWeight=FontWeights.Bold});
        first.Inlines.Add(new Run("ue"){FontStyle=FontStyles.Italic});
        first.Inlines.Add(new Run(" tide"));
        var doc=new FlowDocument(first);
        doc.Blocks.Add(new Paragraph(new Run("sea.")));
        Editor.Document=doc;ResetReview();SetTracking(true);Editor.Focus();
        Select(0,4);MarkReviewPassage();
        Select(2);PlaceReviewPassage();
        RequireReliability(ReviewData.Entries.Count==0 && new ManuscriptMap(doc).Text=="Blue tide\nsea.","Moving into the original selection changed the text.");
        Select(13);PlaceReviewPassage();
        const string moved=" tide\nseaBlue.";
        CheckPair(moved);CheckStyle(9);
        Editor.Undo();
        RequireReliability(ReviewData.Entries.Count==0 && new ManuscriptMap(doc).Text=="Blue tide\nsea.","Move was not one Undo operation.");
        CheckStyle(0);
        Editor.Redo();CheckPair(moved);
        using(var stream=new MemoryStream())
        {
            WriteCzdArchive(stream);stream.Position=0;
            var archive=ReadCzdArchive(stream);
            Editor.Document=archive.Document;ApplyRecoveredSettings(archive.Settings!);ResetReview();CheckPair(moved);
        }
        ApplyDecision(true,ReviewData.Entries.Single(x=>x.Kind==ReviewKind.Insert));
        RequireReliability(ReviewData.Entries.Count==0 && new ManuscriptMap(Editor.Document).Text=="Blue tide\nsea.","Rejecting the destination did not restore the original.");
        CheckStyle(0);

        var prior=Clipboard.GetDataObject();
        try
        {
            void Cut()
            {
                Editor.Document=new FlowDocument(new Paragraph(new Run("boat blue.")));
                ResetReview();SetTracking(true);Editor.Focus();Select(5,4);
                ApplicationCommands.Cut.Execute(null,Editor);
                RequireReliability(new ManuscriptMap(Editor.Document).Text=="boat ." && lastCut!=null,
                    "A routed Cut was not captured for review.");
                Select(0);
            }
            Cut();ApplicationCommands.Paste.Execute(null,Editor);
            CheckPair("blueboat .");
            ApplyDecision(false,ReviewData.Entries.Single(x=>x.Kind==ReviewKind.Delete));
            RequireReliability(ReviewData.Entries.Count==0 && new ManuscriptMap(Editor.Document).Text=="blueboat .",
                "Accepting the source did not accept the complete move.");

            Cut();Clipboard.SetText("blue");ApplicationCommands.Paste.Execute(null,Editor);
            RequireReliability(new ManuscriptMap(Editor.Document).Text=="blueboat ." && ReviewData.Entries.Count==2 &&
                !ReviewData.Entries.Any(x=>x.MoveId!=null),"A later clipboard copy was mistaken for a move.");
        }
        finally
        {
            if(prior==null)Clipboard.Clear();else Clipboard.SetDataObject(prior,true);
        }
    }
}
