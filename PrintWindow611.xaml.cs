using System.Diagnostics;
using System.Globalization;
using System.Printing;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;

namespace CtrlZed;

public sealed class PrintLabel611 : IValueConverter
{
    public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>value switch
    {
        PageOrientation.ReverseLandscape=>"Reverse landscape",
        PageOrientation.ReversePortrait=>"Reverse portrait",
        Duplexing.OneSided=>"One-sided",
        Duplexing.TwoSidedLongEdge=>"Two-sided, long edge",
        Duplexing.TwoSidedShortEdge=>"Two-sided, short edge",
        OutputColor.Color=>"Colour",
        OutputColor.Grayscale=>"Greyscale",
        _=>value?.ToString()??""
    };
    public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
}

internal partial class PrintWindow611 : Window
{
    readonly IPrintDevices611 devices;
    readonly Func<PrinterLayout,DocumentPaginator> paginate;
    readonly Size document;
    readonly Thickness margins;
    readonly bool header,footer;
    readonly PreviewPane preview;
    readonly DocumentPaginator original;
    readonly PrinterLayout initial;
    Device611? device;
    PrinterLayout displayed;
    bool filling,ready,closed,sending;
    int generation;
    string status="";
    internal bool Busy {get;private set;}
    internal DocumentPaginator PreviewSource=>preview.Source;

    internal PrintWindow611(Func<PrinterLayout,DocumentPaginator> paginate,Size document,Thickness margins,
        bool header,bool footer,IPrintDevices611 devices)
    {
        InitializeComponent();
        this.paginate=paginate;
        this.devices=devices;
        this.document=document;
        this.margins=margins;
        this.header=header;
        this.footer=footer;
        Width=Math.Min(1160,SystemParameters.WorkArea.Width);
        Height=Math.Min(850,SystemParameters.WorkArea.Height);
        MinWidth=Math.Min(850,Width);
        MinHeight=Math.Min(480,Height);

        // The document can be previewed before Windows responds and without a queue.
        initial=displayed=new PrinterLayout(document,null,true);
        original=paginate(initial);
        Host.Content=preview=new PreviewPane(original);
        preview.PageChanged+=UpdateState;
        Printers.SelectionChanged+=(_,_)=>{if(!filling)ChoosePrinter();};
        foreach(var box in new[]{Paper,Orientation,Sides,Colour})
            box.SelectionChanged+=(_,_)=>{if(!filling)Revise();};
        Copies.TextChanged+=(_,_)=>{if(!filling)Revise();};
        PageChoice.SelectionChanged+=(_,_)=>{
            RangePanel.Visibility=PageChoice.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;
            UpdateState();
        };
        Range.TextChanged+=(_,_)=>UpdateState();
        RefreshButton.Click+=(_,_)=>Discover();
        ManageButton.Click+=(_,_)=>{
            try{Process.Start(new ProcessStartInfo("ms-settings:printers"){UseShellExecute=true});}
            catch(Exception ex){status="Open Printers & scanners in Windows Settings. "+ex.Message;UpdateState();}
        };
        PreferencesButton.Click+=(_,_)=>Preferences();
        PrintButton.Click+=(_,_)=>Submit();
        CancelButton.Click+=(_,_)=>Close();
        PreviewKeyDown+=(_,e)=>{
            if(sending || preview.ChoosingZoom || Keyboard.FocusedElement is ComboBox{IsDropDownOpen:true})return;
            if(e.Key==Key.Escape){e.Handled=true;Close();return;}
            if(Keyboard.FocusedElement is DependencyObject focus && Settings.IsAncestorOf(focus))return;
            if(!Printers.IsKeyboardFocusWithin && !Range.IsKeyboardFocusWithin && !PageChoice.IsKeyboardFocusWithin)
                preview.Navigate(e);
        };
        Closing+=(_,e)=>{if(sending)e.Cancel=true;};
        Closed+=(_,_)=>{closed=true;generation++;};
        Loaded+=(_,_)=>Discover();
    }

