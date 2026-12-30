using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

internal static class CommentStyle67
{
    internal static string Pack(string mask)=>mask.All(c=>c=='0')?"":mask;
    internal static IEnumerable<(string Text,int Bits)> Parts(string text,string? mask)
    {
        if(string.IsNullOrEmpty(mask)||mask.Length!=text.Length||mask.Any(c=>c<'0'||c>'7'))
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
            if((bits&4)!=0)r.TextDecorations=TextDecorations.Underline;
            target.Add(r);
        }
    }
    internal static (string Text,string Mask) Read(FlowDocument doc)
    {
        var text=new StringBuilder();var mask=new StringBuilder();
        void Add(string s,int bits){s=s.ReplaceLineEndings("\n");text.Append(s);mask.Append((char)('0'+bits),s.Length);}
        void Visit(InlineCollection items,bool underline=false)
        {
            foreach(var item in items)
            {
                bool u=underline||item.TextDecorations?.Any(x=>x.Location==TextDecorationLocation.Underline)==true;
                if(item is Span span)Visit(span.Inlines,u);
                else if(item is LineBreak)Add("\n",0);
                else if(item is Run r)Add(r.Text,(r.FontWeight.ToOpenTypeWeight()>=600?1:0)|(r.FontStyle!=FontStyles.Normal?2:0)|(u?4:0));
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