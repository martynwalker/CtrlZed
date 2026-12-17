using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace CtrlZed;

internal sealed class DocumentLexicon62
{
    public HashSet<string> Words {get;set;}=new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string,string> Preferred {get;set;}=new(StringComparer.Ordinal);
    public HashSet<string> Ignored {get;set;}=new(StringComparer.Ordinal);

    internal static bool Valid(string? text,int limit)=>!string.IsNullOrWhiteSpace(text)
        && text.Length<=limit && !text.Any(char.IsControl);
    internal static bool ValidEntry(string? text)=>Valid(text,160) && text!.Any(char.IsLetter);

    internal void Validate()
    {
        if(Words==null || Preferred==null || Ignored==null ||
           Words.Count>10000 || Preferred.Count>10000 || Ignored.Count>10000 ||
           Words.Any(w=>!ValidEntry(w)) || Ignored.Any(k=>!Valid(k,512)) ||
           Preferred.Any(p=>!Valid(p.Key,512) || !Valid(p.Value,256)))
            throw new InvalidDataException("The document dictionary or its consistency rules contain an invalid entry.");
    }

    internal DocumentLexicon62 Copy()
    {
        Validate();
        return new()
        {
            Words=new(Words,StringComparer.OrdinalIgnoreCase),
            Preferred=new(Preferred,StringComparer.Ordinal),
            Ignored=new(Ignored,StringComparer.Ordinal)
        };
    }
}

public partial class MainWindow
{
    DocumentLexicon62 Lexicon62 {get;set;}=new();
    event Action? LexiconChanged62;
    bool HasDocumentLanguage62=>Lexicon62.Words.Count+Lexicon62.Preferred.Count+Lexicon62.Ignored.Count>0;
    DocumentLexicon62? CaptureDocumentLanguage62()=>HasDocumentLanguage62?Lexicon62.Copy():null;

    void ReplaceDocumentLanguage62(DocumentLexicon62? incoming)
    {
        Lexicon62=incoming?.Copy()??new();
        sessionIgnore62.Clear();
        ResetDocumentSpelling62(true);
        LexiconChanged62?.Invoke();
    }

    void LexiconEdited62()
    {
        Lexicon62.Validate();
        if(!spellingEntries62.SetEquals(Lexicon62.Words))ResetDocumentSpelling62(true);
        MarkDirty("Document dictionary and consistency choices updated. Save as .czd to keep them.");
        LexiconChanged62?.Invoke();
    }

    // WPF custom lexicons are files. Never write a protected manuscript's
    // names to a plain .lex file or to the user's portable dictionary. Apply
    // IgnoreAll to verified word ranges on this editor's in-memory speller.
    readonly HashSet<string> sessionIgnore62=new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> spellingEntries62=new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> acceptedWords62=new(StringComparer.OrdinalIgnoreCase);
    static readonly Regex TermPart62=new(@"[\p{L}\p{M}\p{N}]+(?:[’'\-][\p{L}\p{M}\p{N}]+)*",RegexOptions.CultureInvariant);
    DispatcherTimer? spellingDelay62;
    bool scanAll62;
    readonly HashSet<Paragraph> changedParagraphs62=new();
    Queue<Paragraph>? spellingQueue62;

    void InstallDocumentSpelling62()
    {
        spellingDelay62=new DispatcherTimer(DispatcherPriority.ApplicationIdle){Interval=TimeSpan.FromMilliseconds(230)};
        spellingDelay62.Tick+=(_,_)=>ScanDocumentSpelling62();
        Editor.TextChanged+=(_,e)=>
        {
            if(acceptedWords62.Count==0 || !SpellCheck.GetIsEnabled(Editor))return;
            if(!scanAll62)
            {
                foreach(var change in e.Changes)
                {
                    var a=Editor.Document.ContentStart.GetPositionAtOffset(change.Offset)?.Paragraph;
                    var b=Editor.Document.ContentStart.GetPositionAtOffset(change.Offset+change.AddedLength)?.Paragraph;
                    if(a==null || a!=b){scanAll62=true;break;}
                    changedParagraphs62.Add(a);
                }
            }
            QueueSpelling62();
        };
        Editor.IsEnabledChanged+=(_,_)=>{if(Editor.IsEnabled)ResetDocumentSpelling62(false);};
        Closed+=(_,_)=>spellingDelay62.Stop();
    }

    void QueueSpelling62()
    {
        if(spellingDelay62==null)return;
        spellingDelay62.Stop();
        spellingDelay62.Interval=TimeSpan.FromMilliseconds(230);
        spellingDelay62.Start();
    }

