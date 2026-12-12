using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Documents;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using W=DocumentFormat.OpenXml.Wordprocessing;

namespace CtrlZed;

internal static partial class WordReview
{
    static readonly XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main",
        w14="http://schemas.microsoft.com/office/word/2010/wordml",
        w15="http://schemas.microsoft.com/office/word/2012/wordml",
        mc="http://schemas.openxmlformats.org/markup-compatibility/2006";
    static string Id(XElement e)=>(string?)e.Attribute(w+"id")??"";
    static bool On(string? s)=>s is not ("0" or "false" or "off");
    static DateTime Date(XElement e)=>DateTime.TryParse((string?)e.Attribute(w+"date"),CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var t)?t:DateTime.MinValue;
    static string Author(XElement e)=>(string?)e.Attribute(w+"author")??"Unknown reviewer";
    static string Unit(XElement e)=>e.Name.Namespace!=w?"":e.Name.LocalName switch
    {
        "t" or "delText"=>e.Value,"tab"=>"\t","br" or "cr"=>"\v","drawing"=>"\ufffc",
        "noBreakHyphen"=>"‑","softHyphen"=>"\u00ad",_=>""
    };
    static string RunText(XElement run)=>string.Concat(run.Elements().Select(Unit));
    static string ParagraphText(XElement p)=>string.Concat(p.Descendants(w+"r").Select(RunText));
    static XElement Text(string value,bool deleted=false)=>new(w+(deleted?"delText":"t"),new XAttribute(XNamespace.Xml+"space","preserve"),value);
    static IEnumerable<XElement> Tokens(string text,bool deleted=false)
    {
        int start=0;
        for(int i=0;i<text.Length;i++)
        {
            if(text[i]!='\t' && text[i]!='\v')continue;
            if(i>start)yield return Text(text[start..i],deleted);
            yield return new XElement(w+(text[i]=='\t'?"tab":"br"));start=i+1;
        }
        if(start<text.Length)yield return Text(text[start..],deleted);
    }
    static object[] Stamp(ReviewEntry x,int id)=>new object[]{
        new XAttribute(w+"id",id),new XAttribute(w+"author",x.Author),
        x.Utc==DateTime.MinValue?Array.Empty<object>():new object[]{new XAttribute(w+"date",x.Utc.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ",CultureInfo.InvariantCulture))}};
    internal sealed record Input(ManuscriptReview State,string? Text);
    internal static void Attach(FlowDocument doc,Input incoming)
    {
        if(incoming.Text!=null && new ManuscriptMap(doc).Text!=incoming.Text)
            throw new InvalidDataException("This Word layout changes the positions of review marks. Open the original in Word to preserve them.");
        ManuscriptReview.Set(doc,incoming.State);
    }
    static InvalidDataException Unsupported(string reason)=>new($"CtrlZed cannot yet import {reason}. Keep the original and resolve those items in a separate Word copy.");
    internal static Input Read(MainDocumentPart main)
    {
        var toggle=main.DocumentSettingsPart?.Settings?.GetFirstChild<W.TrackRevisions>();
        var state=new ManuscriptReview{Tracking=toggle!=null && (toggle.Val?.Value??true)};
        var body=main.Document!.Body!;
        var notes=main.WordprocessingCommentsPart?.Comments;
        if(notes==null && !body.Descendants().Any(e=>e.LocalName is "ins" or "del" or "commentReference" ||
            e.LocalName.StartsWith("move",StringComparison.Ordinal) || e.LocalName.EndsWith("Change",StringComparison.Ordinal)))
            return new(state,null);
        var xml=XElement.Parse(body.OuterXml,LoadOptions.PreserveWhitespace);
        var warnings=new List<string>();
        ReadFormatting(main,xml,warnings);
        ReadMoves(xml);
        var unsupported=xml.Descendants().FirstOrDefault(e=>e.Name.Namespace==w && (e.Name.LocalName.StartsWith("move",StringComparison.Ordinal) ||
            e.Name.LocalName.EndsWith("Change",StringComparison.Ordinal) || e.Name.LocalName is "cellIns" or "cellDel" or "cellMerge"));
        if(unsupported!=null)throw Unsupported("Word move or structural revisions ("+unsupported.Name.LocalName+")");
        int drawings=xml.Descendants(w+"drawing").Count(e=>e.Ancestors(w+"ins").Any());
        if(drawings>0)warnings.Add($"The document contains {drawings} tracked picture insertion(s). CtrlZed treats these pictures as current content. Picture placement, headers and footers may differ from Word.");
        var starts=new Dictionary<string,int>();var ends=new Dictionary<string,int>();var refs=new Dictionary<string,int>();
        var final=new StringBuilder();
        XElement? previousElement=null;
        int previousIndex=-1;
        void Revision(XElement e,ReviewKind kind,string text,XElement? earlier=null,ReviewStyle? deletedStyle=null)
        {
            if(text.Length==0)return;
            int pos=final.Length;
            if(kind==ReviewKind.Insert)final.Append(text);
            var entry=new ReviewEntry(kind,pos,final.Length,text,Author(e),Date(e))
            {
                MoveId=e.Annotation<WordMove>()?.Id,
                Before=deletedStyle==null?Array.Empty<ReviewSpan>():new[]{new ReviewSpan(0,text.Length,deletedStyle)},
                EarlierAuthor=earlier==null?null:Author(earlier),
                EarlierUtc=earlier==null?default:Date(earlier)
            };
            // Join adjacent runs split by proofing and formatting within the same Word edit.
            var prev=previousIndex<0?null:state.Entries[previousIndex];
            if(prev!=null && (previousElement==e || entry.MoveId!=null && prev.MoveId==entry.MoveId) &&
               prev.Kind==kind && prev.End==pos && prev.EarlierAuthor==entry.EarlierAuthor)
            {
                if(prev.Author!=entry.Author)throw Unsupported("a move with multiple authors");
                var spans=ReviewFormatting.Join(prev.Before,prev.Text.Length,entry.Before);
                state.Entries[previousIndex]=prev with {End=final.Length,Text=prev.Text+text,Before=spans};
            }
            else
            {
                previousIndex=state.Entries.Count;
                state.Entries.Add(entry);
            }
            previousElement=e;
        }
        void Visit(XElement el,XElement? insertion=null,XElement? deletion=null)
        {
            if(el.Name==w+"pPr" || el.Name==w+"rPr")return;
            if(el.Name==w+"commentRangeStart")starts[Id(el)]=final.Length;
            else if(el.Name==w+"commentRangeEnd")ends[Id(el)]=final.Length;
            else if(el.Name==w+"commentReference")refs[Id(el)]=final.Length;
            else if(el.Name==w+"r")
            {
                int start=final.Length;
                var old=deletion==null?null:DocxInterop.HistoricalStyle(main,ParagraphStyle(el),el.Element(w+"rPr"));
                foreach(var item in el.Elements())
                {
                    if(item.Name==w+"commentReference"){refs[Id(item)]=final.Length;continue;}
                    string value=Unit(item);
                    if(item.Name==w+"drawing")
                    {
                        if(deletion!=null)throw Unsupported("a tracked picture deletion");
                        final.Append(value);previousElement=null;
                    }
                    else if(deletion!=null)Revision(deletion,ReviewKind.Delete,value,insertion,value=="\v"?null:old);
                    else if(insertion!=null)Revision(insertion,ReviewKind.Insert,value);
                    else final.Append(value);
                }
                if(el.Annotation<WordFormatting>() is {} f && final.Length>start)
                {
                    var length=final.Length-start;
                    state.Entries.Add(new ReviewEntry(ReviewKind.Format,start,final.Length,final.ToString(start,length),Author(f.Stamp),Date(f.Stamp))
                    {
                        Before=new[]{new ReviewSpan(0,length,f.Before)},
                        After=new[]{new ReviewSpan(0,length,f.After)}
                    });
                }
            }
            else
            {
                if(el.Name==w+"ins")insertion=el;
                if(el.Name==w+"del")deletion=el;
                foreach(var child in el.Elements())Visit(child,insertion,deletion);
            }
        }
        var paragraphs=xml.Descendants(w+"p").ToArray();
        for(int i=0;i<paragraphs.Length;i++)
        {
            var p=paragraphs[i];Visit(p);
            var mark=p.Element(w+"pPr")?.Element(w+"rPr");
            var del=mark?.Element(w+"del");var ins=mark?.Element(w+"ins");
            if(i+1==paragraphs.Length){if(del!=null || ins!=null)warnings.Add("Word marks the final paragraph terminator. Its revision stays in the original.");break;}
            if(del!=null)Revision(del,ReviewKind.Delete,"\n",ins);
            else if(ins!=null)Revision(ins,ReviewKind.Insert,"\n");
            else final.Append('\n');
        }
        ReadComments(main,state,starts,ends,refs);
        // The editor presents the final text. The review window owns removed text.
        foreach(var p in paragraphs.SkipLast(1).Reverse())
        {
            if(p.Element(w+"pPr")?.Element(w+"rPr")?.Element(w+"del")==null)continue;
            var next=p.ElementsAfterSelf().FirstOrDefault();
            if(next?.Name!=w+"p")throw Unsupported("a paragraph deletion across a table or section boundary");
            p.Add(next.Elements().Where(e=>e.Name!=w+"pPr").ToArray());next.Remove();
        }
        foreach(var e in xml.Descendants(w+"del").ToArray())e.Remove();
        foreach(var e in xml.Descendants(w+"ins").ToArray())e.ReplaceWith(e.Elements().ToArray());
        main.Document!.Body=new W.Body(xml.ToString(SaveOptions.DisableFormatting));
        if(warnings.Count>0)state.ImportNotice=string.Join("\n\n",warnings.Distinct());
        state.Check(final.ToString());
        return new(state,final.ToString());
    }

    internal static void Write(MainDocumentPart main,FlowDocument doc)
    {
        var state=ManuscriptReview.For(doc);
        if(!state.Active)return;
        if(state.Tracking)
        {
            var settings=main.DocumentSettingsPart!.Settings!;
            settings.PrependChild(new W.TrackRevisions());settings.Save();
        }
        if(state.Entries.Count==0)return;
        var text=new ManuscriptMap(doc).Text;
        state.Check(text);
        var xml=XElement.Parse(main.Document!.Body!.OuterXml,LoadOptions.PreserveWhitespace);
        var ps=xml.Descendants(w+"p").ToArray();
        if(string.Join("\n",ps.Select(ParagraphText))!=text)throw new InvalidDataException("The Word layout changes review positions. Save as CZD to keep every mark.");
        var notes=WriteComments(main,state.Entries.Where(x=>x.Kind==ReviewKind.Comment).ToArray());
        var inserts=state.Entries.Where(x=>x.Kind==ReviewKind.Insert).OrderBy(x=>x.Start).ToArray();
        var removed=state.Entries.Where(x=>x.Kind==ReviewKind.Delete).ToLookup(x=>x.Start);
        var starts=notes.ToLookup(x=>x.Start);var ends=notes.Reverse().ToLookup(x=>x.End);
        var cuts=state.Entries.SelectMany(x=>new[]{x.Start,x.End}).ToHashSet();
        var formats=state.Entries.Where(x=>x.Kind==ReviewKind.Format).OrderBy(x=>x.Start).ToArray();
        foreach(var x in formats)foreach(var span in x.Before)cuts.Add(x.Start+span.Start);
        var moves=state.Entries.Where(x=>x.MoveId!=null).Select(x=>x.MoveId!).Distinct()
            .Select((id,index)=>(id,name:"CtrlZedMove"+index)).ToDictionary(x=>x.id,x=>x.name);
        int pos=0,serial=notes.Length,insIndex=0,formatIndex=0;
        int destinationId=-1;
        ReviewEntry? Insertion()
        {
            while(insIndex<inserts.Length && inserts[insIndex].End<=pos)insIndex++;
            return insIndex<inserts.Length && inserts[insIndex].Start<=pos?inserts[insIndex]:null;
        }
        foreach(var original in ps)
        {
            var p=original;
            // Keep hyperlinks in manuscript order. Splitting runs at revision
            // boundaries must count linked words just like ordinary text.
            var content=p.Elements().Where(x=>x.Name==w+"r" || x.Name==w+"hyperlink").ToArray();
            var runs=content.SelectMany(x=>x.Name==w+"r"?new[]{x}.AsEnumerable():x.Elements(w+"r")).ToArray();
            foreach(var child in content)child.Remove();
            XElement? sourceLink=null,targetLink=null;
            void AppendRun(XElement run,XElement? link)
            {
                if(link==null){p.Add(run);return;}
                if(link!=sourceLink || targetLink==null || p.LastNode!=targetLink)
                {
                    sourceLink=link;
                    targetLink=new XElement(w+"hyperlink",link.Attributes());p.Add(targetLink);
                }
                targetLink.Add(run);
            }
            int BeginMove(ReviewEntry move,string kind)
            {
                var id=serial++;
                p.Add(new XElement(w+(kind+"RangeStart"),Stamp(move,id),new XAttribute(w+"name",moves[move.MoveId!])));
                return id;
            }
            void EndMove(int id,string kind)=>p.Add(new XElement(w+(kind+"RangeEnd"),new XAttribute(w+"id",id)));
            void ParagraphMark(ReviewEntry x,string kind)
            {
                var props=p.Element(w+"pPr");
                if(props==null){props=new(w+"pPr");p.AddFirst(props);}
                var r=props.Element(w+"rPr");
                if(r==null){r=new(w+"rPr");props.Add(r);}
                r.Add(new XElement(w+kind,Stamp(x,serial++)));
            }
            void Boundary()
            {
                foreach(var x in starts[pos])p.Add(new XElement(w+"commentRangeStart",new XAttribute(w+"id",x.Id)));
                foreach(var x in ends[pos])
                {
                    p.Add(new XElement(w+"commentRangeEnd",new XAttribute(w+"id",x.Id)));
                    p.Add(new XElement(w+"r",new XElement(w+"commentReference",new XAttribute(w+"id",x.Id))));
                }
                foreach(var x in removed[pos])
                {
                    int offset=0;
                    int sourceId=x.MoveId!=null?BeginMove(x,"moveFrom"):-1;
                    bool first=true;
                    foreach(var line in x.Text.Split('\n'))
                    {
                        if(!first)
                        {
                            var next=new XElement(w+"p",p.Element(w+"pPr"));
                            if(x.EarlierAuthor!=null)ParagraphMark(x.EarlierInsertion(),"ins");
                            ParagraphMark(x,"del");p.AddAfterSelf(next);p=next;
                        }
                        if(line.Length>0)
                        {
                            var deleted=new XElement(w+(x.MoveId==null?"del":"moveFrom"),Stamp(x,serial++),RemovedRuns(x,offset,line));
                            p.Add(x.EarlierAuthor==null?deleted:new XElement(w+"ins",Stamp(x.EarlierInsertion(),serial++),deleted));
                        }
                        first=false;
                        offset+=line.Length+1;
                    }
                    if(sourceId>=0)EndMove(sourceId,"moveFrom");
                }
            }
            foreach(var run in runs)
            {
                string value=RunText(run);
                var link=run.Parent;
                if(value.Length==0){AppendRun(run,link);continue;}
                for(int i=0;i<value.Length;)
                {
                    Boundary();
                    int j=i+1;
                    while(j<value.Length && !cuts.Contains(pos+j-i))j++;
                    var part=i==0 && j==value.Length?run:new XElement(w+"r",run.Element(w+"rPr"),Tokens(value[i..j]));
                    while(formatIndex<formats.Length && formats[formatIndex].End<=pos)formatIndex++;
                    if(formatIndex<formats.Length && formats[formatIndex].Start<=pos)
                        MarkFormatting(part,formats[formatIndex],pos,serial++);
                    var x=Insertion();
                    if(x?.MoveId!=null && pos==x.Start)destinationId=BeginMove(x,"moveTo");
                    AppendRun(x==null?part:new XElement(w+(x.MoveId==null?"ins":"moveTo"),Stamp(x,serial++),part),link);
                    pos+=j-i;i=j;
                    if(x?.MoveId!=null && pos==x.End)EndMove(destinationId,"moveTo");
                }
            }
            Boundary();
            if(pos<text.Length && Insertion() is {} mark)ParagraphMark(mark,"ins");
            pos++;
        }
        main.Document!.Body=new W.Body(xml.ToString(SaveOptions.DisableFormatting));
    }

}
