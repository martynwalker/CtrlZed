using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

// No WPF objects in the review history. Sizes use device-independent pixels,
// colours use #RRGGBB or #AARRGGBB, and offsets count UTF-16 manuscript units.
internal sealed record ReviewStyle(string Font="Calibri",double Size=16,
    bool Bold=false,bool Italic=false,bool Underline=false,bool Strike=false,
    string Colour="#000000",string? Background=null,int Baseline=0);
internal sealed record ReviewSpan(int Start,int Length,ReviewStyle Style);

internal static class ReviewFormatting
{
    static string Hex(Color c)=>c==Colors.Black?"#000000":c.A==255
        ?$"#{c.R:X2}{c.G:X2}{c.B:X2}":$"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    internal static ReviewStyle Style(Run run)
    {
        bool underline=false,strike=false;
        string? background=null;
        int baseline=0;
        // A Span can paint a highlight or underline over all its children.
        // Paragraph shading belongs to the layout, not the deleted passage.
        for(Inline? inline=run;inline!=null;inline=inline.Parent as Inline)
        {
            if(inline.TextDecorations is { } marks)
                foreach(var mark in marks)
                {
                    underline|=mark.Location==TextDecorationLocation.Underline;
                    strike|=mark.Location==TextDecorationLocation.Strikethrough;
                }
            if(background==null && inline.Background is SolidColorBrush b && b.Color.A>0)
                background=Hex(b.Color);
            if(baseline==0)baseline=inline.BaselineAlignment switch
            {
                BaselineAlignment.Subscript=>-1,BaselineAlignment.Superscript=>1,_=>0
            };
        }
        var family=run.FontFamily?.Source;
        return new(string.IsNullOrWhiteSpace(family)?"Calibri":family,run.FontSize,
            run.FontWeight.ToOpenTypeWeight()>=600,run.FontStyle==FontStyles.Italic,
            underline,strike,run.Foreground is SolidColorBrush colour?Hex(colour.Color):"#000000",
            background,baseline);
    }

    static void Add(List<ReviewSpan> spans,int start,int length,ReviewStyle style)
    {
        if(length<=0)return;
        if(spans.Count!=0 && spans[^1] is {} last && last.Start+last.Length==start && last.Style==style)
            spans[^1]=last with {Length=last.Length+length};
        else spans.Add(new(start,length,style));
    }

    internal static ReviewSpan[] Capture(FlowDocument doc,ManuscriptMap map)
    {
        // Iterate the existing map once. Field displays and structural characters
        // have manuscript coordinates but cannot be formatted like ordinary text.
        var spans=new List<ReviewSpan>();
        foreach(var piece in map.Pieces)
            if(piece.Run && piece.Length>0 && piece.A.Parent is Run run)
                Add(spans,piece.Start,piece.Length,Style(run));
        return spans.ToArray();
    }

    internal static ReviewSpan[] Slice(ReviewSpan[] source,int start,int length)
    {
        if(length<=0 || source.Length==0)return Array.Empty<ReviewSpan>();
        int lo=0,hi=source.Length;
        while(lo<hi)
        {
            int mid=lo+(hi-lo)/2;
            if(source[mid].Start+source[mid].Length<=start)lo=mid+1;else hi=mid;
        }
        var result=new List<ReviewSpan>();
        int end=checked(start+length);
        for(int i=lo;i<source.Length && source[i].Start<end;i++)
        {
            var s=source[i];
            int left=Math.Max(s.Start,start),right=Math.Min(end,s.Start+s.Length);
            Add(result,left-start,right-left,s.Style);
        }
        return result.ToArray();
    }

    internal static ReviewSpan[] Join(ReviewSpan[] left,int leftLength,ReviewSpan[] right)
    {
        if(right.Length==0)return left;
        var result=new List<ReviewSpan>(left);
        foreach(var s in right)Add(result,checked(leftLength+s.Start),s.Length,s.Style);
        return result.ToArray();
    }

