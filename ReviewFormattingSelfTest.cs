using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

internal static class ReviewFormattingSelfTest
{
    static void Expect(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("Review formatting: "+detail);
    }

    internal static void Run()
    {
        MixedRuns();
        Decorations();
        Overlap();
        UntrackedEdits();
        RepeatedEdits();
        Validate();
    }

    static void Decorations()
    {
        var doc=new FlowDocument(new Paragraph(new Run("H2O")));
        var map=new ManuscriptMap(doc);
        var original=ReviewFormatting.Capture(doc,map).Single();
        var sub=original.Style with {Baseline=-1,Strike=true,Underline=true};
        ReviewFormatting.Apply(map,1,new[]{new ReviewSpan(0,1,sub)});
        map=new ManuscriptMap(doc);
        var spans=ReviewFormatting.Capture(doc,map);
        Expect(spans.Length==3 && spans[1]==new ReviewSpan(1,1,sub),
            "Subscript, underline or strikethrough was not restored on one character.");
        ReviewFormatting.Apply(map,0,new[]{original});
        Expect(ReviewFormatting.Capture(doc,new ManuscriptMap(doc)).Single()==original,
            "Character decorations were not cleared.");
    }

    static void MixedRuns()
    {
        var p=new Paragraph(new Run("ab"){FontWeight=FontWeights.Bold,Foreground=Brushes.DarkBlue});
        p.Inlines.Add(new Run("cd"){FontStyle=FontStyles.Italic,FontSize=20,Background=Brushes.Yellow,
            TextDecorations=TextDecorations.Underline});
        p.Inlines.Add(new LineBreak());
        p.Inlines.Add(new Run("Today"){Tag=MainWindow.FieldTagPrefix+"{date}"});
        p.Inlines.Add(new Run("ef"));
        var source=new FlowDocument(p);
        var map=new ManuscriptMap(source);
        var before=ReviewFormatting.Capture(source,map);
        Expect(before.Length==3 && before[0].Style.Bold && before[0].Style.Colour=="#00008B" &&
            before[1].Style.Underline && before[1].Style.Background=="#FFFF00" && before[2].Start==11,
            "Mixed runs, line break or displayed field positions were incorrect.");

        // Restore a deleted passage inside a *single* run. Both edges of the
        // passage must leave the neighbouring text and formatting untouched.
        var restored=new FlowDocument(new Paragraph(new Run("!abcd?")));
        ReviewFormatting.Apply(new ManuscriptMap(restored),1,ReviewFormatting.Slice(before,0,4));
        var updated=new ManuscriptMap(restored);
        var styles=ReviewFormatting.Capture(restored,updated);
        Expect(updated.Text=="!abcd?" && ReviewFormatting.Slice(styles,1,4).SequenceEqual(before.Take(2)) &&
            !styles[0].Style.Bold && !styles[^1].Style.Italic && styles[^1].Style.Background==null,
            "Restoration lost formatting or changed a neighbour.");

        var state=new ManuscriptReview{Tracking=true};
        var normal=new FlowDocument(new Paragraph(new Run("!abcd?")));
        var original=ReviewFormatting.Capture(normal,new ManuscriptMap(normal));
        ReviewFormatting.Track(state,updated.Text,original,styles,"A");
        state.Check(updated.Text);
        var change=state.Entries.Single();
        Expect(change.Start==1 && change.Text=="abcd" && change.After.Length==2 &&
            ReviewFormatting.Describe(change).Contains("Bold"),"A mixed selection did not form a single revision.");
        ReviewFormatting.Apply(updated,change.Start,change.Before);
        Expect(ReviewFormatting.Capture(restored,new ManuscriptMap(restored)).SequenceEqual(original),
            "Rejecting mixed formatting did not restore the original style.");
    }

