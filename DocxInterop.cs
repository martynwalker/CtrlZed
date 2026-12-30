using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CtrlZed;

public sealed class DocxLoadResult
{
    public FlowDocument Document { get; init; } = new();
    public string Header { get; init; } = "";
    public string Footer { get; init; } = "";
    public double PageWidth { get; init; }
    public double PageHeight { get; init; }
    public Thickness? Margins { get; init; }
    public string Title { get; init; } = "";
    public string Author { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Keywords { get; init; } = "";
}

public static class DocxInterop
{
    static readonly ConditionalWeakTable<FlowDocument,W.Styles> ImportedStyleDefinitions=new();
    static readonly ConditionalWeakTable<Paragraph,ImportedParagraphStyle> ImportedParagraphStyles=new();
    static readonly ConditionalWeakTable<FlowDocument,StyleSetStore.StyleSet> DocumentStyleSets=new();
    sealed record ImportedParagraphStyle(string? Id,string? Role);

    internal static string? GetImportedParagraphRole(Paragraph paragraph)
        =>ImportedParagraphStyles.TryGetValue(paragraph,out var style)?style.Role:null;

    internal static StyleSetStore.StyleSet? GetDocumentStyles(FlowDocument document)
        =>DocumentStyleSets.TryGetValue(document,out var styles)?styles:null;

    internal static void SetDocumentStyles(FlowDocument document,StyleSetStore.StyleSet styles)
    {
        DocumentStyleSets.Remove(document);
        DocumentStyleSets.Add(document,StyleSetStore.NormalizeSet(styles));
    }

    internal static void CopyDocumentStyles(FlowDocument source,FlowDocument target)
    {
        if(DocumentStyleSets.TryGetValue(source,out var styles))SetDocumentStyles(target,styles);
        if(ImportedStyleDefinitions.TryGetValue(source,out var original))
        {
            ImportedStyleDefinitions.Remove(target);
            ImportedStyleDefinitions.Add(target,(W.Styles)original.CloneNode(true));
        }
        var before=StyleParagraphs(source.Blocks).ToList();
        var after=StyleParagraphs(target.Blocks).ToList();
        for(var index=0;index<Math.Min(before.Count,after.Count);index++)
        {
            after[index].Tag=before[index].Tag;
            after[index].Margin=before[index].Margin;
            after[index].TextIndent=before[index].TextIndent;
            after[index].LineHeight=before[index].LineHeight;
            after[index].LineStackingStrategy=before[index].LineStackingStrategy;
            after[index].KeepWithNext=before[index].KeepWithNext;
            after[index].KeepTogether=before[index].KeepTogether;
            after[index].BreakPageBefore=before[index].BreakPageBefore;
            if(ImportedParagraphStyles.TryGetValue(before[index],out var originalStyle))
            {
                ImportedParagraphStyles.Remove(after[index]);
                ImportedParagraphStyles.Add(after[index],originalStyle);
            }
        }
    }

    internal static IEnumerable<Paragraph> StyleParagraphs(IEnumerable<Block> blocks)
    {
        foreach(var block in blocks)
        {
            if(block is Paragraph paragraph)yield return paragraph;
            else if(block is Section section)
                foreach(var value in StyleParagraphs(section.Blocks))yield return value;
            else if(block is List list)
                foreach(var item in list.ListItems)
                    foreach(var value in StyleParagraphs(item.Blocks))yield return value;
            else if(block is Table table)
                foreach(var group in table.RowGroups)
                    foreach(var row in group.Rows)
                        foreach(var cell in row.Cells)
                            foreach(var value in StyleParagraphs(cell.Blocks))yield return value;
        }
    }

    static string StyleIdentity(string styleId)
        =>styleId.StartsWith("CZ_",StringComparison.Ordinal)?styleId[3..]:"docx:"+styleId;

    static string WordStyleId(string name,StyleSetStore.TextStyle style)
        =>StyleSetStore.ParagraphStyleNames.Contains(name,StringComparer.OrdinalIgnoreCase)
            ?name.Replace(" ","")
            :style.Id.StartsWith("docx:",StringComparison.Ordinal)?style.Id[5..]:"CZ_"+style.Id;

    static string? ImportedStyleRole(MainDocumentPart main,string? styleId)
    {
        static string? KnownRole(string? value)
            =>string.Concat((value??"").Where(c=>!char.IsWhiteSpace(c))).ToLowerInvariant() switch
            {
                "normal"=>"Normal",
                "heading1"=>"Heading 1",
                "heading2"=>"Heading 2",
                "heading3"=>"Heading 3",
                "quote"=>"Quote",
                "caption"=>"Caption",
                _=>null
            };

        var name=main.StyleDefinitionsPart?.Styles?.Elements<W.Style>()
            .FirstOrDefault(style=>style.Type?.Value==W.StyleValues.Paragraph &&
                string.Equals(style.StyleId?.Value,styleId,StringComparison.OrdinalIgnoreCase))
            ?.GetFirstChild<W.StyleName>()?.Val?.Value;
        return KnownRole(styleId)??KnownRole(name)??name??styleId;
    }

    sealed record NumberingInfo(int NumberId,int Level,TextMarkerStyle MarkerStyle);

    public static void Save(string path,FlowDocument document)
        =>Save(path,document,"","",794,1123,new Thickness(72),"","","","");

    public static void Save(
        string path,FlowDocument document,string header,string footer,
        double pageWidth,double pageHeight,Thickness margins,
        string title,string author,string subject,string keywords)
    {
        using var word=WordprocessingDocument.Create(path,WordprocessingDocumentType.Document);
        var main=word.AddMainDocumentPart();
        main.Document=new W.Document(new W.Body());
        var body=main.Document!.Body ?? main.Document.AppendChild(new W.Body());

        word.PackageProperties.Title=title??"";
        word.PackageProperties.Creator=author??"";
        word.PackageProperties.Subject=subject??"";
        word.PackageProperties.Keywords=keywords??"";

        ImportedStyleDefinitions.TryGetValue(document,out var originalStyles);
        EnsureStyles(main,originalStyles,GetDocumentStyles(document));
        WriteStyleAliases(main,GetDocumentStyles(document));
        EnsureNumbering(main);
        EnsureDocumentSettings(main);

        uint imageId=1;
        AppendBlocks(main,body,document.Blocks,ref imageId);

        var section=new W.SectionProperties();
        if(!string.IsNullOrWhiteSpace(header))
        {
            var part=main.AddNewPart<HeaderPart>();
            part.Header=new W.Header(BuildHeaderFooterParagraph(header));
            part.Header.Save();
            section.Append(new W.HeaderReference
            {
                Type=W.HeaderFooterValues.Default,
                Id=main.GetIdOfPart(part)
            });
        }
        if(!string.IsNullOrWhiteSpace(footer))
        {
            var part=main.AddNewPart<FooterPart>();
            part.Footer=new W.Footer(BuildHeaderFooterParagraph(footer));
            part.Footer.Save();
            section.Append(new W.FooterReference
            {
                Type=W.HeaderFooterValues.Default,
                Id=main.GetIdOfPart(part)
            });
        }

        section.Append(new W.PageSize
        {
            Width=(UInt32Value)(uint)Math.Max(1,Math.Round(pageWidth*15)),
            Height=(UInt32Value)(uint)Math.Max(1,Math.Round(pageHeight*15))
        });
        section.Append(new W.PageMargin
        {
            Top=(Int32Value)(int)Math.Round(margins.Top*15),
            Right=(UInt32Value)(uint)Math.Max(0,Math.Round(margins.Right*15)),
            Bottom=(Int32Value)(int)Math.Round(margins.Bottom*15),
            Left=(UInt32Value)(uint)Math.Max(0,Math.Round(margins.Left*15)),
            Header=(UInt32Value)360U,
            Footer=(UInt32Value)360U,
            Gutter=(UInt32Value)0U
        });

        body.Append(section);
        WordReview.Write(main,document);
        main.Document.Save();
    }

    public static FlowDocument Load(string path)=>LoadWithLayout(path).Document;