    void ResetDocumentSpelling62(bool clearIgnores)
    {
        contextualSpellingCts?.Cancel();
        spellingDelay62?.Stop();
        changedParagraphs62.Clear();
        spellingQueue62=null;
        spellingEntries62.Clear();
        spellingEntries62.UnionWith(Lexicon62.Words);
        acceptedWords62.Clear();
        acceptedWords62.UnionWith(sessionIgnore62);
        foreach(var term in Lexicon62.Words)
        {
            acceptedWords62.Add(term);
            foreach(Match part in TermPart62.Matches(term))
            {
                acceptedWords62.Add(part.Value);
                foreach(var word in part.Value.Split('-','’','\''))acceptedWords62.Add(word);
            }
        }
        if(!SpellCheck.GetIsEnabled(Editor))return;
        if(clearIgnores)
        {
            // WPF owns the ignore list for the lifetime of the speller.
            // Recreate it on New/Open and after deleting a saved entry.
            SpellCheck.SetIsEnabled(Editor,false);
            SpellCheck.SetIsEnabled(Editor,true);
        }
        scanAll62=true;
        if(acceptedWords62.Count>0)QueueSpelling62();
    }

    void ScanDocumentSpelling62()
    {
        spellingDelay62?.Stop();
        if(!Editor.IsEnabled || !SpellCheck.GetIsEnabled(Editor) || acceptedWords62.Count==0)return;
        if(scanAll62)
        {
            spellingQueue62=new Queue<Paragraph>(EnumerateDocumentParagraphs());
            scanAll62=false;
        }
        else
        {
            spellingQueue62??=new();
            foreach(var p in changedParagraphs62)spellingQueue62.Enqueue(p);
        }
        changedParagraphs62.Clear();
        var clock=Stopwatch.StartNew();
        while(spellingQueue62.TryDequeue(out var paragraph))
        {
            if(paragraph.Parent==null || !paragraph.ContentStart.IsInSameDocument(Editor.Document.ContentStart))continue;
            var text=new TextRange(paragraph.ContentStart,paragraph.ContentEnd).Text;
            var checkedHere=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(Match match in TermPart62.Matches(text))
            {
                if(!acceptedWords62.Contains(match.Value) || !checkedHere.Add(match.Value))continue;
                var point=PointerAtTextOffset(paragraph.ContentStart,paragraph.ContentEnd,match.Index+1);
                if(point!=null)IgnoreDocumentWord62(point);
            }
            if(clock.ElapsedMilliseconds>=10 && spellingQueue62.Count>0)
            {
                if(spellingDelay62!=null)
                {
                    spellingDelay62.Interval=TimeSpan.FromMilliseconds(10);
                    spellingDelay62.Start();
                }
                return;
            }
        }
        spellingQueue62=null;
    }

    bool IgnoreDocumentWord62(TextPointer position)
    {
        if(acceptedWords62.Count==0)return false;
        var range=Editor.GetSpellingErrorRange(position);
        if(range==null || !acceptedWords62.Contains(range.Text.Trim()))return false;
        var error=Editor.GetSpellingError(position);
        if(error==null)return false;
        error.IgnoreAll();
        return true;
    }

    TextPointer? NextDocumentError62(TextPointer start)
    {
        var point=Editor.GetNextSpellingErrorPosition(start,LogicalDirection.Forward);
        while(point!=null && acceptedWords62.Count>0)
        {
            var range=Editor.GetSpellingErrorRange(point);
            if(range==null || !IgnoreDocumentWord62(point))break;
            if(range.End.CompareTo(point)<=0)return null;
            point=Editor.GetNextSpellingErrorPosition(range.End,LogicalDirection.Forward);
        }
        return point;
    }

    bool AddDocumentWord62(string entry)
    {
        if(Editor.IsReadOnly || !Editor.IsEnabled || !DocumentLexicon62.ValidEntry(entry) || Lexicon62.Words.Count>=10000)return false;
        if(!Lexicon62.Words.Add(entry.Trim()))return false;
        LexiconEdited62();
        return true;
    }

    sealed record DictionaryRow62(string Key,string Label,int Kind)
    {
        public override string ToString()=>Label;
    }

    void ShowDocumentDictionary62()
    {
        var window=CreateDocumentDictionary62();
        window.ShowDialog();
    }

