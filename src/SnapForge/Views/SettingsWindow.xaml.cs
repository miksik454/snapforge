using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using SnapForge.Core.Imaging;
using SnapForge.Core.Ocr;
using SnapForge.Core.Settings;

namespace SnapForge.Views;

/// <summary>
/// Settings UI. Loads from <see cref="ISettingsStore"/>, edits, saves on click.
/// All form-state synchronisation lives in <see cref="LoadFromSettings"/> /
/// <see cref="ApplyToSettings"/>.
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly ISettingsStore _settingsStore;
    private readonly IOcrService _ocrService;
    private readonly ILogger<SettingsWindow> _logger;
    private SnapForgeSettings _editing = new();

    public SettingsWindow(ISettingsStore settingsStore, IOcrService ocrService, ILogger<SettingsWindow> logger)
    {
        InitializeComponent();
        _settingsStore = settingsStore;
        _ocrService = ocrService;
        _logger = logger;

        Loaded += async (_, _) =>
        {
            try
            {
                _editing = (await _settingsStore.LoadAsync().ConfigureAwait(true)).Clone();
                LoadFromSettings(_editing);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load settings.");
                MessageBox.Show(this, ex.Message, "SnapForge", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
    }

    private void LoadFromSettings(SnapForgeSettings s)
    {
        OutputDirectoryBox.Text = s.OutputDirectory ?? string.Empty;
        FileNameTemplateBox.Text = s.FileNameTemplate;
        SelectComboBoxByTag(FormatBox, s.ImageFormat.ToString());
        JpegQualityBox.Text = s.JpegQuality.ToString();
        IncludeCursorCheck.IsChecked = s.IncludeCursor;
        LaunchOnStartupCheck.IsChecked = s.LaunchOnStartup;

        // OCR languages
        OcrLanguageBox.Items.Clear();
        OcrLanguageBox.Items.Add(new ComboBoxItem { Content = "(System default)", Tag = null });
        try
        {
            foreach (var lang in _ocrService.GetAvailableLanguages())
            {
                OcrLanguageBox.Items.Add(new ComboBoxItem
                {
                    Content = $"{lang.DisplayName} ({lang.LanguageTag})",
                    Tag = lang.LanguageTag,
                });
            }
        }
        catch (Exception ex)
        {
            OcrInfoText.Text = $"OCR engine unavailable: {ex.Message}";
        }

        SelectComboBoxByTag(OcrLanguageBox, s.OcrLanguageTag);

        ActionSave.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.SaveToDisk);
        ActionCopyImage.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.CopyImageToClipboard);
        ActionCopyPath.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.CopyFilePathToClipboard);
        ActionEditor.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.OpenInEditor);
        ActionOcr.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.RunOcrToClipboard);
        ActionNotify.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.ShowNotification);
        ActionShutter.IsChecked = s.PostCapturePipeline.Contains(PostCaptureAction.PlayShutterSound);

        HotkeyList.ItemsSource = s.Hotkeys;
    }

    private void ApplyToSettings(SnapForgeSettings s)
    {
        s.OutputDirectory = string.IsNullOrWhiteSpace(OutputDirectoryBox.Text) ? null : OutputDirectoryBox.Text;
        s.FileNameTemplate = string.IsNullOrWhiteSpace(FileNameTemplateBox.Text)
            ? "{date}_{time}_{counter:0000}"
            : FileNameTemplateBox.Text;
        s.ImageFormat = Enum.TryParse<ImageFormat>((FormatBox.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out var fmt)
            ? fmt
            : ImageFormat.Png;
        s.JpegQuality = int.TryParse(JpegQualityBox.Text, out int q) ? Math.Clamp(q, 1, 100) : 92;
        s.IncludeCursor = IncludeCursorCheck.IsChecked == true;
        s.LaunchOnStartup = LaunchOnStartupCheck.IsChecked == true;
        s.OcrLanguageTag = (OcrLanguageBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();

        var pipeline = new List<PostCaptureAction>();
        if (ActionEditor.IsChecked == true) { pipeline.Add(PostCaptureAction.OpenInEditor); }
        if (ActionSave.IsChecked == true) { pipeline.Add(PostCaptureAction.SaveToDisk); }
        if (ActionCopyImage.IsChecked == true) { pipeline.Add(PostCaptureAction.CopyImageToClipboard); }
        if (ActionCopyPath.IsChecked == true) { pipeline.Add(PostCaptureAction.CopyFilePathToClipboard); }
        if (ActionOcr.IsChecked == true) { pipeline.Add(PostCaptureAction.RunOcrToClipboard); }
        if (ActionShutter.IsChecked == true) { pipeline.Add(PostCaptureAction.PlayShutterSound); }
        if (ActionNotify.IsChecked == true) { pipeline.Add(PostCaptureAction.ShowNotification); }
        s.PostCapturePipeline = pipeline;
    }

    private static void SelectComboBoxByTag(ComboBox box, string? tag)
    {
        for (int i = 0; i < box.Items.Count; i++)
        {
            if (box.Items[i] is ComboBoxItem item)
            {
                string? itemTag = item.Tag?.ToString();
                if (string.Equals(itemTag, tag, StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedIndex = i;
                    return;
                }
            }
        }

        if (box.Items.Count > 0)
        {
            box.SelectedIndex = 0;
        }
    }

    private void OnBrowseFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select output folder",
            InitialDirectory = string.IsNullOrWhiteSpace(OutputDirectoryBox.Text)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
                : OutputDirectoryBox.Text,
        };
        if (dialog.ShowDialog(this) == true)
        {
            OutputDirectoryBox.Text = dialog.FolderName;
        }
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        try
        {
            ApplyToSettings(_editing);
            await _settingsStore.SaveAsync(_editing).ConfigureAwait(true);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings.");
            MessageBox.Show(this, ex.Message, "SnapForge", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