    // PrintQueue objects are thread-affine. Only plain descriptions and a
    // serialised, validated job ticket come back to the document's UI thread.
    static Task<T> OnPrinterThread<T>(Func<T> read)
    {
        var result=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker=new Thread(()=>
        {
            try{result.TrySetResult(read());}
            catch(Exception ex){result.TrySetException(ex);}
        }){IsBackground=true,Name="CtrlZed printer settings"};
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        return result.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }

    int Begin(string message)
    {
        Busy=true;ready=false;status=message;
        UpdateState();
        return ++generation;
    }

    void DocumentOnly(string message)
    {
        device=null;ready=false;Settings.IsEnabled=false;
        if(preview.Source!=original)preview.Present(original);
        displayed=initial;
        Busy=false;status=message+" Showing the document preview.";
        UpdateState();
    }

    async void Discover()
    {
        var previous=Printers.SelectedItem as string;
        var request=Begin("Finding printers…");
        Settings.IsEnabled=Printers.IsEnabled=RefreshButton.IsEnabled=false;
        try
        {
            var found=await OnPrinterThread(devices.Discover);
            if(request!=generation)return;
            filling=true;
            try
            {
                Printers.ItemsSource=found.Printers;
                Printers.SelectedItem=previous!=null && found.Printers.Contains(previous)?previous:found.Default;
            }
            finally{filling=false;}
            Printers.IsEnabled=RefreshButton.IsEnabled=true;
            if(found.Printers.Length==0)DocumentOnly("No printers found. Add a printer in Windows and refresh the list.");
            else ChoosePrinter();
        }
        catch(Exception ex)
        {
            if(request!=generation)return;
            Printers.IsEnabled=RefreshButton.IsEnabled=true;
            DocumentOnly("Could not list printers. "+ex.Message);
        }
    }

    void ChoosePrinter()
    {
        device=null;Settings.IsEnabled=false;
        if(Printers.SelectedItem is not string name)
        {
            generation++;
            DocumentOnly("Choose a printer to print.");
            return;
        }
        Resolve(()=>devices.Prepare(name,document),false);
    }

    bool CopyCount(Device611 printer,out int count)=>
        int.TryParse(Copies.Text.Trim(),NumberStyles.None,CultureInfo.CurrentCulture,out count)
        && count>=1 && count<=printer.MaxCopies;

    void Revise()
    {
        if(device is not {} basis || sending)return;
        if(!CopyCount(basis,out int count))
        {
            generation++;Busy=ready=false;status="";UpdateState();return;
        }
        var paper=Paper.SelectedItem as Paper611;
        var direction=Orientation.SelectedItem as PageOrientation?;
        var sides=Sides.SelectedItem as Duplexing?;
        var colour=Colour.SelectedItem as OutputColor?;
        Resolve(()=>devices.Prepare(basis.Name,document,basis,paper==basis.Paper?null:paper,
            direction==basis.Orientation?null:direction,count==basis.Copies?null:count,
            sides==basis.Duplex?null:sides,colour==basis.Colour?null:colour),true);
    }

    async void Resolve(Func<Device611> prepare,bool editing)
    {
        int request=Begin(editing?"Updating the preview…":"Reading printer settings…");
        try
        {
            // Coalesce keystrokes and discard late replies from an earlier queue.
            if(editing)await Task.Delay(180);
            if(request!=generation)return;
            var result=await OnPrinterThread(prepare);
            if(request!=generation)return;
            Present(result);
        }
        catch(Exception ex)
        {
            if(request!=generation)return;
            DocumentOnly("Could not prepare this printer. "+ex.Message);
        }
    }