    public static DocxLoadResult LoadWithLayout(string path)
    {
        using var sourceStream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        using var snapshot=new MemoryStream();
        sourceStream.CopyTo(snapshot);
        snapshot.Position=0;
        using var word=WordprocessingDocument.Open(snapshot,false);
        var result=new FlowDocument();
        var main=word.MainDocumentPart;
        var body=main?.Document?.Body;
        if(main==null || body==null)return new DocxLoadResult{Document=result};

        if(main.StyleDefinitionsPart?.Styles is W.Styles styles)
            ImportedStyleDefinitions.Add(result,(W.Styles)styles.CloneNode(true));
        SetDocumentStyles(result,ReadDocumentStyles(main));

        var review=WordReview.Read(main);
        body=main.Document!.Body!;
        var children=body.ChildElements.ToList();
        for(var i=0;i<children.Count;i++)
        {
            if(children[i] is W.Paragraph paragraph)
            {
                var info=GetNumberingInfo(main,paragraph);
                if(info==null)
                {
                    result.Blocks.Add(FromWordParagraph(main,paragraph));
                    continue;
                }

                var list=new List{MarkerStyle=info.MarkerStyle};
                while(i<children.Count && children[i] is W.Paragraph listParagraph)
                {
                    var current=GetNumberingInfo(main,listParagraph);
                    if(current==null || current.NumberId!=info.NumberId || current.Level!=info.Level)break;
                    var item=new ListItem();
                    item.Blocks.Add(FromWordParagraph(main,listParagraph));
                    list.ListItems.Add(item);
                    i++;
                }
                i--;
                result.Blocks.Add(list);
            }
            else if(children[i] is W.Table table)result.Blocks.Add(FromWordTable(main,table));
        }

        WordReview.Attach(result,review);
        var section=body.Descendants<W.SectionProperties>().LastOrDefault()
                    ??body.Elements<W.SectionProperties>().LastOrDefault();
        string header="",footer="";
        double width=0,height=0;
        Thickness? margins=null;

        if(section!=null)
        {
            var headerReference=section.Elements<W.HeaderReference>()
                .FirstOrDefault(x=>x.Type?.Value==W.HeaderFooterValues.Default)
                ??section.Elements<W.HeaderReference>().FirstOrDefault();
            if(headerReference?.Id?.Value is string headerId &&
               main.GetPartById(headerId) is HeaderPart headerPart &&
               headerPart.Header!=null)
                header=ReadHeaderFooter(headerPart.Header);

            var footerReference=section.Elements<W.FooterReference>()
                .FirstOrDefault(x=>x.Type?.Value==W.HeaderFooterValues.Default)
                ??section.Elements<W.FooterReference>().FirstOrDefault();
            if(footerReference?.Id?.Value is string footerId &&
               main.GetPartById(footerId) is FooterPart footerPart &&
               footerPart.Footer!=null)
                footer=ReadHeaderFooter(footerPart.Footer);

            var size=section.GetFirstChild<W.PageSize>();
            if(size?.Width?.Value is uint w && w>0)width=w/15.0;
            if(size?.Height?.Value is uint h && h>0)height=h/15.0;

            var pageMargin=section.GetFirstChild<W.PageMargin>();
            if(pageMargin!=null)
            {
                margins=new Thickness(
                    (pageMargin.Left?.Value??1440U)/15.0,
                    (pageMargin.Top?.Value??1440)/15.0,
                    (pageMargin.Right?.Value??1440U)/15.0,
                    (pageMargin.Bottom?.Value??1440)/15.0);
            }
        }

        TableSizing.Reflow(result,(width>0?width:794)-(margins?.Left??72)-(margins?.Right??72));
        return new DocxLoadResult
        {
            Document=result,
            Header=header,
            Footer=footer,
            PageWidth=width,
            PageHeight=height,
            Margins=margins,
            Title=word.PackageProperties.Title??"",
            Author=word.PackageProperties.Creator??"",
            Subject=word.PackageProperties.Subject??"",
            Keywords=word.PackageProperties.Keywords??""
        };
    }

    static void EnsureDocumentSettings(MainDocumentPart main)
    {
        var part=main.DocumentSettingsPart??main.AddNewPart<DocumentSettingsPart>();
        part.Settings=new W.Settings(new W.UpdateFieldsOnOpen{Val=true});
        part.Settings.Save();
    }

