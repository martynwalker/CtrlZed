using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Documents;

namespace CtrlZed;

// Coordinates refer to the final manuscript. A paragraph boundary occupies one
// character, as does an image or soft break. WPF formatting boundaries occupy none.
internal sealed class ManuscriptMap
{
    readonly List<(int Start,int Length,TextPointer A,TextPointer B,bool Run)> pieces=new();
    internal IEnumerable<(int Start,int Length,TextPointer A,TextPointer B,bool Run)> Pieces=>pieces;
    public string Text {get;}
    public ManuscriptMap(FlowDocument doc)
    {
        var text=new StringBuilder();
        TextPointer? last=null;
        void Add(string value,TextPointer a,TextPointer b,bool run=false)
        {
            pieces.Add((text.Length,value.Length,a,b,run));
            text.Append(value);
        }
        void Visit(InlineCollection children)
        {
            foreach(var child in children)
                switch(child)
                {
                    // A displayed field can be wider or shorter than its stored code.
                    // Keep the code as the review coordinate and select the whole value.
                    case Run r when r.Tag is string tag && tag.StartsWith(MainWindow.FieldTagPrefix,StringComparison.Ordinal):
                        Add(tag[MainWindow.FieldTagPrefix.Length..],r.ContentStart,r.ContentEnd);break;
                    case Run r: Add(r.Text,r.ContentStart,r.ContentEnd,true);break;
                    case Span s: Visit(s.Inlines);break;
                    case LineBreak b: Add("\v",b.ElementStart,b.ElementEnd);break;
                    case InlineUIContainer u: Add("\ufffc",u.ElementStart,u.ElementEnd);break;
                }
        }
        foreach(var p in DocxInterop.StyleParagraphs(doc.Blocks))
        {
            if(last!=null)Add("\n",last,p.ContentStart);
            Add("",p.ContentStart,p.ContentStart);
            Visit(p.Inlines);
            last=p.ContentEnd;
        }
        if(last==null)Add("",doc.ContentStart,doc.ContentStart);
        Text=text.ToString();
    }
    public int Offset(TextPointer p)
    {
        foreach(var s in pieces)
        {
            if(p.CompareTo(s.A)<=0)return s.Start;
            if(p.CompareTo(s.B)<0)return s.Start+(s.Run?s.A.GetOffsetToPosition(p):0);
        }
        return Text.Length;
    }
    public TextPointer At(int offset,bool end=false)
    {
        if(offset<0 || offset>Text.Length)throw new InvalidDataException("Review position outside the manuscript.");
        foreach(var s in pieces)
        {
            if(offset>s.Start+s.Length || (!end && offset==s.Start+s.Length))continue;
            if(offset==s.Start)return s.A;
            if(offset==s.Start+s.Length)return s.B;
            if(!s.Run)return end?s.B:s.A;
            return s.A.GetPositionAtOffset(offset-s.Start)!;
        }
        return pieces[^1].B;
    }
}

