using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CtrlZed;

internal partial class ConsistencyPane62 : UserControl
{
    internal ConsistencyPane62()=>InitializeComponent();
}

public partial class MainWindow
{
    ConsistencyReview62? consistency62;
    void ShowConsistency62()
    {
        if(consistency62!=null){consistency62.Check();return;}
        if(marks!=null)CloseReview();
        consistency62=new ConsistencyReview62(this);
        consistency62.Check();
    }
    void CloseConsistency62()
    {
        consistency62?.Close();
        consistency62=null;
    }

    sealed class ConsistencyReview62
    {
        readonly MainWindow owner;
        internal readonly ConsistencyPane62 View=new();
        readonly bool inactive;
        readonly double originalWidth;
        const string All="All categories";
        internal bool Busy=>pending!=null;
        CancellationTokenSource? pending;
        ConsistencySnapshot62? snapshot;
        IReadOnlyList<ConsistencyGroup62> results=Array.Empty<ConsistencyGroup62>();
        readonly HashSet<(string Key,int Paragraph,int Start,string Text)> exceptions=new();
        bool closed,applying,populating;
        record Form(string Value,string Label);
        record Context(ConsistencyHit62 Hit,string Location,string Before,string Match,string After);
        ConsistencyGroup62? Group=>View.Groups.SelectedItem as ConsistencyGroup62;
        Context? Occurrence=>View.Occurrences.SelectedItem as Context;
        string? Choice=>(View.Variants.SelectedItem as Form)?.Value;
        bool Editable=>!owner.Editor.IsReadOnly && owner.Editor.IsEnabled;
        bool Current=>snapshot!=null && snapshot.Document==owner.Editor.Document && !Busy && !closed;

