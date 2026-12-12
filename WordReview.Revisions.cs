using System.IO;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;

namespace CtrlZed;

internal static partial class WordReview
{
    sealed record WordMove(string Id);
    sealed record WordFormatting(XElement Stamp,ReviewStyle Before,ReviewStyle After);
    static string? ParagraphStyle(XElement run)=>
        (string?)run.Ancestors(w+"p").FirstOrDefault()?.Element(w+"pPr")?.Element(w+"pStyle")?.Attribute(w+"val");

    // Pair the two locations by name. The IDs match a range start to its own
    // end, *not* a moveFrom to its moveTo. Give each pair a safe native ID.
    static void ReadMoves(XElement body)
    {
        var names=new Dictionary<string,WordMove>();
        var locations=new HashSet<(string Name,string Kind)>();
        var markers=new List<XElement>();
        XElement? start=null;
        string kind="";
        WordMove? active=null;
        bool hasText=false;
        foreach(var e in body.Descendants())
        {
            if(e.Name.Namespace!=w)continue;
            var tag=e.Name.LocalName;
            if(tag is "moveFromRangeStart" or "moveToRangeStart")
            {
                var name=(string?)e.Attribute(w+"name");
                kind=tag=="moveFromRangeStart"?"moveFrom":"moveTo";
                if(start!=null || e.Parent?.Name!=w+"p" || string.IsNullOrWhiteSpace(name) ||
                    Id(e)=="" || !locations.Add((name,kind)))
                    throw Unsupported("overlapping or unnamed moves");
                if(!names.TryGetValue(name,out active))names[name]=active=new WordMove(Guid.NewGuid().ToString("N"));
                start=e;markers.Add(e);hasText=false;
            }
            else if(tag is "moveFromRangeEnd" or "moveToRangeEnd")
            {
                if(start==null || start.Parent!=e.Parent || tag!=kind+"RangeEnd" || Id(start)!=Id(e) || !hasText)
                    throw Unsupported("a move spanning paragraph marks or a broken move range");
                markers.Add(e);start=null;active=null;
            }
            else if(tag is "moveFrom" or "moveTo")
            {
                if(start==null || tag!=kind || e.Ancestors(w+"p").FirstOrDefault()!=start.Parent ||
                   e.Ancestors().Any(x=>x.Name==w+"ins" || x.Name==w+"del") ||
                   e.Descendants().Any(x=>x.Name==w+"ins" || x.Name==w+"del" || x.Name==w+"drawing" ||
                       x.Name==w+"fldChar" || x.Name==w+"instrText" || x.Name==w+"br" || x.Name==w+"cr"))
                    throw Unsupported("a structural move or a move containing further text revisions");
                // Some documents give the author or date on the range only.
                foreach(var key in new[]{w+"author",w+"date"})
                    if(e.Attribute(key)==null && start.Attribute(key) is {} source)
                        e.SetAttributeValue(key,source.Value);
                e.AddAnnotation(active!);
                e.Name=w+(tag=="moveFrom"?"del":"ins");
            }
            else if(start!=null && tag=="r" && RunText(e).Length!=0)
            {
                if(!e.Ancestors().Any(x=>x.Annotation<WordMove>()==active))
                    throw Unsupported("unmarked text inside a move range");
                hasText=true;
            }
        }
        if(start!=null || locations.Count!=2*names.Count)throw Unsupported("a move with a missing source or destination");
        foreach(var marker in markers)marker.Remove();
    }

    static bool UnsupportedRunProperty(XElement property)=>property.Name.Namespace!=w || property.Name.LocalName is not
        ("rFonts" or "b" or "i" or "u" or "strike" or "color" or "sz" or "shd" or "highlight" or "vertAlign" or "lang");