    // Split only at actual changes of character style, never per character.
    readonly record struct Segment(int Start,int End,ReviewStyle Before,ReviewStyle After,ReviewEntry? Owner);
    static IEnumerable<Segment> Pairs(ReviewSpan[] before,ReviewSpan[] after,ReviewEntry? owner=null)
    {
        int offset=owner?.Start??0;
        for(int i=0,j=0;i<before.Length && j<after.Length;)
        {
            var a=before[i];var b=after[j];
            int start=Math.Max(a.Start,b.Start),end=Math.Min(a.Start+a.Length,b.Start+b.Length);
            if(start<end)yield return new(offset+start,offset+end,a.Style,b.Style,owner);
            if(a.Start+a.Length<=end)i++;
            if(b.Start+b.Length<=end)j++;
        }
    }
    static IEnumerable<Segment> Prior(IEnumerable<ReviewEntry> entries)=>
        entries.Where(e=>e.Kind==ReviewKind.Format).OrderBy(e=>e.Start).SelectMany(e=>Pairs(e.Before,e.After,e));

    // Union of old formatting revisions and this edit. Each side is sorted and
    // non-overlapping. Gaps in one side must not swallow revisions on the other.
    static IEnumerable<(int Start,int End,Segment? Old,Segment? Edit)> Overlay(
        IEnumerable<Segment> previous,IEnumerable<Segment> edits)
    {
        using var a=previous.GetEnumerator();
        using var b=edits.GetEnumerator();
        bool hasOld=a.MoveNext(),hasEdit=b.MoveNext();
        int pos=0;
        while(hasOld || hasEdit)
        {
            int older=hasOld?a.Current.Start:int.MaxValue,newer=hasEdit?b.Current.Start:int.MaxValue;
            pos=Math.Max(pos,Math.Min(older,newer));
            bool old=older<=pos,edit=newer<=pos;
            int end=Math.Min(old?a.Current.End:older,edit?b.Current.End:newer);
            yield return (pos,end,old?a.Current:null,edit?b.Current:null);
            if(old && end==a.Current.End)hasOld=a.MoveNext();
            if(edit && end==b.Current.End)hasEdit=b.MoveNext();
            pos=end;
        }
    }

    // If a pending formatting change is then deleted, rejecting the deletion
    // must put the original formatting back rather than silently accepting it.
    internal static ReviewSpan[] Original(ReviewSpan[] styles,IEnumerable<ReviewEntry> entries)
    {
        if(!entries.Any(e=>e.Kind==ReviewKind.Format))return styles;
        var result=new List<ReviewSpan>();
        foreach(var (start,end,old,current) in Overlay(Prior(entries),Pairs(styles,styles)))
            Add(result,start,end-start,old?.Before??current!.Value.After);
        return result.ToArray();
    }

    // Changes made with tracking switched off are final, even when they affect
    // a passage with an earlier pending change to a different property.
    static ReviewStyle Untracked(ReviewStyle original,ReviewStyle before,ReviewStyle after)=>new(
        before.Font==after.Font?original.Font:after.Font,
        before.Size==after.Size?original.Size:after.Size,
        before.Bold==after.Bold?original.Bold:after.Bold,
        before.Italic==after.Italic?original.Italic:after.Italic,
        before.Underline==after.Underline?original.Underline:after.Underline,
        before.Strike==after.Strike?original.Strike:after.Strike,
        before.Colour==after.Colour?original.Colour:after.Colour,
        before.Background==after.Background?original.Background:after.Background,
        before.Baseline==after.Baseline?original.Baseline:after.Baseline);

