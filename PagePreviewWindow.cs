using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace CtrlZed;

public sealed class PagePreviewWindow : Window
{
    readonly PreviewPane preview;
    public PagePreviewWindow(DocumentPaginator paginator)
    {
        Title="CtrlZed Page Preview";
        Width=Math.Min(1000,SystemParameters.WorkArea.Width);
        Height=Math.Min(860,SystemParameters.WorkArea.Height);
        MinHeight=340;
        MinWidth=Math.Min(690,Width);
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        preview=new PreviewPane(paginator);
        Content=preview;
        preview.AddCloseButton(()=>Close());
        PreviewKeyDown+=(_,e)=>
        {
            if(preview.ChoosingZoom)return;
            if(e.Key==Key.Escape){e.Handled=true;Close();}
            else preview.Navigate(e);
        };
    }
    internal void VerifyNavigation61()=>preview.VerifyNavigation61();
}

// The document preview and the printer-specific preview share one page viewer.
internal sealed class PreviewPane : DockPanel
{
    readonly DockPanel bar=new(){Background=Brushes.WhiteSmoke,LastChildFill=false};
    readonly TextBlock total=new(){VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(9,0,9,0)};
    internal event Action? PageChanged;
    internal DocumentPaginator Source=>paginator;
    internal int PageNumber=>pageIndex+1;
    internal bool ChoosingZoom=>zoom.IsDropDownOpen;
    const double Surround=18;
    DocumentPaginator paginator;
    readonly ScrollViewer scroll;
    readonly Border paper=new(){Background=Brushes.White};
    readonly TextBlock sizeLabel=new(){VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.DarkSlateGray};
    readonly Button previous=CommandButton("◀  Previous","Previous page (Page Up)");
    readonly Button next=CommandButton("Next  ▶","Next page (Page Down)");
    readonly TextBox number=new(){MinWidth=42,MaxWidth=80,TextAlignment=TextAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};
    readonly ComboBox zoom=new(){Width=100,VerticalContentAlignment=VerticalAlignment.Center};
    int count;
    Size sheet;
    int pageIndex;
    static readonly int[] Percentages={50,72,85,100,125,150,200};

    static Button CommandButton(string label,string hint)=>new()
    {
        Content=label,ToolTip=hint,MinWidth=70,Padding=new Thickness(10,3,10,3),Margin=new Thickness(3,0,3,0)
    };

    internal PreviewPane(DocumentPaginator paginator)
    {
        this.paginator=paginator;
        Background=new SolidColorBrush(Color.FromRgb(230,233,235));
        DockPanel.SetDock(bar,Dock.Top);
        Children.Add(bar);
        var nav=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(9,9,0,9),Height=29};
        bar.Children.Add(nav);
        void Label(string text)=>nav.Children.Add(new TextBlock
            {Text=text,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(9,0,9,0)});
        nav.Children.Add(previous);
        Label("Page");
        AutomationProperties.SetName(number,"Page number");
        number.ToolTip="Enter a page number and press Enter";
        nav.Children.Add(number);
        nav.Children.Add(total);
        nav.Children.Add(next);
        Label("Zoom");
        AutomationProperties.SetName(zoom,"Preview magnification");
        zoom.Items.Add("Fit page");
        zoom.Items.Add("Fit width");
        foreach(int value in Percentages)zoom.Items.Add(value+"%");
        zoom.SelectedIndex=0;
        nav.Children.Add(zoom);