    static void EnsureStyles(MainDocumentPart main,W.Styles? originalStyles,StyleSetStore.StyleSet? catalogue=null)
    {
        var part=main.StyleDefinitionsPart??main.AddNewPart<StyleDefinitionsPart>();
        if(part.Styles!=null && part.Styles.Elements<W.Style>().Any())return;

        var styles=new W.Styles();
        styles.Append(CreateParagraphStyle("Normal","Normal",null,"Normal",false,22,false,false,0,120,0,0));
        styles.Append(CreateParagraphStyle("Heading1","heading 1","Normal","Normal",true,32,true,false,240,120,0,0));
        styles.Append(CreateParagraphStyle("Heading2","heading 2","Normal","Normal",true,28,true,false,200,100,0,0));
        styles.Append(CreateParagraphStyle("Heading3","heading 3","Normal","Normal",true,24,true,false,160,80,0,0));
        styles.Append(CreateParagraphStyle("Quote","Quote","Normal","Normal",false,22,false,true,120,120,540,540));
        styles.Append(CreateParagraphStyle("Caption","Caption","Normal","Normal",false,18,false,true,40,120,0,0));
        if(originalStyles!=null)
        {
            var merged=(W.Styles)originalStyles.CloneNode(true);
            var ids=merged.Elements<W.Style>().Select(style=>style.StyleId?.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach(var style in styles.Elements<W.Style>())
                if(ids.Add(style.StyleId?.Value))merged.Append(style.CloneNode(true));
            styles=merged;
        }
        if(catalogue!=null)
            foreach(var (name,spec) in catalogue.Styles)
            {
                var definition=CreateDocumentParagraphStyle(name,spec,catalogue);
                var original=styles.Elements<W.Style>().FirstOrDefault(existing=>
                    string.Equals(existing.StyleId?.Value,definition.StyleId?.Value,StringComparison.OrdinalIgnoreCase));
                if(original!=null)
                {
                    definition=MergeDocumentParagraphStyle(original,definition);
                    original.Remove();
                }
                styles.Append(definition);
            }
        part.Styles=styles;
        part.Styles.Save();
    }

    static W.Style MergeDocumentParagraphStyle(W.Style original,W.Style edited)
    {
        // Retain imported style attributes, inheritance and properties that
        // CtrlZed does not edit (for example tabs, borders and language).
        var merged=(W.Style)original.CloneNode(true);
        foreach(var child in edited.ChildElements)
        {
            var current=merged.ChildElements.FirstOrDefault(value=>value.GetType()==child.GetType());
            if(child is W.BasedOn && current!=null)continue;
            if(current==null)merged.AddChild(child.CloneNode(true));
            else MergeEditedStyleProperties(current,child);
        }
        return merged;
    }

    static void MergeEditedStyleProperties(OpenXmlElement original,OpenXmlElement edited)
    {
        // First-line and hanging indents are mutually exclusive. All other
        // untouched attributes remain on the imported element.
        if(edited is W.Indentation indent)
        {
            const string wordNamespace="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            if(indent.FirstLine!=null)original.RemoveAttribute("hanging",wordNamespace);
            if(indent.Hanging!=null)original.RemoveAttribute("firstLine",wordNamespace);
        }
        var retainAutomaticLineSpacing=original is W.SpacingBetweenLines oldSpacing &&
            edited is W.SpacingBetweenLines newSpacing &&
            oldSpacing.LineRule?.Value==W.LineSpacingRuleValues.Auto &&
            newSpacing.LineRule?.Value==W.LineSpacingRuleValues.Auto;
        foreach(var attribute in edited.GetAttributes())
        {
            // The editor's Auto option has no multiple-line-spacing control.
            // Retain an imported 1.5x/2x value unless exact height is selected.
            if(retainAutomaticLineSpacing && attribute.LocalName is "line" or "lineRule")continue;
            original.SetAttribute(attribute);
        }
        if(original is not OpenXmlCompositeElement composite)return;
        foreach(var child in edited.ChildElements)
        {
            var current=composite.ChildElements.FirstOrDefault(value=>value.GetType()==child.GetType());
            if(current==null)composite.AddChild(child.CloneNode(true));
            else MergeEditedStyleProperties(current,child);
        }
    }

    static W.Style CreateParagraphStyle(
        string id,string name,string? basedOn,string next,bool primary,
        int halfPoints,bool bold,bool italic,int before,int after,int left,int right)
    {
        var style=new W.Style{Type=W.StyleValues.Paragraph,StyleId=id};
        style.Append(new W.StyleName{Val=name});
        if(!string.IsNullOrWhiteSpace(basedOn))style.Append(new W.BasedOn{Val=basedOn});
        style.Append(new W.NextParagraphStyle{Val=next});
        if(primary)style.Append(new W.PrimaryStyle());

        var paragraphProperties=new W.StyleParagraphProperties();
        if(id.StartsWith("Heading",StringComparison.Ordinal))
        {
            paragraphProperties.Append(new W.KeepNext());
            paragraphProperties.Append(new W.KeepLines());
        }
        paragraphProperties.Append(new W.SpacingBetweenLines
        {
            Before=before.ToString(),After=after.ToString()
        });
        if(left>0 || right>0)
            paragraphProperties.Append(new W.Indentation{Left=left.ToString(),Right=right.ToString()});
        if(id.StartsWith("Heading",StringComparison.Ordinal) && int.TryParse(id[^1..],out var headingLevel))
            paragraphProperties.Append(new W.OutlineLevel{Val=headingLevel-1});
        style.Append(paragraphProperties);

        var runProperties=new W.StyleRunProperties();
        if(bold)runProperties.Append(new W.Bold());
        if(italic)runProperties.Append(new W.Italic());
        runProperties.Append(new W.FontSize{Val=halfPoints.ToString()});
        style.Append(runProperties);
        return style;
    }

    static W.Style CreateDocumentParagraphStyle(string name,StyleSetStore.TextStyle spec,StyleSetStore.StyleSet catalogue)
    {
        var id=WordStyleId(name,spec);
        var following=StyleSetStore.NormalizeFollowingStyle(spec.FollowingStyle,catalogue);
        var next=StyleSetStore.ResolveStyle(catalogue,following)??catalogue.Styles["Normal"];
        var definition=new W.Style{Type=W.StyleValues.Paragraph,StyleId=id};
        if(string.Equals(name,"Normal",StringComparison.OrdinalIgnoreCase))definition.Default=true;
        definition.Append(new W.StyleName{Val=name});
        var aliases=catalogue.Aliases.Where(pair=>string.Equals(pair.Value,spec.Id,StringComparison.OrdinalIgnoreCase))
            .Select(pair=>pair.Key).Where(alias=>!alias.Contains(','))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(aliases.Length>0)definition.Append(new W.Aliases{Val=string.Join(",",aliases)});
        if(id!="Normal")definition.Append(new W.BasedOn{Val="Normal"});
        definition.Append(new W.NextParagraphStyle{Val=WordStyleId(following,next)});
        var paragraphs=new W.StyleParagraphProperties();
        paragraphs.Append(new W.KeepNext{Val=spec.KeepWithNext});
        paragraphs.Append(new W.KeepLines{Val=spec.KeepTogether});
        paragraphs.Append(new W.PageBreakBefore{Val=spec.BreakPageBefore});
        var spacing=new W.SpacingBetweenLines{Before=Twips(spec.MarginTop),After=Twips(spec.MarginBottom)};
        if(spec.LineHeight>0)
        {
            spacing.Line=Twips(spec.LineHeight);
            spacing.LineRule=W.LineSpacingRuleValues.Exact;
        }
        else { spacing.Line="240";spacing.LineRule=W.LineSpacingRuleValues.Auto; }
        paragraphs.Append(spacing);
        var indent=new W.Indentation{Left=Twips(spec.MarginLeft),Right=Twips(spec.MarginRight)};
        if(spec.FirstLineIndent>=0)indent.FirstLine=Twips(spec.FirstLineIndent);
        else indent.Hanging=Twips(-spec.FirstLineIndent);
        paragraphs.Append(indent);
        paragraphs.Append(new W.Justification{Val=spec.Alignment.ToLowerInvariant() switch
        {
            "center" or "centre"=>W.JustificationValues.Center,
            "right"=>W.JustificationValues.Right,
            "justify"=>W.JustificationValues.Both,
            _=>W.JustificationValues.Left
        }});
        paragraphs.Append(new W.OutlineLevel{Val=spec.OutlineLevel>0?spec.OutlineLevel-1:9});
        definition.Append(paragraphs);
        var runs=new W.StyleRunProperties();
        runs.Append(new W.RunFonts{Ascii=spec.FontFamily,HighAnsi=spec.FontFamily});
        runs.Append(new W.Bold{Val=spec.Bold});
        runs.Append(new W.Italic{Val=spec.Italic});
        var colour="000000";
        try
        {
            if(ColorConverter.ConvertFromString(spec.Colour) is Color value)colour=Rgb(value);
        }
        catch { }
        runs.Append(new W.Color{Val=colour});
        runs.Append(new W.FontSize{Val=((int)Math.Round(spec.SizePt*2)).ToString()});
        runs.Append(new W.Underline{Val=spec.Underline?W.UnderlineValues.Single:W.UnderlineValues.None});
        definition.Append(runs);
        return definition;
    }

    static IEnumerable<W.Style> StyleChain(MainDocumentPart main,string? id)
    {
        var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var chain=new System.Collections.Generic.List<W.Style>();
        while(!string.IsNullOrWhiteSpace(id) && visited.Add(id))
        {
            var style=main.StyleDefinitionsPart?.Styles?.Elements<W.Style>()
                .FirstOrDefault(value=>string.Equals(value.StyleId?.Value,id,StringComparison.OrdinalIgnoreCase));
            if(style==null)break;
            chain.Add(style);
            id=style.BasedOn?.Val?.Value;
        }
        chain.Reverse();
        return chain;
    }

    static StyleSetStore.StyleSet ReadDocumentStyles(MainDocumentPart main)
    {
        var result=new StyleSetStore.StyleSet{Name="Imported document"};
        foreach(var definition in main.StyleDefinitionsPart?.Styles?.Elements<W.Style>()??Enumerable.Empty<W.Style>())
        {
            if(definition.Type?.Value!=W.StyleValues.Paragraph || string.IsNullOrWhiteSpace(definition.StyleId?.Value))continue;
            var id=definition.StyleId!.Value!;
            var role=ImportedStyleRole(main,id)??id;
            var name=role;
            var suffix=2;
            while(result.Styles.ContainsKey(name))name=role+" ("+(suffix++)+")";
            var paragraph=new Paragraph{FontFamily=new FontFamily("Calibri"),FontSize=16};
            ApplyImportedStyle(main,paragraph,id);
            var prototype=new Run();
            var outline=0;
            foreach(var inherited in StyleChain(main,id))
            {
                ApplyTextProperties(prototype,inherited.StyleRunProperties);
                if(inherited.StyleParagraphProperties?.GetFirstChild<W.OutlineLevel>()?.Val?.Value is int level)
                    outline=level>=0 && level<=8?level+1:0;
            }
            double Finite(double value)=>double.IsFinite(value)?Math.Max(0,value):0;
            var spec=new StyleSetStore.TextStyle
            {
                Id=StyleSetStore.ParagraphStyleNames.Contains(name,StringComparer.OrdinalIgnoreCase)?name.Replace(" ",""):StyleIdentity(id),
                FontFamily=paragraph.FontFamily.Source,SizePt=paragraph.FontSize*72/96,
                Colour=paragraph.Foreground is SolidColorBrush foreground?"#"+Rgb(foreground.Color):"#000000",
                Bold=paragraph.FontWeight>=FontWeights.SemiBold,Italic=paragraph.FontStyle==FontStyles.Italic,
                Underline=HasDecoration(prototype.TextDecorations,TextDecorationLocation.Underline),
                Alignment=paragraph.TextAlignment==TextAlignment.Center?"Centre":paragraph.TextAlignment==TextAlignment.Justify?"Justify":paragraph.TextAlignment.ToString(),
                MarginLeft=Finite(paragraph.Margin.Left),MarginTop=Finite(paragraph.Margin.Top),
                MarginRight=Finite(paragraph.Margin.Right),MarginBottom=Finite(paragraph.Margin.Bottom),
                FirstLineIndent=paragraph.TextIndent,LineHeight=Finite(paragraph.LineHeight),
                KeepWithNext=paragraph.KeepWithNext,KeepTogether=paragraph.KeepTogether,
                BreakPageBefore=paragraph.BreakPageBefore,OutlineLevel=outline,
                FollowingStyle=definition.NextParagraphStyle?.Val?.Value??"Normal"
            };
            result.Styles[name]=spec;
            foreach(var alias in (definition.GetFirstChild<W.Aliases>()?.Val?.Value??"")
                        .Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
                if(!string.Equals(alias,name,StringComparison.OrdinalIgnoreCase))result.Aliases[alias]=spec.Id;
        }
        foreach(var spec in result.Styles.Values)
            spec.FollowingStyle=ImportedStyleRole(main,spec.FollowingStyle)??"Normal";
        ReadStyleAliases(main,result);
        return StyleSetStore.NormalizeSet(result);
    }

    const string StyleAliasNamespace="urn:ctrlzed:styles:v1";

    static void WriteStyleAliases(MainDocumentPart main,StyleSetStore.StyleSet? catalogue)
    {
        if(catalogue==null || catalogue.Aliases.Count==0)return;
        XNamespace ns=StyleAliasNamespace;
        var root=new XElement(ns+"styleAliases",new XAttribute("version","1"));
        foreach(var (alias,id) in catalogue.Aliases)
        {
            var name=StyleSetStore.ResolveStyleName(catalogue,id);
            if(name==null)continue;
            root.Add(new XElement(ns+"alias",new XAttribute("name",alias),
                new XAttribute("styleId",WordStyleId(name,catalogue.Styles[name]))));
        }
        // Word's w:aliases is comma-delimited. Keep an exact companion map so
        // a valid user style name containing a comma survives a round trip.
        var part=main.AddCustomXmlPart(CustomXmlPartType.CustomXml);
        using var stream=part.GetStream(FileMode.Create,FileAccess.Write);
        root.Save(stream);
    }

    static void ReadStyleAliases(MainDocumentPart main,StyleSetStore.StyleSet catalogue)
    {
        XNamespace ns=StyleAliasNamespace;
        foreach(var part in main.CustomXmlParts)
        {
            try
            {
                using var stream=part.GetStream(FileMode.Open,FileAccess.Read);
                using var reader=XmlReader.Create(stream,new XmlReaderSettings
                {
                    DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null
                });
                var root=XElement.Load(reader);
                if(root.Name!=ns+"styleAliases")continue;
                foreach(var alias in root.Elements(ns+"alias"))
                {
                    var name=alias.Attribute("name")?.Value;
                    var wordId=alias.Attribute("styleId")?.Value;
                    if(string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(wordId))continue;
                    var canonical=ImportedStyleRole(main,wordId);
                    var style=StyleSetStore.ResolveStyle(catalogue,StyleIdentity(wordId))
                        ??(canonical==null?null:StyleSetStore.ResolveStyle(catalogue,canonical));
                    if(style!=null && !catalogue.Styles.ContainsKey(name))catalogue.Aliases[name]=style.Id;
                }
            }
            catch(XmlException) { }
            catch(InvalidDataException) { }
            catch(IOException) { }
        }
    }

    static W.Paragraph BuildHeaderFooterParagraph(string template)
    {
        var paragraph=new W.Paragraph();
        paragraph.Append(new W.ParagraphProperties(
            new W.Justification{Val=W.JustificationValues.Center}));
        var tokens=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            ["{page}"]="PAGE",
            ["{pages}"]="NUMPAGES",
            ["{filename}"]="FILENAME",
            ["{date}"]="DATE \\@ \"dd MMMM yyyy\"",
            ["{time}"]="TIME \\@ \"HH:mm\""
        };

        var index=0;
        while(index<template.Length)
        {
            var match=tokens
                .Select(pair=>(Index:template.IndexOf(pair.Key,index,StringComparison.OrdinalIgnoreCase),Token:pair.Key,Field:pair.Value))
                .Where(x=>x.Index>=0)
                .OrderBy(x=>x.Index)
                .FirstOrDefault();
            if(match.Token==null)
            {
                AppendPlainText(paragraph,template[index..]);
                break;
            }
            if(match.Index>index)AppendPlainText(paragraph,template[index..match.Index]);
            AppendField(paragraph,match.Field,match.Token);
            index=match.Index+match.Token.Length;
        }
        return paragraph;
    }

    static void AppendPlainText(W.Paragraph paragraph,string text)
    {
        if(text.Length==0)return;
        var buffer=new StringBuilder();
        void Flush()
        {
            if(buffer.Length==0)return;
            paragraph.Append(new W.Run(new W.Text(buffer.ToString()){Space=SpaceProcessingModeValues.Preserve}));
            buffer.Clear();
        }
        foreach(var character in text)
        {
            if(character=='\t')
            {
                Flush();
                paragraph.Append(new W.Run(new W.TabChar()));
            }
            else if(character is '\r' or '\n')
            {
                if(character=='\n')continue;
                Flush();
                paragraph.Append(new W.Run(new W.Break()));
            }
            else buffer.Append(character);
        }
        Flush();
    }

    static void AppendField(W.Paragraph paragraph,string instruction,string fallback)
    {
        paragraph.Append(new W.Run(new W.FieldChar{FieldCharType=W.FieldCharValues.Begin}));
        paragraph.Append(new W.Run(new W.FieldCode(" "+instruction+" "){Space=SpaceProcessingModeValues.Preserve}));
        paragraph.Append(new W.Run(new W.FieldChar{FieldCharType=W.FieldCharValues.Separate}));
        paragraph.Append(new W.Run(new W.Text(fallback)));
        paragraph.Append(new W.Run(new W.FieldChar{FieldCharType=W.FieldCharValues.End}));
    }

    static string ReadHeaderFooter(OpenXmlElement root)
    {
        var result=new StringBuilder();
        var inField=false;
        var fieldCode="";
        foreach(var element in root.Descendants())
        {
            if(element is W.FieldChar fieldCharacter)
            {
                var type=fieldCharacter.FieldCharType?.Value;
                if(type==W.FieldCharValues.Begin)
                {
                    inField=true;
                    fieldCode="";
                }
                else if(type==W.FieldCharValues.End)
                {
                    var code=fieldCode.Trim().ToUpperInvariant();
                    if(code.StartsWith("NUMPAGES"))result.Append("{pages}");
                    else if(code.StartsWith("PAGE"))result.Append("{page}");
                    else if(code.StartsWith("FILENAME"))result.Append("{filename}");
                    else if(code.StartsWith("DATE"))result.Append("{date}");
                    else if(code.StartsWith("TIME"))result.Append("{time}");
                    inField=false;
                    fieldCode="";
                }
            }
            else if(element is W.FieldCode code && inField)fieldCode+=code.Text;
            else if(element is W.Text text && !inField)result.Append(text.Text);
            else if(element is W.TabChar && !inField)result.Append('\t');
            else if(element is W.Break && !inField)result.AppendLine();
        }
        return result.ToString().TrimEnd('\r','\n');
    }

    static void AppendBlocks(
        MainDocumentPart main,OpenXmlCompositeElement target,IEnumerable<Block> blocks,ref uint imageId)
    {
        foreach(var block in blocks)
        {
            switch(block)
            {
                case Paragraph paragraph:
                    target.Append(ToWordParagraph(main,paragraph,ref imageId));
                    break;
                case Table table:
                    target.Append(ToWordTable(main,table,ref imageId));
                    break;
                case List list:
                    AppendList(main,target,list,ref imageId);
                    break;
                case Section section:
                    AppendBlocks(main,target,section.Blocks,ref imageId);
                    break;
            }
        }
    }

    static W.Paragraph ToWordParagraph(MainDocumentPart main,Paragraph paragraph,ref uint imageId)
    {
        var wordParagraph=new W.Paragraph();
        var properties=new W.ParagraphProperties();
        var style=DetectStyleId(main,paragraph);
        if(style!=null)properties.Append(new W.ParagraphStyleId{Val=style});
        properties.Append(new W.KeepNext{Val=paragraph.KeepWithNext});
        properties.Append(new W.KeepLines{Val=paragraph.KeepTogether});
        properties.Append(new W.PageBreakBefore{Val=paragraph.BreakPageBefore});

        if(paragraph.Background is SolidColorBrush paragraphBackground && paragraphBackground.Color.A>0)
            properties.Append(new W.Shading
            {
                Val=W.ShadingPatternValues.Clear,
                Color="auto",
                Fill=Rgb(paragraphBackground.Color)
            });

        var spacing=new W.SpacingBetweenLines();
        var hasSpacing=false;
        if(Math.Abs(paragraph.Margin.Top)>0.01)
        {
            spacing.Before=Twips(paragraph.Margin.Top);
            hasSpacing=true;
        }
        if(Math.Abs(paragraph.Margin.Bottom)>0.01)
        {
            spacing.After=Twips(paragraph.Margin.Bottom);
            hasSpacing=true;
        }
        if(!double.IsNaN(paragraph.LineHeight) && paragraph.LineHeight>0)
        {
            spacing.Line=Twips(paragraph.LineHeight);
            spacing.LineRule=paragraph.LineStackingStrategy==LineStackingStrategy.BlockLineHeight
                ?W.LineSpacingRuleValues.Exact:W.LineSpacingRuleValues.AtLeast;
            hasSpacing=true;
        }
        if(hasSpacing)properties.Append(spacing);

        var indentation=new W.Indentation();
        var hasIndentation=false;
        if(Math.Abs(paragraph.Margin.Left)>0.01)
        {
            indentation.Left=Twips(paragraph.Margin.Left);
            hasIndentation=true;
        }
        if(Math.Abs(paragraph.Margin.Right)>0.01)
        {
            indentation.Right=Twips(paragraph.Margin.Right);
            hasIndentation=true;
        }
        if(Math.Abs(paragraph.TextIndent)>0.01)
        {
            if(paragraph.TextIndent>0)indentation.FirstLine=Twips(paragraph.TextIndent);
            else indentation.Hanging=Twips(-paragraph.TextIndent);
            hasIndentation=true;
        }
        if(hasIndentation)properties.Append(indentation);

        var alignment=W.JustificationValues.Left;
        if(paragraph.TextAlignment==TextAlignment.Center)alignment=W.JustificationValues.Center;
        else if(paragraph.TextAlignment==TextAlignment.Right)alignment=W.JustificationValues.Right;
        else if(paragraph.TextAlignment==TextAlignment.Justify)alignment=W.JustificationValues.Both;
        properties.Append(new W.Justification{Val=alignment});

        wordParagraph.Append(properties);
        AppendInlines(main,wordParagraph,paragraph.Inlines,ref imageId);
        return wordParagraph;
    }

    static string Twips(double dip)=>Math.Max(0,(int)Math.Round(dip*15)).ToString();

    static void EnsureNumbering(MainDocumentPart main)
    {
        var part=main.NumberingDefinitionsPart??main.AddNewPart<NumberingDefinitionsPart>();
        if(part.Numbering!=null)return;

        var definitions=new (int Id,W.NumberFormatValues Format,string LevelText)[]
        {
            (1,W.NumberFormatValues.Bullet,"•"),
            (2,W.NumberFormatValues.Decimal,"%1."),
            (3,W.NumberFormatValues.LowerLetter,"%1."),
            (4,W.NumberFormatValues.UpperLetter,"%1."),
            (5,W.NumberFormatValues.LowerRoman,"%1."),
            (6,W.NumberFormatValues.UpperRoman,"%1.")
        };
        var numbering=new W.Numbering();
        foreach(var definition in definitions)
        {
            var abstractNumber=new W.AbstractNum{AbstractNumberId=definition.Id};
            abstractNumber.Append(new W.MultiLevelType{Val=W.MultiLevelValues.SingleLevel});
            abstractNumber.Append(new W.Level(
                new W.StartNumberingValue{Val=1},
                new W.NumberingFormat{Val=definition.Format},
                new W.LevelText{Val=definition.LevelText},
                new W.LevelJustification{Val=W.LevelJustificationValues.Left},
                new W.PreviousParagraphProperties(new W.Indentation{Left="720",Hanging="360"}))
            {LevelIndex=0});
            numbering.Append(abstractNumber);
        }
        foreach(var definition in definitions)
            numbering.Append(new W.NumberingInstance(new W.AbstractNumId{Val=definition.Id}){NumberID=definition.Id});
        part.Numbering=numbering;
        part.Numbering.Save();
    }

    static NumberingInfo? GetNumberingInfo(MainDocumentPart main,W.Paragraph paragraph)
    {
        var properties=paragraph.ParagraphProperties?.NumberingProperties;
        var numberId=properties?.NumberingId?.Val?.Value;
        if(numberId==null)return null;
        var level=properties?.NumberingLevelReference?.Val?.Value??0;
        var numbering=main.NumberingDefinitionsPart?.Numbering;
        if(numbering==null)return new NumberingInfo(numberId.Value,level,TextMarkerStyle.Disc);

        var instance=numbering.Elements<W.NumberingInstance>()
            .FirstOrDefault(x=>x.NumberID?.Value==numberId.Value);
        var abstractId=instance?.AbstractNumId?.Val?.Value;
        var abstractNumber=numbering.Elements<W.AbstractNum>()
            .FirstOrDefault(x=>x.AbstractNumberId?.Value==abstractId);
        var levelDefinition=abstractNumber?.Elements<W.Level>()
            .FirstOrDefault(x=>x.LevelIndex?.Value==level)
            ??abstractNumber?.Elements<W.Level>().FirstOrDefault();
        var format=levelDefinition?.NumberingFormat?.Val?.Value;
        var marker=TextMarkerStyle.Disc;
        if(format==W.NumberFormatValues.Decimal)marker=TextMarkerStyle.Decimal;
        else if(format==W.NumberFormatValues.LowerLetter)marker=TextMarkerStyle.LowerLatin;
        else if(format==W.NumberFormatValues.UpperLetter)marker=TextMarkerStyle.UpperLatin;
        else if(format==W.NumberFormatValues.LowerRoman)marker=TextMarkerStyle.LowerRoman;
        else if(format==W.NumberFormatValues.UpperRoman)marker=TextMarkerStyle.UpperRoman;
        return new NumberingInfo(numberId.Value,level,marker);
    }

    static int NumberIdFor(TextMarkerStyle style)=>style switch
    {
        TextMarkerStyle.Decimal=>2,
        TextMarkerStyle.LowerLatin=>3,
        TextMarkerStyle.UpperLatin=>4,
        TextMarkerStyle.LowerRoman=>5,
        TextMarkerStyle.UpperRoman=>6,
        _=>1
    };

    static void AppendList(
        MainDocumentPart main,OpenXmlCompositeElement target,List list,ref uint imageId)
    {
        var numberId=NumberIdFor(list.MarkerStyle);
        foreach(var item in list.ListItems)
        foreach(var block in item.Blocks)
        {
            if(block is Paragraph paragraph)
            {
                var wordParagraph=ToWordParagraph(main,paragraph,ref imageId);
                wordParagraph.ParagraphProperties??=new W.ParagraphProperties();
                wordParagraph.ParagraphProperties.NumberingProperties=new W.NumberingProperties(
                    new W.NumberingLevelReference{Val=0},
                    new W.NumberingId{Val=numberId});
                target.Append(wordParagraph);
            }
            else if(block is Table table)target.Append(ToWordTable(main,table,ref imageId));
            else if(block is Section section)AppendBlocks(main,target,section.Blocks,ref imageId);
        }
    }

    static void AppendInlines(
        MainDocumentPart main,OpenXmlCompositeElement target,InlineCollection inlines,ref uint imageId)
    {
        foreach(var inline in inlines)
        {
            if(inline is Run run)target.Append(ToWordRun(run));
            else if(inline is LineBreak)target.Append(new W.Run(new W.Break()));
            else if(inline is Hyperlink link && DocumentAddress.Allowed(link.NavigateUri))
            {
                var relationship=main.AddHyperlinkRelationship(link.NavigateUri!,true);
                var wordLink=new W.Hyperlink{Id=relationship.Id};
                AppendInlines(main,wordLink,link.Inlines,ref imageId);
                target.Append(wordLink);
            }
            else if(inline is Span span)AppendInlines(main,target,span.Inlines,ref imageId);
            else if(inline is InlineUIContainer container &&
                    container.Child is Image image &&
                    VectorImageSupport.GetBitmapSource(image) is BitmapSource bitmap)
                target.Append(ToWordImageRun(main,bitmap,image,ref imageId));
        }
    }

    static W.Run ToWordRun(Run run)
    {
        var effective=new TextRange(run.ContentStart,run.ContentEnd);
        var properties=new W.RunProperties();

        var fontValue=effective.GetPropertyValue(TextElement.FontFamilyProperty);
        var font=fontValue is FontFamily family?family:run.FontFamily;
        if(!string.IsNullOrWhiteSpace(font?.Source))
            properties.Append(new W.RunFonts{Ascii=font.Source,HighAnsi=font.Source});

        var weightValue=effective.GetPropertyValue(TextElement.FontWeightProperty);
        var weight=weightValue is FontWeight fontWeight?fontWeight:run.FontWeight;
        properties.Append(new W.Bold{Val=weight.ToOpenTypeWeight()>=600});

        var styleValue=effective.GetPropertyValue(TextElement.FontStyleProperty);
        var style=styleValue is FontStyle fontStyle?fontStyle:run.FontStyle;
        properties.Append(new W.Italic{Val=style==FontStyles.Italic});

        var decorationValue=effective.GetPropertyValue(Inline.TextDecorationsProperty);
        var decorations=decorationValue as TextDecorationCollection??run.TextDecorations;
        if(HasDecoration(decorations,TextDecorationLocation.Strikethrough))properties.Append(new W.Strike());

        var foregroundValue=effective.GetPropertyValue(TextElement.ForegroundProperty);
        var foreground=foregroundValue as SolidColorBrush??run.Foreground as SolidColorBrush;
        if(foreground!=null && foreground.Color.A>0)
            properties.Append(new W.Color{Val=Rgb(foreground.Color)});

        var sizeValue=effective.GetPropertyValue(TextElement.FontSizeProperty);
        var size=sizeValue is double fontSize?fontSize:run.FontSize;
        if(!double.IsNaN(size) && size>0)
            properties.Append(new W.FontSize{Val=((int)Math.Round(size*72/96*2)).ToString()});

        var background=EffectiveInlineBackground(run);
        var highlight=background!=null && background.Color.A>0?ToWordHighlight(background.Color):null;
        // A close palette match can erase a pending colour change on exchange.
        // Use shading for non-palette RGB values.
        if(highlight!=null && BrushFromHighlight(highlight.Value)?.Color!=background!.Color)highlight=null;
        if(highlight!=null)properties.Append(new W.Highlight{Val=highlight});
        properties.Append(new W.Underline{Val=HasDecoration(decorations,TextDecorationLocation.Underline)
            ?W.UnderlineValues.Single:W.UnderlineValues.None});
        if(background!=null && background.Color.A>0 && highlight==null)
        {
            properties.Append(new W.Shading
            {
                Val=W.ShadingPatternValues.Clear,
                Color="auto",
                Fill=Rgb(background.Color)
            });
        }

        var baselineValue=effective.GetPropertyValue(Inline.BaselineAlignmentProperty);
        var baseline=baselineValue is BaselineAlignment alignment?alignment:run.BaselineAlignment;
        if(baseline==BaselineAlignment.Superscript)
            properties.Append(new W.VerticalTextAlignment{Val=W.VerticalPositionValues.Superscript});
        else if(baseline==BaselineAlignment.Subscript)
            properties.Append(new W.VerticalTextAlignment{Val=W.VerticalPositionValues.Subscript});

        var language=run.Language?.IetfLanguageTag;
        if(!string.IsNullOrWhiteSpace(language))properties.Append(new W.Languages{Val=language});
        return new W.Run(properties,new W.Text(run.Text??""){Space=SpaceProcessingModeValues.Preserve});
    }

    static SolidColorBrush? EffectiveInlineBackground(Run run)
    {
        if(run.ReadLocalValue(TextElement.BackgroundProperty) is SolidColorBrush local && local.Color.A>0)
            return local;

        DependencyObject? current=run.Parent as DependencyObject;
        while(current is Span span)
        {
            if(span.ReadLocalValue(TextElement.BackgroundProperty) is SolidColorBrush spanBackground && spanBackground.Color.A>0)
                return spanBackground;
            current=span.Parent as DependencyObject;
        }
        return null;
    }

    static bool HasDecoration(TextDecorationCollection? collection,TextDecorationLocation location)
        =>collection?.Any(x=>x.Location==location)==true;

    static string Rgb(System.Windows.Media.Color colour)
        =>$"{colour.R:X2}{colour.G:X2}{colour.B:X2}";

    static W.HighlightColorValues? ToWordHighlight(System.Windows.Media.Color colour)
    {
        if(colour.R>220 && colour.G>210 && colour.B<120)return W.HighlightColorValues.Yellow;
        if(colour.R<120 && colour.G>190 && colour.B<120)return W.HighlightColorValues.Green;
        if(colour.R<120 && colour.G>190 && colour.B>190)return W.HighlightColorValues.Cyan;
        if(colour.R>220 && colour.G<150 && colour.B>180)return W.HighlightColorValues.Magenta;
        if(colour.R>220 && colour.G<140 && colour.B<140)return W.HighlightColorValues.Red;
        if(colour.R<130 && colour.G<160 && colour.B>200)return W.HighlightColorValues.Blue;
        return null;
    }

    static SolidColorBrush? BrushFromHighlight(W.HighlightColorValues value)
    {
        System.Windows.Media.Color colour;
        if(value==W.HighlightColorValues.Yellow)colour=Colors.Yellow;
        else if(value==W.HighlightColorValues.Green)colour=Colors.Lime;
        else if(value==W.HighlightColorValues.Cyan)colour=Colors.Cyan;
        else if(value==W.HighlightColorValues.Magenta)colour=Colors.Magenta;
        else if(value==W.HighlightColorValues.Red)colour=Colors.Red;
        else if(value==W.HighlightColorValues.Blue)colour=Colors.Blue;
        else if(value==W.HighlightColorValues.DarkYellow)colour=Color.FromRgb(128,128,0);
        else if(value==W.HighlightColorValues.DarkGreen)colour=Color.FromRgb(0,128,0);
        else if(value==W.HighlightColorValues.DarkCyan)colour=Color.FromRgb(0,128,128);
        else if(value==W.HighlightColorValues.DarkMagenta)colour=Color.FromRgb(128,0,128);
        else if(value==W.HighlightColorValues.DarkRed)colour=Color.FromRgb(128,0,0);
        else if(value==W.HighlightColorValues.DarkBlue)colour=Color.FromRgb(0,0,128);
        else if(value==W.HighlightColorValues.LightGray)colour=Colors.LightGray;
        else if(value==W.HighlightColorValues.DarkGray)colour=Colors.DarkGray;
        else if(value==W.HighlightColorValues.Black)colour=Colors.Black;
        else return null;
        var brush=new SolidColorBrush(colour);
        brush.Freeze();
        return brush;
    }

    internal static W.Run ToWordImageRun(
        OpenXmlPart main,BitmapSource bitmap,Image image,ref uint imageId)
    {
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=new MemoryStream();
        encoder.Save(stream);
        stream.Position=0;

        var part=main switch
        {
            MainDocumentPart document70=>document70.AddImagePart(ImagePartType.Png),
            WordprocessingCommentsPart comments70=>comments70.AddNewPart<ImagePart>("image/png"),
            _=>throw new InvalidOperationException("Unsupported picture location.")
        };
        part.FeedData(stream);
        var relationshipId=main.GetIdOfPart(part);
        var widthDip=!double.IsNaN(image.Width)&&image.Width>0
            ?image.Width
            :(image.ActualWidth>0?image.ActualWidth:bitmap.PixelWidth*96.0/Math.Max(1,bitmap.DpiX));
        var heightDip=!double.IsNaN(image.Height)&&image.Height>0
            ?image.Height
            :(image.ActualHeight>0?image.ActualHeight:bitmap.PixelHeight*96.0/Math.Max(1,bitmap.DpiY));
        var cx=(long)Math.Max(1,widthDip*9525);
        var cy=(long)Math.Max(1,heightDip*9525);
        var id=imageId++;

        var nonVisual=new PIC.NonVisualPictureProperties(
            new PIC.NonVisualDrawingProperties{Id=id,Name=$"CtrlZed Picture {id}.png"},
            new PIC.NonVisualPictureDrawingProperties());
        var blipFill=new PIC.BlipFill(
            new A.Blip{Embed=relationshipId},
            new A.Stretch(new A.FillRectangle()));
        var shapeProperties=new PIC.ShapeProperties(
            new A.Transform2D(
                new A.Offset{X=0L,Y=0L},
                new A.Extents{Cx=cx,Cy=cy}),
            new A.PresetGeometry(new A.AdjustValueList()){Preset=A.ShapeTypeValues.Rectangle});
        var picture=new PIC.Picture(nonVisual,blipFill,shapeProperties);
        var graphicData=new A.GraphicData(picture)
        {
            Uri="http://schemas.openxmlformats.org/drawingml/2006/picture"
        };
        var graphic=new A.Graphic(graphicData);
        var inline=new DW.Inline(
            new DW.Extent{Cx=cx,Cy=cy},
            new DW.EffectExtent{LeftEdge=0L,TopEdge=0L,RightEdge=0L,BottomEdge=0L},
            new DW.DocProperties
            {
                Id=id,
                Name=$"CtrlZed Picture {id}",
                Description=image.ToolTip?.ToString()??""
            },
            new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks{NoChangeAspect=true}),
            graphic)
        {
            DistanceFromTop=0U,
            DistanceFromBottom=0U,
            DistanceFromLeft=0U,
            DistanceFromRight=0U
        };
        return new W.Run(new W.Drawing(inline));
    }

