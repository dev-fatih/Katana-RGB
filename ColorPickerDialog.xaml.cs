using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace KatanaRGB;

public partial class ColorPickerDialog : Window
{
    private bool _suppress;

    private static readonly string[] PresetColors =
    [
        "#E5253F", "#FF0000", "#FF5500", "#FFB800", "#FFE600", "#00E676", "#00FF00",
        "#00E5FF", "#0088FF", "#2948FF", "#8A2BE2", "#FF00CC", "#FFFFFF", "#FFD8B1"
    ];

    public string SelectedHex { get; private set; }

    public ColorPickerDialog(string initialHex, string title = "Pick Color")
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowThemeHelper.ApplyDarkDwm(this, setCaptionColor: true);
        Title = title;
        SelectedHex = initialHex;

        foreach (string hex in PresetColors)
        {
            var rgb = RgbColor.FromHex(hex);
            var btn = new Button
            {
                Width = 34,
                Height = 34,
                Margin = new Thickness(3),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = new SolidColorBrush(Color.FromRgb(rgb.R, rgb.G, rgb.B)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(70, 80, 102)),
                BorderThickness = new Thickness(1.2),
                Tag = hex
            };
            btn.Click += (s, _) =>
            {
                if (s is Button b && b.Tag is string h)
                    SetColor(RgbColor.FromHex(h));
            };
            PresetsGrid.Children.Add(btn);
        }

        SetColor(RgbColor.FromHex(initialHex));
    }

    private void SetColor(RgbColor c)
    {
        _suppress = true;
        SliderR.Value = c.R;
        SliderG.Value = c.G;
        SliderB.Value = c.B;
        ValR.Text = c.R.ToString();
        ValG.Text = c.G.ToString();
        ValB.Text = c.B.ToString();
        SelectedHex = c.ToHex();
        HexBox.Text = SelectedHex;
        PreviewBorder.Background = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
        _suppress = false;
    }

    private void RgbSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppress || ValR == null) return;
        byte r = (byte)SliderR.Value;
        byte g = (byte)SliderG.Value;
        byte b = (byte)SliderB.Value;
        SetColor(new RgbColor(r, g, b));
    }

    private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppress) return;
        string txt = HexBox.Text.Trim().TrimStart('#');
        if (txt.Length == 6 &&
            byte.TryParse(txt.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out byte r) &&
            byte.TryParse(txt.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out byte g) &&
            byte.TryParse(txt.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out byte b))
        {
            _suppress = true;
            SliderR.Value = r;
            SliderG.Value = g;
            SliderB.Value = b;
            ValR.Text = r.ToString();
            ValG.Text = g.ToString();
            ValB.Text = b.ToString();
            SelectedHex = $"#{r:X2}{g:X2}{b:X2}";
            PreviewBorder.Background = new SolidColorBrush(Color.FromRgb(r, g, b));
            _suppress = false;
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
