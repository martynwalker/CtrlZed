using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;

namespace CtrlZed;

public partial class MainWindow
{
    static readonly Regex Mention66=new(@"(?<![\w.@])@(?:\[(?<name>[^\[\]\r\n]{1,100})\]|(?<name>[\p{L}\p{N}_][\p{L}\p{N}_-]{0,99})(?![\w-]))",RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1));
    internal static string[] Tags66(string text)=>Mention66.Matches(text).Cast<Match>()
        .Select(m=>m.Groups["name"].Value.Trim()).Where(n=>n.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    sealed record Note66(ReviewEntry Root,ReviewReply? Reply,string Author,string Text,string[] Tags)
    {
        public string? Picture=>Reply==null?Root.Picture70:Reply.Picture70;
        public override string ToString()=>(Picture==null?"":$"[Pictures × {ReviewPicture70.Pictures(Picture).Length}] ")+(Root.Resolved?"Resolved":"Open")+" · "+Author+
            (Reply==null?"":" (reply)")+"    "+Text.ReplaceLineEndings(" ");
    }

    IEnumerable<Note66> Notes66()
    {
        foreach(var x in ReviewData.Entries.Where(v=>v.Kind==ReviewKind.Comment).OrderBy(v=>v.Start))
        {
            yield return new(x,null,x.Author,x.Text,Tags66(x.Text));
            foreach(var r in x.Replies)yield return new(x,r,r.Author,r.Text,Tags66(r.Text));
        }
    }

    static string Report67(IEnumerable<Note66> messages)
    {
        var html=new System.Text.StringBuilder("""
            <!doctype html><html lang="en-GB"><meta charset="utf-8"><title>CtrlZed review</title>
            <style>@page{size:A4;margin:18mm}body{font:11pt/1.5 Segoe UI,sans-serif;color:#20354a;max-width:46em;margin:auto}
            article{border-top:1px solid #a8bac6;break-inside:avoid;padding:1em 0}h2{font-size:11pt;margin:0}
            p{white-space:pre-wrap;overflow-wrap:anywhere;margin:.5em 0}small{color:#475c71}</style>
            <body><h1>Comments and replies</h1>
            """);
        var ids=new Dictionary<string,int>();
        foreach(var n in messages)
        {
            if(!ids.ContainsKey(n.Root.Id))ids[n.Root.Id]=ids.Count+1;
            var date=n.Reply?.Utc??n.Root.Utc;
            html.Append("<article><small>Thread ").Append(ids[n.Root.Id]).Append(n.Root.Resolved?" · Resolved":" · Open")
                .Append(n.Reply==null?" · Comment":" · Reply").Append(date==DateTime.MinValue?"":date.ToUniversalTime().ToString(" · dd MMM yyyy HH:mm 'UTC'",System.Globalization.CultureInfo.InvariantCulture))
                .Append("</small><h2>").Append(System.Net.WebUtility.HtmlEncode(n.Author)).Append("</h2><p>");
            foreach(var (segment,format,url) in ReviewLinks69.Split(n.Text,n.Reply?.NoteStyle??n.Root.NoteStyle))
            {
            if(url!=null)html.Append("<a rel=\"noreferrer\" href=\"").Append(System.Net.WebUtility.HtmlEncode(url.AbsoluteUri)).Append("\">");
            foreach(var (text,bits) in CommentStyle67.Parts(segment,format))
            {
                var safe=System.Net.WebUtility.HtmlEncode(text);
                if((bits&1)!=0)safe="<strong>"+safe+"</strong>";
                if((bits&2)!=0)safe="<em>"+safe+"</em>";
                if((bits&4)!=0)safe="<u>"+safe+"</u>";
                if((bits&8)!=0)safe="<s>"+safe+"</s>";
                if((bits&16)!=0)safe="<sup>"+safe+"</sup>";
                if((bits&32)!=0)safe="<sub>"+safe+"</sub>";
                var css72=CommentStyle67.Css(bits);
                if(css72.Length>0)safe="<span style=\""+css72+"\">"+safe+"</span>";
                html.Append(safe);
            }
            if(url!=null)html.Append("</a>");
            }
            html.Append("</p>");
            foreach(var picture70 in ReviewPicture70.Pictures(n.Picture))
            {
                _=ReviewPicture70.Read(picture70);
                html.Append("<img alt=\"Comment picture\" style=\"max-width:100%;max-height:100mm\" src=\"data:image/png;base64,")
                    .Append(System.Net.WebUtility.HtmlEncode(picture70)).Append("\">");
            }
            html.Append("</article>");
        }
        return html.Append("</body></html>").ToString();
    }

    void FindNotes66()
    {
        var rows=Notes66().ToArray();
        var panel=new DockPanel{Margin=new Thickness(14)};
        var w=new Window{Title="Find Comments and Mentions",Owner=this,Width=820,Height=590,MinWidth=460,MinHeight=350,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
        var search=new TextBox{Padding=new Thickness(5),ToolTip="Search author or message"};
        var person=new ComboBox{MinWidth=150,MaxWidth=260};
        person.Items.Add("All messages");person.Items.Add("Any mention");
        foreach(var tag in rows.SelectMany(n=>n.Tags).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n=>n))person.Items.Add("@"+tag);
        person.SelectedIndex=0;
        var state=new ComboBox{ItemsSource=new[]{"All threads","Open only","Resolved only"},SelectedIndex=0,Margin=new Thickness(8,0,8,0)};
        var bar=new WrapPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,8)};
        var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
        var linked=new CheckBox{Content="With links",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
        var linkedRows=rows.Where(n=>ReviewLinks69.Split(n.Text,null).Any(s=>s.Url!=null)).ToHashSet();
        var pictured=new CheckBox{Content="With pictures",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};
        bar.Children.Add(pictured);bar.Children.Add(linked);bar.Children.Add(person);bar.Children.Add(state);bar.Children.Add(count);
        var list=new ListBox();
        var detail=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Height=94,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(6)};
        var go=new Button{Content="Go to message",IsDefault=true,HorizontalAlignment=HorizontalAlignment.Right,Padding=new Thickness(12,5,12,5)};
        void Put(UIElement item,Dock edge){DockPanel.SetDock(item,edge);panel.Children.Add(item);}
        Put(new TextBlock{Text="Search comments and replies by author or text"},Dock.Top);
        Put(search,Dock.Top);Put(bar,Dock.Top);var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var report=new Button{Content="Save printable report…",Margin=new Thickness(0,0,10,0),Padding=go.Padding};
        var copy69=new Button{Content="Copy web addresses",Padding=go.Padding,Margin=new Thickness(0,0,8,0)};
        copy69.Click+=(_,_)=>{
            var urls=list.Items.Cast<Note66>().SelectMany(n=>ReviewLinks69.Split(n.Text,null))
                .Where(x=>x.Url!=null).Select(x=>x.Url!.AbsoluteUri).Distinct(StringComparer.Ordinal).ToArray();
            if(urls.Length==0)return;
            try{Clipboard.SetText(string.Join(Environment.NewLine,urls));count.Text=urls.Length+" copied";}
            catch(System.Runtime.InteropServices.ExternalException){MessageBox.Show(w,"Clipboard busy. Please try again.");}
        };
        actions.Children.Add(copy69);
        actions.Children.Add(report);actions.Children.Add(go);
        Put(actions,Dock.Bottom);Put(detail,Dock.Bottom);var pictureView70=new ContentControl();Put(pictureView70,Dock.Bottom);panel.Children.Add(list);
        void Filter()
        {
            var q=search.Text.Trim();
            var matches=rows.Where(n=>(pictured.IsChecked!=true || n.Picture!=null) && (linked.IsChecked!=true || linkedRows.Contains(n)) && (state.SelectedIndex==0 || n.Root.Resolved==(state.SelectedIndex==2)) &&
                (person.SelectedIndex==0 || (person.SelectedIndex==1?n.Tags.Length>0:n.Tags.Contains(((string)person.SelectedItem)[1..],StringComparer.OrdinalIgnoreCase))) &&
                (n.Text.Contains(q,StringComparison.OrdinalIgnoreCase)||n.Author.Contains(q,StringComparison.OrdinalIgnoreCase))).ToArray();
            list.ItemsSource=matches;list.SelectedIndex=matches.Length>0?0:-1;
            copy69.IsEnabled=matches.Any(linkedRows.Contains);
            report.IsEnabled=go.IsEnabled=matches.Length>0;count.Text=matches.Length+" of "+rows.Length;
        }
        list.SelectionChanged+=(_,_)=>detail.Text=(list.SelectedItem as Note66)?.Text??"";
        list.MouseDoubleClick+=(_,_)=>{if(list.SelectedItem!=null)w.DialogResult=true;};
        report.Click+=(_,_)=>{
            var file=new Microsoft.Win32.SaveFileDialog{Filter="HTML report|*.html",FileName="Review.html"};
            if(file.ShowDialog(w)!=true)return;
            try{System.IO.File.WriteAllText(file.FileName,Report67(list.Items.Cast<Note66>()));}
            catch(Exception ex){MessageBox.Show(w,ex.Message,"Save review report");}
        };
        go.Click+=(_,_)=>w.DialogResult=true;
        list.SelectionChanged+=(_,_)=>pictureView70.Content=(list.SelectedItem as Note66)?.Picture is {} data70?ReviewPicture70.Tile(data70):null;
        pictured.Click+=(_,_)=>Filter();
        linked.Click+=(_,_)=>Filter();
        search.TextChanged+=(_,_)=>Filter();person.SelectionChanged+=(_,_)=>Filter();state.SelectionChanged+=(_,_)=>Filter();
        Filter();w.Loaded+=(_,_)=>search.Focus();
        if(w.ShowDialog()!=true || list.SelectedItem is not Note66 selected)return;
        ShowReview();
        if(marks==null)return;
        marks.SelectedItem=selected.Root;
        LocateMark();
        SelectThreadMessage(selected.Reply?.Id);
    }
}