    static W.Table ToWordTable(MainDocumentPart main,Table table,ref uint imageId)
    {
        var wordTable=new W.Table();
        wordTable.AppendChild(new W.TableProperties());
        const string ns="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        static OpenXmlElement Margin(OpenXmlElement side,double size)
        {
            side.SetAttribute(new OpenXmlAttribute("w","w",ns,Twips(TableSizing.Gap(size))));
            side.SetAttribute(new OpenXmlAttribute("w","type",ns,"dxa"));
            return side;
        }
        static W.BorderType Line(W.BorderType side,double size,string colour)
        {
            side.Val=size>0?W.BorderValues.Single:W.BorderValues.Nil;
            if(size>0){side.Size=(uint)Math.Clamp(Math.Round(size*6),2,96);side.Color=colour;}
            return side;
        }
        var fit=TableSizing.Current(table);
        if(fit!=null)
        {
            var props=wordTable.GetFirstChild<W.TableProperties>()!;
            props.PrependChild(new W.TableJustification{Val=fit.Alignment=="Centre"?W.TableRowAlignmentValues.Center:
                fit.Alignment=="Right"?W.TableRowAlignmentValues.Right:W.TableRowAlignmentValues.Left});
            props.PrependChild(new W.TableWidth{Type=W.TableWidthUnitValues.Pct,Width=Math.Round(fit.Percent*50).ToString()});
            props.Append(new W.TableLayout{Type=W.TableLayoutValues.Fixed});
        }
        var grid=new W.TableGrid();
        foreach(var column in table.Columns)
        {
            var gridColumn=new W.GridColumn();
            if(column.Width.IsAbsolute && column.Width.Value>0)gridColumn.Width=Twips(column.Width.Value);
            grid.Append(gridColumn);
        }
        wordTable.Append(grid);

        int remaining=TableDetails.HeadingCount(table);
        foreach(var group in table.RowGroups)
        {
          var map=new CellGrid(group);
          for(int r=0;r<group.Rows.Count;r++)
          {
            var wordRow=new W.TableRow();
            if(remaining-- > 0)wordRow.Append(new W.TableRowProperties(new W.TableHeader()));
            foreach(var slot in map.Area(r,r,0,map.Count-1).OrderBy(x=>x.Col))
            {
                var cell=slot.Cell;
                var wordCell=new W.TableCell();
                var cellProperties=new W.TableCellProperties();
                if(fit!=null && slot.Right<table.Columns.Count)
                    cellProperties.Append(new W.TableCellWidth{Type=W.TableWidthUnitValues.Dxa,Width=Twips(table.Columns.Skip(slot.Col).Take(cell.ColumnSpan).Sum(c=>c.Width.Value))});
                if(cell.ColumnSpan>1)cellProperties.Append(new W.GridSpan{Val=cell.ColumnSpan});
                if(cell.RowSpan>1)cellProperties.Append(new W.VerticalMerge{Val=slot.Row==r?W.MergedCellValues.Restart:W.MergedCellValues.Continue});
                var ink=cell.BorderBrush is SolidColorBrush pen?Rgb(pen.Color):"auto";
                var edges=cell.BorderThickness;
                cellProperties.Append(new W.TableCellBorders(Line(new W.TopBorder(),edges.Top,ink),
                    Line(new W.LeftBorder(),edges.Left,ink),Line(new W.BottomBorder(),edges.Bottom,ink),Line(new W.RightBorder(),edges.Right,ink)));
                if(cell.Background is SolidColorBrush background && background.Color.A>0)
                    cellProperties.Append(new W.Shading
                    {
                        Val=W.ShadingPatternValues.Clear,
                        Color="auto",
                        Fill=Rgb(background.Color)
                    });
                var pad=TableLayout.Read(cell).Base;
                cellProperties.Append(new W.TableCellMargin(Margin(new W.TopMargin(),pad.Top),Margin(new W.LeftMargin(),pad.Left),
                    Margin(new W.BottomMargin(),pad.Bottom),Margin(new W.RightMargin(),pad.Right)));
                wordCell.Append(cellProperties);
                if(slot.Row==r)AppendBlocks(main,wordCell,cell.Blocks,ref imageId);
                if(!wordCell.Elements<W.Paragraph>().Any())wordCell.Append(new W.Paragraph());
                wordRow.Append(wordCell);
            }
            wordTable.Append(wordRow);
          }
        }
        return wordTable;
    }

