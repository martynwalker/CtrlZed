using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CtrlZed;

public partial class MainWindow
{
    void VerifyPageSetup61()
    {
        const double dip = 96.0 / 25.4;
        var margins = new Thickness(1081.0 / 15, 963.0 / 15, 1241.0 / 15, 1179.0 / 15);
        // Drive actual modal windows and their Apply / Cancel buttons. Always
        // dismiss the window if a check fails, so the regression run can finish.
        void Exercise(PageSetupWindow dialog, bool accept, Action checks)
        {
            if (IsVisible) dialog.Owner = this;
            Exception? failure = null;
            dialog.Loaded += (_, _) => dialog.Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    checks();
                    var button = ReliabilityControl<Button>(dialog, accept ? "Apply" : "Cancel");
                    RequireReliability(button.IsEnabled && (accept ? button.IsDefault : button.IsCancel),
                        "Page Setup did not enable the expected keyboard action.");
                    var peer = new ButtonAutomationPeer(button);
                    ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
                    PumpInput();
                    RequireReliability(!dialog.IsVisible, "The Page Setup button failed to dismiss the dialogue.");
                }
                catch (Exception e) { failure = e; }
                finally { if (dialog.IsVisible) dialog.Close(); }
            }, DispatcherPriority.ApplicationIdle);
            var result = dialog.ShowDialog();
            if (failure != null) throw new InvalidOperationException("Page Setup dialogue failed.", failure);
            RequireReliability(result == accept, "Page Setup returned the wrong result.");
        }

        var original = new Size(1123, 794);
        var existing = new PageSetupWindow(original, margins);
        Exercise(existing, true, () =>
        {
            RequireReliability((string?)ReliabilityControl<ComboBox>(existing, "Paper").SelectedItem == "A4" &&
                ReliabilityControl<RadioButton>(existing, "Landscape").IsChecked == true, "Landscape A4 was reset on opening.");
            ReliabilityControl<RadioButton>(existing, "Portrait").IsChecked = true;
            RequireReliability(ReliabilityControl<Grid>(existing, "Sheet").Width == 794, "Portrait did not swap the paper dimensions.");
            ReliabilityControl<RadioButton>(existing, "Landscape").IsChecked = true;
        });
        RequireReliability(existing.PaperSize == original && existing.Margins == margins, "An unchanged layout lost precision.");

        var imported = new Size(8077.0 / 15, 11981.0 / 15);
        var custom = new PageSetupWindow(imported, margins);
        Exercise(custom, true, () =>
        {
            RequireReliability((string?)ReliabilityControl<ComboBox>(custom, "Paper").SelectedItem == "Custom", "Imported paper did not open as Custom.");
            ReliabilityControl<TextBox>(custom, "TopMargin").Text = "0";
        });
        RequireReliability(custom.PaperSize == imported && custom.Margins == new Thickness(margins.Left, 0, margins.Right, margins.Bottom),
            "Editing one margin changed unrelated imported measurements.");

        var edited = new PageSetupWindow(new Size(559, 794), margins);
        Exercise(edited, true, () =>
        {
            var paper = ReliabilityControl<ComboBox>(edited, "Paper");
            var sheet = ReliabilityControl<Grid>(edited, "Sheet");
            var area = ReliabilityControl<Border>(edited, "TextArea");
            var apply = ReliabilityControl<Button>(edited, "Apply");
            TextBox Box(string name) => ReliabilityControl<TextBox>(edited, name);
            RequireReliability((string?)paper.SelectedItem == "A5", "Legacy A5 was not recognised.");
            foreach (var (preset, w, h) in new[] { ("A3", 297d, 420d), ("US Letter", 215.9, 279.4), ("US Legal", 215.9, 355.6) })
            {
                paper.SelectedItem = preset;
                RequireReliability(Math.Abs(sheet.Width - w * dip) < 0.001 && Math.Abs(sheet.Height - h * dip) < 0.001,
                    "Incorrect preview dimensions for " + preset + ".");
            }
            foreach (var bad in new[] { "", "-1", "Infinity", "NaN", "1,000,000", "210" })
            {
                Box("LeftMargin").Text = bad;
                RequireReliability(!apply.IsEnabled && sheet.Visibility == Visibility.Hidden &&
                    ReliabilityControl<TextBlock>(edited, "SetupWarning").Text.Length > 0, "Invalid margins left a usable preview.");
            }
            Box("LeftMargin").Text = "20";
            Box("RightMargin").Text = "15";
            Box("TopMargin").Text = "18";
            Box("BottomMargin").Text = "22";
            foreach (var bad in new[] { "0", "-4", "65", "NaN", "999999999" })
            {
                Box("PaperHeight").Text = bad;
                RequireReliability(!apply.IsEnabled, "An unusable paper height was accepted.");
            }
            Box("PaperHeight").Text = "230";
            Box("PaperWidth").Text = "160";
            edited.UpdateLayout();
            RequireReliability((string?)paper.SelectedItem == "Custom" && apply.IsEnabled && sheet.IsVisible &&
                Math.Abs(area.ActualWidth - 125 * dip) < 0.01 && Math.Abs(area.ActualHeight - 190 * dip) < 0.01 &&
                ReliabilityControl<TextBlock>(edited, "AreaSize").Text == "125 × 190 mm",
                "Custom paper or its live text area did not reflect the four margins.");
            RequireReliability(edited.ActualWidth < 1024 && edited.ActualHeight < 720, "Page Setup no longer fits a small screen.");
            CaptureReliabilityWindow(edited, "CtrlZed61Setup.png");
        });
        RequireReliability(edited.PaperSize == new Size(160 * dip, 230 * dip) &&
            edited.Margins == new Thickness(20 * dip, 18 * dip, 15 * dip, 22 * dip), "Applied measurements did not match the preview.");

        var cancelled = new PageSetupWindow(imported, margins);
        Exercise(cancelled, false, () =>
        {
            ReliabilityControl<ComboBox>(cancelled, "Paper").SelectedItem = "US Letter";
            ReliabilityControl<TextBox>(cancelled, "TopMargin").Text = "40";
        });
        RequireReliability(cancelled.PaperSize == imported && cancelled.Margins == margins, "Cancel committed a provisional layout.");
    }
}
