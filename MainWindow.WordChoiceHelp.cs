using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    internal void InstallBeta33WordChoiceHelp()
    {
        var help=MainMenu.Items.OfType<MenuItem>()
            .FirstOrDefault(x=>string.Equals(NormalisedMenuHeader(x.Header),"Help",StringComparison.OrdinalIgnoreCase));
        if(help==null || help.Items.OfType<MenuItem>().Any(x=>(x.Tag as string)=="CtrlZedWordChoiceHelp"))return;

        var item=new MenuItem{Header="Word Choice & _Poetry…",Tag="CtrlZedWordChoiceHelp",ToolTip="Open the maintained word choice and poetry guide on GitHub"};
        item.Click+=(_,__)=>ShowBeta33WordChoiceHelp();
        var aboutIndex=help.Items.OfType<object>().ToList()
            .FindIndex(x=>x is MenuItem m && NormalisedMenuHeader(m.Header).StartsWith("About",StringComparison.OrdinalIgnoreCase));
        help.Items.Insert(aboutIndex>=0?Math.Max(0,aboutIndex-1):help.Items.Count,item);
    }

    void ShowBeta33WordChoiceHelp()=>OpenHelpPage(HelpTopic.WordChoicePoetry);

}

internal static class Beta33WordChoiceHelpBootstrap
{
    [ModuleInitializer]
    public static void Initialise()
    {
        EventManager.RegisterClassHandler(
            typeof(MainWindow),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnLoaded));
    }

    static void OnLoaded(object sender,RoutedEventArgs e)
    {
        if(sender is not MainWindow window)return;
        window.ContentRendered-=OnContentRendered;
        window.ContentRendered+=OnContentRendered;
    }

    static void OnContentRendered(object? sender,EventArgs e)
    {
        if(sender is not MainWindow window)return;
        window.Dispatcher.BeginInvoke(new Action(window.InstallBeta33WordChoiceHelp),DispatcherPriority.ApplicationIdle);
    }
}