    static Paragraph FromWordParagraph(MainDocumentPart main,W.Paragraph source)
    {
        var result=new Paragraph();
        var style=source.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
        var effectiveStyle=style??main.StyleDefinitionsPart?.Styles?.Elements<W.Style>()
            .FirstOrDefault(item=>item.Type?.Value==W.StyleValues.Paragraph && item.Default?.Value==true)?.StyleId?.Value;
        var role=ImportedStyleRole(main,effectiveStyle);
        ImportedParagraphStyles.Add(result,new ImportedParagraphStyle(style??effectiveStyle,role));
        if(role!=null)
            result.Tag=MainWindow.ParagraphStyleTagPrefix+(StyleSetStore.ParagraphStyleNames.Contains(role,StringComparer.OrdinalIgnoreCase)
                ?role:"#"+StyleIdentity(effectiveStyle??role));
        if(!string.IsNullOrWhiteSpace(effectiveStyle))ApplyImportedStyle(main,result,effectiveStyle);
        ApplyParagraphProperties(result,source.ParagraphProperties);
        AppendParagraphContent(main,result,source);
        return result;
    }

    static void AppendParagraphContent(MainDocumentPart main,Paragraph target,OpenXmlElement parent,Hyperlink? enclosingLink=null)
    {
        var destination=enclosingLink?.Inlines??target.Inlines;
        foreach(var child in parent.ChildElements)
        {
            if(child is W.ParagraphProperties)continue;
            if(child is W.Run run)
            {
                foreach(var item in run.ChildElements)
                {
                    if(item is W.Text text)destination.Add(FromWordRun(main,target,run,text.Text));
                    else if(item is W.TabChar)destination.Add(FromWordRun(main,target,run,"\t"));
                    else if(item is W.Break || item.LocalName=="cr")destination.Add(new LineBreak());
                    else if(item.LocalName=="noBreakHyphen")destination.Add(FromWordRun(main,target,run,"‑"));
                    else if(item.LocalName=="softHyphen")destination.Add(FromWordRun(main,target,run,"\u00AD"));
                    else if(item is W.Drawing drawing)
                    {
                        var image=FromWordDrawing(main,drawing);
                        if(image!=null)destination.Add(new InlineUIContainer(image));
                    }
                }
            }
            else if(child is W.Hyperlink wordLink && enclosingLink==null &&
                    main.HyperlinkRelationships.FirstOrDefault(r=>r.Id==wordLink.Id?.Value && r.IsExternal) is {} relationship &&
                    DocumentAddress.Allowed(relationship.Uri))
            {
                var link=new Hyperlink{NavigateUri=relationship.Uri};
                destination.Add(link);
                AppendParagraphContent(main,target,wordLink,link);
            }
            else if(child is OpenXmlCompositeElement composite)
                AppendParagraphContent(main,target,composite,enclosingLink);
        }
    }

