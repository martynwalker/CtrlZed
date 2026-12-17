using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace CtrlZed;

public partial class MainWindow
{
    // All responses are synthetic. Exercise the real editor, review window,
    // request builder and parser without configuring or contacting a provider.
    void VerifySentiment62()
    {
        static void Check(bool ok,string why)=>RequireReliability(ok,"Sentiment Rephraser — "+why);
        static string Reply(string text)=>JsonSerializer.Serialize(new{text});
        static void CheckInput(string prompt,WritingMode mode,string source,string tone,string hint)
        {
            const string marker="INPUT DATA (JSON)\n";
            var offset=prompt.IndexOf(marker,StringComparison.Ordinal);
            Check(offset>=0,"No structured request data.");
            using var json=JsonDocument.Parse(prompt[(offset+marker.Length)..]);
            var data=json.RootElement;
            var profile=WritingModeProfiles.Get(mode);
            var writing=data.GetProperty("writingMode");
            Check(data.EnumerateObject().Count()==4 && data.GetProperty("source").GetString()==source &&
                data.GetProperty("tone").GetString()==tone && data.GetProperty("hint").GetString()==hint &&
                writing.GetProperty("DisplayName").GetString()==profile.DisplayName &&
                writing.GetProperty("Description").GetString()==profile.Description,
                "The request did not match the chosen mode, source, tone and intention.");
        }
        var savedTransport=SentimentRephraserService.GeneratorOverride;
        var savedDocument=Editor.Document;
        var savedView=CurrentEditorViewMode;
        var savedState=(languageSettings.WritingMode,languageSettings.AllowAiLanguageServices,dirty,Editor.IsReadOnly);
        var clipboard=Clipboard.GetDataObject();
        var prompts=new List<string>();
        const string opening="We still need the signed agreement. ";
        const string condition="We cannot release the £4,500 payment without it.";
        const string hint="Keep the condition clear and ask for the signed copy.";
        const string response="Could you please send us the signed agreement? We cannot release the £4,500 payment until we receive it.";
        const string edited="Please return the signed agreement. We cannot release the £4,500 payment until we receive it.";
        const string outside="OUTSIDE_SELECTED_PASSAGE";
        Task<string> Respond(string prompt,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();prompts.Add(prompt);
            return Task.FromResult(Reply(response));
        }
        Window Dialog()=>sentimentRephraserWindow??throw new InvalidOperationException("Sentiment Rephraser did not open.");
        T Control<T>(string suffix) where T:FrameworkElement=>ReliabilityControl<T>(Dialog(),"Sentiment"+suffix);
        Button ButtonFor(string suffix)=>Control<Button>(suffix);
        TextBox Box(string suffix)=>Control<TextBox>(suffix);
        void Click(string suffix)
        {
            var button=ButtonFor(suffix);
            Check(button.IsEnabled,suffix+" is unexpectedly disabled. "+Control<TextBlock>("Status").Text);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            PumpInput();
        }
        void Generate()
        {
            Click("Generate");
            WaitSentence(()=>!ButtonFor("Cancel").IsEnabled,"The rephrase request did not finish.");
            Check(ButtonFor("Apply").IsEnabled && !Box("Result").IsReadOnly && Box("Result").Text==response,
                "The preview was not available for editing. "+Control<TextBlock>("Status").Text);
        }
        try
        {
            SentimentRephraserService.GeneratorOverride=Respond;
            foreach(var invalid in new[]{"{}", "{\"text\":7}", "{\"text\":\" \"}", "{\"text\":\"one\",\"text\":\"two\"}",
                "{\"text\":\"one\",\"comment\":true}",Reply("invalid\uFFFC"),Reply(new string('x',24001))})
                RejectVoice(()=>SentimentRephraserService.ParseResponse(invalid),"The rephraser accepted an invalid reply.");

            RejectVoice(()=>SentimentRephraserService.BuildPrompt(WritingModeProfiles.Get(WritingMode.Fiction),
                new string('x',16001),"Match Writing Mode",""),"The rephraser accepted an oversized selection.");
            using(var cancelled=new CancellationTokenSource())
            {
                cancelled.Cancel();
                try
                {
                    AwaitSentenceTask(SentimentRephraserService.RephraseAsync(WritingModeProfiles.Get(WritingMode.Business),
                        opening+condition,"Match Writing Mode","",cancelled.Token));
                    throw new InvalidOperationException("A pre-cancelled rephrase completed.");
                }
                catch(OperationCanceledException){}
                Check(prompts.Count==0,"A pre-cancelled rephrase reached the transport.");
            }

            var first=new Run(opening){FontWeight=FontWeights.Bold,Foreground=Brushes.Navy};
            var second=new Run(condition){FontStyle=FontStyles.Italic};
            var paragraph=new Paragraph(first);paragraph.Inlines.Add(second);
            var doc=new FlowDocument(paragraph);
            doc.Blocks.Add(new Paragraph(new Run(outside)));
            SentenceSetDocument(doc,EditorViewMode.Continuous);
            Editor.Selection.Select(first.ContentStart,second.ContentEnd);
            dirty=false;
            var before=PagedDocumentText();
            languageSettings.WritingMode=WritingMode.Business;
            languageSettings.AllowAiLanguageServices=false;
            var review=MainMenu.Items.OfType<MenuItem>().Single(item=>(item.Tag as string)=="CtrlZedReviewMenu");
            var commands=review.Items.OfType<MenuItem>().ToList();
            var command=commands.Single(item=>(item.Tag as string)=="CtrlZedSentimentRephraser");
            var voice=commands.Single(item=>(item.Tag as string)=="CtrlZedCharacterVoice");
            Check(commands.IndexOf(command)==commands.IndexOf(voice)+1,"The Review command is not next to Character Voice.");
            command.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));PumpInput();
            Check(!ButtonFor("Generate").IsEnabled && prompts.Count==0,"The language services setting was ignored.");
            Dialog().Close();PumpInput();

