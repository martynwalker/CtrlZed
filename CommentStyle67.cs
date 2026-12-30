using System.Windows.Media;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

internal static class CommentStyle67
{
    internal static readonly string[] Ink={"","C00000","0070C0","008000","7030A0","ED7D31","203864","595959"};
    internal static readonly string[] Highlight={"","yellow","cyan","green"};
    internal static readonly string[] Paper={"","FFFF00","00FFFF","00FF00"};
    internal static readonly int[] Points={0,9,10,11,12,14,16,18};
    internal static SolidColorBrush Paint(string hex)=>new((Color)ColorConverter.ConvertFromString("#"+hex));
    internal static int Index(string[] list,string? key)=>Math.Max(0,Array.FindIndex(list,s=>string.Equals(s,key,StringComparison.OrdinalIgnoreCase)));
    static string? Hex(Brush? brush)=>brush is SolidColorBrush b?b.Color.ToString()[3..]:null;
    static int Extra(Run r)
    {
        var size=r.ReadLocalValue(TextElement.FontSizeProperty) is double v?(int)Math.Round(v*.75):0;
        return Index(Ink,Hex(r.Foreground))*64+Index(Paper,Hex(r.Background))*512+
            Math.Max(0,Array.IndexOf(Points,size))*2048;
    }
    internal static string Css(int bits)
    {
        var ink=Ink[(bits>>6)&7];var paper=Paper[(bits>>9)&3];var size=Points[(bits>>11)&7];
        return (ink==""?"":"color:#"+ink+";")+(paper==""?"":"background-color:#"+paper+";")+(size==0?"":"font-size:"+size+"pt;");
    }
    internal static string Pack(string mask)=>mask.All(c=>c=='0')?"":mask;
    internal static IEnumerable<(string Text,int Bits)> Parts(string text,string? mask)
    {
        if(string.IsNullOrEmpty(mask)||mask.Length!=text.Length||mask.Any(c=>c<'0'||c>'0'+16383))
        {yield return(text,0);yield break;}
        for(int i=0;i<text.Length;)
        {
            int j=i+1;
            while(j<text.Length && (mask[j]==mask[i]||char.IsLowSurrogate(text[j])))j++;
            yield return(text[i..j],mask[i]-'0');i=j;
        }
    }
    internal static void Populate(InlineCollection target,string text,string mask)
    {
        foreach(var (part,bits) in Parts(text,mask))
        {
            var r=new Run(part);
            if((bits&1)!=0)r.FontWeight=FontWeights.Bold;
            if((bits&2)!=0)r.FontStyle=FontStyles.Italic;
            if((bits&12)!=0)
            {
                var marks=new TextDecorationCollection();
                if((bits&4)!=0)marks.Add(TextDecorations.Underline[0]);
                if((bits&8)!=0)marks.Add(TextDecorations.Strikethrough[0]);
                r.TextDecorations=marks;
            }
            if((bits&16)!=0)r.BaselineAlignment=BaselineAlignment.Superscript;
            if((bits&32)!=0)r.BaselineAlignment=BaselineAlignment.Subscript;
            var ink=Ink[(bits>>6)&7];var paper=Paper[(bits>>9)&3];var size=Points[(bits>>11)&7];
            if(ink!="")r.Foreground=Paint(ink);
            if(paper!="")r.Background=Paint(paper);
            if(size!=0)r.FontSize=size*96d/72;
            target.Add(r);
        }
    }
    internal static (string Text,string Mask) Read(FlowDocument doc)
    {
        var text=new StringBuilder();var mask=new StringBuilder();
        void Add(string s,int bits){s=s.ReplaceLineEndings("\n");text.Append(s);mask.Append((char)('0'+bits),s.Length);}
        void Visit(InlineCollection items,bool underline=false,bool strike=false,BaselineAlignment baseline=BaselineAlignment.Baseline)
        {
            foreach(var item in items)
            {
                bool u=underline||item.TextDecorations?.Any(x=>x.Location==TextDecorationLocation.Underline)==true;
                bool crossed=strike||item.TextDecorations?.Any(x=>x.Location==TextDecorationLocation.Strikethrough)==true;
                var align=item.BaselineAlignment==BaselineAlignment.Baseline?baseline:item.BaselineAlignment;
                if(item is Span span)Visit(span.Inlines,u,crossed,align);
                else if(item is LineBreak)Add("\n",0);
                else if(item is Run r)Add(r.Text,Extra(r)|(r.FontWeight.ToOpenTypeWeight()>=600?1:0)|(r.FontStyle!=FontStyles.Normal?2:0)|(u?4:0)|(crossed?8:0)|(align==BaselineAlignment.Superscript?16:align==BaselineAlignment.Subscript?32:0));
                else throw new InvalidOperationException("Only text is supported in comments.");
            }
        }
        bool first=true;
        foreach(var b in doc.Blocks)
        {
            if(b is not Paragraph p)throw new InvalidOperationException("Use plain paragraphs in comments.");
            if(!first)Add("\n",0);first=false;Visit(p.Inlines);
        }
        return(text.ToString(),Pack(mask.ToString()));
    }
}