    static Image? FromWordDrawing(MainDocumentPart main,W.Drawing drawing)
    {
        var relationshipId=drawing.Descendants<A.Blip>().FirstOrDefault()?.Embed?.Value;
        if(string.IsNullOrWhiteSpace(relationshipId))return null;
        if(!main.TryGetPartById(relationshipId,out var relatedPart) || relatedPart is not ImagePart part)return null;

        // A compressed package part can expose a non-seekable stream. WPF
        // downloads those streams asynchronously even with OnLoad, so closing
        // the package stream after EndInit can race its background inflater.
        // Give the decoder a complete, seekable copy before it sees the data.
        using var imageData=new MemoryStream();
        using(var stream=part.GetStream(FileMode.Open,FileAccess.Read))stream.CopyTo(imageData);
        imageData.Position=0;
        var bitmap=new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption=BitmapCacheOption.OnLoad;
        bitmap.StreamSource=imageData;
        bitmap.EndInit();
        bitmap.Freeze();
        var extent=drawing.Descendants<DW.Extent>().FirstOrDefault();
        var image=new Image{Source=bitmap,Stretch=Stretch.Uniform,Margin=new Thickness(4)};
        if(extent?.Cx?.Value is long cx && cx>0)image.Width=cx/9525.0;
        if(extent?.Cy?.Value is long cy && cy>0)image.Height=cy/9525.0;
        var description=drawing.Descendants<DW.DocProperties>().FirstOrDefault()?.Description?.Value;
        if(!string.IsNullOrWhiteSpace(description))image.ToolTip=description;
        return image;
    }

