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
        string Author,DateTime Utc,bool Resolved,string Mask,string? Picture);

    static string NoteMask67(XElement[] paragraphs)
    {
        var mask=new System.Text.StringBuilder();
        foreach(var p in paragraphs)
        {
            if(p!=paragraphs[0])mask.Append('0');
            foreach(var r in p.Descendants(w+"r"))
            {
                var props=r.Element(w+"rPr");
                bool Has(string tag)=>props?.Element(w+tag) is {} flag &&
                    (string?)flag.Attribute(w+"val")!="none" && On((string?)flag.Attribute(w+"val"));
                string? Attr72(string key)=>(string?)props?.Element(w+key)?.Attribute(w+"val");
                int size72=int.TryParse(Attr72("sz"),out var half72)&&half72%2==0?Math.Max(0,Array.IndexOf(CommentStyle67.Points,half72/2)):0;
                int extra72=64*CommentStyle67.Index(CommentStyle67.Ink,Attr72("color"))+512*CommentStyle67.Index(CommentStyle67.Highlight,Attr72("highlight"))+2048*size72;
                mask.Append((char)('0'+extra72+(Has("b")?1:0)+(Has("i")?2:0)+(Has("u")?4:0)+(Has("strike")||Has("dstrike")?8:0)+
                    ((string?)props?.Element(w+"vertAlign")?.Attribute(w+"val") switch {"superscript"=>16,"subscript"=>32,_=>0})),RunText(r).Length);
            }
        }
        return CommentStyle67.Pack(mask.ToString());
    }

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
                foreach(var link69 in note.Descendants(w+"hyperlink").ToArray())
                {
                    var key69=(string?)link69.Attribute(Rel69+"id");
                    if(key69==null)continue;
                    var target69=main.WordprocessingCommentsPart!.HyperlinkRelationships.FirstOrDefault(h=>h.Id==key69 && h.IsExternal)?.Uri;
                    if(target69==null || !ReviewLinks69.Valid(target69.OriginalString,out var checked69))continue;
                    var label69=string.Concat(link69.Descendants(w+"r").Select(RunText));
                    if(!ReviewLinks69.Valid(label69,out var shown69) || shown69!.AbsoluteUri!=checked69!.AbsoluteUri)
                    {
                        if(ReviewLinks69.Label71(label69))
                        {
                            link69.AddBeforeSelf(new XElement(w+"r",Tokens("[")));
                            link69.AddAfterSelf(new XElement(w+"r",Tokens("]("+checked69!.AbsoluteUri+")")));
                        }
                        else link69.AddAfterSelf(new XElement(w+"r",Tokens(" ("+checked69!.AbsoluteUri+")")));
                    }
                }
                var pictures71=new List<string>();
                foreach(var drawing70 in note.Descendants(w+"drawing").ToArray())
                {
                    XNamespace a70="http://schemas.openxmlformats.org/drawingml/2006/main";
                    var id70=(string?)drawing70.Descendants(a70+"blip").FirstOrDefault()?.Attribute(Rel69+"embed");
                    if(pictures71.Count>=8 || id70==null ||
                       main.WordprocessingCommentsPart!.Parts.Where(pair=>pair.RelationshipId==id70).Select(pair=>pair.OpenXmlPart).FirstOrDefault() is not ImagePart image70)
                        throw Unsupported("more than eight or linked pictures in a Word comment");
                    using var input70=image70.GetStream(System.IO.FileMode.Open,System.IO.FileAccess.Read);
                    pictures71.Add(ReviewPicture70.Import(input70));
                    drawing70.Remove();
                }
                string? picture70=pictures71.Count==0?null:string.Join(".",pictures71);
                var ps=note.Descendants(w+"p").ToArray();
                var value=string.Join("\n",ps.Select(ParagraphText)).Replace("\v","\n");
                if(picture70!=null && string.IsNullOrWhiteSpace(value))value="[Picture]";
                var pid=(string?)ps.LastOrDefault()?.Attribute(w14+"paraId")??"";
                extensions.TryGetValue(pid,out var ext);
                if(pid.Length!=0 && !paragraphs.Add(pid) && extensions.Count>0)
                    throw Unsupported("ambiguous Word comment paragraphs");
                var parent=(string?)ext?.Attribute(w15+"paraIdParent");
                if(parent=="")throw Unsupported("a Word reply with an empty parent");
                notes.Add(new(notes.Count,id,pid,parent,value,Author(note),Date(note),On((string?)ext?.Attribute(w15+"done")??"0"),NoteMask67(ps),picture70));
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
                var reply=new ReviewReply(n.Text,n.Author,n.Utc){ParentId=item.Parent,Resolved=n.Resolved,Picture70=n.Picture,NoteStyle=n.Mask};
                replies.Add(reply);
                Enqueue(n.ParagraphId,reply.Id);
            }
            state.Entries.Add(new ReviewEntry(ReviewKind.Comment,start,end,root.Text,root.Author,root.Utc)
                {Picture70=root.Picture,NoteStyle=root.Mask,Resolved=root.Resolved,Replies=replies.ToArray()});
        }
        if(visited!=notes.Count)throw Unsupported("a missing or circular Word reply parent");
    }

    // Include a matching body reference for each message so older readers
    // without commentsExtended support can still find the individual notes.
    static readonly XNamespace Rel69="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    static (int Id,int Start,int End)[] WriteComments(MainDocumentPart main,ReviewEntry[] notes)
    {
        if(notes.Length==0)return Array.Empty<(int,int,int)>();
        var anchors=new List<(int,int,int)>();
        var part=main.AddNewPart<WordprocessingCommentsPart>();
        var relationships69=new Dictionary<string,string>();
        var comments=new XElement(w+"comments",new XAttribute(XNamespace.Xmlns+"r",Rel69),new XAttribute(XNamespace.Xmlns+"w",w),
            new XAttribute(XNamespace.Xmlns+"w14",w14),new XAttribute(XNamespace.Xmlns+"mc",mc),new XAttribute(mc+"Ignorable","w14"));
        var extra=new XElement(w15+"commentsEx",new XAttribute(XNamespace.Xmlns+"w15",w15));
        uint drawingId70=1000000;
        int serial=1;
        string Append(ReviewEntry x,string? parent)
        {
            int id=anchors.Count;
            anchors.Add((id,x.Start,x.End));
            var note=new XElement(w+"comment",Stamp(x,id));comments.Add(note);
            string pid="";
            int offset67=0;
            foreach(var line in x.Text.ReplaceLineEndings("\n").Split('\n'))
            {
                pid=(serial++).ToString("X8",CultureInfo.InvariantCulture);
                var para67=new XElement(w+"p",new XAttribute(w14+"paraId",pid));
                var mask=x.NoteStyle?.Length==x.Text.Length?x.NoteStyle.Substring(offset67,line.Length):"";
                foreach(var (segment69,format69,address69) in ReviewLinks69.Split(line,mask))
                {
                var container69=para67;
                if(address69!=null)
                {
                    if(!relationships69.TryGetValue(address69.AbsoluteUri,out var relId69))
                        relationships69[address69.AbsoluteUri]=relId69=part.AddHyperlinkRelationship(address69,true).Id;
                    container69=new XElement(w+"hyperlink",new XAttribute(Rel69+"id",relId69));
                    para67.Add(container69);
                }
                foreach(var (token69,bits) in CommentStyle67.Parts(segment69,format69))
                {
                    var style=new XElement(w+"rPr");
                    if((bits&1)!=0)style.Add(new XElement(w+"b"));
                    if((bits&2)!=0)style.Add(new XElement(w+"i"));
                    if((bits&8)!=0)style.Add(new XElement(w+"strike"));
                    var ink72=CommentStyle67.Ink[(bits>>6)&7];
                    var size72=CommentStyle67.Points[(bits>>11)&7];
                    var paper72=CommentStyle67.Highlight[(bits>>9)&3];
                    if(ink72!="")style.Add(new XElement(w+"color",new XAttribute(w+"val",ink72)));
                    if(size72>0)style.Add(new XElement(w+"sz",new XAttribute(w+"val",size72*2)));
                    if(paper72!="")style.Add(new XElement(w+"highlight",new XAttribute(w+"val",paper72)));
                    if((bits&4)!=0)style.Add(new XElement(w+"u",new XAttribute(w+"val","single")));
                    if((bits&48)!=0)style.Add(new XElement(w+"vertAlign",new XAttribute(w+"val",(bits&16)!=0?"superscript":"subscript")));
                    container69.Add(new XElement(w+"r",bits==0?null:style,Tokens(token69)));
                }
                }
                note.Add(para67);offset67+=line.Length+1;
            }
            foreach(var data70 in ReviewPicture70.Pictures(x.Picture70))
            {
                var bitmap70=ReviewPicture70.Read(data70);
                var scale70=Math.Min(1,360d/Math.Max(bitmap70.PixelWidth,bitmap70.PixelHeight));
                var size70=new System.Windows.Controls.Image{Width=bitmap70.PixelWidth*scale70,Height=bitmap70.PixelHeight*scale70};
                var run70=DocxInterop.ToWordImageRun(part,bitmap70,size70,ref drawingId70);
                note.Elements(w+"p").Last().Add(XElement.Parse(run70.OuterXml));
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
                var message=x with {Picture70=r.Picture70,NoteStyle=r.NoteStyle,Text=r.Text,Author=r.Author,Utc=r.Utc,Resolved=r.Resolved};
                parents.Add(r.Id,Append(message,r.ParentId==null?root:parents[r.ParentId]));
            }
        }

        part.Comments=new W.Comments(comments.ToString(SaveOptions.DisableFormatting));part.Comments.Save();
        var extension=main.AddNewPart<WordprocessingCommentsExPart>();
        extension.CommentsEx=new W15.CommentsEx(extra.ToString(SaveOptions.DisableFormatting));extension.CommentsEx.Save();
        return anchors.ToArray();
    }
}
