using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace CtrlZed;

internal sealed class PageSetupWindow : Window
{
    const double DipPerMm = 96.0 / 25.4;
    static readonly (string Name, double Width, double Height)[] Presets =
    {
        ("A4", 210, 297), ("A5", 148, 210), ("A3", 297, 420),
        ("US Letter", 215.9, 279.4), ("US Legal", 215.9, 355.6)
    };

    readonly ComboBox paper = new() { Name = "Paper", MinHeight = 28, VerticalContentAlignment = VerticalAlignment.Center };
    readonly RadioButton portrait = new() { Name = "Portrait", Content = "_Portrait" };
    readonly RadioButton landscape = new() { Name = "Landscape", Content = "Land_scape" };
    readonly TextBox width = Measurement("PaperWidth"), height = Measurement("PaperHeight");
    readonly TextBox left = Measurement("LeftMargin"), right = Measurement("RightMargin");
    readonly TextBox top = Measurement("TopMargin"), bottom = Measurement("BottomMargin");
    readonly Button apply = new() { Name = "Apply", Content = "_Apply", IsDefault = true, MinWidth = 88, MinHeight = 30 };
    readonly Button cancel = new() { Name = "Cancel", Content = "_Cancel", IsCancel = true, MinWidth = 88, MinHeight = 30, Margin = new Thickness(8, 0, 0, 0) };
    readonly TextBlock warning = new() { Name = "SetupWarning", Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    readonly Grid sheet = new() { Name = "Sheet", Background = Brushes.White };
    readonly Border outline = new() { BorderBrush = Brushes.SlateGray };
    readonly Border textArea = new() { Name = "TextArea", Background = new SolidColorBrush(Color.FromRgb(219, 239, 237)), BorderBrush = Brushes.Teal };
    readonly TextBlock areaSize = new() { Name = "AreaSize", FontWeight = FontWeights.SemiBold, Foreground = Brushes.DarkSlateGray, HorizontalAlignment = HorizontalAlignment.Center };
    bool updating;

    internal Size PaperSize { get; private set; }
    internal Thickness Margins { get; private set; }

    internal PageSetupWindow(Size currentPaper, Thickness currentMargins)
    {
        PaperSize = currentPaper;
        Margins = currentMargins;
        Title = "Page Setup";
        Width = 660;
        SizeToContent = SizeToContent.Height;
        MaxHeight = Math.Min(580, SystemParameters.WorkArea.Height);
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        FontSize = 13;
        NameScope.SetNameScope(this, new NameScope());
        foreach (var control in new FrameworkElement[] { paper, portrait, landscape, width, height,
            left, right, top, bottom, apply, cancel, warning, sheet, textArea, areaSize })
            RegisterName(control.Name, control);
        AutomationProperties.SetLiveSetting(warning, AutomationLiveSetting.Polite);
        Content = BuildForm();

        // Old documents used whole DIPs. DOCX dimensions are multiples of a twip.
        var wide = currentPaper.Width > currentPaper.Height;
        var match = Array.FindIndex(Presets, p =>
            Math.Abs((wide ? p.Height : p.Width) * DipPerMm - currentPaper.Width) <= 0.51 &&
            Math.Abs((wide ? p.Width : p.Height) * DipPerMm - currentPaper.Height) <= 0.51);
        paper.ItemsSource = Presets.Select(p => p.Name).Append("Custom").ToArray();
        paper.SelectedIndex = match < 0 ? Presets.Length : match;
        SetValueMm(width, currentPaper.Width, match < 0 ? null : wide ? Presets[match].Height : Presets[match].Width);
        SetValueMm(height, currentPaper.Height, match < 0 ? null : wide ? Presets[match].Width : Presets[match].Height);
        SetValueMm(left, currentMargins.Left);
        SetValueMm(right, currentMargins.Right);
        SetValueMm(top, currentMargins.Top);
        SetValueMm(bottom, currentMargins.Bottom);

        paper.SelectionChanged += (_, _) =>
        {
            if (updating || paper.SelectedIndex < 0 || paper.SelectedIndex >= Presets.Length) return;
            var preset = Presets[paper.SelectedIndex];
            var rotated = landscape.IsChecked == true;
            updating = true;
            SetValueMm(width, (rotated ? preset.Height : preset.Width) * DipPerMm);
            SetValueMm(height, (rotated ? preset.Width : preset.Height) * DipPerMm);
            updating = false;
            RefreshPreview();
        };
        portrait.Checked += ChangeOrientation;
        landscape.Checked += ChangeOrientation;
        foreach (var box in new[] { width, height, left, right, top, bottom })
            box.TextChanged += (_, _) =>
            {
                if (updating) return;
                if (box == width || box == height) paper.SelectedIndex = Presets.Length;
                RefreshPreview();
            };
        apply.Click += (_, _) =>
        {
            if (!TryRead(out var size, out var margins, out _)) return;
            PaperSize = size;
            Margins = margins;
            DialogResult = true;
        };
        Loaded += (_, _) => paper.Focus();
        RefreshPreview();
    }

    UIElement BuildForm()
    {
        var root = new DockPanel { Margin = new Thickness(20) };
        var footer = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) };
        buttons.Children.Add(apply);
        buttons.Children.Add(cancel);
        DockPanel.SetDock(buttons, Dock.Right);
        footer.Children.Add(buttons);
        footer.Children.Add(warning);

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(264) });
        root.Children.Add(new ScrollViewer { Content = columns, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var form = new StackPanel { Margin = new Thickness(0, 0, 22, 0) };
        columns.Children.Add(form);
        form.Children.Add(Field("Paper si_ze", paper));
        form.Children.Add(Pair(portrait, landscape));
        form.Children.Add(Pair(Field("_Width (mm)", width), Field("_Height (mm)", height)));
        form.Children.Add(new Separator { Margin = new Thickness(0, 18, 0, 12) });
        form.Children.Add(new TextBlock { Text = "Margins (mm)", FontSize = 15, FontWeight = FontWeights.SemiBold });
        form.Children.Add(Pair(Field("_Left", left), Field("_Right", right)));
        form.Children.Add(Pair(Field("_Top", top), Field("_Bottom", bottom)));

        var preview = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var panel = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(242, 245, 247)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(212, 220, 225)),
            BorderThickness = new Thickness(1), Padding = new Thickness(14), Child = preview
        };
        Grid.SetColumn(panel, 1);
        columns.Children.Add(panel);
        preview.Children.Add(new TextBlock { Text = "Page preview", FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
        sheet.Children.Add(textArea);
        sheet.Children.Add(outline);
        preview.Children.Add(new Viewbox { Child = sheet, Stretch = Stretch.Uniform, Height = 212, Margin = new Thickness(0, 14, 0, 14) });
        preview.Children.Add(new TextBlock { Text = "Text area", HorizontalAlignment = HorizontalAlignment.Center });
        preview.Children.Add(areaSize);
        return root;
    }

    static StackPanel Field(string caption, Control control)
    {
        var field = new StackPanel();
        var label = new Label { Content = caption, Target = control, Padding = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLabeledBy(control, label);
        field.Children.Add(label);
        field.Children.Add(control);
        return field;
    }

    static UniformGrid Pair(FrameworkElement first, FrameworkElement second)
    {
        var row = new UniformGrid { Columns = 2, Margin = new Thickness(0, 12, 0, 0) };
        first.Margin = new Thickness(0, 0, 6, 0);
        second.Margin = new Thickness(6, 0, 0, 0);
        row.Children.Add(first);
        row.Children.Add(second);
        return row;
    }

    static TextBox Measurement(string name)
    {
        var box = new TextBox { Name = name, MinHeight = 28, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(5, 1, 5, 1) };
        box.GotKeyboardFocus += (_, _) => box.SelectAll();
        return box;
    }

    // Keep the original DIP value alongside its display string so that editing a
    // single margin never rounds the other three or changes the paper dimensions.
    static void SetValueMm(TextBox box, double dip, double? nominalMm = null)
    {
        box.Text = (nominalMm ?? dip / DipPerMm).ToString("0.###", CultureInfo.CurrentCulture);
        box.Tag = (box.Text, dip);
    }

    static double ReadDip(TextBox box)
    {
        var original = ((string Text, double Dip))box.Tag;
        var input = box.Text.Trim();
        if (input == original.Text) return original.Dip;
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return double.TryParse(input, style, CultureInfo.CurrentCulture, out var value) ||
               double.TryParse(input, style, CultureInfo.InvariantCulture, out value) ? value * DipPerMm : double.NaN;
    }

    void ChangeOrientation(object sender, RoutedEventArgs args)
    {
        if (updating) return;
        updating = true;
        (width.Text, height.Text) = (height.Text, width.Text);
        (width.Tag, height.Tag) = (height.Tag, width.Tag);
        updating = false;
        RefreshPreview();
    }

    bool TryRead(out Size size, out Thickness margins, out string error)
    {
        size = default;
        margins = default;
        var w = ReadDip(width);
        var h = ReadDip(height);
        var l = ReadDip(left);
        var r = ReadDip(right);
        var t = ReadDip(top);
        var b = ReadDip(bottom);
        // Match the minimum dimensions of the editor and pagination map.
        if (!double.IsFinite(w + h) || w > 1_000_000 || h > 1_000_000)
            error = "Enter a valid paper width and height in millimetres.";
        else if (w < 240 || h < 320)
            error = "Paper must be at least 63.5 mm wide and 84.67 mm high.";
        else if (!double.IsFinite(l + t + r + b) || l < 0 || t < 0 || r < 0 || b < 0)
            error = "Enter a number of zero or more for each margin.";
        else if (w - l - r < 120 || h - t - b < 180)
            error = "Reduce the margins to leave a text area at least 31.75 mm wide and 47.625 mm high.";
        else
        {
            size = new Size(w, h);
            margins = new Thickness(l, t, r, b);
            error = "";
            return true;
        }
        return false;
    }

    void RefreshPreview()
    {
        var w = ReadDip(width);
        var h = ReadDip(height);
        updating = true;
        portrait.IsEnabled = landscape.IsEnabled = w > 0 && h > 0 && double.IsFinite(w + h) && w != h;
        if (w > 0 && h > 0)
        {
            portrait.IsChecked = w <= h;
            landscape.IsChecked = w > h;
        }
        updating = false;

        apply.IsEnabled = TryRead(out var size, out var margins, out var error);
        warning.Text = error;
        sheet.Visibility = apply.IsEnabled ? Visibility.Visible : Visibility.Hidden;
        areaSize.Text = "—";
        if (!apply.IsEnabled) return;
        sheet.Width = size.Width;
        sheet.Height = size.Height;
        textArea.Margin = margins;
        var line = new Thickness(Math.Max(size.Width, size.Height) / 212);
        textArea.BorderThickness = line;
        outline.BorderThickness = line;
        var areaWidth = (size.Width - margins.Left - margins.Right) / DipPerMm;
        var areaHeight = (size.Height - margins.Top - margins.Bottom) / DipPerMm;
        areaSize.Text = $"{areaWidth:0.##} × {areaHeight:0.##} mm";
    }
}
