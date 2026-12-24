using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace KatanaRGB;

public partial class MainWindow : Window
{
    private readonly Msi1565HidController _hid = new();
    private AppSettings _settings;
    private KeyboardProfile _editingProfile;
    private bool _updatingUi;

    // Fiery Orange Dragon gradient for active effect cards
    private static readonly Brush ActiveBorderBrush = new LinearGradientBrush(
        Color.FromRgb(255, 82, 16),
        Color.FromRgb(255, 178, 56),
        new Point(0, 1),
        new Point(1, 0));

    private static readonly SolidColorBrush InactiveBorderBrush = new(Color.FromRgb(50, 57, 74));
    private static readonly SolidColorBrush AccentOrangeBrush = new(Color.FromRgb(255, 107, 26));
    private static readonly SolidColorBrush MutedBrush = new(Color.FromRgb(142, 152, 173));
    private static readonly SolidColorBrush WhiteTextBrush = new(Color.FromRgb(242, 245, 250));
    private static readonly SolidColorBrush TabActiveBg = new(Color.FromRgb(27, 31, 41));

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowThemeHelper.ApplyDarkDwm(this, setCaptionColor: false);
        StateChanged += MainWindow_StateChanged;

        _settings = ProfileStore.Load();
        _editingProfile = _settings.Profiles[_settings.ActiveProfileIndex].Clone();
        ChkSaveFlash.IsChecked = _settings.SaveToFlash;