    static void ReadFormatting(MainDocumentPart main,XElement body,List<string> warnings)
    {
        // Remove earlier property trees before counting text changes, because
        // they can themselves contain obsolete paragraph revisions.
        int skipped=0;
        var changes=body.Descendants().Where(e=>e.Name.Namespace==w &&
            (e.Name.LocalName is "rPrChange" or "pPrChange" or "sectPrChange" or "tblPrChange" or "trPrChange" or "tcPrChange")).ToArray();
        foreach(var change in changes)
        {
            var props=change.Parent;
            var run=props?.Parent;
            var old=change.Element(w+"rPr");
            change.Remove();
            if(change.Name!=w+"rPrChange" || props?.Name!=w+"rPr" || run?.Name!=w+"r" || old==null ||
                !run.Ancestors(w+"p").Any() || run.Ancestors(w+"del").Any() || run.Ancestors(w+"moveFrom").Any() ||
                run.Elements().Any(t=>t.Name.Namespace!=w || t.Name.LocalName is not ("rPr" or "t" or "tab" or "noBreakHyphen" or "softHyphen")) ||
                RunText(run).Length==0)
            {
                skipped++;
                continue;
            }
            var style=ParagraphStyle(run);
            var before=DocxInterop.HistoricalStyle(main,style,old);
            var after=DocxInterop.HistoricalStyle(main,style,props);
            if(before==after || run.Annotation<WordFormatting>()!=null)
            {
                skipped++;
                continue;
            }
            run.AddAnnotation(new WordFormatting(change,before,after));
            if(old.Elements().Concat(props.Elements()).Any(UnsupportedRunProperty))
                warnings.Add("Some run properties are outside CtrlZed’s character formatting. Keep the Word original for their history.");
        }
        if(body.Descendants(w+"r").Any(r=>(r.Ancestors(w+"del").Any() || r.Ancestors(w+"moveFrom").Any()) &&
            (r.Ancestors(w+"hyperlink").Any() || r.Elements(w+"rPr").Elements().Any(UnsupportedRunProperty))))
            warnings.Add("Some removed text contains a link or additional formatting. Keep the original to restore those details.");
        if(skipped>0)warnings.Add($"Word records {skipped} additional formatting or layout change(s). CtrlZed uses the supported current formatting. Earlier formatting remains in the original.");
    }

    static XElement HistoricalProperties(ReviewStyle style)
    {
        static string Rgb(string colour)=>colour[^6..];
        XElement Flag(string key,bool flag)=>new(w+key,new XAttribute(w+"val",flag?"1":"0"));
        XElement Property(string key,object value)=>new(w+key,new XAttribute(w+"val",value));
        return new XElement(w+"rPr",
            new XElement(w+"rFonts",new XAttribute(w+"ascii",style.Font),new XAttribute(w+"hAnsi",style.Font)),
            Flag("b",style.Bold),Flag("i",style.Italic),Flag("strike",style.Strike),
            Property("color",Rgb(style.Colour)),Property("sz",(int)Math.Clamp(Math.Round(style.Size*1.5),1,3276)),
            Property("u",style.Underline?"single":"none"),
            style.Background==null?null:new XElement(w+"shd",new XAttribute(w+"val","clear"),new XAttribute(w+"fill",Rgb(style.Background))),
            Property("vertAlign",style.Baseline switch {-1=>"subscript",1=>"superscript",_=>"baseline"}));
    }

    static IEnumerable<XElement> RemovedRuns(ReviewEntry entry,int start,string line)
    {
        bool deleted=entry.MoveId==null;
        int i=0;
        foreach(var span in ReviewFormatting.Slice(entry.Before,start,line.Length))
        {
            if(i<span.Start)yield return new XElement(w+"r",Tokens(line[i..span.Start],deleted));
            i=span.Start+span.Length;
            yield return new XElement(w+"r",HistoricalProperties(span.Style),Tokens(line[span.Start..i],deleted));
        }
        if(i<line.Length)yield return new XElement(w+"r",Tokens(line[i..],deleted));
    }

    static void MarkFormatting(XElement run,ReviewEntry format,int position,int serial)
    {
        var span=format.Before.FirstOrDefault(s=>s.Start<=position-format.Start && position-format.Start<s.Start+s.Length);
        if(span==null)throw new InvalidDataException("Missing historical formatting. Save a CZD copy before exporting to Word.");
        var props=run.Element(w+"rPr");
        if(props==null){props=new XElement(w+"rPr");run.AddFirst(props);}
        props.Add(new XElement(w+"rPrChange",Stamp(format,serial),HistoricalProperties(span.Style)));
    }
}
