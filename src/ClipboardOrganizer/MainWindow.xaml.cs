using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using ClipboardOrganizer.Models;
using ClipboardOrganizer.Services;

namespace ClipboardOrganizer;

public partial class MainWindow : Window
{
    private enum RecordingState
    {
        Ready,
        Recording,
        Paused,
        Finished
    }

    private readonly ObservableCollection<ClipboardEntry> _entries = [];
    private RecordingState _state;
    private ClipboardMonitor? _monitor;
    private OutputPreview _preview = new(string.Empty, []);
    private bool _ready;

    public MainWindow()
    {
        InitializeComponent();
        EntriesList.ItemsSource = _entries;
        _ready = true;
        UpdateRecordingControls();
        UpdateEntries();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        try
        {
            _monitor = new ClipboardMonitor((HwndSource)PresentationSource.FromVisual(this));
            _monitor.TextCopied += RecordText;
            _monitor.ReadFailed += () => ShowFeedback(
                "クリップボードを読み取れませんでした。別のアプリでもう一度コピーしてください。", error: true);
        }
        catch (Win32Exception exception)
        {
            ShowFeedback($"クリップボード監視を初期化できませんでした。エラー {exception.NativeErrorCode}", error: true);
        }

        UpdateRecordingControls();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!e.Cancel)
        {
            _monitor?.Dispose();
        }
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void ToggleMaximizeWindow_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            SystemCommands.RestoreWindow(this);
        }
        else
        {
            SystemCommands.MaximizeWindow(this);
        }
    }

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();

    private void Start_Click(object sender, RoutedEventArgs e) => StartRecording();

    private void Resume_Click(object sender, RoutedEventArgs e) => StartRecording();

    private void Pause_Click(object sender, RoutedEventArgs e) => StopRecording(RecordingState.Paused);

    private void Finish_Click(object sender, RoutedEventArgs e) => StopRecording(RecordingState.Finished);

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        StopRecording(RecordingState.Ready);
        _entries.Clear();
        NamesInput.Clear();
        UpdateEntries();
    }

    private void OptionsChanged(object sender, RoutedEventArgs e) => UpdatePreview();

    private void SeparatorChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();

    private void NamesChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    private void CopyContent_Click(object sender, RoutedEventArgs e) =>
        CopyOutput(_preview.Content, "内容をコピーしました。");

    private void CopyTable_Click(object sender, RoutedEventArgs e) =>
        CopyOutput(OutputFormatter.FormatTable(_preview.Rows), "表をコピーしました。");

    private void StartRecording()
    {
        if (_monitor is null)
        {
            return;
        }

        try
        {
            _monitor.Start();
            _state = RecordingState.Recording;
            UpdateRecordingControls();
            ShowFeedback(string.Empty);
        }
        catch (Win32Exception exception)
        {
            ShowFeedback($"記録を開始できませんでした。エラー {exception.NativeErrorCode}", error: true);
        }
    }

    private void StopRecording(RecordingState nextState)
    {
        _monitor?.Stop();
        _state = nextState;
        UpdateRecordingControls();
        ShowFeedback(string.Empty);
    }

    private void RecordText(string text)
    {
        _entries.Add(new ClipboardEntry(_entries.Count + 1, text));
        UpdateEntries();
    }

    private void UpdateRecordingControls()
    {
        StartButton.IsEnabled = _monitor is not null && _state is (RecordingState.Ready or RecordingState.Finished);
        PauseButton.IsEnabled = _state == RecordingState.Recording;
        ResumeButton.IsEnabled = _state == RecordingState.Paused;
        FinishButton.IsEnabled = PauseButton.IsEnabled || ResumeButton.IsEnabled;

        (string label, string dotBrush) = _state switch
        {
            RecordingState.Recording => ("記録中", "RecordingDot"),
            RecordingState.Paused => ("一時停止中", "PausedDot"),
            RecordingState.Finished => ("終了済み", "IdleDot"),
            _ => ("待機中", "IdleDot")
        };
        StatusText.Text = label;
        StatusDot.Fill = (Brush)FindResource(dotBrush);
        EmptyEntriesText.Text = _state switch
        {
            RecordingState.Recording => "別のアプリでコピーしたテキストがここに表示されます。",
            RecordingState.Paused => "再開してから、別のアプリでテキストをコピーしてください。",
            _ => "スタートを押し、別のアプリでテキストをコピーしてください。"
        };
    }

    private void UpdateEntries()
    {
        CountText.Text = $"{_entries.Count} 件";
        EmptyEntriesText.Visibility = _entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EntriesList.Visibility = _entries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (!_ready)
        {
            return;
        }

        bool minecraftMode = MinecraftMode.IsChecked == true;
        CoordinateOptions.IsEnabled = minecraftMode;
        _preview = OutputFormatter.CreatePreview(_entries, NamesInput.Text, minecraftMode,
            UseBrackets.IsChecked == true, (CoordinateSeparator)Separator.SelectedIndex);
        ContentPreview.Text = _preview.Content;
        TablePreview.ItemsSource = _preview.Rows;
        CopyContentButton.IsEnabled = _preview.Content.Length > 0;
        CopyTableButton.IsEnabled = _preview.Rows.Count > 0;
    }

    private void CopyOutput(string text, string successMessage)
    {
        try
        {
            ClipboardMonitor.CopyText(text);
            ShowFeedback(successMessage);
        }
        catch (ExternalException)
        {
            ShowFeedback("クリップボードに書き込めませんでした。もう一度お試しください。", error: true);
        }
    }

    private void ShowFeedback(string message, bool error = false)
    {
        FeedbackText.Text = message;
        FeedbackText.Foreground = (Brush)FindResource(error ? "ErrorText" : "Muted");
    }
}
