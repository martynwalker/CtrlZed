using System.Diagnostics;
using System.Windows;

namespace CtrlZed;

internal enum HelpTopic { UserGuide, LanguageAssistance, ComingSoon, WordChoicePoetry }

/// <summary>Explicit links to the maintained documentation; no browser work occurs during menu creation.</summary>
internal static class HelpLinks
{
    const string DocumentationRoot="https://github.com/martynwalker/CtrlZed/blob/main/docs/";
    internal static Action<string>? OpenOverride { get; set; }

    internal static string UrlFor(HelpTopic topic)=>DocumentationRoot+(topic switch
    {
        HelpTopic.UserGuide=>"USER-GUIDE.md",
        HelpTopic.LanguageAssistance=>"LANGUAGE-ASSISTANCE.md",
        HelpTopic.ComingSoon=>"COMING-SOON.md",
        HelpTopic.WordChoicePoetry=>"WORD-CHOICE-POETRY.md",
        _=>throw new ArgumentOutOfRangeException(nameof(topic))
    });

    internal static bool TryOpen(HelpTopic topic,out string? error)
    {
        var url=UrlFor(topic);
        try
        {
            if(OpenOverride is { } open)open(url);
            else Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
            error=null;return true;
        }
        catch(Exception failure)
        {
            error=failure.Message;return false;
        }
    }
}

public partial class MainWindow
{
    void UserGuide_Click(object sender,RoutedEventArgs e)=>OpenHelpPage(HelpTopic.UserGuide);

    void OpenHelpPage(HelpTopic topic)
    {
        Status.Text=HelpLinks.TryOpen(topic,out var error)
            ?"Online help opened in your browser."
            :$"Could not open online help: {error} Open {HelpLinks.UrlFor(topic)} in your browser.";
    }
}
