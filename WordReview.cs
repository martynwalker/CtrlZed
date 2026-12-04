using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Documents;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using W=DocumentFormat.OpenXml.Wordprocessing;
using W15=DocumentFormat.OpenXml.Office2013.Word;

namespace CtrlZed;

internal static class WordReview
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
    static InvalidDataException Unsupported()=>new("This document contains revisions or comment threads that CtrlZed cannot safely reproduce. Keep the original and use Word to prepare a copy with those items resolved.");
    internal static Input Read(MainDocumentPart main)
    {
        var toggle=main.DocumentSettingsPart?.Settings?.GetFirstChild<W.TrackRevisions>();
        var state=new ManuscriptReview{Tracking=toggle!=null && (toggle.Val?.Value??true)};
        var body=main.Document!.Body!;
        var notes=main.WordprocessingCommentsPart?.Comments;
        if(notes==null && !body.Descendants().Any(e=>e.LocalName is "ins" or "del" or "moveFrom" or "moveTo" or "commentReference" || e.LocalName.EndsWith("Change",StringComparison.Ordinal)))
            return new(state,null);
        var xml=XElement.Parse(body.OuterXml,LoadOptions.PreserveWhitespace);
        if(xml.Descendants().Any(e=>e.Name.Namespace==w && (e.Name.LocalName.StartsWith("move",StringComparison.Ordinal) ||
            e.Name.LocalName.EndsWith("Change",StringComparison.Ordinal) || e.Name.LocalName is "cellIns" or "cellDel" or "cellMerge")))throw Unsupported();
        var done=new HashSet<string>();
        if(main.WordprocessingCommentsExPart?.CommentsEx is {} extra)
            foreach(var ext in XElement.Parse(extra.OuterXml).Elements(w15+"commentEx"))
            {
                if(ext.Attribute(w15+"paraIdParent")!=null)throw Unsupported();
                if(On((string?)ext.Attribute(w15+"done")??"0"))done.Add((string?)ext.Attribute(w15+"paraId")??"");
            }
        var starts=new Dictionary<string,int>();var ends=new Dictionary<string,int>();var refs=new Dictionary<string,int>();
        var final=new StringBuilder();
        void Revision(XElement e,ReviewKind kind,string text)
        {
            if(text.Length==0)return;
            int pos=final.Length;
            if(kind==ReviewKind.Insert)final.Append(text);
            state.Entries.Add(new(kind,pos,final.Length,text,Author(e),Date(e)));
        }
        void Visit(XElement el)
        {
            if(el.Name==w+"pPr")return;
            if(el.Name==w+"commentRangeStart")starts[Id(el)]=final.Length;
            else if(el.Name==w+"commentRangeEnd")ends[Id(el)]=final.Length;
            else if(el.Name==w+"commentReference")refs[Id(el)]=final.Length;
            else if(el.Name==w+"ins" || el.Name==w+"del")
            {
                if(el.Elements().Any(e=>e.Name!=w+"r") || el.Descendants(w+"drawing").Any())throw Unsupported();
                Revision(el,el.Name==w+"ins"?ReviewKind.Insert:ReviewKind.Delete,ParagraphText(el));
            }
            else if(el.Name==w+"r")
            {
                final.Append(RunText(el));
                foreach(var r in el.Elements(w+"commentReference"))refs[Id(r)]=final.Length;
            }
            else foreach(var child in el.Elements())Visit(child);
        }
        var paragraphs=xml.Descendants(w+"p").ToArray();
        for(int i=0;i<paragraphs.Length;i++)
        {
            var p=paragraphs[i];Visit(p);
            var mark=p.Element(w+"pPr")?.Element(w+"rPr");
            var del=mark?.Element(w+"del");var ins=mark?.Element(w+"ins");
            if(i+1==paragraphs.Length){if(del!=null || ins!=null)throw Unsupported();break;}
            if(del!=null)Revision(del,ReviewKind.Delete,"\n");
            else if(ins!=null)Revision(ins,ReviewKind.Insert,"\n");
            else final.Append('\n');
        }
        if(notes!=null)
            foreach(var note in XElement.Parse(notes.OuterXml,LoadOptions.PreserveWhitespace).Elements(w+"comment"))
            {
                string id=Id(note);
                if(!refs.ContainsKey(id) && !starts.ContainsKey(id))throw Unsupported();
                int start=starts.GetValueOrDefault(id,refs.GetValueOrDefault(id));
                int end=ends.GetValueOrDefault(id,start);
                var ps=note.Descendants(w+"p").ToArray();
                var value=string.Join("\n",ps.Select(ParagraphText)).Replace("\v","\n");
                var pid=(string?)ps.LastOrDefault()?.Attribute(w14+"paraId")??"";
                state.Entries.Add(new ReviewEntry(ReviewKind.Comment,start,end,value,Author(note),Date(note)){Resolved=done.Contains(pid)});
            }
        // The editor presents the final text. The review window owns removed text.
        foreach(var p in paragraphs.Reverse())
        {
            if(p.Element(w+"pPr")?.Element(w+"rPr")?.Element(w+"del")==null)continue;
            var next=p.ElementsAfterSelf().FirstOrDefault();
            if(next?.Name!=w+"p")throw Unsupported();
            p.Add(next.Elements().Where(e=>e.Name!=w+"pPr").ToArray());next.Remove();
        }
        foreach(var e in xml.Descendants(w+"del").ToArray())e.Remove();
        foreach(var e in xml.Descendants(w+"ins").ToArray())e.ReplaceWith(e.Elements().ToArray());
        main.Document!.Body=new W.Body(xml.ToString(SaveOptions.DisableFormatting));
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
        var notes=state.Entries.Where(x=>x.Kind==ReviewKind.Comment).ToArray();
        if(notes.Length>0)WriteComments(main,notes);
        var ids=notes.Select((x,i)=>(x,i)).ToDictionary(t=>t.x,t=>t.i);
        var inserts=state.Entries.Where(x=>x.Kind==ReviewKind.Insert).OrderBy(x=>x.Start).ToArray();
        var removed=state.Entries.Where(x=>x.Kind==ReviewKind.Delete).ToLookup(x=>x.Start);
        var starts=notes.ToLookup(x=>x.Start);var ends=notes.ToLookup(x=>x.End);
        var cuts=state.Entries.SelectMany(x=>new[]{x.Start,x.End}).ToHashSet();
        int pos=0,serial=notes.Length,insIndex=0;
        ReviewEntry? Insertion()
        {
            while(insIndex<inserts.Length && inserts[insIndex].End<=pos)insIndex++;
            return insIndex<inserts.Length && inserts[insIndex].Start<=pos?inserts[insIndex]:null;
        }
        foreach(var original in ps)
        {
            var p=original;
            var runs=p.Elements(w+"r").ToArray();
            foreach(var run in runs)run.Remove();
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
                foreach(var x in starts[pos])p.Add(new XElement(w+"commentRangeStart",new XAttribute(w+"id",ids[x])));
                foreach(var x in ends[pos])
                {
                    p.Add(new XElement(w+"commentRangeEnd",new XAttribute(w+"id",ids[x])));
                    p.Add(new XElement(w+"r",new XElement(w+"commentReference",new XAttribute(w+"id",ids[x]))));
                }
                foreach(var x in removed[pos])
                {
                    bool first=true;
                    foreach(var line in x.Text.Split('\n'))
                    {
                        if(!first)
                        {
                            var next=new XElement(w+"p",p.Element(w+"pPr"));
                            ParagraphMark(x,"del");p.AddAfterSelf(next);p=next;
                        }
                        if(line.Length>0)p.Add(new XElement(w+"del",Stamp(x,serial++),new XElement(w+"r",Tokens(line,true))));
                        first=false;
                    }
                }
            }
            foreach(var run in runs)
            {
                string value=RunText(run);
                if(value.Length==0){p.Add(run);continue;}
                for(int i=0;i<value.Length;)
                {
                    Boundary();
                    int j=i+1;
                    while(j<value.Length && !cuts.Contains(pos+j-i))j++;
                    var part=i==0 && j==value.Length?run:new XElement(w+"r",run.Element(w+"rPr"),Tokens(value[i..j]));
                    var x=Insertion();
                    p.Add(x==null?part:new XElement(w+"ins",Stamp(x,serial++),part));
                    pos+=j-i;i=j;
                }
            }
            Boundary();
            if(pos<text.Length && Insertion() is {} mark)ParagraphMark(mark,"ins");
            pos++;
        }
        main.Document!.Body=new W.Body(xml.ToString(SaveOptions.DisableFormatting));
    }
    static void WriteComments(MainDocumentPart main,ReviewEntry[] notes)
    {
        var comments=new XElement(w+"comments",new XAttribute(XNamespace.Xmlns+"w",w),
            new XAttribute(XNamespace.Xmlns+"w14",w14),new XAttribute(XNamespace.Xmlns+"mc",mc),new XAttribute(mc+"Ignorable","w14"));
        var extra=new XElement(w15+"commentsEx",new XAttribute(XNamespace.Xmlns+"w15",w15));
        int serial=1;
        for(int i=0;i<notes.Length;i++)
        {
            var x=notes[i];var note=new XElement(w+"comment",Stamp(x,i));comments.Add(note);
            string pid="";
            foreach(var line in x.Text.ReplaceLineEndings("\n").Split('\n'))
            {
                pid=(serial++).ToString("X8",CultureInfo.InvariantCulture);
                note.Add(new XElement(w+"p",new XAttribute(w14+"paraId",pid),new XElement(w+"r",Tokens(line))));
            }
            extra.Add(new XElement(w15+"commentEx",new XAttribute(w15+"paraId",pid),new XAttribute(w15+"done",x.Resolved?"1":"0")));
        }
        var part=main.AddNewPart<WordprocessingCommentsPart>();
        part.Comments=new W.Comments(comments.ToString(SaveOptions.DisableFormatting));part.Comments.Save();
        var extension=main.AddNewPart<WordprocessingCommentsExPart>();
        extension.CommentsEx=new W15.CommentsEx(extra.ToString(SaveOptions.DisableFormatting));extension.CommentsEx.Save();
    }
}
