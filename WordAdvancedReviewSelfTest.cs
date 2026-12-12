using System.IO;
using System.Windows.Documents;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using W=DocumentFormat.OpenXml.Wordprocessing;

namespace CtrlZed;

internal static class WordAdvancedReviewSelfTest
{
    static void Check(bool valid,string message)
    {
        if(!valid)throw new InvalidOperationException("Word advanced review: "+message);
    }

    internal static void Run()
    {
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".docx");
        try
        {
            // Independent markup. The source and destination have different
            // range IDs, the moved text is split into two runs and the words
            // preceding a formatting change are a hyperlink.
            using(var package=WordprocessingDocument.Create(path,DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
            {
                var main=package.AddMainDocumentPart();
                main.AddHyperlinkRelationship(new Uri("https://example.org/review"),true,"rGuide");
                main.Document=new W.Document("""
                    <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
                        xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><w:body><w:p>
                    <w:moveFromRangeStart w:id="1" w:name="Walk" w:author="Lee" w:date="2026-12-12T10:00:00Z"/>
                    <w:moveFrom w:id="2" w:author="Lee" w:date="2026-12-12T10:00:00Z">
                    <w:r><w:rPr><w:b/></w:rPr><w:t xml:space="preserve">Go </w:t></w:r>
                    <w:r><w:rPr><w:i/></w:rPr><w:t>slow</w:t></w:r></w:moveFrom>
                    <w:moveFromRangeEnd w:id="1"/>
                    <w:hyperlink r:id="rGuide"><w:r><w:t>Read</w:t></w:r></w:hyperlink>
                    <w:r><w:t xml:space="preserve"> </w:t></w:r>
                    <w:del w:id="3" w:author="Jane"><w:r><w:rPr><w:color w:val="215F9F"/></w:rPr><w:delText>blue</w:delText></w:r>
                    <w:r><w:rPr><w:strike/></w:rPr><w:delText xml:space="preserve"> grey</w:delText></w:r></w:del>
                    <w:r><w:rPr><w:b/><w:color w:val="118855"/><w:highlight w:val="yellow"/><w:u w:val="single"/>
                    <w:rPrChange w:id="4" w:author="Robin"><w:rPr><w:i/><w:sz w:val="30"/><w:vertAlign w:val="superscript"/></w:rPr></w:rPrChange>
                    </w:rPr><w:t>green</w:t></w:r><w:r><w:t xml:space="preserve">. </w:t></w:r>
                    <w:moveToRangeStart w:id="6" w:name="Walk" w:author="Lee" w:date="2026-12-12T10:00:00Z"/>
                    <w:moveTo w:id="7" w:author="Lee" w:date="2026-12-12T10:00:00Z">
                    <w:r><w:rPr><w:b/><w:i/><w:rPrChange w:id="8" w:author="Alex"><w:rPr><w:b/></w:rPr></w:rPrChange></w:rPr>
                    <w:t xml:space="preserve">Go </w:t></w:r></w:moveTo>
                    <w:moveTo w:id="9" w:author="Lee" w:date="2026-12-12T10:00:00Z">
                    <w:r><w:rPr><w:i/></w:rPr><w:t>slow</w:t></w:r></w:moveTo>
                    <w:moveToRangeEnd w:id="6"/></w:p></w:body></w:document>
                    """);
            }
            var doc=DocxInterop.Load(path);
            Verify(doc);
            DocxInterop.Save(path,doc);
            using(var file=WordprocessingDocument.Open(path,false))
            {
                var errors=new OpenXmlValidator().Validate(file).Take(4).ToArray();
                Check(errors.Length==0,string.Join(" | ",errors.Select(x=>x.Path?.XPath+" "+x.Description)));
                var body=file.MainDocumentPart!.Document!.Body!;
                Check(body.Descendants<W.MoveFromRangeStart>().Count()==1 && body.Descendants<W.MoveToRangeStart>().Count()==1 &&
                    body.Descendants<W.RunPropertiesChange>().Count()==2,"missing Word move or property history");
            }
            Verify(DocxInterop.Load(path));

            using(var file=WordprocessingDocument.Open(path,true))
            {
                var docPart=file.MainDocumentPart!.Document!;
                docPart.Descendants<W.MoveFromRangeEnd>().Single().Remove();
                docPart.Save();
            }
            bool refused=false;
            try{DocxInterop.Load(path);}catch(InvalidDataException){refused=true;}
            Check(refused,"an unmatched move was accepted");
        }
        finally{File.Delete(path);}
    }

    static void Verify(FlowDocument doc)
    {
        var state=ManuscriptReview.For(doc);
        var entries=state.Entries;
        Check(new ManuscriptMap(doc).Text=="Read green. Go slow","final text or linked run order changed");
        Check(((Paragraph)doc.Blocks.FirstBlock!).Inlines.OfType<Hyperlink>().Single().NavigateUri?.AbsolutePath=="/review",
            "lost hyperlink relationship");
        var move=entries.Single(x=>x.Kind==ReviewKind.Delete && x.MoveId!=null);
        var to=entries.Single(x=>x.Kind==ReviewKind.Insert);
        Check(move.Start==0 && to.Start==12 && move.MoveId==to.MoveId && move.Text=="Go slow" && to.Text==move.Text &&
            move.Before.Length==2 && move.Before[0].Style.Bold && move.Before[1].Style.Italic,"paired move or source formatting");
        var deleted=entries.Single(x=>x.Author=="Jane");
        Check(deleted.Start==5 && deleted.Text=="blue grey" && deleted.Before.Length==2 &&
            deleted.Before[0].Style.Colour=="#215F9F" && deleted.Before[1].Start==4 && deleted.Before[1].Style.Strike,
            "lost rich deleted text");
        var format=entries.Single(x=>x.Kind==ReviewKind.Format && x.Author=="Robin");
        var old=format.Before.Single().Style;
        var current=format.After.Single().Style;
        Check(format.Start==5 && format.Text=="green" && old.Italic && old.Baseline==1 && old.Size==20 &&
            current.Bold && current.Underline && current.Colour=="#118855" && current.Background=="#FFFF00",
            "format, original character style or range");
        Check(entries.Any(x=>x.Kind==ReviewKind.Format && x.Start==12 && x.Author=="Alex" &&
            x.Before.Single().Style.Bold && x.After.Single().Style.Italic),"formatting at move destination");
    }
}
