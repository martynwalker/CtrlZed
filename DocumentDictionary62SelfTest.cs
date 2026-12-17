using System.IO;
using System.Security;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyDictionary62()
    {
        static void Check(bool condition,string message)=>RequireReliability(condition,"Document dictionary — "+message);
        var oldDocument=Editor.Document;
        var oldDictionary=CaptureDocumentLanguage62();
        var wasDirty=dirty;
        var wasSpelling=SpellCheck.GetIsEnabled(Editor);
        var profile=PersonalDictionaryStore.LoadWords().ToArray();
        var oldSuppression=suppressDirty;
        const string name="Trelowenna";
        Window? window=null;
        try
        {
            suppressDirty=true;
            var paragraph=new Paragraph(new Run(name+" sailed towards Little Marlowe."));
            Editor.Document=new FlowDocument(paragraph);ResetReview();
            ReplaceDocumentLanguage62(null);dirty=false;
            var review=MainMenu.Items.OfType<MenuItem>().Single(i=>Equals(i.Tag,"CtrlZedReviewMenu"));
            Check(review.Items.OfType<MenuItem>().Count(i=>Equals(i.Tag,"CtrlZedDocumentDictionary"))==1,
                "the Review menu needs one document dictionary command.");
            var manuscript=new TextRange(Editor.Document.ContentStart,Editor.Document.ContentEnd).Text;
            SpellCheck.SetIsEnabled(Editor,true);
            var point=PointerAtTextOffset(paragraph.ContentStart,paragraph.ContentEnd,2)!;
            bool wasFlagged=Editor.GetSpellingErrorRange(point)?.Text==name;
            Check(!AddDocumentWord62(" ") && !AddDocumentWord62("Bad\nentry"),"invalid terms accepted.");
            Check(AddDocumentWord62(name) && dirty && !AddDocumentWord62(name.ToUpperInvariant()),
                "adding a name did not mark the document or duplicate detection failed.");
            ScanDocumentSpelling62();
            Check(acceptedWords62.Contains(name) && (!wasFlagged || Editor.GetSpellingError(point)==null),
                "the editor still flagged a known name.");
            Lexicon62.Preferred.Add("Spelling · organisation","organisation");
            Lexicon62.Ignored.Add("Repetition · ferry");
            LexiconEdited62();
            window=CreateDocumentDictionary62();
            window.Show();PumpInput();
            var term=ReliabilityControl<TextBox>(window,"DictionaryEntry");
            var add=ReliabilityControl<Button>(window,"DictionaryAdd");
            term.Text="Little Marlowe";
            Check(add.IsEnabled,"a place name could not be added.");
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(acceptedWords62.Contains("Marlowe") && Lexicon62.Words.Contains("Little Marlowe"),
                "the dictionary lost a multi-word name.");
            var words=ReliabilityControl<ListBox>(window,"DictionaryWords");
            Check(words.Items.Count==2 && HasDocumentWorkshopData,"native save did not include the dictionary.");
            CaptureReliabilityWindow(window,"CtrlZed62Dictionary.png");
            var state=CaptureDocumentSettings();
            using var archive=new MemoryStream();
            WriteCzdArchive(archive);archive.Position=0;
            var reopened=ReadCzdArchive(archive);
            var recovery=JsonSerializer.Deserialize<CzdSettings>(JsonSerializer.Serialize(state))!;
            using var password=new SecureString();
            foreach(char c in "Synthetic dictionary example")password.AppendChar(c);
            using var encrypted=new MemoryStream();
            CzdProtection.Encrypt(encrypted,archive.ToArray(),password);
            encrypted.Position=0;
            using var decrypted=new MemoryStream(CzdProtection.Decrypt(encrypted,password));
            var protectedSettings=ReadCzdArchive(decrypted).Settings!;
            var remove=ReliabilityControl<Button>(window,"DictionaryRemove");
            words.SelectedIndex=0;remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(Lexicon62.Words.Count==1 && Lexicon62.Words.Contains(name),"wrong word removed.");
            var tabs=ReliabilityControl<TabControl>(window,"DictionaryTabs");
            tabs.SelectedIndex=1;
            var rules=ReliabilityControl<ListBox>(window,"DictionaryRules");
            rules.SelectedIndex=0;remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(rules.Items.Count==1 && Lexicon62.Ignored.Count+Lexicon62.Preferred.Count==1,
                "a consistency choice could not be removed.");
            window.Close();window=null;
            Check(new TextRange(Editor.Document.ContentStart,Editor.Document.ContentEnd).Text==manuscript,
                "dictionary editing changed manuscript text.");
            foreach(var settings in new[]{reopened.Settings!,recovery,protectedSettings})
            {
                ReplaceDocumentLanguage62(null);
                Check(!HasDocumentLanguage62 && acceptedWords62.Count==0,"terms persisted after a document change.");
                ReplaceDocumentLanguage62(settings.DocumentLanguage);
                Check(Lexicon62.Words.SetEquals(new[]{"trelowenna","Little Marlowe"}) &&
                    Lexicon62.Preferred["Spelling · organisation"]=="organisation" && Lexicon62.Ignored.Contains("Repetition · ferry"),
                    "a native, protected or recovery copy lost the saved terms or preferences.");
                Lexicon62.Words.Clear();
                Check(settings.DocumentLanguage!.Words.Count==2,"live edits changed a saved snapshot.");
            }
            ReplaceDocumentLanguage62(null);
            Check(!wasFlagged || Editor.GetSpellingError(point)!=null,"the previous dictionary leaked into an empty one.");
            Check(PersonalDictionaryStore.LoadWords().SequenceEqual(profile),"the profile dictionary changed.");
            Check(CaptureDocumentLanguage62()==null,"empty settings must remain compatible with legacy files.");
        }
        finally
        {
            window?.Close();SpellCheck.SetIsEnabled(Editor,wasSpelling);
            Editor.Document=oldDocument;ResetReview();
            ReplaceDocumentLanguage62(oldDictionary);suppressDirty=oldSuppression;dirty=wasDirty;UpdateTitle();
        }
    }
}