    internal static void Track(ManuscriptReview state,string text,ReviewSpan[] before,ReviewSpan[] after,string author)
    {
        if(!state.Tracking && !state.Entries.Any(x=>x.Kind==ReviewKind.Format))return;
        var edits=Pairs(before,after).Where(s=>s.Before!=s.After).ToArray();
        if(edits.Length==0)return;

        // Retain the first baseline on overlap. A change followed by its exact
        // inverse disappears. Split proposals preserve their reviewer and date.
        var result=state.Entries.Where(e=>e.Kind!=ReviewKind.Format).ToList();
        var used=new HashSet<string>(StringComparer.Ordinal);
        var now=DateTime.UtcNow;
        var left=new List<ReviewSpan>();var right=new List<ReviewSpan>();
        int first=0,last=0;
        ReviewEntry? source=null;
        void Flush()
        {
            if(first==last)return;
            var item=new ReviewEntry(ReviewKind.Format,first,last,text[first..last],source?.Author??author,source?.Utc??now)
                {Before=left.ToArray(),After=right.ToArray()};
            if(source!=null && used.Add(source.Id))item=item with {Id=source.Id};
            result.Add(item);
            left.Clear();right.Clear();first=last;
        }
        foreach(var (start,end,prior,edit) in Overlay(Prior(state.Entries),edits))
        {
            if(!state.Tracking && prior==null)continue;
            var original=prior?.Before??edit!.Value.Before;
            var current=edit?.After??prior!.Value.After;
            var owner=prior?.Owner;
            if(edit is {} change)
            {
                if(state.Tracking)owner=null;
                else original=Untracked(original,change.Before,change.After);
                if(original==current)continue;
            }
            if(last!=start || !ReferenceEquals(source,owner))Flush();
            if(first==last){source=owner;first=start;}
            Add(left,start-first,end-start,original);Add(right,start-first,end-start,current);
            last=end;
        }
        Flush();
        state.Entries=result.OrderBy(e=>e.Start).ToList();
    }

    internal static void Apply(ManuscriptMap map,int offset,ReviewSpan[] spans)
    {
        if(spans.Length==0)return;
        // Resolve every range before applying the first property. WPF splits
        // and coalesces runs, invalidating the old map's symbol distances.
        var ranges=new List<(TextRange Range,ReviewStyle From,ReviewStyle To)>();
        int i=0;
        foreach(var p in map.Pieces)
        {
            if(!p.Run || p.Length==0 || p.A.Parent is not Run run)continue;
            while(i<spans.Length && offset+spans[i].Start+spans[i].Length<=p.Start)i++;
            if(i==spans.Length)break;
            if(offset+spans[i].Start>=p.Start+p.Length)continue;
            var current=Style(run);
            for(int j=i;j<spans.Length && offset+spans[j].Start<p.Start+p.Length;j++)
            {
                var s=spans[j];
                int a=Math.Max(p.Start,offset+s.Start),b=Math.Min(p.Start+p.Length,offset+s.Start+s.Length);
                if(a>=b || current==s.Style)continue;
                var from=p.A.GetPositionAtOffset(a-p.Start,LogicalDirection.Forward)!;
                var to=p.A.GetPositionAtOffset(b-p.Start,LogicalDirection.Backward)!;
                ranges.Add((new TextRange(from,to),current,s.Style));
            }
        }
        for(int j=ranges.Count-1;j>=0;j--)
        {
            var (range,from,to)=ranges[j];
            if(from.Font!=to.Font)range.ApplyPropertyValue(TextElement.FontFamilyProperty,new FontFamily(to.Font));
            if(from.Size!=to.Size)range.ApplyPropertyValue(TextElement.FontSizeProperty,to.Size);
            if(from.Bold!=to.Bold)range.ApplyPropertyValue(TextElement.FontWeightProperty,to.Bold?FontWeights.Bold:FontWeights.Normal);
            if(from.Italic!=to.Italic)range.ApplyPropertyValue(TextElement.FontStyleProperty,to.Italic?FontStyles.Italic:FontStyles.Normal);
            if(from.Colour!=to.Colour)range.ApplyPropertyValue(TextElement.ForegroundProperty,Brush(to.Colour));
            if(from.Background!=to.Background)range.ApplyPropertyValue(TextElement.BackgroundProperty,to.Background==null?null:Brush(to.Background));
            if(from.Underline!=to.Underline || from.Strike!=to.Strike)
            {
                var marks=new TextDecorationCollection();
                if(to.Underline)marks.Add(TextDecorations.Underline[0]);
                if(to.Strike)marks.Add(TextDecorations.Strikethrough[0]);
                range.ApplyPropertyValue(Inline.TextDecorationsProperty,marks.Count==0?null:marks);
            }
            if(from.Baseline!=to.Baseline)
                range.ApplyPropertyValue(Inline.BaselineAlignmentProperty,to.Baseline switch
                {
                    -1=>BaselineAlignment.Subscript,1=>BaselineAlignment.Superscript,_=>BaselineAlignment.Baseline
                });
        }
        static SolidColorBrush Brush(string hex)
        {
            var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();return brush;
        }
    }

