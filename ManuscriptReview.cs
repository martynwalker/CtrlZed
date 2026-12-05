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

internal enum ReviewKind { Comment, Insert, Delete }
internal sealed record ReviewEntry(ReviewKind Kind,int Start,int End,string Text,string Author,DateTime Utc)
{
    public string Id {get;init;}=Guid.NewGuid().ToString("N");
    public bool Resolved {get;init;}
    // Word can record one reviewer deleting a second reviewer's pending insertion.
    public string? EarlierAuthor {get;init;}
    public DateTime EarlierUtc {get;init;}
    public ReviewEntry EarlierInsertion()=>new(ReviewKind.Insert,Start,Start+Text.Length,Text,EarlierAuthor!,EarlierUtc);
    public override string ToString()
    {
        var label=Kind switch {ReviewKind.Insert=>"Inserted",ReviewKind.Delete=>EarlierAuthor==null?"Deleted":"Deleted insertion",_=>Resolved?"Resolved":"Comment"};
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
    public ManuscriptReview Copy()=>new(){Tracking=Tracking,Entries=Entries.ToList()};
    public void Check(string text)
    {
        if(Entries==null || Entries.Any(x=>x==null || !Enum.IsDefined(x.Kind) || x.Text==null ||
            x.Start<0 || x.End<x.Start || x.End>text.Length ||
            (x.Kind==ReviewKind.Delete && x.Start!=x.End) ||
            (x.Kind==ReviewKind.Insert && (x.Start==x.End || text[x.Start..x.End]!=x.Text))))
            throw new InvalidDataException("Review marks do not match the manuscript. Keep the original file.");
        int end=0;
        foreach(var x in Entries.Where(x=>x.Kind==ReviewKind.Insert).OrderBy(x=>x.Start))
        {
            if(x.Start<end)throw new InvalidDataException("Overlapping insertions cannot be exchanged safely.");
            end=x.End;
        }
    }

    public void Edit(string before,string after,int hint,string author,bool record)
    {
        if(before==after)return;
        int i=0,old=before.Length,next=after.Length;
        // Prefer the actual edit position when repeated letters admit multiple matches.
        while(i<hint && i<old && i<next && before[i]==after[i])i++;
        while(old>i && next>i && before[old-1]==after[next-1]){old--;next--;}
        while(i<old && i<next && before[i]==after[i])i++;
        if(i>0 && i<before.Length && char.IsLowSurrogate(before[i]))i--;
        if(old<before.Length && char.IsLowSurrogate(before[old])){old++;next++;}
        Splice(before,after,i,old,next,author,record);
    }

    internal void Splice(string before,string after,int a,int b,int c,string author,bool record)
    {
        int delta=c-b;
        int Move(int x,bool right)=>x<a?x:x>b?x+delta:x==b && b>a?c:right?c:a;
        var now=DateTime.UtcNow;
        var result=new List<ReviewEntry>();
        int cursor=a;
        void Deleted(int until)
        {
            if(record && until>cursor)
            {
                var lost=before[cursor..until].Replace("\ufffc","");
                if(lost.Length>0)result.Add(new(ReviewKind.Delete,a,a,lost,author,now));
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
        Entries=new();
        foreach(var x in result.OrderBy(x=>x.Start).ThenBy(x=>x.Kind==ReviewKind.Insert?1:0))
        {
            var p=Entries.LastOrDefault();
            if(record && p!=null && p.EarlierAuthor==null && x.EarlierAuthor==null && p.Kind==x.Kind && x.Kind!=ReviewKind.Comment && p.Author==x.Author &&
               p.End==x.Start && Math.Abs((p.Utc-x.Utc).TotalSeconds)<60)
                Entries[^1]=p with {End=x.End,Text=p.Text+x.Text};
            else Entries.Add(x);
        }
    }
}