    Window CreateDocumentDictionary62()
    {
        var doc=Editor.Document;
        bool writable=!Editor.IsReadOnly && Editor.IsEnabled;
        var w=new Window{Title="Document Dictionary",Owner=this,
            Width=Math.Min(600,SystemParameters.WorkArea.Width),Height=Math.Min(580,SystemParameters.WorkArea.Height),
            MinWidth=390,MinHeight=360,WindowStartupLocation=WindowStartupLocation.CenterOwner,Icon=Branding.CreateIconImageSource()};
        NameScope.SetNameScope(w,new NameScope());
        T Named<T>(string name,T control,string caption) where T:FrameworkElement
        {
            control.Name=name;w.RegisterName(name,control);AutomationProperties.SetName(control,caption);return control;
        }
        var root=new DockPanel{Margin=new Thickness(18)};
        w.Content=root;
        void At(UIElement element,Dock side){DockPanel.SetDock(element,side);root.Children.Add(element);}
        At(new TextBlock{Text="Document Dictionary",FontSize=21,FontWeight=FontWeights.SemiBold},Dock.Top);
        At(new TextBlock{Text="Keep names, places and specialist terms with this .czd document. Spelling accepts the individual words in each entry. Your personal dictionary is unchanged.",
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,13),Foreground=Brushes.DarkSlateGray},Dock.Top);
        var edit=new DockPanel{Margin=new Thickness(0,0,0,12)};
        var add=Named("DictionaryAdd",new Button{Content="_Add",MinWidth=84,Margin=new Thickness(8,0,0,0),IsDefault=true},"Add entry");
        var term=Named("DictionaryEntry",new TextBox{MaxLength=160,Padding=new Thickness(6),IsEnabled=writable},"Name, place or specialist term");
        DockPanel.SetDock(add,Dock.Right);edit.Children.Add(add);edit.Children.Add(term);At(edit,Dock.Top);
        var selection=Editor.Selection.Text.Trim();
        if(DocumentLexicon62.ValidEntry(selection))term.Text=selection;
        var buttons=new DockPanel{Margin=new Thickness(0,12,0,0)};
        var close=Named("DictionaryClose",new Button{Content="_Close",IsCancel=true,MinWidth=85,Padding=new Thickness(8,5,8,5)},"Close dictionary");
        DockPanel.SetDock(close,Dock.Right);buttons.Children.Add(close);
        var remove=Named("DictionaryRemove",new Button{Content="_Remove selected",HorizontalAlignment=HorizontalAlignment.Left,Padding=close.Padding},"Remove selected entry");
        buttons.Children.Add(remove);At(buttons,Dock.Bottom);
        var hint=new TextBlock{Margin=new Thickness(0,9,0,0),TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DarkSlateGray};
        At(hint,Dock.Bottom);
        var tabs=Named("DictionaryTabs",new TabControl(),"Dictionary and consistency choices");At(tabs,Dock.Top);
        var words=Named("DictionaryWords",new ListBox{Padding=new Thickness(6)},"Document entries");
        var rules=Named("DictionaryRules",new ListBox{Padding=new Thickness(6)},"Consistency choices");
        var wordTab=new TabItem{Content=words};
        var ruleTab=new TabItem{Content=rules};
        tabs.Items.Add(wordTab);tabs.Items.Add(ruleTab);tabs.SelectedIndex=0;
        ListBox Active()=>tabs.SelectedIndex==0?words:rules;
        bool CanEdit()=>writable && !Editor.IsReadOnly && Editor.IsEnabled && Editor.Document==doc;
        void ValidateEntry()
        {
            var value=term.Text.Trim();
            var exists=Lexicon62.Words.Contains(value);
            add.IsEnabled=CanEdit() && !exists && DocumentLexicon62.ValidEntry(value) && Lexicon62.Words.Count<10000;
            remove.IsEnabled=CanEdit() && Active().SelectedItem is DictionaryRow62;
            hint.Text=!CanEdit()?"This document is read-only.":exists?"That entry is already in this dictionary.":
                Lexicon62.Words.Count>=10000?"This dictionary already holds 10,000 entries.":
                tabs.SelectedIndex==1?"Remove a saved choice to review that issue again. Document text stays unchanged.":
                "Add an entry here or right-click a word with a red spelling mark.";
        }
        void Refresh()
        {
            words.ItemsSource=Lexicon62.Words.OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).Select(x=>new DictionaryRow62(x,x,0)).ToArray();
            rules.ItemsSource=Lexicon62.Preferred.Select(pair=>new DictionaryRow62(pair.Key,"Prefer “"+pair.Value+"”   ·   "+pair.Key,1))
                .Concat(Lexicon62.Ignored.Select(k=>new DictionaryRow62(k,"Ignore   ·   "+k,2))).OrderBy(x=>x.Label).ToArray();
            wordTab.Header=$"Entries ({words.Items.Count})";
            ruleTab.Header=$"Consistency choices ({rules.Items.Count})";
            ValidateEntry();
        }
        add.Click+=(_,_)=>{
            if(!CanEdit() || !AddDocumentWord62(term.Text))return;
            term.Clear();tabs.SelectedIndex=0;Refresh();term.Focus();
        };
        remove.Click+=(_,_)=>{
            if(!CanEdit() || Active().SelectedItem is not DictionaryRow62 row)return;
            if(row.Kind==0)Lexicon62.Words.Remove(row.Key);
            else if(row.Kind==1)Lexicon62.Preferred.Remove(row.Key);
            else Lexicon62.Ignored.Remove(row.Key);
            LexiconEdited62();Refresh();
        };
        term.TextChanged+=(_,_)=>ValidateEntry();
        tabs.SelectionChanged+=(_,_)=>ValidateEntry();
        close.Click+=(_,_)=>w.Close();
        w.Loaded+=(_,_)=>{term.Focus();term.SelectAll();};
        Refresh();return w;
    }
}