    static Run FromWordRun(MainDocumentPart main,Paragraph paragraph,W.Run source,string text)
    {
        var result=new Run(text);
        if(ImportedParagraphStyles.TryGetValue(paragraph,out var original))
            foreach(var inherited in StyleChain(main,original.Id??"Normal"))
                ApplyTextProperties(result,inherited.StyleRunProperties);
        ApplyTextProperties(result,source.RunProperties);
        return result;
    }

    // Historical direct properties inherit the paragraph style, not the current run.
    // Use the same style chain and units as ordinary Word text.
    internal static ReviewStyle HistoricalStyle(MainDocumentPart main,string? paragraphStyle,XElement? properties)
    {
        var prototype=new Run("X");
        paragraphStyle??=main.StyleDefinitionsPart?.Styles?.Elements<W.Style>()
            .FirstOrDefault(item=>item.Type?.Value==W.StyleValues.Paragraph && item.Default?.Value==true)?.StyleId?.Value;
        foreach(var inherited in StyleChain(main,paragraphStyle??"Normal"))
            ApplyTextProperties(prototype,inherited.StyleRunProperties);
        if(properties!=null)
        {
            var direct=new W.RunProperties(properties.ToString(SaveOptions.DisableFormatting));
            foreach(var inherited in StyleChain(main,direct.GetFirstChild<W.RunStyle>()?.Val?.Value))
                ApplyTextProperties(prototype,inherited.StyleRunProperties);
            ApplyTextProperties(prototype,direct);
        }
        return ReviewFormatting.Style(prototype);
    }

    static void ApplyTextProperties(TextElement target,OpenXmlElement? properties)
    {
        if(properties==null)return;
        var bold=properties.GetFirstChild<W.Bold>();
        if(bold!=null)target.FontWeight=(bold.Val?.Value??true)?FontWeights.Bold:FontWeights.Normal;
        var italic=properties.GetFirstChild<W.Italic>();
        if(italic!=null)target.FontStyle=(italic.Val?.Value??true)?FontStyles.Italic:FontStyles.Normal;

        if(target is Inline inline)
        {
            var decorations=new TextDecorationCollection();
            var underline=properties.GetFirstChild<W.Underline>()?.Val?.Value;
            if(underline!=null && underline!=W.UnderlineValues.None)
                decorations.Add(TextDecorations.Underline[0]);
            var strike=properties.GetFirstChild<W.Strike>();
            if(strike!=null && (strike.Val?.Value??true))
                decorations.Add(TextDecorations.Strikethrough[0]);
            if(decorations.Count>0 || properties.GetFirstChild<W.Underline>()!=null || strike!=null)
                inline.TextDecorations=decorations;
        }

        var fonts=properties.GetFirstChild<W.RunFonts>();
        var font=fonts?.Ascii?.Value??fonts?.HighAnsi?.Value;
        if(!string.IsNullOrWhiteSpace(font))target.FontFamily=new FontFamily(font);
        var size=properties.GetFirstChild<W.FontSize>()?.Val?.Value;
        if(double.TryParse(size,out var halfPoints) && halfPoints>0)
            target.FontSize=halfPoints/2*96/72;

        var colour=properties.GetFirstChild<W.Color>()?.Val?.Value;
        if(TryBrush(colour,out var foreground))target.Foreground=foreground;
        var highlight=properties.GetFirstChild<W.Highlight>()?.Val?.Value;
        var highlightBrush=highlight==null?null:BrushFromHighlight(highlight.Value);
        if(highlightBrush!=null)target.Background=highlightBrush;
        else
        {
            var fill=properties.GetFirstChild<W.Shading>()?.Fill?.Value;
            if(TryBrush(fill,out var background))target.Background=background;
        }

        if(target is Inline baselineInline)
        {
            var vertical=properties.GetFirstChild<W.VerticalTextAlignment>()?.Val?.Value;
            if(vertical==W.VerticalPositionValues.Superscript)
                baselineInline.BaselineAlignment=BaselineAlignment.Superscript;
            else if(vertical==W.VerticalPositionValues.Subscript)
                baselineInline.BaselineAlignment=BaselineAlignment.Subscript;
        }
        var language=properties.GetFirstChild<W.Languages>()?.Val?.Value;
        if(!string.IsNullOrWhiteSpace(language))
        {
            try{target.Language=System.Windows.Markup.XmlLanguage.GetLanguage(language);}
            catch{ }
        }
    }

    static bool TryBrush(string? value,out SolidColorBrush brush)
    {
        brush=Brushes.Transparent;
        if(string.IsNullOrWhiteSpace(value) ||
           string.Equals(value,"auto",StringComparison.OrdinalIgnoreCase) ||
           value.Length!=6)return false;
        try
        {
            var colour=(System.Windows.Media.Color)ColorConverter.ConvertFromString("#"+value)!;
            brush=new SolidColorBrush(colour);
            brush.Freeze();
            return true;
        }
        catch{return false;}
    }

    static void ApplyParagraphProperties(Paragraph paragraph,OpenXmlElement? properties)
    {
        if(properties==null)return;
        var justification=properties.GetFirstChild<W.Justification>()?.Val?.Value;
        if(justification==W.JustificationValues.Left)paragraph.TextAlignment=TextAlignment.Left;
        else if(justification==W.JustificationValues.Center)paragraph.TextAlignment=TextAlignment.Center;
        else if(justification==W.JustificationValues.Right)paragraph.TextAlignment=TextAlignment.Right;
        else if(justification==W.JustificationValues.Both)paragraph.TextAlignment=TextAlignment.Justify;
        var pageBreak=properties.GetFirstChild<W.PageBreakBefore>();
        if(pageBreak!=null)paragraph.BreakPageBefore=pageBreak.Val?.Value??true;
        var keepLines=properties.GetFirstChild<W.KeepLines>();
        if(keepLines!=null)paragraph.KeepTogether=keepLines.Val?.Value??true;
        var keepNext=properties.GetFirstChild<W.KeepNext>();
        if(keepNext!=null)paragraph.KeepWithNext=keepNext.Val?.Value??true;

        var paragraphFill=properties.GetFirstChild<W.Shading>()?.Fill?.Value;
        if(TryBrush(paragraphFill,out var paragraphBackground))paragraph.Background=paragraphBackground;

        var margin=paragraph.Margin;
        var spacing=properties.GetFirstChild<W.SpacingBetweenLines>();
        if(spacing!=null)
        {
            margin=new Thickness(
                margin.Left,
                TryTwips(spacing.Before?.Value,margin.Top),
                margin.Right,
                TryTwips(spacing.After?.Value,margin.Bottom));
            paragraph.LineStackingStrategy=spacing.LineRule?.Value==W.LineSpacingRuleValues.Exact
                ?LineStackingStrategy.BlockLineHeight:LineStackingStrategy.MaxHeight;
            if(spacing.LineRule?.Value==W.LineSpacingRuleValues.Auto)paragraph.LineHeight=double.NaN;
            else if(double.TryParse(spacing.Line?.Value,out var line) && line>0)
                paragraph.LineHeight=line/15.0;
        }
        var indentation=properties.GetFirstChild<W.Indentation>();
        if(indentation!=null)
        {
            margin=new Thickness(
                TryTwips(indentation.Left?.Value,margin.Left),
                margin.Top,
                TryTwips(indentation.Right?.Value,margin.Right),
                margin.Bottom);
            if(double.TryParse(indentation.FirstLine?.Value,out var first))paragraph.TextIndent=first/15.0;
            else if(double.TryParse(indentation.Hanging?.Value,out var hanging))paragraph.TextIndent=-hanging/15.0;
        }
        paragraph.Margin=margin;
    }