    internal static string Describe(ReviewEntry x)
    {
        var descriptions=new List<string>();
        static string Vertical(int value)=>value switch {-1=>"subscript",1=>"superscript",_=>"normal"};
        void Change(string value){if(!descriptions.Contains(value))descriptions.Add(value);}
        foreach(var pair in Pairs(x.Before,x.After))
        {
            var a=pair.Before;var b=pair.After;
            if(a.Bold!=b.Bold)Change(b.Bold?"Bold on":"Bold off");
            if(a.Italic!=b.Italic)Change(b.Italic?"Italics on":"Italics off");
            if(a.Underline!=b.Underline)Change(b.Underline?"Underline on":"Underline off");
            if(a.Strike!=b.Strike)Change(b.Strike?"Strikethrough on":"Strikethrough off");
            if(a.Font!=b.Font)Change($"{a.Font} → {b.Font}");
            if(a.Size!=b.Size)Change($"{a.Size*.75:0.##} → {b.Size*.75:0.##} pt");
            if(a.Colour!=b.Colour)Change($"Text colour {a.Colour} → {b.Colour}");
            if(a.Background!=b.Background)Change($"Highlight {a.Background??"none"} → {b.Background??"none"}");
            if(a.Baseline!=b.Baseline)Change($"{Vertical(a.Baseline)} → {Vertical(b.Baseline)}");
            if(descriptions.Count>8)return string.Join(" · ",descriptions.Take(8))+" …";
        }
        return descriptions.Count==0?"Character formatting":string.Join(" · ",descriptions);
    }

    internal static void Check(ReviewEntry x)
    {
        static bool Colour(string s)=>s is {Length:7 or 9} && s[0]=='#' && s.Skip(1).All(Uri.IsHexDigit);
        static InvalidDataException Invalid()=>new("The saved character formatting does not match the review text. Keep the original file.");
        bool full=x.Kind==ReviewKind.Format;
        if(full && (x.Text.Length==0 || x.End-x.Start!=x.Text.Length))throw Invalid();
        void CheckSpans(ReviewSpan[] spans)
        {
            if(spans==null)throw Invalid();
            int end=0;
            foreach(var s in spans)
            {
                if(s==null || s.Start<end || (full && s.Start!=end) || s.Length<=0 || s.Length>x.Text.Length-s.Start ||
                    s.Style is not {} style || string.IsNullOrWhiteSpace(style.Font) || style.Font.Length>1024 ||
                    style.Font.Any(char.IsControl) || !double.IsFinite(style.Size) || style.Size<=0 || style.Size>35791 ||
                    !Colour(style.Colour) || (style.Background!=null && !Colour(style.Background)) ||
                    style.Baseline is <-1 or >1)throw Invalid();
                end=s.Start+s.Length;
            }
            if(full && end!=x.Text.Length)throw Invalid();
        }
        CheckSpans(x.Before);CheckSpans(x.After);
    }
}
