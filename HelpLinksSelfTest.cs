using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    internal static int RunDocumentSelfTest(bool pageLayout,bool language62)
    {
        var report=new StringBuilder(language62?"Beta 62 consistency, dictionary and sentiment\r\n":pageLayout?"Beta 61 page layout and printing\r\n":"Beta 55 maintained help links regression\r\n");
        var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"CtrlZed");
        var files=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
        var directories=Directory.Exists(root)?Directory.GetDirectories(root,"*",SearchOption.AllDirectories).Prepend(root).ToHashSet(StringComparer.OrdinalIgnoreCase):new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var oldOpen=HelpLinks.OpenOverride;var oldShutdown=Application.Current.ShutdownMode;
        MainWindow? window=null;Exception? failure=null;var captured=false;
        try
        {
            if(Directory.Exists(root))foreach(var path in Directory.GetFiles(root,"*",SearchOption.AllDirectories))files[path]=File.ReadAllBytes(path);
            captured=true;Directory.CreateDirectory(root);foreach(var path in Directory.GetFiles(root,"Recovery*"))File.Delete(path);
            var unsolicitedCalls=0;HelpLinks.OpenOverride=_=>unsolicitedCalls++;
            Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            window=new MainWindow{Width=1080,Height=780,WindowState=WindowState.Normal};
            window.Show();window.Activate();SetForegroundWindow(new WindowInteropHelper(window).Handle);PumpInput();
            RequireReliability(unsolicitedCalls==0,"Starting the editor launched online help without a request.");
            window.recoveryTimer.Stop();window.uiRefreshTimer.Stop();window.grammarReviewTimer?.Stop();
            window.languageSettings.SpellingEnabled=false;window.languageSettings.ContextualSpellingSuggestions=false;
            window.languageSettings.GrammarAndStyleSuggestions=false;SpellCheck.SetIsEnabled(window.Editor,false);
            if(language62)window.VerifyLanguage62(report);
            else if(pageLayout)window.VerifyPageLayout61(report);
            else
            {
                window.VerifyMaintainedHelpLinks(report);
                window.VerifyManuscriptReview(report);
                window.VerifyAdvancedReview(report);
            }
        }
        catch(Exception error){failure=error;report.AppendLine("FAIL: "+error);}
        finally
        {
            try
            {
                if(window!=null)
                {
                    foreach(var dialog in window.OwnedWindows.OfType<Window>().ToArray())dialog.Close();
                    window.closingApproved=true;window.recoveryTimer.Stop();window.uiRefreshTimer.Stop();window.grammarReviewTimer?.Stop();
                    window.beta35PaginationTimer?.Stop();window.beta35PaginationCancellation?.Cancel();window.grammarAiCancellation?.Cancel();window.Close();
                }
                HelpLinks.OpenOverride=oldOpen;Application.Current.ShutdownMode=oldShutdown;
                if(captured)
                {
                    if(Directory.Exists(root))foreach(var path in Directory.GetFiles(root,"*",SearchOption.AllDirectories))if(!files.ContainsKey(path))File.Delete(path);
                    foreach(var pair in files){Directory.CreateDirectory(Path.GetDirectoryName(pair.Key)!);File.WriteAllBytes(pair.Key,pair.Value);}
                    if(Directory.Exists(root))foreach(var path in Directory.GetDirectories(root,"*",SearchOption.AllDirectories).Append(root).OrderByDescending(path=>path.Length))
                        if(!directories.Contains(path) && !Directory.EnumerateFileSystemEntries(path).Any())Directory.Delete(path);
                    report.AppendLine("PASS: original application files restored; no browser or network was used.");
                }
            }
            catch(Exception error){failure??=error;report.AppendLine("FAIL: cleanup: "+error);}
            File.WriteAllText(Path.Combine(Path.GetTempPath(),language62?"CtrlZed62Language.txt":pageLayout?"CtrlZed61Layout.txt":"CtrlZed55HelpLinks.txt"),report.ToString());
            if(failure!=null)File.WriteAllText(Path.Combine(Path.GetTempPath(),"CtrlZedSelfTestFailure.txt"),failure.ToString());
        }
        return failure==null?0:136;
    }

    void VerifyMaintainedHelpLinks(StringBuilder report)
    {
        SentenceSetDocument(new FlowDocument(new Paragraph(new Run("HELP_READ_ONLY_DOCUMENT_55"){FontWeight=FontWeights.Bold})),EditorViewMode.Continuous);
        PumpInput();dirty=false;
        var help=MainMenu.Items.OfType<MenuItem>().Single(item=>NormalisedMenuHeader(item.Header)=="Help");
        // Repeating the dynamic installer must not produce duplicate entries.
        InstallBeta33WordChoiceHelp();InstallBeta33WordChoiceHelp();InstallGrammarUi();PumpInput();
        var routes=new (HelpTopic Topic,string Tag,string File)[]
        {
            (HelpTopic.UserGuide,"CtrlZedUserGuide","USER-GUIDE.md"),
            (HelpTopic.LanguageAssistance,"CtrlZedLanguageHelp","LANGUAGE-ASSISTANCE.md"),
            (HelpTopic.ComingSoon,"CtrlZedComingSoonHelp","COMING-SOON.md"),
            (HelpTopic.WordChoicePoetry,"CtrlZedWordChoiceHelp","WORD-CHOICE-POETRY.md")
        };
        var links=new List<string>();HelpLinks.OpenOverride=url=>links.Add(url);
        RequireReliability((help.Items.OfType<MenuItem>().First().Tag as string)=="CtrlZedUserGuide","The user guide is not the first Help command.");
        foreach(var route in routes)RequireReliability(help.Items.OfType<MenuItem>().Count(item=>(item.Tag as string)==route.Tag)==1,"A maintained help entry is missing or duplicated.");
        var keyboard=help.Items.OfType<MenuItem>().Single(item=>NormalisedMenuHeader(item.Header).StartsWith("Keyboard Shortcuts",StringComparison.Ordinal));
        RequireReliability(help.Items.OfType<MenuItem>().Any(item=>NormalisedMenuHeader(item.Header).StartsWith("CtrlZed on GitHub",StringComparison.Ordinal)) && help.Items.Contains(AboutMenu),"Existing GitHub or About help commands were removed.");
        var originalDocument=Editor.Document;var body=new TextRange(originalDocument.ContentStart,originalDocument.ContentEnd).Text;var wasDirty=dirty;
        var windows=Application.Current.Windows.Count;
        help.IsSubmenuOpen=true;PumpInput();
        RequireReliability(links.Count==0,"Opening the Help menu launched a browser.");
        CaptureMaintainedHelpMenu(help,report);help.IsSubmenuOpen=false;PumpInput();
        foreach(var route in routes)
        {
            var expected="https://github.com/martynwalker/CtrlZed/blob/main/docs/"+route.File;
            RequireReliability(HelpLinks.UrlFor(route.Topic)==expected,"A help topic points away from its canonical maintained page.");
            help.Items.OfType<MenuItem>().Single(item=>(item.Tag as string)==route.Tag).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));PumpInput();
            RequireReliability(links.Count==Array.IndexOf(routes,route)+1 && links[^1]==expected,"A Help click dispatched to the wrong page or launched more than once.");
            RequireReliability(Application.Current.Windows.Count==windows,"A migrated help entry still opened an embedded content window.");
        }
        RequireReliability(ReferenceEquals(originalDocument,Editor.Document) && new TextRange(Editor.Document.ContentStart,Editor.Document.ContentEnd).Text==body && dirty==wasDirty,"Reading Help changed the manuscript or its saved state.");
        report.AppendLine("PASS: four unique Help commands route to the maintained GitHub pages only on explicit clicks; the menu itself and manuscript remain unchanged.");

        HelpLinks.OpenOverride=_=>throw new IOException("Synthetic browser launch failure.");
        UserGuideMenu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));PumpInput();
        RequireReliability(Status.Text.StartsWith("Could not open online help:",StringComparison.Ordinal) && Status.Text.Contains(HelpLinks.UrlFor(HelpTopic.UserGuide),StringComparison.Ordinal) && Application.Current.Windows.Count==windows,"Browser launch failure was not handled inline with a usable fallback URL.");
        HelpLinks.OpenOverride=url=>links.Add(url);
        report.AppendLine("PASS: a failed browser launch returns an inline error and the correct fallback address, without a blocking dialogue.");

        var previousProfile=profile;profile=KeyboardProfile.WordStar40;
        try{VerifyNativeHelpDialog(keyboard,"CtrlZed Keyboard Shortcuts — WordStar 4.0");VerifyNativeHelpDialog(AboutMenu,"About CtrlZed");}
        finally{profile=previousProfile;}
        RequireReliability(links.Count==4,"Keyboard Shortcuts or About was redirected to the browser.");
        report.AppendLine("PASS: Keyboard Shortcuts still opens the selected keyboard's native list, and About remains a native dialogue.");
    }

    void VerifyNativeHelpDialog(MenuItem item,string expectedTitle)
    {
        string? title=null;Exception? failure=null;
        Dispatcher.BeginInvoke(new Action(()=>
        {
            var dialog=Application.Current.Windows.OfType<Window>().SingleOrDefault(candidate=>ReferenceEquals(candidate.Owner,this));
            if(dialog==null){failure=new InvalidOperationException("The native Help dialogue did not appear.");return;}
            title=dialog.Title;dialog.Close();
        }),DispatcherPriority.Loaded);
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));PumpInput();
        if(failure!=null)throw failure;RequireReliability(title==expectedTitle,"An existing native Help command changed its destination or keyboard profile.");
    }

    static void CaptureMaintainedHelpMenu(MenuItem help,StringBuilder report)
    {
        if(help.Template.FindName("PART_Popup",help) is not Popup {Child:FrameworkElement content} || content.ActualWidth<1 || content.ActualHeight<1)
        {report.AppendLine("Help menu popup was checked natively; this theme exposed no capture surface.");return;}
        content.UpdateLayout();var bitmap=new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth),(int)Math.Ceiling(content.ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file=File.Create(Path.Combine(Path.GetTempPath(),"CtrlZed55HelpMenu.png"));encoder.Save(file);
    }
}
