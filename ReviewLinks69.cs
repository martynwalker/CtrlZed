using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;

namespace CtrlZed;

internal static class ReviewLinks69
{
    static readonly Regex Candidate=new(@"(?<![\w@])https?://[^\s<>""'\\]+",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromSeconds(2));
    internal static bool Valid(string text,out Uri? url)
    {
        url=null;
        if(text.Length>2048 || text.Any(c=>char.IsWhiteSpace(c)||char.IsControl(c)||c=='\\') ||
           !Uri.TryCreate(text,UriKind.Absolute,out var value) || value.Scheme is not ("https" or "http") ||
           value.Host.Length==0 || value.UserInfo.Length!=0)return false;
        url=value;return true;
    }
    static readonly Regex Labelled=new(@"(?<!@)\[(?<label>[^\[\]\r\n]{1,160})\]\((?<url>https?://(?:[^\s()<>""'\\]|\([^\s()<>""'\\]*\))+)\)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromSeconds(2));
    internal static bool Label71(string value)=>value.Length is >0 and <=160 &&
        !string.IsNullOrWhiteSpace(value) && value.IndexOfAny(new[]{'[',']','\r','\n'})<0;
    internal static IEnumerable<(string Value,string Mask,Uri? Url)> Split(string text,string? mask)
    {
        string Style(int start,int len)=>mask?.Length==text.Length?mask.Substring(start,len):"";
        int offset=0;
        foreach(Match match in Labelled.Matches(text))
        {
            var label=match.Groups["label"];
            if(!Label71(label.Value)||!Valid(match.Groups["url"].Value,out var link))continue;
            if(offset<match.Index)
                foreach(var part in Plain(text[offset..match.Index],Style(offset,match.Index-offset)))yield return part;
            yield return(label.Value,Style(label.Index,label.Length),link);
            offset=match.Index+match.Length;
        }
        if(offset<text.Length || offset==0)
            foreach(var part in Plain(text[offset..],Style(offset,text.Length-offset)))yield return part;
    }
    static IEnumerable<(string Value,string Mask,Uri? Url)> Plain(string text,string? mask)
    {
        string Style(int start,int len)=>mask?.Length==text.Length?mask.Substring(start,len):"";
        int offset=0;
        foreach(Match m in Candidate.Matches(text))
        {
            if(m.Length>2050)continue;
            var raw=m.Value.TrimEnd('.',',',';',':','!','?','’','”');
            foreach(var (open,close) in new[]{('(',')'),('[',']'),('{','}')})
            {
                int excess=raw.Count(c=>c==close)-raw.Count(c=>c==open);
                while(excess-->0 && raw.EndsWith(close))raw=raw[..^1];
            }
            if(!Valid(raw,out var uri))continue;
            if(m.Index>offset)yield return(text[offset..m.Index],Style(offset,m.Index-offset),null);
            yield return(raw,Style(m.Index,raw.Length),uri);
            offset=m.Index+raw.Length;
        }
        if(offset<text.Length || text.Length==0)yield return(text[offset..],Style(offset,text.Length-offset),null);
    }
    internal static void Display(InlineCollection target,string text,string mask)
    {
        foreach(var (value,format,url) in Split(text,mask))
        {
            if(url==null){CommentStyle67.Populate(target,value,format);continue;}
            var link=new Hyperlink{ToolTip=url.AbsoluteUri};
            CommentStyle67.Populate(link.Inlines,value,format);
            link.Click+=(_,e)=>{
                e.Handled=true;
                if(MessageBox.Show("Open this address in your browser?\n\n"+url.AbsoluteUri,"Comment link",
                   MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                try{Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});}
                catch(Exception ex){MessageBox.Show(ex.Message,"Open link");}
            };
            target.Add(link);
        }
    }
}