internal enum ReviewKind { Comment, Insert, Delete, Format }
internal sealed record ReviewEntry(ReviewKind Kind,int Start,int End,string Text,string Author,DateTime Utc)
{
    public string Id {get;init;}=Guid.NewGuid().ToString("N");
    public bool Resolved {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Picture70 {get;init;}
    public string NoteStyle {get;init;}="";
    public ReviewReply[] Replies {get;init;}=Array.Empty<ReviewReply>();
    public ReviewSpan[] Before {get;init;}=Array.Empty<ReviewSpan>();
    public ReviewSpan[] After {get;init;}=Array.Empty<ReviewSpan>();
    // The source and destination share an identity, including across a CZD save.
    public string? MoveId {get;init;}
    // Word can record one reviewer deleting a second reviewer's pending insertion.
    public string? EarlierAuthor {get;init;}
    public DateTime EarlierUtc {get;init;}
    public ReviewEntry EarlierInsertion()=>new(ReviewKind.Insert,Start,Start+Text.Length,Text,EarlierAuthor!,EarlierUtc);
    public override string ToString()
    {
        var label=Kind switch
        {
            ReviewKind.Insert=>MoveId==null?"Inserted":"Moved to",
            ReviewKind.Delete when MoveId!=null=>"Moved from",
            ReviewKind.Delete=>EarlierAuthor==null?"Deleted":"Deleted insertion",
            ReviewKind.Format=>"Formatting",
            _=>Resolved?"Resolved":"Comment"
        };
        if(Replies.Length!=0)label+=Replies.Length==1?" · 1 reply":$" · {Replies.Length} replies";
        var line=Text.Replace("\r","").Replace("\n"," ¶ ").Replace("\v"," ↵ ");
        return $"{label}   ·   {Author}    {(line.Length>110?line[..110]+"…":line)}";
    }
}

internal sealed class ManuscriptReview
{
    static readonly ConditionalWeakTable<FlowDocument,ManuscriptReview> states=new();
    public static ManuscriptReview For(FlowDocument d)=>states.GetValue(d,_=>new());
    public static void Set(FlowDocument d,ManuscriptReview value){states.Remove(d);states.Add(d,value);}
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ImportNotice {get;set;}
    public bool Tracking {get;set;}
    public List<ReviewEntry> Entries {get;set;}=new();
    public bool Active=>Tracking || Entries.Count!=0;
    public ManuscriptReview Copy()=>new(){Tracking=Tracking,Entries=Entries.ToList(),ImportNotice=ImportNotice};
    public void Check(string text)
    {
        if(Entries==null || Entries.Any(x=>x==null || !Enum.IsDefined(x.Kind) || x.Text==null ||
            string.IsNullOrWhiteSpace(x.Id) || x.Author==null || x.Replies==null || x.Before==null || x.After==null ||
            x.Start<0 || x.End<x.Start || x.End>text.Length ||
            (x.Kind==ReviewKind.Delete && x.Start!=x.End) ||
            ((x.Kind is ReviewKind.Insert or ReviewKind.Format) && (x.Start==x.End || text[x.Start..x.End]!=x.Text))))
            throw new InvalidDataException("Review marks do not match the manuscript. Keep the original file.");
        var unique=new HashSet<string>();
        foreach(var x in Entries)
        {
            if(!unique.Add(x.Id))throw new InvalidDataException("Duplicate review mark.");
            ReviewThreads.Check(x);
            ReviewFormatting.Check(x);
        }
        foreach(var kind in new[]{ReviewKind.Insert,ReviewKind.Format})
        {
            int end=0;
            foreach(var x in Entries.Where(x=>x.Kind==kind).OrderBy(x=>x.Start))
            {
                if(x.Start<end)throw new InvalidDataException("Overlapping revisions of the same kind cannot be exchanged safely.");
                end=x.End;
            }
        }
        foreach(var pair in Entries.Where(x=>x.MoveId!=null).GroupBy(x=>x.MoveId))
            if(string.IsNullOrWhiteSpace(pair.Key) || pair.Count()!=2 || !IsMove(pair))
                throw new InvalidDataException("The two ends of a tracked move do not match. Keep the original document.");
    }

    static bool IsMove(IEnumerable<ReviewEntry> pair)
    {
        var from=pair.FirstOrDefault(x=>x.Kind==ReviewKind.Delete);
        var to=pair.FirstOrDefault(x=>x.Kind==ReviewKind.Insert);
        return from!=null && to!=null && from.Text==to.Text && from.EarlierAuthor==null &&
            (from.Start<=to.Start || from.Start>=to.End);
    }

    public void Edit(string before,string after,int hint,string author,bool record,ReviewSpan[]? styles=null)
    {
        if(before==after)return;
        int i=0,old=before.Length,next=after.Length;
        // Prefer the actual edit position when repeated letters admit multiple matches.
        while(i<hint && i<old && i<next && before[i]==after[i])i++;
        while(old>i && next>i && before[old-1]==after[next-1]){old--;next--;}
        while(i<old && i<next && before[i]==after[i])i++;
        if(i>0 && i<before.Length && char.IsLowSurrogate(before[i]))i--;
        if(old<before.Length && char.IsLowSurrogate(before[old])){old++;next++;}
        Splice(before,after,i,old,next,author,record,styles);
    }

