using System.Text;
using System.Windows.Documents;

namespace CtrlZed;

public partial class MainWindow
{
    internal sealed record ConsistencyRun62(Run Run,int Start,int End);

    // Only the strings are passed to the scanner. The UI thread retains a
    // small index of run boundaries, independent of WPF element markers.
    internal sealed class ConsistencySnapshot62(
        FlowDocument document,long revision,string[] paragraphs,ConsistencyRun62[][] spans)
    {
        public FlowDocument Document {get;}=document;
        public IReadOnlyList<string> Paragraphs {get;}=paragraphs;
        internal long Revision {get;}=revision;
        internal ConsistencyRun62[][] Spans {get;}=spans;
    }

    internal ConsistencySnapshot62 CaptureConsistency62()
    {
        InstallFontFinderTargetTracking();
        var paragraphs=new List<string>();
        var spans=new List<ConsistencyRun62[]>();
        foreach(var paragraph in EnumerateDocumentParagraphs())
        {
            var text=new StringBuilder();
            var runs=new List<ConsistencyRun62>();
            void Read(InlineCollection inlines)
            {
                foreach(var inline in inlines)
                {
                    if(inline is Hyperlink || inline.Tag is string tag && tag.StartsWith(FieldTagPrefix,StringComparison.Ordinal))
                        text.Append('\uFFFC');
                    else if(inline is Span span)Read(span.Inlines);
                    else if(inline is Run run)
                    {
                        int start=text.Length;
                        text.Append(run.Text);
                        if(text.Length>start)runs.Add(new(run,start,text.Length));
                    }
                    else text.Append('\uFFFC'); // Image, soft break or other non-text content.
                }
            }
            bool calculated=false;
            for(TextElement? parent=paragraph.Parent as TextElement;parent!=null;parent=parent.Parent as TextElement)
                if(parent is TableCell cell && TableDetails.GetFormula(cell)!=null){calculated=true;break;}
            if(calculated)text.Append('\uFFFC');else Read(paragraph.Inlines);

            // Match field codes after joining runs, since their braces may
            // have different formatting. Mask without shifting later offsets.
            string value=text.ToString();
            if(value.Contains('{'))
                value=SentenceCompletionFieldToken.Replace(value,m=>new string('\uFFFC',m.Length));
            paragraphs.Add(value);
            spans.Add(runs.ToArray());
        }
        return new(Editor.Document,fontFinderDocumentVersion,paragraphs.ToArray(),spans.ToArray());
    }

    const string Changed62="The document or finding has changed. Check consistency again.";

    int LocateConsistency62(ConsistencySnapshot62 snapshot,ConsistencyHit62 hit)
    {
        if(snapshot.Document!=Editor.Document || snapshot.Revision!=fontFinderDocumentVersion ||
           hit.Paragraph<0 || hit.Paragraph>=snapshot.Paragraphs.Count)
            throw new InvalidOperationException(Changed62);
        var text=snapshot.Paragraphs[hit.Paragraph];
        if(hit.Length<=0 || hit.Start<0 || hit.Length>text.Length-hit.Start ||
           !text.AsSpan(hit.Start,hit.Length).SequenceEqual(hit.Text.AsSpan()) ||
           hit.Text.Contains('\uFFFC') || char.IsLowSurrogate(hit.Text[0]) || char.IsHighSurrogate(hit.Text[^1]))
            throw new InvalidOperationException(Changed62);
        var spans=snapshot.Spans[hit.Paragraph];
        int left=0,right=spans.Length;
        while(left<right)
        {
            int middle=left+(right-left)/2;
            if(spans[middle].End<=hit.Start)left=middle+1;else right=middle;
        }
        int end=hit.Start+hit.Length,position=hit.Start;
        for(int i=left;position<end;i++)
        {
            if(i>=spans.Length || spans[i].Start>position)throw new InvalidOperationException(Changed62);
            var s=spans[i];
            int next=Math.Min(end,s.End);
            if(s.Run.Parent==null || s.Run.Text.Length!=s.End-s.Start || s.Run.Tag is string tag && tag.StartsWith(FieldTagPrefix,StringComparison.Ordinal) ||
                !s.Run.Text.AsSpan(position-s.Start,next-position).SequenceEqual(text.AsSpan(position,next-position)))
                throw new InvalidOperationException(Changed62);
            position=next;
        }
        return left;
    }

    internal void NavigateConsistency62(ConsistencySnapshot62 snapshot,ConsistencyHit62 hit)
    {
        int index=LocateConsistency62(snapshot,hit);
        var spans=snapshot.Spans[hit.Paragraph];
        var first=spans[index];
        int end=hit.Start+hit.Length;
        while(spans[index].End<end)index++;
        var last=spans[index];
        var a=first.Run.ContentStart.GetPositionAtOffset(hit.Start-first.Start)!;
        var b=last.Run.ContentStart.GetPositionAtOffset(end-last.Start)!;
        Editor.IsInactiveSelectionHighlightEnabled=true;
        Editor.Selection.Select(b,a);
        ScrollBeta35TextPointerIntoView(a);
    }