            languageSettings.AllowAiLanguageServices=true;
            command.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));PumpInput();
            var dialog=Dialog();
            ShowSentimentRephraser();PumpInput();
            Check(ReferenceEquals(Dialog(),dialog) && dialog.Owner==this && dialog.IsVisible,"Opening twice created a second window.");
            var business=WritingModeProfiles.Get(WritingMode.Business);
            var tone=Control<ComboBox>("Tone");
            Check(Box("Source").Text==opening+condition && Control<TextBlock>("Mode").Text.Contains(business.DisplayName) &&
                tone.SelectedIndex==0 && prompts.Count==0 && !dirty && !ButtonFor("Apply").IsEnabled,
                "Opening did not capture only the selection and current mode, or it acted without a request.");
            Generate();
            Check(prompts.Count==1 && prompts[0].Contains("British",StringComparison.OrdinalIgnoreCase) && !prompts[0].Contains(outside)
                && !dirty && PagedDocumentText()==before,"The default request disclosed unrelated content, missed its mode or changed the document.");

            CheckInput(prompts[0],WritingMode.Business,opening+condition,"Match Writing Mode","");
            tone.SelectedItem="Diplomatic";
            Check(!ButtonFor("Apply").IsEnabled && prompts.Count==1,"Changing tone left a superseded preview usable or sent a request.");
            Box("Hint").Text=hint;
            Generate();
            Check(prompts.Count==2 && prompts[1].Contains(hint) && prompts[1].Contains("Diplomatic") &&
                !prompts[1].Contains(outside),"Explicit tone or audience instructions were missing or context leaked.");
            CheckInput(prompts[1],WritingMode.Business,opening+condition,"Diplomatic",hint);
            CaptureReliabilityWindow(dialog,"CtrlZed62Sentiment.png");
            Box("Result").Text=edited;
            Click("Copy");
            Check(Clipboard.GetText()==edited && PagedDocumentText()==before && !dirty,"Copy changed the document or lost the reviewed wording.");
            ResetSentenceUndo();Click("Apply");
            Check(PagedDocumentText()==before.Replace(opening+condition,edited,StringComparison.Ordinal) && Editor.CanUndo,
                "Applying the edited preview changed text outside the selection or could not be undone.");
            var inserted=SentenceFindText(EnumerateDocumentParagraphs().First(),edited);
            Check(Equals(inserted.GetPropertyValue(TextElement.FontWeightProperty),FontWeights.Bold) &&
                inserted.GetPropertyValue(TextElement.ForegroundProperty) is SolidColorBrush ink && ink.Color==Colors.Navy,
                "The replacement lost the opening character formatting.");
            Editor.Undo();PumpInput();
            var restored=EnumerateDocumentParagraphs().First();
            Check(PagedDocumentText()==before && Editor.CanRedo &&
                Equals(SentenceFindText(restored,opening).GetPropertyValue(TextElement.FontWeightProperty),FontWeights.Bold) &&
                Equals(SentenceFindText(restored,condition).GetPropertyValue(TextElement.FontStyleProperty),FontStyles.Italic),
                "One Undo did not restore the original wording and mixed formatting.");
            if(dialog.IsVisible)dialog.Close();
            PumpInput();

            // A mode change must protect a ready result even before focus
            // returns to the dialogue or the settings refresh timer ticks.
            Editor.Selection.Select(restored.ContentStart,restored.ContentEnd);
            ShowSentimentRephraser();PumpInput();Generate();
            languageSettings.WritingMode=WritingMode.PersonalLetter;
            ButtonFor("Apply").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));PumpInput();
            Check(PagedDocumentText()==before && !ButtonFor("Apply").IsEnabled,"An earlier mode's preview could still be applied.");
            Generate();
            Check(prompts.Last().Contains(WritingModeProfiles.Get(WritingMode.PersonalLetter).DisplayName),
                "A new request kept the old Writing Mode.");
            new TextRange(restored.ContentEnd,restored.ContentEnd).Text=" Later amendment.";
            PumpInput();
            Check(!ButtonFor("Apply").IsEnabled && PagedDocumentText().Contains("Later amendment."),
                "The preview could overwrite a subsequently edited passage.");
            Dialog().Close();PumpInput();

            var dest=new Paragraph(new Run("Destination: "));
            SentenceSetDocument(new FlowDocument(dest),EditorViewMode.Paged);
            Editor.CaretPosition=dest.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
            var prior=PagedDocumentText();
            ShowSentimentRephraser();PumpInput();
            Check(Box("Source").Text.Length==0,"An empty selection silently supplied context at the caret.");
            Box("Source").Text=opening+condition;
            SentimentRephraserService.GeneratorOverride=(_,_)=>Task.FromResult("{\"text\":false}");
            Click("Generate");
            WaitSentence(()=>ButtonFor("Generate").IsEnabled,"An invalid reply prevented retry.");
            Check(!ButtonFor("Apply").IsEnabled && PagedDocumentText()==prior,"An invalid reply became usable.");

            var pending=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            CancellationToken request=default;
            bool started=false,returned=false;
            SentimentRephraserService.GeneratorOverride=async(_,token)=>
            {
                request=token;started=true;
                var result=await pending.Task;
                returned=true;
                return result;
            };
            Click("Generate");
            WaitSentence(()=>started,"The delayed request did not start.");
            Click("Cancel");
            pending.SetResult(Reply("This late reply must be discarded."));
            WaitSentence(()=>returned,"The delayed fixture did not finish.");PumpInput();
            Check(request.IsCancellationRequested && !ButtonFor("Apply").IsEnabled && !Box("Result").Text.Contains("late reply") &&
                PagedDocumentText()==prior,"Cancellation allowed a late reply to become usable.");
            SentimentRephraserService.GeneratorOverride=Respond;
            Generate();
            Check(prompts.Last().Contains(opening.Trim()) && !prompts.Last().Contains("Destination:"),
                "The pasted passage included unrelated document text.");
            ResetSentenceUndo();Click("Apply");
            Check(PagedDocumentText().StartsWith("Destination: "+response,StringComparison.Ordinal) && Editor.CanUndo,
                "Pasted text did not insert at the captured caret.");
            Editor.Undo();PumpInput();
            Check(PagedDocumentText()==prior,"Undo did not restore the captured caret destination.");
        }
        finally
        {
            sentimentRephraserWindow?.Close();
            SentimentRephraserService.GeneratorOverride=savedTransport;
            Editor.Document=savedDocument;
            ApplyPage();ApplyBeta35ViewMode(savedView,false);
            (languageSettings.WritingMode,languageSettings.AllowAiLanguageServices,dirty,Editor.IsReadOnly)=savedState;
            if(clipboard==null)Clipboard.Clear();else Clipboard.SetDataObject(clipboard,true);
            UpdateTitle();PumpInput();
        }
    }
}
