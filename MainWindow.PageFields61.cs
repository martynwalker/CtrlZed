using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    const int PageFieldPassLimit61=8;
    const string UnstablePageFields61="Page numbers could not settle after reflow. Leave more space around the field or insert a page break.";
    static readonly Regex FieldCode61=new(@"\{(?:(?:field|system|user)[:.])?[A-Za-z0-9_-]+\}",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    readonly record struct FieldSegment61(InlineCollection Parent,Run Run,int Start,int Length);
    sealed record SplitCode61(string Opening,List<(Run Run,string Text)> Rest);
    static readonly ConditionalWeakTable<Run,SplitCode61> splitCodes61=new();

    // A change of font or emphasis does not interrupt a field. Pictures,
    // explicit line breaks and previously expanded fields do.
    static string FieldText61(InlineCollection inlines,List<FieldSegment61> segments,bool skipTagged)
    {
        var text=new StringBuilder();
        void Visit(InlineCollection collection)
        {
            foreach(var inline in collection)
            {
                if(inline is Span span){Visit(span.Inlines);continue;}
                if(inline is not Run run || (skipTagged && run.Tag!=null)){text.Append('\uFFFC');continue;}
                if(run.Text.Length==0)continue;
                segments.Add(new(collection,run,text.Length,run.Text.Length));
                text.Append(run.Text);
            }
        }
        Visit(inlines);
        return text.ToString();
    }

    // Replace matches from right to left so that the offsets in the original
    // paragraph remain valid. Preserve the style of the opening brace, and
    // retain the other pieces for the return from Values to field codes.
    static void InsertField61(List<FieldSegment61> segments,int start,int length,string token,string value,bool rememberSplit)
    {
        var index=segments.FindLastIndex(s=>s.Start<=start);
        var first=segments[index];
        var offset=start-first.Start;
        var end=start+length;
        var run=first.Run;
        var displayed=offset==0?run:CloneRun(run,value);
        var last=Math.Min(offset+length,first.Length);
        if(last<run.Text.Length)first.Parent.InsertAfter(run,CloneRun(run,run.Text[last..]));
        if(offset>0)first.Parent.InsertAfter(run,displayed);
        if(end>first.Start+first.Length)
        {
            var split=new SplitCode61(run.Text[offset..],new());
            for(int i=index+1;i<segments.Count && segments[i].Start<end;i++)
            {
                var part=segments[i];
                var take=Math.Min(part.Length,end-part.Start);
                split.Rest.Add((part.Run,part.Run.Text[..take]));
                part.Run.Text=part.Run.Text[take..];
            }
            if(rememberSplit)splitCodes61.Add(displayed,split);
        }
        displayed.Tag=FieldTagPrefix+token;
        run.Text=offset>0?run.Text[..offset]:value;
    }

    static void RestoreFieldRun61(Run run,string token)
    {
        if(splitCodes61.TryGetValue(run,out var split))
        {
            // A user may have removed a neighbouring run while editing.
            // In that case restore the entire code at the surviving marker.
            if(split.Rest.All(p=>p.Run.Parent!=null && p.Run.ContentStart.Paragraph==run.ContentStart.Paragraph))
            {
                token=split.Opening;
                foreach(var (part,text) in split.Rest)part.Text=text+part.Text;
            }
            splitCodes61.Remove(run);
        }
        run.Text=token;
        run.Tag=null;
    }

    void ExpandFieldsInInlineCollection(InlineCollection inlines,HashSet<string>? missingFields)
    {
        var segments=new List<FieldSegment61>();
        var text=FieldText61(inlines,segments,true);
        if(!text.Contains('{'))return;
        foreach(Match match in FieldCode61.Matches(text).Cast<Match>().Reverse())
        {
            if(!TryExpandDocumentField(match.Value,out var expanded)){missingFields?.Add(match.Value);continue;}
            InsertField61(segments,match.Index,match.Length,match.Value,expanded,missingFields!=null);
        }
    }

    static string? DisplayedToken61(Run run)=>
        run.Tag is string tag && tag.StartsWith(FieldTagPrefix,StringComparison.Ordinal)?tag[FieldTagPrefix.Length..]:null;

    // RTF and XamlPackage can coalesce adjacent runs and discard their Tag.
    // Match display text by character offset, never by searching for a number
    // which might appear elsewhere in the paragraph. Only the copy is edited.
    internal static void CopyHeadingFields61(Paragraph source,Paragraph clone)
    {
        var from=new List<FieldSegment61>();
        var sourceText=FieldText61(source.Inlines,from,false);
        if(!from.Any(s=>DisplayedToken61(s.Run)!=null))return;
        var to=new List<FieldSegment61>();
        var targetText=FieldText61(clone.Inlines,to,false);
        if(targetText!=sourceText)
            throw new InvalidOperationException("Could not match a displayed field to its print copy. Switch to field codes and try again.");
        foreach(var part in from.AsEnumerable().Reverse())
            if(DisplayedToken61(part.Run) is string token)
                InsertField61(to,part.Start,part.Length,token,part.Run.Text,false);
    }

    void PreparePreviewFields61(FlowDocument clone)
    {
        // Editing a Run also invalidates WPF enumerators over enclosing blocks.
        // Finish the paragraph walk before changing anything in the print copy.
        var paragraphs=EnumerateParagraphs(clone).ToArray();
        if(fieldValuesVisible)
            foreach(var (source,target) in EnumerateParagraphs(Editor.Document).Zip(paragraphs))
                CopyHeadingFields61(source,target);
        foreach(var paragraph in paragraphs)
            ExpandFieldsInInlineCollection(paragraph.Inlines,null);
    }

    // Compare the two expansions once per distinct token, which also finds
    // indirect references such as {user:folio} -> {user:n} of {pages}.
    List<(Run Run,string Token)> PageFields61(FlowDocument document)
    {
        var used=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        var fields=new List<(Run,string)>();
        foreach(var paragraph in EnumerateParagraphs(document))
        {
            var segments=new List<FieldSegment61>();
            FieldText61(paragraph.Inlines,segments,false);
            foreach(var part in segments)
            {
                if(DisplayedToken61(part.Run) is not string token)continue;
                if(!used.TryGetValue(token,out var dynamicValue))
                    used[token]=dynamicValue=TryExpandDocumentField(token,out var first,1,1) &&
                        TryExpandDocumentField(token,out var other,2,3) && first!=other;
                if(dynamicValue)fields.Add((part.Run,token));
            }
        }
        return fields;
    }

    // Read all positions before the first edit invalidates pagination.
    bool ApplyPageFields61(List<(Run Run,string Token)> fields,int pages,Func<Run,int> pageNumber)
    {
        var changes=new List<(Run Run,string Value)>();
        foreach(var (run,token) in fields)
        {
            int page=pageNumber(run);
            if(page<1 || page>pages)throw new InvalidOperationException("A field could not be placed on a page.");
            if(TryExpandDocumentField(token,out var value,page,pages) && value!=run.Text)changes.Add((run,value));
        }
        foreach(var (run,value) in changes)run.Text=value;
        return changes.Count!=0;
    }

    DocumentPaginator PaginateFields61(Func<FlowDocument> prepare,Size size)=>
        RepeatingTableHeadings.Paginate(prepare,size,(document,paginator)=>
        {
            var fields=PageFields61(document);
            for(int pass=0;pass<PageFieldPassLimit61;pass++)
            {
                if(!ApplyPageFields61(fields,paginator.PageCount,run=>paginator.GetPageNumber(run.ContentStart)+1))return;
                paginator.ComputePageCount();
            }
            throw new InvalidOperationException(UnstablePageFields61);
        });

    bool hasPageFields61;
    bool updatingPageFields61;
    int consecutiveFieldUpdates61;
    bool DisplayedPageFields61=>fieldValuesVisible && hasPageFields61;

    bool ApplyEditorPageFields61(List<(Run Run,string Token)> fields,PaginationMapResult map)
    {
        int Page(Run run)
        {
            var offset=Editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart);
            var lo=0;
            var hi=map.PageStartOffsets.Count;
            while(lo<hi)
            {
                int mid=lo+(hi-lo)/2;
                if(map.PageStartOffsets[mid]<=offset)lo=mid+1;else hi=mid;
            }
            return Math.Max(1,lo);
        }
        return ApplyPageFields61(fields,map.PageCount,Page);
    }

    // On the initial toggle the current map still measures the longer field
    // codes. Use the editor's own RTF layout and source-offset mapper, with
    // no print-only table continuations. Edits then use the background map.
    void ResolveEditorPageFields61()
    {
        var fields=PageFields61(Editor.Document);
        consecutiveFieldUpdates61=0;
        hasPageFields61=fields.Count>0;
        if(!hasPageFields61)return;
        for(int pass=0;pass<PageFieldPassLimit61;pass++)
        {
            var layout=PaginationLayoutSnapshot.Capture(Editor.Document);
            var map=PaginationMapBuilder.BuildCore(SnapshotEditorRtf(),pageWidth,pageHeight,pageMargins,
                "",CancellationToken.None,false,layout);
            if(!ApplyEditorPageFields61(fields,map))return;
        }
        throw new InvalidOperationException(UnstablePageFields61);
    }

    void UpdateDisplayedPageFields61(PaginationMapResult map)
    {
        if(!DisplayedPageFields61 || updatingPageFields61 || suppressDirty || beta35PaginationDirty ||
           !ReferenceEquals(beta35PaginationDocument,Editor.Document))return;
        if(consecutiveFieldUpdates61>=PageFieldPassLimit61)
        {
            Status.Text=UnstablePageFields61;
            return;
        }
        updatingPageFields61=true;
        suppressDirty=true;
        try
        {
            var fields=PageFields61(Editor.Document);
            hasPageFields61=fields.Count>0;
            Editor.BeginChange();
            try{consecutiveFieldUpdates61=ApplyEditorPageFields61(fields,map)?consecutiveFieldUpdates61+1:0;}
            finally{Editor.EndChange();}
        }
        finally{suppressDirty=false;updatingPageFields61=false;}
    }
}
