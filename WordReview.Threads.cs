using System.Globalization;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using W=DocumentFormat.OpenXml.Wordprocessing;
using W15=DocumentFormat.OpenXml.Office2013.Word;

namespace CtrlZed;

internal static partial class WordReview
{
    // Body anchors use w:id. A thread uses the last paragraph's w14:paraId
    // and w15:paraIdParent instead. A reply need not have its own body anchor.
    sealed record WordNote(int Index,string Id,string ParagraphId,string? Parent,string Text,
        string Author,DateTime Utc,bool Resolved);

    static void ReadComments(MainDocumentPart main,ManuscriptReview state,
        Dictionary<string,int> starts,Dictionary<string,int> ends,Dictionary<string,int> refs)
    {
        var extensions=new Dictionary<string,XElement>(StringComparer.OrdinalIgnoreCase);
        if(main.WordprocessingCommentsExPart?.CommentsEx is {} extra)
            foreach(var ext in XElement.Parse(extra.OuterXml).Elements(w15+"commentEx"))
            {
                var pid=(string?)ext.Attribute(w15+"paraId");
                if(string.IsNullOrEmpty(pid) || !extensions.TryAdd(pid,ext))
                    throw Unsupported("ambiguous Word comment metadata");
            }

        var notes=new List<WordNote>();
        var bodyIds=new HashSet<string>();
        var paragraphs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if(main.WordprocessingCommentsPart?.Comments is {} comments)
            foreach(var note in XElement.Parse(comments.OuterXml,LoadOptions.PreserveWhitespace).Elements(w+"comment"))
            {
                var id=Id(note);
                if(id.Length==0 || !bodyIds.Add(id))throw Unsupported("ambiguous Word comment identifiers");
                var ps=note.Descendants(w+"p").ToArray();
                var value=string.Join("\n",ps.Select(ParagraphText)).Replace("\v","\n");
                var pid=(string?)ps.LastOrDefault()?.Attribute(w14+"paraId")??"";
                extensions.TryGetValue(pid,out var ext);
                if(pid.Length!=0 && !paragraphs.Add(pid) && extensions.Count>0)
                    throw Unsupported("ambiguous Word comment paragraphs");
                var parent=(string?)ext?.Attribute(w15+"paraIdParent");
                if(parent=="")throw Unsupported("a Word reply with an empty parent");
                notes.Add(new(notes.Count,id,pid,parent,value,Author(note),Date(note),On((string?)ext?.Attribute(w15+"done")??"0")));
            }
        if(starts.Keys.Concat(ends.Keys).Concat(refs.Keys).Any(id=>!bodyIds.Contains(id)) ||
           extensions.Keys.Any(id=>!paragraphs.Contains(id)))
            throw Unsupported("a Word reference to a missing comment");

        // Resolve after reading the entire part. Replies can precede their
        // parents in the XML. Traverse without recursive calls on untrusted data.
        var children=notes.Where(n=>n.Parent!=null).ToLookup(n=>n.Parent!,StringComparer.OrdinalIgnoreCase);
        int visited=0;
        foreach(var root in notes.Where(n=>n.Parent==null))
        {
            if(!refs.ContainsKey(root.Id) && !starts.ContainsKey(root.Id))
                throw Unsupported("a comment without a body anchor");
            int start=starts.GetValueOrDefault(root.Id,refs.GetValueOrDefault(root.Id));
            int end=ends.GetValueOrDefault(root.Id,start);
            var replies=new List<ReviewReply>();
            var queue=new PriorityQueue<(WordNote Note,string? Parent),int>();
            void Enqueue(string pid,string? parent)
            {
                if(pid.Length==0)return;
                foreach(var n in children[pid])queue.Enqueue((n,parent),n.Index);
            }
            visited++;
            Enqueue(root.ParagraphId,null);
            while(queue.TryDequeue(out var item,out _))
            {
                var n=item.Note;
                if(++visited>notes.Count)throw Unsupported("ambiguous parentage in a Word thread");
                var reply=new ReviewReply(n.Text,n.Author,n.Utc){ParentId=item.Parent,Resolved=n.Resolved};
                replies.Add(reply);
                Enqueue(n.ParagraphId,reply.Id);
            }
            state.Entries.Add(new ReviewEntry(ReviewKind.Comment,start,end,root.Text,root.Author,root.Utc)
                {Resolved=root.Resolved,Replies=replies.ToArray()});
        }
        if(visited!=notes.Count)throw Unsupported("a missing or circular Word reply parent");
    }

    // Include a matching body reference for each message so older readers
    // without commentsExtended support can still find the individual notes.
    static (int Id,int Start,int End)[] WriteComments(MainDocumentPart main,ReviewEntry[] notes)
    {
        if(notes.Length==0)return Array.Empty<(int,int,int)>();
        var anchors=new List<(int,int,int)>();
        var comments=new XElement(w+"comments",new XAttribute(XNamespace.Xmlns+"w",w),
            new XAttribute(XNamespace.Xmlns+"w14",w14),new XAttribute(XNamespace.Xmlns+"mc",mc),new XAttribute(mc+"Ignorable","w14"));
        var extra=new XElement(w15+"commentsEx",new XAttribute(XNamespace.Xmlns+"w15",w15));
        int serial=1;
        string Append(ReviewEntry x,string? parent)
        {
            int id=anchors.Count;
            anchors.Add((id,x.Start,x.End));
            var note=new XElement(w+"comment",Stamp(x,id));comments.Add(note);
            string pid="";
            foreach(var line in x.Text.ReplaceLineEndings("\n").Split('\n'))
            {
                pid=(serial++).ToString("X8",CultureInfo.InvariantCulture);
                note.Add(new XElement(w+"p",new XAttribute(w14+"paraId",pid),new XElement(w+"r",Tokens(line))));
            }
            extra.Add(new XElement(w15+"commentEx",new XAttribute(w15+"paraId",pid),
                parent==null?null:new XAttribute(w15+"paraIdParent",parent),new XAttribute(w15+"done",x.Resolved?"1":"0")));
            return pid;
        }
        foreach(var x in notes)
        {
            string root=Append(x,null);
            var parents=new Dictionary<string,string>();
            foreach(var r in x.Replies)
            {
                var message=x with {Text=r.Text,Author=r.Author,Utc=r.Utc,Resolved=r.Resolved};
                parents.Add(r.Id,Append(message,r.ParentId==null?root:parents[r.ParentId]));
            }
        }
        var part=main.AddNewPart<WordprocessingCommentsPart>();
        part.Comments=new W.Comments(comments.ToString(SaveOptions.DisableFormatting));part.Comments.Save();
        var extension=main.AddNewPart<WordprocessingCommentsExPart>();
        extension.CommentsEx=new W15.CommentsEx(extra.ToString(SaveOptions.DisableFormatting));extension.CommentsEx.Save();
        return anchors.ToArray();
    }
}