    static void Overlap()
    {
        const string text="abcdefgh";
        var normal=new ReviewStyle();
        var bold=normal with {Bold=true};
        var combined=bold with {Italic=true};
        ReviewSpan[] original={new(0,8,normal)};
        ReviewSpan[] first={new(0,8,bold)};
        ReviewSpan[] next={new(0,2,bold),new(2,4,combined),new(6,2,bold)};
        var state=new ManuscriptReview{Tracking=true};
        ReviewFormatting.Track(state,text,original,first,"Ann");
        var snapshot=state.Copy();
        ReviewFormatting.Track(state,text,first,next,"Bob");
        state.Check(text);
        Expect(state.Entries.Count==3 && state.Entries[1].Author=="Bob" &&
            state.Entries.Count(x=>x.Author=="Ann")==2 && snapshot.Entries.Single().Text==text &&
            ReviewFormatting.Original(next,state.Entries).SequenceEqual(original),
            "Overlapping changes lost their baseline or mutated the previous snapshot.");
        var reverted=state.Copy();
        ReviewFormatting.Track(reverted,text,next,original,"Bob");
        Expect(!reverted.Entries.Any(),"A complete formatting reversal left pending proposals.");

        state.Splice(text,"abgh",2,6,2,"Bob",true,next);
        state.Check("abgh");
        var deletion=state.Entries.Single(e=>e.Kind==ReviewKind.Delete);
        Expect(deletion.Text=="cdef" && deletion.Before.Single()==new ReviewSpan(0,4,normal),
            "A later deletion silently accepted earlier formatting.");
        var split=new ManuscriptReview{Tracking=true};
        ReviewFormatting.Track(split,text,original,first,"Ann");
        split.Splice(text,"abXcdefgh",2,2,3,"Bob",true,first);
        split.Check("abXcdefgh");
        Expect(split.Entries.Count(x=>x.Kind==ReviewKind.Format)==2 &&
            split.Entries.Single(x=>x.Kind==ReviewKind.Insert).Text=="X",
            "Inserting text inside a format proposal damaged its ranges.");
    }

    static void UntrackedEdits()
    {
        var plain=new ReviewStyle();
        var blue=plain with {Colour="#2244BB"};
        var state=new ManuscriptReview{Tracking=true};
        ReviewSpan[] Span(ReviewStyle style)=>new[]{new ReviewSpan(0,2,style)};
        ReviewFormatting.Track(state,"ab",Span(plain),Span(blue),"Ann");
        state.Tracking=false;
        ReviewFormatting.Track(state,"ab",Span(blue),Span(blue with {Bold=true}),"Bob");
        var pending=state.Entries.Single();
        Expect(pending.Author=="Ann" && pending.Before.Single().Style==(plain with {Bold=true}) &&
            pending.After.Single().Style==(blue with {Bold=true}),
            "Rejection would lose an unrelated untracked edit.");
    }

    static void RepeatedEdits()
    {
        // Independent, per-character reference for intervals split repeatedly
        // by different reviewers, including changes inside proposed text.
        const string text="a manuscript in progress";
        var state=new ManuscriptReview{Tracking=true};
        state.Entries.Add(new(ReviewKind.Insert,2,12,"manuscript","Pat",DateTime.UtcNow));
        var rng=new Random(406);
        var plain=new ReviewStyle();
        var original=Enumerable.Range(0,text.Length).Select(i=>plain with {Bold=i%3==0}).ToArray();
        var current=original.ToArray();
        ReviewSpan[] Pack(ReviewStyle[] values)
        {
            var result=new List<ReviewSpan>();
            for(int i=0,j;i<values.Length;i=j)
            {
                for(j=i+1;j<values.Length && values[i]==values[j];j++){}
                result.Add(new(i,j-i,values[i]));
            }
            return result.ToArray();
        }
        for(int pass=0;pass<60;pass++)
        {
            int a=rng.Next(text.Length),b=rng.Next(a+1,text.Length+1);
            var before=Pack(current);
            bool bold=rng.Next(2)==0;
            state.Tracking=rng.Next(3)!=0;
            for(int k=a;k<b;k++)
            {
                var style=current[k];
                current[k]=bold?style with {Bold=!style.Bold}:style with {Italic=!style.Italic};
                if(!state.Tracking)original[k]=bold?original[k] with {Bold=current[k].Bold}:
                    original[k] with {Italic=current[k].Italic};
            }
            var after=Pack(current);
            ReviewFormatting.Track(state,text,before,after,pass%2==0?"Sue":"Stan");
            state.Check(text);
            Expect(state.Entries.Count(e=>e.Kind==ReviewKind.Insert)==1 &&
                ReviewFormatting.Original(after,state.Entries).SequenceEqual(Pack(original)),
                "Successive changes lost the underlying styles or insertion.");
        }
    }

    static void Validate()
    {
        var entry=new ReviewEntry(ReviewKind.Format,0,2,"ab","A",DateTime.UtcNow);
        var style=new ReviewStyle();
        foreach(var bad in new[]{new ReviewSpan(0,1,style),new ReviewSpan(1,int.MaxValue,style),
            new ReviewSpan(0,2,style with {Size=double.NaN}),new ReviewSpan(0,2,style with {Colour="broken"})})
        {
            bool rejected=false;
            try{ReviewFormatting.Check(entry with {Before=new[]{bad},After=new[]{new ReviewSpan(0,2,style)}});}
            catch(InvalidDataException){rejected=true;}
            Expect(rejected,"Invalid native formatting was accepted.");
        }
    }
}