    // Align formatting boundaries with the unchanged prefix and suffix.
    // A replacement contained in one run never borrows an adjacent style.
    static int ReplacementOffset62(string old,string value,int boundary)
    {
        if(boundary<=0)return 0;
        if(boundary>=old.Length)return value.Length;
        int left=0;
        while(left<old.Length && left<value.Length && old[left]==value[left])left++;
        int right=0;
        while(right<old.Length-left && right<value.Length-left && old[^(right+1)]==value[^(right+1)])right++;
        int mapped=boundary<=left?boundary:boundary>=old.Length-right?value.Length-(old.Length-boundary):
            left+(int)((long)(boundary-left)*(value.Length-left-right)/(old.Length-left-right));
        if(mapped>0 && mapped<value.Length && char.IsLowSurrogate(value[mapped]))mapped--;
        return mapped;
    }

    internal void ReplaceConsistency62(ConsistencySnapshot62 snapshot,IReadOnlyList<(ConsistencyHit62 Hit,string Replacement)> edits)
    {
        if(Editor.IsReadOnly || !Editor.IsEnabled || reviewing || suppressDirty || !Editor.IsUndoEnabled)
            throw new InvalidOperationException("The manuscript is not available for an undoable edit.");
        var changes=new List<(Run Run,int Offset,int Length,string Text)>();
        var revisions=new List<(int Start,string Old,string Value)>();
        var map=ReviewData.Active?new ManuscriptMap(Editor.Document):null;
        var positions=map?.Pieces.Where(p=>p.Run && p.Length>0 && p.A.Parent is Run)
            .ToDictionary(p=>(Run)p.A.Parent,p=>p.Start);
        int priorParagraph=-1,priorStart=0,count=0;
        // Validate every occurrence and precompute the exact review offsets
        // before touching the editor. Work backwards even within a single run.
        foreach(var (hit,value) in edits.OrderByDescending(e=>e.Hit.Paragraph).ThenByDescending(e=>e.Hit.Start))
        {
            int index=LocateConsistency62(snapshot,hit);
            if(value==hit.Text)continue;
            if(string.IsNullOrWhiteSpace(value) || value.Any(c=>char.IsControl(c) || c is '\uFFFC' or '\u2028' or '\u2029') ||
                SentenceCompletionFieldToken.IsMatch(value))
                throw new InvalidOperationException("Choose a non-empty plain-text alternative on one line.");
            int end=hit.Start+hit.Length;
            if(hit.Paragraph==priorParagraph && end>priorStart)
                throw new InvalidOperationException("These occurrences overlap. Change one occurrence at a time.");
            priorParagraph=hit.Paragraph;priorStart=hit.Start;count++;
            var spans=snapshot.Spans[hit.Paragraph];
            var first=spans[index];
            if(positions!=null)
            {
                if(!positions.TryGetValue(first.Run,out int start))throw new InvalidOperationException(Changed62);
                start+=hit.Start-first.Start;
                if(ReviewData.Entries.Any(e=>e.Kind!=ReviewKind.Comment && e.Start<start+hit.Length && e.End>start))
                    throw new InvalidOperationException("A selected occurrence contains a pending change. Review that change first or choose another occurrence.");
                revisions.Add((start,hit.Text,value));
            }
            int last=index;
            while(spans[last].End<end)last++;
            for(int i=last;i>=index;i--)
            {
                var part=spans[i];
                int a=Math.Max(part.Start,hit.Start),b=Math.Min(part.End,end);
                int from=ReplacementOffset62(hit.Text,value,a-hit.Start);
                int to=ReplacementOffset62(hit.Text,value,b-hit.Start);
                if(!hit.Text.AsSpan(a-hit.Start,b-a).SequenceEqual(value.AsSpan(from,to-from)))
                    changes.Add((part.Run,a-part.Start,b-a,value[from..to]));
            }
        }
        if(count==0)return;

        // One normal TextChanged diff would turn the entire interval between
        // distant hits into a tracked deletion. Record just the requested hits.
        var state=ReviewData.Copy();
        var expected=map?.Text;
        if(map!=null)
        {
            var styles=state.Tracking?ReviewFormatting.Capture(Editor.Document,map):null;
            foreach(var (start,old,value) in revisions)
            {
                if(start<0 || start+old.Length>expected!.Length || !expected.AsSpan(start,old.Length).SequenceEqual(old.AsSpan()))
                    throw new InvalidOperationException(Changed62);
                var after=string.Concat(expected.AsSpan(0,start),value.AsSpan(),expected.AsSpan(start+old.Length));
                state.Splice(expected,after,start,start+old.Length,start+value.Length,Reviewer,state.Tracking,styles,separate:true);
                expected=after;
            }
        }
        CommitReviewEdit(()=>
        {
            foreach(var (run,offset,length,text) in changes)
            {
                var at=run.ContentStart.GetPositionAtOffset(offset,LogicalDirection.Backward)!;
                if(text.Length!=0)at.InsertTextInRun(text);
                var remove=run.ContentStart.GetPositionAtOffset(offset+text.Length)!;
                if(remove.DeleteTextInRun(length)!=length)throw new InvalidOperationException(Changed62);
            }
            if(expected!=null && new ManuscriptMap(Editor.Document).Text!=expected)
                throw new InvalidOperationException(Changed62);
            ManuscriptReview.Set(Editor.Document,state);
        },count==1?"Updated one occurrence. Ctrl+Z to undo.":$"Updated {count:N0} occurrences. Ctrl+Z to undo.");
        UpdateDocumentStats();
    }
}