        internal ConsistencyReview62(MainWindow window)
        {
            owner=window;
            inactive=owner.Editor.IsInactiveSelectionHighlightEnabled;
            originalWidth=owner.ReviewPane.Width;
            owner.ReviewPane.Width=394;
            owner.ReviewPane.Child=View;
            owner.ReviewPane.Visibility=Visibility.Visible;
            owner.Editor.TextChanged+=TextChanged;
            owner.LexiconChanged62+=DictionaryChanged;
            owner.Closed+=OwnerClosed;
            View.CloseButton.Click+=(_,_)=>owner.CloseConsistency62();
            View.ScanButton.Click+=(_,_)=>{if(Busy)Cancel();else Check();};
            View.Dictionary.Click+=(_,_)=>owner.ShowDocumentDictionary62();
            View.Category.SelectionChanged+=(_,_)=>{if(!populating)Filter();};
            View.Groups.SelectionChanged+=(_,_)=>{if(!populating)ShowGroup();};
            View.Variants.SelectionChanged+=(_,_)=>{if(!populating)Controls();};
            View.Occurrences.SelectionChanged+=(_,_)=>{if(!populating)Controls();};
            View.Occurrences.MouseDoubleClick+=(_,_)=>Navigate();
            View.Occurrences.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Navigate();e.Handled=true;}};
            View.GoTo.Click+=(_,_)=>Navigate();
            View.Prefer.Click+=(_,_)=>Remember(false);
            View.Ignore.Click+=(_,_)=>Remember(true);
            View.Skip.Click+=(_,_)=>IgnoreOnce();
            View.ReplaceOne.Click+=(_,_)=>Apply(false);
            View.ReplaceAll.Click+=(_,_)=>Apply(true);
        }

        void OwnerClosed(object? sender,EventArgs e)=>Close();
        internal void Close()
        {
            if(closed)return;
            closed=true;
            pending?.Cancel();pending=null;
            owner.LexiconChanged62-=DictionaryChanged;
            owner.Closed-=OwnerClosed;
            owner.Editor.TextChanged-=TextChanged;
            owner.Editor.IsInactiveSelectionHighlightEnabled=inactive;
            owner.ReviewPane.Child=null;
            owner.ReviewPane.Width=originalWidth;
            owner.ReviewPane.Visibility=Visibility.Collapsed;
        }

        void Message(string text,bool warning=false)
        {
            View.Notice.Text=text;
            View.Notice.Foreground=warning?Brushes.SaddleBrown:Brushes.DarkSlateGray;
        }
        void Reset(string reason)
        {
            pending?.Cancel();pending=null;
            results=Array.Empty<ConsistencyGroup62>();snapshot=null;
            View.Groups.ItemsSource=null;
            View.Category.IsEnabled=false;
            View.ScanButton.Content="Check again";
            View.Count.Text=reason;
            ShowGroup();
        }
        void TextChanged(object sender,TextChangedEventArgs args)
        {
            if(applying || closed)return;
            exceptions.Clear();
            if(snapshot==null && !Busy)return;
            Reset("Document changed");
            Message("Choose Check again to review the current text.");
        }
        void DictionaryChanged()
        {
            if(!applying && !closed)Check();
        }
        void Cancel(){Reset("Check cancelled");Message("No text was changed.");}
        internal async void Check(string? feedback=null)
        {
            if(closed)return;
            var key=Group?.Key;
            var category=View.Category.SelectedItem as string;
            Reset("Checking this document…");
            var request=pending=new CancellationTokenSource();
            View.ScanButton.Content="Cancel";
            Message("Checking locally. No text leaves the computer.");
            try
            {
                // Keep WPF text pointers on the dispatcher. The scan works on
                // ordinary strings and a private copy of the document dictionary.
                var capture=owner.CaptureConsistency62();
                var lexicon=owner.Lexicon62.Copy();
                var token=request.Token;
                var findings=await Task.Run(()=>ConsistencyEngine62.Scan(capture.Paragraphs,lexicon.Words,token,lexicon.Preferred),token);
                if(closed || request!=pending)return;
                if(capture.Document!=owner.Editor.Document || capture.Revision!=owner.fontFinderDocumentVersion)
                {
                    Reset("Document changed");Message("Choose Check again to review the current text.");return;
                }
                pending=null;snapshot=capture;
                results=findings.Where(g=>!lexicon.Ignored.Contains(g.Key)).ToArray();
                View.ScanButton.Content="Check again";
                Rebuild(category,key);
                Message(feedback??(View.Groups.Items.Count==0?"No further findings from these checks.":"Select an occurrence and choose Go to text."));
            }
            catch(Exception error)
            {
                if(closed || request!=pending)return;
                Reset("Check stopped");Message(error.Message,true);
            }
            finally{request.Dispose();}
        }

        void Rebuild(string? category,string? key)
        {
            var categories=results.Select(g=>g.Category).Distinct().Order().Prepend(All).ToArray();
            populating=true;
            View.Category.ItemsSource=categories;
            View.Category.SelectedItem=categories.Contains(category)?category:All;
            View.Category.IsEnabled=categories.Length>1;
            populating=false;
            Filter(key);
        }
        void Filter(string? key=null)
        {
            if(!Current)return;
            var selected=View.Category.SelectedItem as string;
            var visible=results.Where(g=>selected==All || g.Category==selected)
                .Select(g=>exceptions.Count==0?g:g with { Hits=g.Hits.Where(h=>
                    !exceptions.Contains((g.Key,h.Paragraph,h.Start,h.Text))).ToArray() })
                .Where(g=>g.Hits.Count>0).ToArray();
            populating=true;
            View.Groups.ItemsSource=visible;
            View.Groups.SelectedItem=visible.FirstOrDefault(g=>g.Key==key)??visible.FirstOrDefault();
            if(Group!=null)View.Groups.ScrollIntoView(Group);
            populating=false;
            View.Count.Text=$"{visible.Length:N0} {(visible.Length==1?"finding":"findings")}   ·   {visible.Sum(g=>g.Hits.Count):N0} occurrences";
            ShowGroup();
        }
        Context Explain(ConsistencyHit62 hit)
        {
            var text=snapshot!.Paragraphs[hit.Paragraph];
            int end=hit.Start+hit.Length;
            int a=Math.Max(0,hit.Start-36),b=Math.Min(text.Length,end+45);
            if(a>0 && char.IsLowSurrogate(text[a]))a--;
            if(b<text.Length && char.IsLowSurrogate(text[b]))b++;
            static string Plain(string s)=>s.Replace('\uFFFC',' ').Replace('\t',' ').ReplaceLineEndings(" ");
            return new(hit,$"Paragraph {hit.Paragraph+1:N0}",(a>0?"…":"")+Plain(text[a..hit.Start]),hit.Text,
                Plain(text[end..b])+(b<text.Length?"…":""));
        }
        void ShowGroup()
        {
            populating=true;
            var group=Group;
            View.Occurrences.ItemsSource=null;
            View.Variants.ItemsSource=null;
            View.Explanation.Text=group?.Explanation??"";
            bool change=group?.CanReplace==true;
            View.Alternatives.Visibility=View.Changes.Visibility=change?Visibility.Visible:Visibility.Collapsed;
            if(Current && group!=null)
            {
                if(change)
                {
                    var counts=group.Hits.GroupBy(h=>h.Text).OrderByDescending(g=>g.Count()).ToDictionary(g=>g.Key,g=>g.Count());
                    if(group.Suggested is {} extra)counts.TryAdd(extra,0);
                    owner.Lexicon62.Preferred.TryGetValue(group.Key,out var saved);
                    var forms=counts.Select(p=>new Form(p.Key,$"{p.Key}  ({p.Value:N0})"+(p.Key==saved?"  ·  preferred":""))).ToArray();
                    View.Variants.ItemsSource=forms;
                    View.Variants.SelectedItem=forms.FirstOrDefault(f=>f.Value==saved)??forms.FirstOrDefault(f=>f.Value==group.Suggested)??forms.FirstOrDefault();
                }
                var contexts=group.Hits.Select(Explain).ToArray();
                View.Occurrences.ItemsSource=contexts;
                View.Occurrences.SelectedItem=contexts.FirstOrDefault(c=>Proposed(c.Hit)!=null)??contexts.FirstOrDefault();
                if(Occurrence!=null)View.Occurrences.ScrollIntoView(Occurrence);
            }
            populating=false;
            Controls();
        }
        string? Proposed(ConsistencyHit62 hit)
        {
            if(Group is not {} g || Choice is not {} choice)return null;
            var value=ConsistencyEngine62.Replacement(g,hit,choice);
            return value==hit.Text?null:value;
        }
        void Controls()
        {
            var h=Occurrence?.Hit;
            bool active=Current && Group!=null;
            View.GoTo.IsEnabled=View.Skip.IsEnabled=active && h!=null;
            View.Ignore.IsEnabled=active && Editable;
            View.Prefer.IsEnabled=active && Editable && Choice!=null && owner.Lexicon62.Preferred.GetValueOrDefault(Group!.Key)!=Choice;
            var replacement=h==null?null:Proposed(h);
            View.ReplaceOne.IsEnabled=active && Editable && replacement!=null;
            View.ReplaceOne.ToolTip=replacement==null?null:$"Change {h!.Text} to {replacement}";
            int n=active && Editable && Group!.CanReplace?Group.Hits.Count(x=>Proposed(x)!=null):0;
            View.ReplaceAll.IsEnabled=n>0;
            View.ReplaceAll.Content=$"Replace all ({n:N0})";
            View.ReplaceAll.ToolTip="Change only the differing occurrences in this group. Ctrl+Z undoes the whole change.";
        }
        void Navigate()
        {
            if(!Current || Occurrence==null)return;
            try{owner.NavigateConsistency62(snapshot!,Occurrence.Hit);Message("The selected occurrence is highlighted in the manuscript.");}
            catch(Exception error){Message(error.Message,true);}
        }
        void IgnoreOnce()
        {
            if(!Current || Group is not {} group || Occurrence?.Hit is not {} hit)return;
            exceptions.Add((group.Key,hit.Paragraph,hit.Start,hit.Text));
            Filter(group.Key);Message("Skipped for this review. Editing the manuscript resets temporary exceptions.");
        }
        void Remember(bool ignore)
        {
            if(!Current || !Editable || Group is not {} group || (!ignore && Choice==null))return;
            try
            {
                var rules=owner.Lexicon62.Copy();
                if(ignore){rules.Ignored.Add(group.Key);rules.Preferred.Remove(group.Key);}
                else rules.Preferred[group.Key]=Choice!;
                rules.Validate();
                owner.Lexicon62.Ignored=rules.Ignored;
                owner.Lexicon62.Preferred=rules.Preferred;
                applying=true;owner.LexiconEdited62();
                Check(ignore?"Group ignored. Review saved exceptions in Document Dictionary.":"Preferred form saved for this document. The wording is unchanged.");
            }
            catch(Exception error){Message(error.Message,true);}
            finally{applying=false;}
        }
        void Apply(bool all)
        {
            if(!Current || !Editable || Group is not {} group || Occurrence==null)return;
            var edits=new List<(ConsistencyHit62 Hit,string Replacement)>();
            foreach(var hit in group.Hits)
                if((all || hit==Occurrence.Hit) && Proposed(hit) is {} value)edits.Add((hit,value));
            if(edits.Count==0)return;
            try
            {
                applying=true;
                owner.ReplaceConsistency62(snapshot!,edits);
                // Keep ignored occurrences anchored through our own edits.
                var updated=exceptions.Select(e=>(e.Key,e.Paragraph,e.Start+edits.Where(x=>x.Hit.Paragraph==e.Paragraph &&
                    x.Hit.Start<e.Start).Sum(x=>x.Replacement.Length-x.Hit.Length),e.Text)).ToArray();
                exceptions.Clear();exceptions.UnionWith(updated);
                Check($"Changed {edits.Count:N0} {(edits.Count==1?"occurrence":"occurrences")}. Ctrl+Z restores the original.");
            }
            catch(Exception error){Message(error.Message,true);}
            finally{applying=false;}
        }
    }
}
