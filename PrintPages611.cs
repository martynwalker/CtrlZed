using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

// Wrap the finished preview, including its page fields and floating artwork.
// The print writer asks for 0, 1, ... while the original paginator still sees
// the physical page numbers of the whole document.
internal sealed class PrintPages611 : DocumentPaginator
{
    readonly DocumentPaginator preview;
    readonly List<int> ends=new();
    readonly List<int> offsets=new();

    PrintPages611(DocumentPaginator source,List<(int First,int Last)> ranges)
    {
        preview=source;
        // Each entry records a continuous run. Storage is proportional to the
        // number of ranges even if a range contains thousands of pages.
        ranges.Sort();
        int last=0, count=0;
        foreach(var range in ranges)
        {
            if(range.Last<=last)continue;
            int first=Math.Max(range.First,last+1);
            offsets.Add(first-1-count);
            count+=range.Last-first+1;
            ends.Add(count);
            last=range.Last;
        }
    }

    internal static DocumentPaginator Select(DocumentPaginator source,string? specification)
    {
        ArgumentNullException.ThrowIfNull(source);
        if(!source.IsPageCountValid)source.ComputePageCount();
        int total=source.PageCount;
        if(!source.IsPageCountValid || total<1)throw new FormatException("There are no pages ready to print.");
        if(specification==null)return source;

        int Number(string text)
        {
            if(!int.TryParse(text.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out int value))
                throw new FormatException("Enter page numbers or ranges separated by commas, such as 1-3, 5.");
            if(value<1 || value>total)
                throw new FormatException(total==1?"This document has only one page. Enter 1.":$"Enter page numbers between 1 and {total}.");
            return value;
        }

        var ranges=new List<(int First,int Last)>();
        foreach(var item in specification.Replace('–','-').Split(','))
        {
            int dash=item.IndexOf('-');
            int first=Number(dash<0?item:item[..dash]);
            int last=dash<0?first:Number(item[(dash+1)..]);
            if(last<first)throw new FormatException("Start each range with the lower page number.");
            ranges.Add((first,last));
        }
        return new PrintPages611(source,ranges);
    }

    public override int PageCount=>ends[^1];
    public override bool IsPageCountValid=>true;
    public override IDocumentPaginatorSource Source=>preview.Source;
    // The job was paginated for the validated ticket. A late paper size
    // suggestion must not repaginate the document after range selection.
    public override Size PageSize { get=>preview.PageSize; set{ } }
    public override void ComputePageCount(){ }

    public override DocumentPage GetPage(int pageNumber)
    {
        if(pageNumber<0 || pageNumber>=PageCount)return DocumentPage.Missing;
        int index=ends.BinarySearch(pageNumber+1);
        if(index<0)index=~index;
        return preview.GetPage(pageNumber+offsets[index]);
    }

    sealed class Sample : DocumentPaginator
    {
        bool ready;
        public override bool IsPageCountValid=>ready;
        public override void ComputePageCount()=>ready=true;
        public override int PageCount=>ready?7:0;
        public override Size PageSize {get;set;}=new Size(720,960);
        public override IDocumentPaginatorSource Source {get;}=new FlowDocument();
        public override DocumentPage GetPage(int pageNumber)
        {
            var sheet=new Rect(new Point(),PageSize);
            return new DocumentPage(new DrawingVisual(),PageSize,sheet,sheet);
        }
    }

    internal static void Verify()
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException("Print page selection failed. "+why);
        }
        var labels=new List<string>();
        var full=new HeaderFooterPaginator(new Sample(),"","page",(text,n,total)=>
        {
            if(text=="page")labels.Add($"{n}/{total}");
            return "";
        });
        Check(ReferenceEquals(Select(full,null),full) && full.PageCount==7,"All pages did not retain the full preview.");
        var subset=Select(full,"7, 2 – 3, 2, 3-4, 7-7");
        Check(subset.PageCount==4 && subset.IsPageCountValid && ReferenceEquals(subset.Source,full.Source),
            "Unexpected page count or source.");
        subset.PageSize=new Size(300,400);
        subset.ComputePageCount();
        Check(subset.PageSize==new Size(720,960) && subset.PageSize==full.PageSize,"Page size changed after selection.");
        Check(subset.GetPage(-1)==DocumentPage.Missing && subset.GetPage(4)==DocumentPage.Missing,"Outside the selected pages.");
        for(int i=0;i<subset.PageCount;i++)
            Check(subset.GetPage(i).Size==full.PageSize,"The selected page did not match preview.");
        var current=Select(full,"5");
        Check(current.PageCount==1 && current.GetPage(0)!=DocumentPage.Missing,"Current preview page was lost.");
        Check(labels.SequenceEqual(new[]{"2/7","3/7","4/7","7/7","5/7"}),"The printed page numbers changed.");
        foreach(var invalid in new[]{""," ","0","-1","2-","1,","1,,3","5-4","1-2-3","2, 8","8-9","*","1.5","2147483648"})
        {
            try{Select(full,invalid);}
            catch(FormatException){continue;}
            throw new InvalidOperationException($"Invalid print range accepted ({invalid}).");
        }
    }
}
