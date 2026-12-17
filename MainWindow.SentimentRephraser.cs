using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CtrlZed;

internal partial class SentimentRephraserWindow : Window
{
    internal SentimentRephraserWindow()
    {
        InitializeComponent();
        var area=SystemParameters.WorkArea;
        Width=Math.Min(990,area.Width);
        Height=Math.Min(730,area.Height);
        MinWidth=Math.Min(820,Width);
        MinHeight=Math.Min(530,Height);
        Icon=Branding.CreateIconImageSource();
        SentimentTone.ItemsSource=SentimentRephraserService.Tones;
        SentimentTone.SelectedIndex=0;
        PreviewKeyDown+=(_,e)=>
        {
            if(e.Key==Key.Escape && !SentimentTone.IsDropDownOpen){e.Handled=true;Close();}
        };
    }
}

public partial class MainWindow
{
    internal Window? sentimentRephraserWindow;

    MenuItem SentimentRephraserMenuItem()
    {
        var item=new MenuItem{Header="Sentiment Rephraser…",Tag="CtrlZedSentimentRephraser"};
        item.Click+=(_,_)=>ShowSentimentRephraser();
        return item;
    }

    public void ShowSentimentRephraser()
    {
        if(sentimentRephraserWindow is {} existing)
        {
            if(existing.WindowState==WindowState.Minimized)existing.WindowState=WindowState.Normal;
            existing.Activate();
            return;
        }

        var w=new SentimentRephraserWindow{Owner=this};
        sentimentRephraserWindow=w;
        var source=w.SentimentSource;
        var result=w.SentimentResult;
        var tone=w.SentimentTone;
        var hint=w.SentimentHint;
        CharacterVoiceTarget? target=null;
        CancellationTokenSource? pending=null;
        bool applying=false,closed=false,available=false,hasResult=false;
        string? fingerprint=null;
        string message="",unavailable="";
        bool warning=false;

        void Notice(string text,bool problem=false)
        {
            message=text;warning=problem;
            Update();
        }

        void Update()
        {
            if(closed)return;
            var busy=pending!=null;
            string? tooLong=source.Text.Length>SentimentRephraserService.MaximumSourceLength
                ?"The original is too long. Choose up to 16,000 characters."
                :hint.Text.Length>SentimentRephraserService.MaximumHintLength
                ?"Shorten the audience or intention to 2,000 characters."
                :result.Text.Length>SentimentRephraserService.MaximumRewriteLength
                ?"Shorten the rephrased passage to 24,000 characters before applying.":null;
            w.SentimentGenerate.IsEnabled=available && !busy && !string.IsNullOrWhiteSpace(source.Text) &&
                source.Text.Length<=SentimentRephraserService.MaximumSourceLength &&
                hint.Text.Length<=SentimentRephraserService.MaximumHintLength && tone.SelectedItem is string;
            w.SentimentCancel.IsEnabled=busy;
            w.Activity.Visibility=busy?Visibility.Visible:Visibility.Hidden;
            w.Activity.IsIndeterminate=busy;
            result.IsReadOnly=!hasResult || busy;
            w.SentimentCopy.IsEnabled=hasResult && !busy && !string.IsNullOrWhiteSpace(result.Text);
            w.SentimentApply.IsEnabled=w.SentimentCopy.IsEnabled && tooLong==null && available &&
                target!=null && !Editor.IsReadOnly && Editor.IsEnabled;
            w.SentimentApply.Content=target?.IsReplacement==true?"Replace selection":"Insert at caret";
            w.Destination.Text=target==null?"No document destination. You can still rephrase and copy text.":
                target.IsReplacement?$"Replace selection changes the captured {target.OriginalText.Length:N0} characters using their opening format. Ctrl+Z restores the original.":
                "Insert at caret places the result at the captured position. Ctrl+Z undoes the insertion.";
            w.SentimentStatus.Text=!available?unavailable:tooLong??message;
            w.SentimentStatus.Foreground=!available || tooLong!=null || warning?Brushes.SaddleBrown:Brushes.DarkSlateGray;
        }

        // A provider can complete after cancellation. Only the request still
        // held in pending may change the window or enable the Apply action.
        void Stop()
        {
            var request=pending;
            pending=null;
            request?.Cancel();
        }
        void Invalidate(string reason)
        {
            if(closed)return;
            Stop();hasResult=false;
            result.Clear();
            Notice(reason);
        }

        void RefreshConfiguration()
        {
            if(closed)return;
            var mode=WritingModeProfiles.Get(languageSettings.WritingMode);
            w.SentimentMode.Text=mode.DisplayName;
            w.ModeDescription.Text=mode.Description;
            try
            {
                var provider=AiManager.GetDefaultProvider();
                var simulated=SentimentRephraserService.GeneratorOverride!=null;
                var identity=simulated?"test":AiDirectService.ConfigurationFingerprint(provider);
                var key=$"{identity}|{provider}|{languageSettings.AllowAiLanguageServices}|{mode.Mode}|{languageSettings.LanguageTag}|{languageSettings.CustomProfileName}";
                w.Disclosure.Text=$"Rephrase sends {provider} the Original, Writing Mode, tone and optional note. It sends no surrounding document text.";
                if(key==fingerprint)return;
                var first=fingerprint==null;
                fingerprint=key;
                unavailable=!languageSettings.AllowAiLanguageServices?"Enable AI language services in Language settings to rephrase text.":
                    !simulated && !AiDirectService.GetProfile(provider).HasKey?$"Configure a {provider} API key in AI settings to rephrase text.":"";
                available=unavailable.Length==0;
                if(!first)Invalidate("Writing Mode or AI settings changed. Choose Rephrase for a new preview.");
                else Update();
            }
            catch(Exception ex)
            {
                fingerprint=null;available=false;
                unavailable="Could not read the AI settings. "+ex.Message;
                Invalidate(unavailable);
            }
        }

        void Capture()
        {
            Invalidate("");
            target=null;
            try
            {
                target=CaptureCharacterVoiceTarget();
                if(target.IsReplacement)source.Text=target.OriginalText;
                Notice(string.IsNullOrWhiteSpace(source.Text)?"Paste text in Original, or select a passage in the document and use the current selection.":
                    "Choose Rephrase to preview the wording for this Writing Mode.");
            }
            catch(InvalidOperationException ex)
            {
                Notice(ex.Message.Replace("Character Voice","Sentiment Rephraser",StringComparison.Ordinal),true);
            }
        }

        async Task Rephrase()
        {
            var previous=fingerprint;
            RefreshConfiguration();
            if(closed || previous!=fingerprint || !w.SentimentGenerate.IsEnabled || tone.SelectedItem is not string selected)return;
            Invalidate("");
            using var request=new CancellationTokenSource();
            pending=request;
            Notice("Rephrasing the passage…");
            try
            {
                var mode=WritingModeProfiles.Get(languageSettings.WritingMode);
                var reply=await SentimentRephraserService.RephraseAsync(mode,source.Text,selected,hint.Text,request.Token);
                if(closed || pending!=request)return;
                RefreshConfiguration();
                if(pending!=request || fingerprint!=previous || !available)return;
                result.Text=reply;
                hasResult=true;
                result.ScrollToHome();
                Notice("Check the meaning, figures and commitments. Edit the preview if needed, then apply it or copy it.");
            }
            catch(OperationCanceledException)
            {
                if(pending==request)Notice("The request ended without a result. You can try again.");
            }
            catch(Exception ex)
            {
                if(pending==request)Notice("Could not rephrase the passage. "+ex.Message,true);
            }
            finally
            {
                if(pending==request){pending=null;Update();}
            }
        }

        void Apply()
        {
            RefreshConfiguration();Update();
            if(closed || !w.SentimentApply.IsEnabled || target==null)return;
            try
            {
                applying=true;
                ApplyCharacterVoiceRewrite(target,result.Text);
                target=null;
                Status.Text="Rephrased passage applied. Ctrl+Z to undo.";
                Invalidate("Passage applied. Ctrl+Z restores the original. Use the current selection or caret for another passage.");
            }
            catch(InvalidOperationException ex)
            {
                if(!IsCharacterVoiceTargetCurrent(target!))target=null;
                Notice(ex.Message,true);
            }
            finally{applying=false;Update();}
        }

        void DocumentChanged(object sender,TextChangedEventArgs args)
        {
            if(applying || closed || target==null)return;
            target=null;Stop();
            Notice("The document changed. Capture the selection or caret again before applying a rephrasing.",true);
        }

        RefreshConfiguration();
        Capture();
        source.TextChanged+=(_,_)=>Invalidate("Original changed. Choose Rephrase for a fresh preview.");
        hint.TextChanged+=(_,_)=>Invalidate("Note changed. Choose Rephrase for a fresh preview.");
        tone.SelectionChanged+=(_,_)=>Invalidate("Tone changed. Choose Rephrase for a fresh preview.");
        result.TextChanged+=(_,_)=>Update();
        w.SentimentUseSelection.Click+=(_,_)=>Capture();
        w.SentimentGenerate.Click+=async (_,_)=>await Rephrase();
        w.SentimentCancel.Click+=(_,_)=>Invalidate("Request cancelled. Your document is unchanged.");
        w.SentimentApply.Click+=(_,_)=>Apply();
        w.SentimentCopy.Click+=(_,_)=>
        {
            RefreshConfiguration();
            if(!w.SentimentCopy.IsEnabled)return;
            try{Clipboard.SetText(result.Text);Notice("Rephrased passage copied as plain text.");}
            catch(System.Runtime.InteropServices.ExternalException){Notice("The clipboard is busy. Try Copy again.",true);}
        };
        w.SentimentLanguage.Click+=(_,_)=>{LanguageSettings_Click(w.SentimentLanguage,new RoutedEventArgs());RefreshConfiguration();};
        w.SentimentAI.Click+=(_,_)=>{AiSettings_Click(w.SentimentAI,new RoutedEventArgs());RefreshConfiguration();};
        w.SentimentClose.Click+=(_,_)=>w.Close();

        var readOnly=DependencyPropertyDescriptor.FromProperty(TextBoxBase.IsReadOnlyProperty,typeof(RichTextBox));
        EventHandler changed=(_,_)=>Update();
        DependencyPropertyChangedEventHandler enabled=(_,_)=>Update();
        Editor.TextChanged+=DocumentChanged;
        readOnly?.AddValueChanged(Editor,changed);
        Editor.IsEnabledChanged+=enabled;
        var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=(_,_)=>RefreshConfiguration();
        w.Activated+=(_,_)=>RefreshConfiguration();
        w.Closed+=(_,_)=>
        {
            closed=true;Stop();timer.Stop();
            Editor.TextChanged-=DocumentChanged;
            readOnly?.RemoveValueChanged(Editor,changed);
            Editor.IsEnabledChanged-=enabled;
            if(ReferenceEquals(sentimentRephraserWindow,w))sentimentRephraserWindow=null;
        };
        timer.Start();
        w.Show();
        if(string.IsNullOrWhiteSpace(source.Text))source.Focus();
    }
}
