using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace CtrlZed;

internal static class WordDecisions73
{
    static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    internal sealed record Item(string Location,string Kind,string Author,string Context,XElement Node,bool Supported)
    {
        public string Decision {get;set;}="Keep";
        public override string ToString()=>$"{Decision}   ·   {Location}   ·   {Kind}   ·   {Author}   ·   {Context}";
    }
    static readonly string[] properties={"pPrChange","rPrChange","sectPrChange","tblPrChange","trPrChange","tcPrChange"};
    static bool Revision(XElement n)=>n.Name.Namespace==W && (n.Name.LocalName is "ins" or "del" or "moveFrom" or "moveTo" or "cellIns" or "cellDel" or "cellMerge" || n.Name.LocalName.EndsWith("Change",StringComparison.Ordinal));
    internal static IEnumerable<Item> Scan(string location,XDocument xml)
    {
        foreach(var n in xml.Descendants().Where(Revision))
        {
            var name=n.Name.LocalName;
            var parent=n.Parent;
            if(parent==null)continue;
            bool prop=properties.Contains(name);
            bool picture=(name is "ins" or "del") && parent.Name==W+"p" && n.Elements().Count()==1 &&
                n.Element(W+"r") is {} run && run.Elements(W+"drawing").Count()==1 &&
                run.Elements().All(e=>e.Name==W+"drawing" || e.Name==W+"rPr") &&
                run.Descendants().Any(e=>e.Name.LocalName=="pic") && !run.Descendants(W+"txbxContent").Any();
            bool safe=!n.Ancestors().Any(Revision) && !n.Descendants().Any(Revision);
            if(prop)
            {
                safe &= parent.Name==W+name[..^6] && n.Elements().Count()==1 && n.Elements().First().Name==parent.Name &&
                    !parent.Descendants().Any(e=>e!=n && Revision(e)) &&
                    !(name=="pPrChange" && parent.Descendants(W+"sectPr").Any());
            }
            else safe &= picture;
            var para=n.Ancestors(W+"p").FirstOrDefault()??parent.Parent?.Descendants(W+"p").FirstOrDefault();
            var excerpt=string.Concat((para??parent).Descendants().Where(t=>t.Name==W+"t"||t.Name==W+"delText").Take(20).Select(t=>t.Value));
            var label=name switch{
                "pPrChange"=>"Paragraph formatting","rPrChange"=>"Character formatting","sectPrChange"=>"Section layout",
                "tblPrChange"=>"Table formatting","trPrChange"=>"Row formatting","tcPrChange"=>"Cell formatting",
                "ins" when picture=>"Picture inserted","del" when picture=>"Picture deleted",_=>name};
            yield return new(location,label,(string?)n.Attribute(W+"author")??"Unknown",excerpt[..Math.Min(110,excerpt.Length)],n,safe);
        }
    }
    internal static void Apply(Item item)
    {
        if(item.Decision=="Keep")return;
        if(!item.Supported || item.Decision is not ("Accept" or "Reject"))throw new InvalidDataException("Unsupported decision.");
        var n=item.Node;
        if(properties.Contains(n.Name.LocalName))
        {
            if(item.Decision=="Accept")n.Remove();
            else n.Parent!.ReplaceWith(new XElement(n.Elements().Single()));
        }
        else if((item.Decision=="Accept")==(n.Name==W+"ins"))n.ReplaceWith(n.Elements().Select(x=>new XElement(x)).ToArray());
        else n.Remove();
    }
    static XDocument Parse(ZipArchiveEntry entry)
    {
        using var stream=entry.Open();
        using var reader=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=24000000});
        return XDocument.Load(reader,LoadOptions.PreserveWhitespace);
    }
    internal static Dictionary<string,XDocument> Read(byte[] original)
    {
        using var zip=new ZipArchive(new MemoryStream(original),ZipArchiveMode.Read);
        if(zip.Entries.Any(e=>e.FullName.StartsWith("_xmlsignatures/",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Keep signed documents in Word.");
        var docs=new Dictionary<string,XDocument>();
        long total=0;
        foreach(var e in zip.Entries.Where(e=>System.Text.RegularExpressions.Regex.IsMatch(e.FullName,@"^word/(document|header\d*|footer\d*|footnotes|endnotes)\.xml$")))
        {
            if((total+=e.Length)>48000000)throw new InvalidDataException("Revision XML exceeds the review limit.");
            docs.Add(e.FullName,Parse(e));
        }
        if(!docs.ContainsKey("word/document.xml"))throw new InvalidDataException("Missing Word document.");
        return docs;
    }
    internal static byte[] Build(byte[] original,Item[] choices)
    {
        var docs=Read(original);
        var fresh=docs.SelectMany(p=>Scan(p.Key,p.Value)).ToArray();
        if(fresh.Length!=choices.Length)throw new InvalidDataException("Revision count changed.");
        var changed=new HashSet<string>();
        for(int i=0;i<choices.Length;i++)
        {
            if(choices[i].Decision=="Keep")continue;
            fresh[i].Decision=choices[i].Decision;Apply(fresh[i]);changed.Add(fresh[i].Location);
        }
        using var result=new MemoryStream();result.Write(original);result.Position=0;
        using(var zip=new ZipArchive(result,ZipArchiveMode.Update,true))
        foreach(var path in changed)
        {
            zip.GetEntry(path)!.Delete();
            using var target=zip.CreateEntry(path).Open();
            docs[path].Save(target,SaveOptions.DisableFormatting);
        }
        var output=result.ToArray();
        if(Read(output).Sum(p=>Scan(p.Key,p.Value).Count())!=choices.Count(i=>i.Decision=="Keep"))
            throw new InvalidDataException("Unexpected revision count in output.");
        return output;
    }
    internal static void Show(Window owner)
    {
        var open=new OpenFileDialog{Filter="Word documents|*.docx"};
        if(open.ShowDialog(owner)!=true)return;
        try
        {
            if(new FileInfo(open.FileName).Length>80000000)throw new InvalidDataException("Choose a document under 80 MB.");
            var bytes=File.ReadAllBytes(open.FileName);
            var all=Read(bytes).SelectMany(p=>Scan(p.Key,p.Value)).ToArray();
            var w=new Window{Owner=owner,WindowStartupLocation=WindowStartupLocation.CenterOwner,Title="Review Word revisions — "+Path.GetFileName(open.FileName),Width=930,Height=590};
            var panel=new DockPanel{Margin=new Thickness(15)};w.Content=panel;
            void Put(UIElement e,Dock edge){DockPanel.SetDock(e,edge);panel.Children.Add(e);}
            Put(new TextBlock{Text="Select revisions to accept or reject. Listed items marked Keep stay in the copy. Complex changes remain for Word.",TextWrapping=TextWrapping.Wrap},Dock.Top);
            var search=new TextBox{Margin=new Thickness(0,10,0,6),Padding=new Thickness(6),ToolTip="Filter by author, location, change or text"};
            Put(search,Dock.Top);
            var supported=new CheckBox{Content="Only changes I can decide here"};Put(supported,Dock.Top);
            var summary=new TextBlock{Margin=new Thickness(0,8,0,8)};Put(summary,Dock.Top);
            var buttons=new WrapPanel();Put(buttons,Dock.Bottom);
            var detail=new TextBox{IsReadOnly=true,Height=110,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            Put(detail,Dock.Bottom);
            var list=new ListBox{SelectionMode=SelectionMode.Extended};panel.Children.Add(list);
            void Refresh()
            {
                var rows=all.Where(i=>(supported.IsChecked!=true||i.Supported)&&i.ToString().Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
                list.ItemsSource=rows;
                summary.Text=$"{rows.Length} of {all.Length} shown   ·   {all.Count(i=>!i.Supported)} for Word   ·   {all.Count(i=>i.Decision=="Accept")} accepted   ·   {all.Count(i=>i.Decision=="Reject")} rejected";
            }
            void Button73(string label,Action click)
            {
                var b=new Button{Content=label,Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,8,6,0)};
                b.Click+=(_,_)=>{try{click();}catch(Exception ex){MessageBox.Show(w,ex.Message);}};buttons.Children.Add(b);
            }
            foreach(var decision in new[]{"Accept","Reject","Keep"})Button73(decision+" selected",()=>{
                foreach(Item item in list.SelectedItems)if(item.Supported)item.Decision=decision;
                Refresh();
            });
            Button73("Save report…",()=>{
                var file=new SaveFileDialog{Filter="Text report|*.txt",FileName="Word revisions.txt"};
                if(file.ShowDialog(w)==true){using var report=new StreamWriter(new FileStream(file.FileName,FileMode.CreateNew,FileAccess.Write));foreach(Item i in list.Items)report.WriteLine((i.Supported?"":"Word only · ")+i);}
            });
            Button73("Save new DOCX…",()=>{
                var file=new SaveFileDialog{Filter="Word documents|*.docx",FileName=Path.GetFileNameWithoutExtension(open.FileName)+" reviewed.docx"};
                if(file.ShowDialog(w)!=true)return;
                var data=Build(bytes,all);
                using(var output=new FileStream(file.FileName,FileMode.CreateNew,FileAccess.Write))output.Write(data);
                MessageBox.Show(w,"Reviewed copy saved. The source is unchanged.");
            });
            list.SelectionChanged+=(_,_)=>detail.Text=list.SelectedItem is Item i?
                (i.Supported?"Decision available":"Word only")+" · "+i+"\n"+i.Node.ToString(SaveOptions.DisableFormatting):"";
            search.TextChanged+=(_,_)=>Refresh();supported.Click+=(_,_)=>Refresh();Refresh();w.ShowDialog();
        }
        catch(Exception ex){MessageBox.Show(owner,ex.Message,"Review Word revisions");}
    }
}