    void Present(Device611 result)
    {
        filling=true;
        try
        {
            device=result;
            Paper.ItemsSource=result.Papers;Paper.SelectedItem=result.Paper;
            Paper.IsEnabled=Paper.Items.Count>1;
            Orientation.ItemsSource=result.Orientations;Orientation.SelectedItem=result.Orientation;
            Orientation.IsEnabled=Orientation.Items.Count>1;
            Sides.ItemsSource=result.Duplexes;Sides.SelectedItem=result.Duplex;
            SidesPanel.Visibility=Sides.Items.Count>0?Visibility.Visible:Visibility.Collapsed;
            Sides.IsEnabled=Sides.Items.Count>1;
            Colour.ItemsSource=result.Colours;Colour.SelectedItem=result.Colour;
            ColourPanel.Visibility=Colour.Items.Count>0?Visibility.Visible:Visibility.Collapsed;
            Colour.IsEnabled=Colour.Items.Count>1;
            var copies=result.Copies.ToString();
            if(Copies.Text!=copies){Copies.Text=copies;Copies.CaretIndex=copies.Length;}
            Copies.ToolTip=$"1 to {result.MaxCopies} copies";
            Settings.IsEnabled=true;
        }
        finally{filling=false;}
        try
        {
            if(displayed!=result.Layout)
            {
                var source=result.Layout==initial?original:paginate(result.Layout);
                preview.Present(source);
                displayed=result.Layout;
            }
            status=(result.Layout.Describe(document,margins,header,footer)+" "+result.Notice).Trim();
            ready=true;
        }
        catch(Exception ex)
        {
            preview.Present(original);displayed=initial;
            ready=false;status=ex.Message+" Showing the document preview. Change the print settings to continue.";
        }
        Busy=false;
        UpdateState();
    }

    void Preferences()
    {
        if(Busy || device is not {} previous)return;
        var wasReady=ready;
        var priorNotice=status;
        Begin("Opening printer preferences…");
        try
        {
            var next=devices.Preferences(new WindowInteropHelper(this).Handle,document,previous);
            if(next!=null){Present(next);return;}
            status=priorNotice;
        }
        catch(Exception ex){status="Could not open printer preferences. "+ex.Message;}
        ready=wasReady;Busy=false;UpdateState();
    }

    DocumentPaginator SelectedPages()=>PrintPages611.Select(PreviewSource,PageChoice.SelectedIndex switch
    {
        0=>null,1=>preview.PageNumber.ToString(CultureInfo.InvariantCulture),_=>Range.Text
    });

    void UpdateState()
    {
        if(closed)return;
        PrintButton.IsEnabled=false;
        PreferencesButton.IsEnabled=device!=null && !Busy;
        string detail="Preview only";
        if(Busy)detail=sending?"Sending to printer…":"Preparing preview…";
        else if(device is {} printer)
        {
            if(!CopyCount(printer,out int copies))detail=$"Enter between 1 and {printer.MaxCopies} copies.";
            else if(ready && printer.Copies==copies && Equals(Printers.SelectedItem,printer.Name))
            {
                try
                {
                    int n=SelectedPages().PageCount;
                    detail=(PageChoice.SelectedIndex==1?$"Page {preview.PageNumber}":n==1?"1 page":$"{n} pages")+
                        (copies==1?"   ·   1 copy":$"   ·   {copies} copies");
                    PrintButton.IsEnabled=true;
                }
                catch(FormatException ex){detail=ex.Message;}
            }
        }
        Summary.Text=detail;
        Notice.Text=status;
        Banner.Visibility=status.Length==0?Visibility.Collapsed:Visibility.Visible;
    }

    void Submit()
    {
        UpdateState();
        if(!PrintButton.IsEnabled || device is not {} selected || sending)return;
        try
        {
            var output=SelectedPages();
            sending=true;
            Begin("Sending to "+selected.Name+"…");
            IsEnabled=false;
            devices.Print(selected,output,"CtrlZed document");
            sending=false;
            Close();
        }
        catch(Exception ex)
        {
            sending=false;IsEnabled=true;Busy=false;ready=true;
            status="Printing failed. "+ex.Message;
            UpdateState();
        }
    }
}