        RefreshDeviceStatus();
        SyncUiFromProfile();
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            RootGrid.Margin = new Thickness(7);
            BtnMaximize.Content = "\uE923"; // Restore glyph
            BtnMaximize.ToolTip = "Restore";
        }
        else
        {
            RootGrid.Margin = new Thickness(0);
            BtnMaximize.Content = "\uE922"; // Maximize glyph
            BtnMaximize.ToolTip = "Maximize";
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void RefreshDeviceStatus()
    {
        var (connected, product, _) = _hid.DetectDevice();
        if (connected)
        {
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            DeviceStatusText.Text = $"{product} Connected";
            DeviceHeaderTitle.Text = product;
        }
        else
        {
            StatusDot.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
            DeviceStatusText.Text = product;
            DeviceHeaderTitle.Text = "MSI 4-Zone RGB Keyboard";
        }
    }

    private void SyncUiFromProfile()
    {
        _updatingUi = true;

        // Profile Tabs
        Button[] tabs = [TabProfile1, TabProfile2, TabProfile3];
        for (int i = 0; i < tabs.Length; i++)
        {
            bool active = i == _settings.ActiveProfileIndex;
            tabs[i].Background = active ? TabActiveBg : Brushes.Transparent;
            tabs[i].Foreground = active ? WhiteTextBrush : MutedBrush;
            tabs[i].BorderBrush = active ? AccentOrangeBrush : Brushes.Transparent;
        }

        // Effect Cards
        SetCardState(BtnSteady, _editingProfile.Mode == LightingMode.Steady);
        SetCardState(BtnBreath, _editingProfile.Mode == LightingMode.Breath);
        SetCardState(BtnColorCycle, _editingProfile.Mode == LightingMode.ColorCycle);
        SetCardState(BtnWave, _editingProfile.Mode == LightingMode.Wave);
        SetCardState(BtnCustomize, _editingProfile.Mode == LightingMode.Customize);
        SetCardState(BtnOff, _editingProfile.Mode == LightingMode.Off);

        // Panel visibility depending on selected mode
        bool isOff = _editingProfile.Mode == LightingMode.Off;
        bool isSteady = _editingProfile.Mode == LightingMode.Steady;
        bool isCustomize = _editingProfile.Mode == LightingMode.Customize;
        bool isAnimated = _editingProfile.Mode is LightingMode.Breath or LightingMode.ColorCycle or LightingMode.Wave;

        ColorSettingPanel.Visibility = isOff ? Visibility.Collapsed : Visibility.Visible;
        AnimatedColorRow.Visibility = isAnimated ? Visibility.Visible : Visibility.Collapsed;
        SteadyColorRow.Visibility = isSteady ? Visibility.Visible : Visibility.Collapsed;
        CustomizeZonesRow.Visibility = isCustomize ? Visibility.Visible : Visibility.Collapsed;
        SpeedPanel.Visibility = isAnimated ? Visibility.Visible : Visibility.Collapsed;
        DirectionPanel.Visibility = _editingProfile.Mode == LightingMode.Wave ? Visibility.Visible : Visibility.Collapsed;
        BrightnessPanel.Visibility = isOff ? Visibility.Collapsed : Visibility.Visible;

        // Rainbow vs Custom Colors indicators
        ChkRainbowDot.Visibility = _editingProfile.UseRainbow ? Visibility.Visible : Visibility.Collapsed;
        ChkRainbow.BorderBrush = _editingProfile.UseRainbow ? AccentOrangeBrush : new SolidColorBrush(Color.FromRgb(76, 86, 106));
        ChkCustomColorsDot.Visibility = !_editingProfile.UseRainbow ? Visibility.Visible : Visibility.Collapsed;
        ChkCustomColors.BorderBrush = !_editingProfile.UseRainbow ? AccentOrangeBrush : new SolidColorBrush(Color.FromRgb(76, 86, 106));

        // Color Swatches
        Ellipse[] animSwatches = [SwatchEllipse0, SwatchEllipse1, SwatchEllipse2, SwatchEllipse3];
        Ellipse[] custSwatches = [CustZoneEllipse0, CustZoneEllipse1, CustZoneEllipse2, CustZoneEllipse3];
        for (int i = 0; i < 4; i++)
        {
            var c = RgbColor.FromHex(_editingProfile.ZoneColorsHex[i]);
            var brush = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
            animSwatches[i].Fill = brush;
            animSwatches[i].Opacity = _editingProfile.UseRainbow ? 0.45 : 1.0;
            custSwatches[i].Fill = brush;
        }

        var sc = RgbColor.FromHex(_editingProfile.SteadyColorHex);
        SteadySwatchEllipse.Fill = new SolidColorBrush(Color.FromRgb(sc.R, sc.G, sc.B));
        SteadyHexText.Text = _editingProfile.SteadyColorHex.ToUpperInvariant();

        // Speed indicators
        SetSpeedState(ChkSlow, ChkSlowDot, TxtSlow, _editingProfile.Speed == LightSpeed.Slow);
        SetSpeedState(ChkMedium, ChkMediumDot, TxtMedium, _editingProfile.Speed == LightSpeed.Medium);
        SetSpeedState(ChkFast, ChkFastDot, TxtFast, _editingProfile.Speed == LightSpeed.Fast);

        // Direction buttons
        bool dirLeft = _editingProfile.Direction == WaveDirection.Left;
        BtnDirLeft.BorderBrush = dirLeft ? AccentOrangeBrush : new SolidColorBrush(Color.FromRgb(59, 67, 87));
        ((TextBlock)BtnDirLeft.Content).Foreground = dirLeft ? AccentOrangeBrush : MutedBrush;
        BtnDirRight.BorderBrush = !dirLeft ? AccentOrangeBrush : new SolidColorBrush(Color.FromRgb(59, 67, 87));
        ((TextBlock)BtnDirRight.Content).Foreground = !dirLeft ? AccentOrangeBrush : MutedBrush;

        // Brightness
        BrightnessSlider.Value = _editingProfile.Brightness;
        BrightnessValueText.Text = $"{_editingProfile.Brightness}%";

        UpdateKeyboardPreview();
        _updatingUi = false;
    }

    private void UpdateKeyboardPreview()
    {
        Border[] zones = [ZonePreview0, ZonePreview1, ZonePreview2, ZonePreview3];
        double bright = _editingProfile.Brightness / 100.0;

        if (_editingProfile.Mode == LightingMode.Off)
        {
            foreach (var z in zones)
                z.Background = new SolidColorBrush(Color.FromRgb(30, 34, 44));
            return;
        }

        if (_editingProfile.Mode == LightingMode.Steady)
        {
            var c = RgbColor.FromHex(_editingProfile.SteadyColorHex).Scale(bright);
            var b = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
            foreach (var z in zones) z.Background = b;
            return;
        }

        if (_editingProfile.Mode != LightingMode.Customize && _editingProfile.UseRainbow)
        {
            RgbColor[] rb =
            [
                new RgbColor(255, 65, 25).Scale(bright),
                new RgbColor(255, 175, 0).Scale(bright),
                new RgbColor(0, 230, 140).Scale(bright),
                new RgbColor(60, 130, 255).Scale(bright)
            ];
            for (int i = 0; i < 4; i++)
                zones[i].Background = new SolidColorBrush(Color.FromRgb(rb[i].R, rb[i].G, rb[i].B));
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            var c = RgbColor.FromHex(_editingProfile.ZoneColorsHex[i]).Scale(bright);
            zones[i].Background = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
        }
    }

    private static void SetCardState(Button btn, bool active)
    {
        btn.BorderBrush = active ? ActiveBorderBrush : InactiveBorderBrush;
        btn.Foreground = active ? WhiteTextBrush : MutedBrush;
        btn.Background = active
            ? new SolidColorBrush(Color.FromRgb(38, 34, 42))
            : new SolidColorBrush(Color.FromRgb(32, 37, 49));
    }

    private static void SetSpeedState(Border box, Rectangle dot, TextBlock lbl, bool active)
    {
        dot.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        box.BorderBrush = active ? AccentOrangeBrush : new SolidColorBrush(Color.FromRgb(76, 86, 106));
        lbl.Foreground = active ? WhiteTextBrush : MutedBrush;
    }

    private void ProfileTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx))
        {
            _settings.ActiveProfileIndex = Math.Clamp(idx, 0, 2);
            _editingProfile = _settings.Profiles[_settings.ActiveProfileIndex].Clone();
            FooterFeedback.Text = "";
            SyncUiFromProfile();
        }
    }

    private void ModeButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && Enum.TryParse<LightingMode>(btn.Tag?.ToString(), out var mode))
        {
            _editingProfile.Mode = mode;
            FooterFeedback.Text = "";
            SyncUiFromProfile();
        }
    }

    private void RainbowSelect_Click(object sender, RoutedEventArgs e)
    {
        _editingProfile.UseRainbow = true;
        SyncUiFromProfile();
    }

    private void CustomColorsSelect_Click(object sender, RoutedEventArgs e)
    {
        _editingProfile.UseRainbow = false;
        SyncUiFromProfile();
    }

    private void ZoneSwatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx) && idx is >= 0 and < 4)
        {
            _editingProfile.UseRainbow = false;
            var dlg = new ColorPickerDialog(_editingProfile.ZoneColorsHex[idx], $"Zone {idx + 1} Color") { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                _editingProfile.ZoneColorsHex[idx] = dlg.SelectedHex;
                SyncUiFromProfile();
            }
        }
    }

    private void ZonePreview_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border bd && int.TryParse(bd.Tag?.ToString(), out int idx) && idx is >= 0 and < 4)
        {
            if (_editingProfile.Mode == LightingMode.Steady)
            {
                SteadySwatch_Click(sender, new RoutedEventArgs());
                return;
            }
            if (_editingProfile.Mode == LightingMode.Off)
                _editingProfile.Mode = LightingMode.Customize;

            _editingProfile.UseRainbow = false;
            var dlg = new ColorPickerDialog(_editingProfile.ZoneColorsHex[idx], $"Zone {idx + 1} Color") { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                _editingProfile.ZoneColorsHex[idx] = dlg.SelectedHex;
                SyncUiFromProfile();
            }
        }
    }

    private void SteadySwatch_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new ColorPickerDialog(_editingProfile.SteadyColorHex, "Steady Keyboard Color") { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _editingProfile.SteadyColorHex = dlg.SelectedHex;
            SyncUiFromProfile();
        }
    }

    private void SpeedButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && Enum.TryParse<LightSpeed>(btn.Tag?.ToString(), out var speed))
        {
            _editingProfile.Speed = speed;
            SyncUiFromProfile();
        }
    }

    private void Direction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && Enum.TryParse<WaveDirection>(btn.Tag?.ToString(), out var dir))
        {
            _editingProfile.Direction = dir;
            SyncUiFromProfile();
        }
    }

    private void BrightnessSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingUi || _editingProfile == null) return;
        _editingProfile.Brightness = (int)Math.Round(BrightnessSlider.Value);
        BrightnessValueText.Text = $"{_editingProfile.Brightness}%";
        UpdateKeyboardPreview();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _editingProfile = _settings.Profiles[_settings.ActiveProfileIndex].Clone();
        FooterFeedback.Foreground = MutedBrush;
        FooterFeedback.Text = "Changes discarded.";
        SyncUiFromProfile();
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            bool saveFlash = ChkSaveFlash.IsChecked == true;
            _hid.ApplyProfile(_editingProfile, saveFlash);

            _settings.SaveToFlash = saveFlash;
            _settings.Profiles[_settings.ActiveProfileIndex] = _editingProfile.Clone();
            ProfileStore.Save(_settings);

            RefreshDeviceStatus();
            FooterFeedback.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
            FooterFeedback.Text = saveFlash
                ? "✓ Applied and saved to keyboard flash memory!"
                : "✓ Applied to keyboard!";
        }
        catch (Exception ex)
        {
            RefreshDeviceStatus();
            FooterFeedback.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            FooterFeedback.Text = $"Error: {ex.Message}";
        }
    }
}
