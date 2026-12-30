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
        public override string ToString()=>(Root.Resolved?"Resolved":"Open")+" · "+Author+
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

    void FindNotes66()
    {
        var rows=Notes66().ToArray();
        var panel=new DockPanel{Margin=new Thickness(14)};
        var w=new Window{Title="Find Comments and Mentions",Owner=this,Width=720,Height=490,MinWidth=460,MinHeight=350,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
        var search=new TextBox{Padding=new Thickness(5),ToolTip="Search author or message"};
        var person=new ComboBox{MinWidth=150,MaxWidth=260};
        person.Items.Add("All messages");person.Items.Add("Any mention");
        foreach(var tag in rows.SelectMany(n=>n.Tags).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n=>n))person.Items.Add("@"+tag);
        person.SelectedIndex=0;
        var state=new ComboBox{ItemsSource=new[]{"All threads","Open only","Resolved only"},SelectedIndex=0,Margin=new Thickness(8,0,8,0)};
        var bar=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,8)};
        var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
        bar.Children.Add(person);bar.Children.Add(state);bar.Children.Add(count);
        var list=new ListBox();
        var detail=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Height=94,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(6)};
        var go=new Button{Content="Go to message",IsDefault=true,HorizontalAlignment=HorizontalAlignment.Right,Padding=new Thickness(12,5,12,5)};
        void Put(UIElement item,Dock edge){DockPanel.SetDock(item,edge);panel.Children.Add(item);}
        Put(new TextBlock{Text="Search comments and replies by author or text"},Dock.Top);
        Put(search,Dock.Top);Put(bar,Dock.Top);Put(go,Dock.Bottom);Put(detail,Dock.Bottom);panel.Children.Add(list);
        void Filter()
        {
            var q=search.Text.Trim();
            var matches=rows.Where(n=>(state.SelectedIndex==0 || n.Root.Resolved==(state.SelectedIndex==2)) &&
                (person.SelectedIndex==0 || (person.SelectedIndex==1?n.Tags.Length>0:n.Tags.Contains(((string)person.SelectedItem)[1..],StringComparer.OrdinalIgnoreCase))) &&
                (n.Text.Contains(q,StringComparison.OrdinalIgnoreCase)||n.Author.Contains(q,StringComparison.OrdinalIgnoreCase))).ToArray();
            list.ItemsSource=matches;list.SelectedIndex=matches.Length>0?0:-1;
            go.IsEnabled=matches.Length>0;count.Text=matches.Length+" of "+rows.Length;
        }
        list.SelectionChanged+=(_,_)=>detail.Text=(list.SelectedItem as Note66)?.Text??"";
        list.MouseDoubleClick+=(_,_)=>{if(list.SelectedItem!=null)w.DialogResult=true;};
        go.Click+=(_,_)=>w.DialogResult=true;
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