        var status=new StackPanel{Background=Brushes.WhiteSmoke};
        DockPanel.SetDock(status,Dock.Bottom);
        Children.Add(status);
        sizeLabel.Margin=new Thickness(14,7,14,7);
        status.Children.Add(sizeLabel);
        var frame=new Border
        {
            BorderBrush=new SolidColorBrush(Color.FromRgb(172,179,184)),BorderThickness=new Thickness(1),
            Margin=new Thickness(Surround),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,
            Child=paper,Background=Brushes.White
        };
        scroll=new ScrollViewer
        {
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            Content=frame,CanContentScroll=false
        };
        Children.Add(scroll);
        scroll.SizeChanged+=(_,_)=>ResizePage();
        previous.Click+=(_,_)=>ShowPage(pageIndex-1);
        next.Click+=(_,_)=>ShowPage(pageIndex+1);
        number.GotKeyboardFocus+=(_,_)=>number.SelectAll();
        number.LostKeyboardFocus+=(_,_)=>number.Text=(pageIndex+1).ToString();
        number.KeyDown+=(_,e)=>
        {
            if(e.Key!=Key.Enter)return;
            e.Handled=true;
            if(int.TryParse(number.Text,out int n) && n>=1 && n<=count){ShowPage(n-1);scroll.Focus();}
            else{number.Text=(pageIndex+1).ToString();number.SelectAll();}
        };
        zoom.SelectionChanged+=(_,_)=>ResizePage();
        Present(paginator);
    }

    internal void AddCloseButton(Action close)
    {
        var button=CommandButton("Close","Close preview (Esc)");
        button.Margin=new Thickness(9);
        DockPanel.SetDock(button,Dock.Right);
        bar.Children.Add(button);
        button.Click+=(_,_)=>close();
    }

    internal void Present(DocumentPaginator source)
    {
        if(!source.IsPageCountValid)source.ComputePageCount();
        paginator=source;
        count=Math.Max(1,paginator.PageCount);
        total.Text="of "+count;
        ShowPage(pageIndex);
    }

    internal void Navigate(KeyEventArgs e)
    {
        if(ChoosingZoom || Keyboard.Modifiers!=ModifierKeys.None)return;
        int? target=e.Key switch
        {
            Key.PageUp=>pageIndex-1,Key.PageDown=>pageIndex+1,
            Key.Home when !number.IsKeyboardFocused=>0,Key.End when !number.IsKeyboardFocused=>count-1,
            _=>(int?)null
        };
        if(target.HasValue){e.Handled=true;ShowPage(target.Value);}
    }

    void ShowPage(int index)
    {
        pageIndex=Math.Clamp(index,0,count-1);
        number.Text=(pageIndex+1).ToString();
        previous.IsEnabled=pageIndex>0;
        next.IsEnabled=pageIndex+1<count;
        var page=paginator.GetPage(pageIndex);
        if(page==DocumentPage.Missing || page.Visual==null)
            throw new InvalidOperationException($"Could not display page {pageIndex+1}.");
        sheet=page.Size;
        paper.Background=PageDrawing.PaperBrush(page);
        ResizePage();
        scroll.ScrollToTop();
        PageChanged?.Invoke();
    }

    void ResizePage()
    {
        if(sheet.Width<=0 || sheet.Height<=0)return;
        double width=Math.Max(1,scroll.ActualWidth-2*(Surround+1)-2);
        double height=Math.Max(1,scroll.ActualHeight-2*(Surround+1)-2);
        double scale=zoom.SelectedIndex switch
        {
            0=>Math.Min(width/sheet.Width,height/sheet.Height),
            1=>Math.Max(1,width-SystemParameters.VerticalScrollBarWidth)/sheet.Width,
            _=>Percentages[zoom.SelectedIndex-2]/100.0
        };
        paper.Width=sheet.Width*scale;
        paper.Height=sheet.Height*scale;
        sizeLabel.Text=$"{sheet.Width*25.4/96:0.#} × {sheet.Height*25.4/96:0.#} mm     ·     {(sheet.Width>sheet.Height?"Landscape":"Portrait")}     ·     {scale:P0}";
    }

    internal void VerifyNavigation61()
    {
        if(count<2 || previous.IsEnabled || !next.IsEnabled || paper.Height>scroll.ActualHeight)
            throw new InvalidOperationException("Fit page or initial preview navigation failed.");
        next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(number.Text!="2" || !previous.IsEnabled)throw new InvalidOperationException("Next did not reach page two.");
        zoom.SelectedIndex=1;
        if(paper.Width>scroll.ActualWidth || Math.Abs(paper.Width/paper.Height-sheet.Width/sheet.Height)>0.001)
            throw new InvalidOperationException("Fit width distorted the sheet.");
        zoom.SelectedItem="100%";
        if(paper.Width!=sheet.Width || paper.Height!=sheet.Height)throw new InvalidOperationException("100% scale changed the paper size.");
        ShowPage(count);
        if(next.IsEnabled || number.Text!=count.ToString())throw new InvalidOperationException("Last page navigation failed.");
        zoom.SelectedIndex=0;
    }
}