    internal void Splice(string before,string after,int a,int b,int c,string author,bool record,ReviewSpan[]? styles=null,bool separate=false)
    {
        int delta=c-b;
        int Move(int x,bool right)=>x<a?x:x>b?x+delta:x==b && b>a?c:right?c:a;
        var now=DateTime.UtcNow;
        var result=new List<ReviewEntry>();
        int cursor=a;
        // If an edited passage was also reformatted, Reject all must restore its
        // original appearance, including when only part of the passage was cut.
        var original=record && b>a && styles!=null ? ReviewFormatting.Original(styles,Entries) : Array.Empty<ReviewSpan>();
        void Deleted(int until)
        {
            if(record && until>cursor)
            {
                for(int start=cursor;start<until;)
                {
                    if(before[start]=='\ufffc'){start++;continue;}
                    int stop=start+1;
                    while(stop<until && before[stop]!='\ufffc')stop++;
                    result.Add(new ReviewEntry(ReviewKind.Delete,a,a,before[start..stop],author,now)
                        {Before=ReviewFormatting.Slice(original,start,stop-start)});
                    start=stop;
                }
            }
        }
        // Deleting previously proposed text cancels that proposal. Only original
        // text becomes a pending deletion. Preserve both sides of split proposals.
        foreach(var x in Entries.OrderBy(x=>x.Start))
        {
            if(x.Kind==ReviewKind.Comment)
            {
                int left=x.Start==a && b>a?a:Move(x.Start,true);
                result.Add(x with {Start=left,End=Math.Max(left,Move(x.End,false))});
            }
            else if(x.Kind==ReviewKind.Delete)
            {
                if(x.Start>a && x.Start<=b){Deleted(x.Start);cursor=Math.Max(cursor,x.Start);}
                int pos=x.Start<=a?x.Start:x.Start<=b?a:x.Start+delta;
                result.Add(x with {Start=pos,End=pos});
            }
            else if(x.Kind==ReviewKind.Format)
            {
                // Formatting describes existing characters, never the text inserted
                // between them. Retain each unaffected portion with relative spans.
                if(x.End<=a){result.Add(x);continue;}
                if(x.Start>=b){result.Add(x with {Start=x.Start+delta,End=x.End+delta});continue;}
                void Keep(int start,int end,int shift,bool split)
                {
                    if(start>=end)return;
                    result.Add(x with {Start=start+shift,End=end+shift,Text=before[start..end],
                        Id=split?Guid.NewGuid().ToString("N"):x.Id,
                        Before=ReviewFormatting.Slice(x.Before,start-x.Start,end-start),
                        After=ReviewFormatting.Slice(x.After,start-x.Start,end-start)});
                }
                Keep(x.Start,a,0,false);
                Keep(b,x.End,delta,x.Start<a);
            }
            else
            {
                if(x.Start<b && x.End>a){Deleted(Math.Min(x.Start,b));cursor=Math.Max(cursor,Math.Min(b,x.End));}
                int left=Math.Min(a,x.End),right=Math.Max(b,x.Start);
                if(left>x.Start)result.Add(x with {End=left,Text=before[x.Start..left]});
                if(right<x.End)result.Add(x with {Start=right+delta,End=x.End+delta,Text=before[right..x.End],
                    Id=left>x.Start?Guid.NewGuid().ToString("N"):x.Id});
            }
        }
        Deleted(b);
        if(record)
        {
            for(int i=a;i<c;)
            {
                if(after[i]=='\ufffc'){i++;continue;}
                int j=i+1;
                while(j<c && after[j]!='\ufffc')j++;
                result.Add(new(ReviewKind.Insert,i,j,after[i..j],author,now));
                i=j;
            }
        }
        // Once a destination has been edited, its surviving text and the source
        // remain independent proposals. Never link an unrelated later paste.
        var unpaired=result.Where(x=>x.MoveId!=null).GroupBy(x=>x.MoveId)
            .Where(g=>g.Count()!=2 || !IsMove(g)).Select(g=>g.Key).ToHashSet();
        Entries=new();
        foreach(var item in result.OrderBy(x=>x.Start).ThenBy(x=>x.Kind==ReviewKind.Insert?1:0))
        {
            var x=item.MoveId!=null && unpaired.Contains(item.MoveId)?item with {MoveId=null}:item;
            var p=Entries.LastOrDefault();
            if(record && !separate && p!=null && p.MoveId==null && x.MoveId==null &&
               p.EarlierAuthor==null && x.EarlierAuthor==null && p.Kind==x.Kind &&
               (x.Kind is ReviewKind.Insert or ReviewKind.Delete) && p.Author==x.Author &&
               p.End==x.Start && Math.Abs((p.Utc-x.Utc).TotalSeconds)<60)
                Entries[^1]=p with {End=x.End,Text=p.Text+x.Text,
                    Before=ReviewFormatting.Join(p.Before,p.Text.Length,x.Before)};
            else Entries.Add(x);
        }
    }
}