    static double TryTwips(string? value,double fallback)
        =>double.TryParse(value,out var twips)?twips/15.0:fallback;

    static Table FromWordTable(MainDocumentPart main,W.Table source)
    {
        var table=new Table
        {
            CellSpacing=0,
            BorderBrush=Brushes.Gray,
            BorderThickness=new Thickness(1),
            Margin=new Thickness(0,8,0,8)
        };
        var rows=source.Elements<W.TableRow>().ToList();
        var maxColumns=rows.Select(row=>row.Elements<W.TableCell>()
                .Sum(cell=>(int)(cell.TableCellProperties?.GetFirstChild<W.GridSpan>()?.Val?.Value??1)))
            .DefaultIfEmpty(1).Max();
        for(var i=0;i<maxColumns;i++)table.Columns.Add(new TableColumn());

        var gridWidths=source.GetFirstChild<W.TableGrid>()?.Elements<W.GridColumn>().ToList();
        if(gridWidths!=null)
        {
            for(var i=0;i<Math.Min(gridWidths.Count,table.Columns.Count);i++)
                if(double.TryParse(gridWidths[i].Width?.Value,out var twips) && twips>0)
                    table.Columns[i].Width=new GridLength(twips/15.0);
        }

        var group=new TableRowGroup();
        table.RowGroups.Add(group);
        var vertical=new Dictionary<int,TableCell>();
        int headings=0;
        static double ReadMargin(OpenXmlElement? element)
        {
            var raw=element?.GetAttributes().FirstOrDefault(a=>a.LocalName=="w").Value;
            return Math.Clamp(TryTwips(raw,5),0,32000);
        }
        static double Weight(W.BorderType? line)=>line==null?0.5:
            line.Val?.Value==W.BorderValues.Nil || line.Val?.Value==W.BorderValues.None?0:(line.Size?.Value??4U)/6d;
        foreach(var row in rows)
        {
            var header=row.GetFirstChild<W.TableRowProperties>()?.GetFirstChild<W.TableHeader>();
            if(group.Rows.Count==headings && header!=null && header.Val?.Value!=W.OnOffOnlyValues.Off)headings++;
            int col=0;
            var tableRow=new TableRow();
            group.Rows.Add(tableRow);
            foreach(var cell in row.Elements<W.TableCell>())
            {
                var properties=cell.TableCellProperties;
                var tableCell=new TableCell
                {
                    BorderBrush=Brushes.LightGray,
                    BorderThickness=new Thickness(0.5),
                    Padding=new Thickness(5),
                    ColumnSpan=(int)(properties?.GetFirstChild<W.GridSpan>()?.Val?.Value??1)
                };
                if(properties?.GetFirstChild<W.TableCellMargin>() is {} m)
                    tableCell.Padding=new Thickness(ReadMargin(m.LeftMargin),ReadMargin(m.TopMargin),ReadMargin(m.RightMargin),ReadMargin(m.BottomMargin));
                if(properties?.GetFirstChild<W.TableCellBorders>() is {} borders)
                {
                    table.BorderThickness=new Thickness(0);
                    tableCell.BorderThickness=new Thickness(Weight(borders.GetFirstChild<W.LeftBorder>()),Weight(borders.GetFirstChild<W.TopBorder>()),
                        Weight(borders.GetFirstChild<W.RightBorder>()),Weight(borders.GetFirstChild<W.BottomBorder>()));
                    if(TryBrush(borders.Elements<W.BorderType>().Select(b=>b.Color?.Value).FirstOrDefault(v=>v!=null),out var ink))tableCell.BorderBrush=ink;
                }
                var fill=properties?.GetFirstChild<W.Shading>()?.Fill?.Value;
                if(TryBrush(fill,out var background))tableCell.Background=background;
                foreach(var paragraph in cell.Elements<W.Paragraph>())
                    tableCell.Blocks.Add(FromWordParagraph(main,paragraph));
                foreach(var nestedTable in cell.Elements<W.Table>())
                    tableCell.Blocks.Add(FromWordTable(main,nestedTable));
                if(tableCell.Blocks.Count==0)tableCell.Blocks.Add(new Paragraph());
                int start=col;col+=tableCell.ColumnSpan;
                var merge=properties?.GetFirstChild<W.VerticalMerge>();
                if(merge!=null && merge.Val?.Value!=W.MergedCellValues.Restart && vertical.TryGetValue(start,out var above) && above.ColumnSpan==tableCell.ColumnSpan)
                {
                    above.RowSpan++;
                    foreach(var block in tableCell.Blocks.ToArray())
                    {
                        if(block is Paragraph empty && empty.Inlines.Count==0)continue;
                        tableCell.Blocks.Remove(block);above.Blocks.Add(block);
                    }
                    continue;
                }
                if(merge?.Val?.Value==W.MergedCellValues.Restart)vertical[start]=tableCell;
                else vertical.Remove(start);
                tableRow.Cells.Add(tableCell);
            }
        }
        if(headings>0)TableDetails.Headings(table,headings);
        var props=source.GetFirstChild<W.TableProperties>();
        var width=props?.GetFirstChild<W.TableWidth>();
        if(width?.Type?.Value==W.TableWidthUnitValues.Pct && int.TryParse(width.Width?.Value,out int pct) &&
            pct>0 && pct<=5000 && maxColumns>0 && new CellGrid(group).Count==maxColumns)
        {
            var align=props?.GetFirstChild<W.TableJustification>()?.Val?.Value;
            var shares=table.Columns.Select(c=>c.Width.IsAbsolute?Math.Max(1,c.Width.Value):1).ToArray();
            TableSizing.Set(table,new(pct/50d,align==W.TableRowAlignmentValues.Center?"Centre":
                align==W.TableRowAlignmentValues.Right?"Right":"Left",shares),shares.Sum()*5000/pct);
        }
        return table;
    }

    static string? DetectStyleId(MainDocumentPart main,Paragraph paragraph)
    {
        if(paragraph.Tag is string role && role.StartsWith(MainWindow.ParagraphStyleTagPrefix,StringComparison.Ordinal))
        {
            var identity=role[MainWindow.ParagraphStyleTagPrefix.Length..];
            if(!identity.StartsWith('#'))return identity.Replace(" ","");
            identity=identity[1..];
            return identity.StartsWith("docx:",StringComparison.Ordinal)?identity[5..]:"CZ_"+identity;
        }
        if(ImportedParagraphStyles.TryGetValue(paragraph,out var originalStyle))return originalStyle.Id;

        var range=new TextRange(paragraph.ContentStart,paragraph.ContentEnd);
        var sizeValue=range.GetPropertyValue(TextElement.FontSizeProperty);
        var weightValue=range.GetPropertyValue(TextElement.FontWeightProperty);
        var styleValue=range.GetPropertyValue(TextElement.FontStyleProperty);
        var size=sizeValue is double sizeDip?sizeDip:0;
        var weight=weightValue is FontWeight fontWeight?fontWeight.ToOpenTypeWeight():0;
        var italic=styleValue is FontStyle fontStyle && fontStyle==FontStyles.Italic;
        if(size>=23 && weight>=600)return "Heading1";
        if(size>=19 && weight>=600)return "Heading2";
        if(size>=17 && weight>=550)return "Heading3";
        if(italic && paragraph.Margin.Left>=24 && paragraph.Margin.Right>=24)return "Quote";
        if(italic && size>0 && size<=15 && paragraph.Margin.Bottom>=5)return "Caption";
        return null;
    }

    static void ApplyImportedStyle(MainDocumentPart main,Paragraph paragraph,string styleId)
    {
        var styles=main.StyleDefinitionsPart?.Styles;
        var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Apply(string id)
        {
            if(styles==null || !visited.Add(id))return;
            var style=styles.Elements<W.Style>()
                .FirstOrDefault(x=>string.Equals(x.StyleId?.Value,id,StringComparison.OrdinalIgnoreCase));
            if(style==null)return;
            var baseId=style.BasedOn?.Val?.Value;
            if(!string.IsNullOrWhiteSpace(baseId))Apply(baseId);
            ApplyParagraphProperties(paragraph,style.StyleParagraphProperties);
            ApplyTextProperties(paragraph,style.StyleRunProperties);
        }
        Apply(styleId);
        if(styles?.Elements<W.Style>().Any(x=>string.Equals(x.StyleId?.Value,styleId,StringComparison.OrdinalIgnoreCase))!=true)
            ApplyBuiltInStyle(paragraph,styleId);
    }

    static void ApplyBuiltInStyle(Paragraph paragraph,string style)
    {
        switch(style.ToLowerInvariant())
        {
            case "heading1":
                paragraph.FontSize=24;
                paragraph.FontWeight=FontWeights.Bold;
                paragraph.KeepWithNext=true;
                break;
            case "heading2":
                paragraph.FontSize=20;
                paragraph.FontWeight=FontWeights.Bold;
                paragraph.KeepWithNext=true;
                break;
            case "heading3":
                paragraph.FontSize=17;
                paragraph.FontWeight=FontWeights.SemiBold;
                paragraph.KeepWithNext=true;
                break;
            case "quote":
                paragraph.FontStyle=FontStyles.Italic;
                paragraph.Margin=new Thickness(36,8,36,8);
                break;
            case "caption":
                paragraph.FontStyle=FontStyles.Italic;
                paragraph.FontSize=12;
                paragraph.Foreground=Brushes.DimGray;
                paragraph.Margin=new Thickness(0,3,0,8);
                break;
        }
    }
}
