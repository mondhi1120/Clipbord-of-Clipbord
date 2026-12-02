using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ClipboardOrganizer.Services;

internal sealed class ClipboardMonitor : IDisposable
{
    private const int ClipboardUpdateMessage = 0x031D;
    private const uint UnicodeTextFormat = 13;
    private const string OutputFormat = "ClipboardOrganizer.Output";
    private const int RetryLimit = 8;

    private readonly HwndSource _source;
    private readonly DispatcherTimer _retryTimer;
    private readonly uint _outputFormat;
    private uint _lastSequence;
    private int _retriesRemaining;
    private bool _listening;

    public ClipboardMonitor(HwndSource source)
    {
        _source = source;
        _outputFormat = RegisterClipboardFormat(OutputFormat);
        if (_outputFormat == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        _retryTimer = new DispatcherTimer(DispatcherPriority.Background, source.Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(35)
        };
        _retryTimer.Tick += RetryRead;
        _source.AddHook(WindowMessage);
    }

    public event Action<string>? TextCopied;
    public event Action? ReadFailed;

    public void Start()
    {
        _lastSequence = GetClipboardSequenceNumber();
        if (!AddClipboardFormatListener(_source.Handle))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        _listening = true;
    }

    public void Stop()
    {
        _retryTimer.Stop();
        if (_listening)
        {
            _listening = false;
            RemoveClipboardFormatListener(_source.Handle);
        }
    }

    public static void CopyText(string text)
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, text);
        data.SetData(OutputFormat, "1");
        Clipboard.SetDataObject(data, copy: true);
    }

    public void Dispose()
    {
        Stop();
        _retryTimer.Tick -= RetryRead;
        _source.RemoveHook(WindowMessage);
    }

    private nint WindowMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == ClipboardUpdateMessage && _listening)
        {
            _retriesRemaining = RetryLimit;
            CaptureClipboard();
        }

        return 0;
    }

    private void RetryRead(object? sender, EventArgs e) => CaptureClipboard();

    private void CaptureClipboard()
    {
        if (TryReadClipboard(out string? text))
        {
            _retryTimer.Stop();
            if (!string.IsNullOrEmpty(text))
            {
                TextCopied?.Invoke(text);
            }
        }
        else if (_retriesRemaining > 0)
        {
            _retriesRemaining--;
            _retryTimer.Start();
        }
        else
        {
            _retryTimer.Stop();
            ReadFailed?.Invoke();
        }
    }

    private bool TryReadClipboard(out string? text)
    {
        text = null;
        if (GetClipboardSequenceNumber() == _lastSequence)
        {
            return true;
        }

        if (!OpenClipboard(_source.Handle))
        {
            return false;
        }

        try
        {
            uint sequence = GetClipboardSequenceNumber();
            if (sequence == _lastSequence)
            {
                return true;
            }

            if (IsClipboardFormatAvailable(_outputFormat) || IsOwnedByThisProcess() ||
                !IsClipboardFormatAvailable(UnicodeTextFormat))
            {
                _lastSequence = sequence;
                return true;
            }

            nint memory = GetClipboardData(UnicodeTextFormat);
            if (memory == 0)
            {
                return false;
            }

            text = ReadUnicodeText(memory);
            // Windows can advance the sequence when it renders a delayed format.
            _lastSequence = GetClipboardSequenceNumber();
            return true;
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static bool IsOwnedByThisProcess()
    {
        nint owner = GetClipboardOwner();
        return owner != 0 && GetWindowThreadProcessId(owner, out uint processId) != 0 &&
            processId == (uint)Environment.ProcessId;
    }

    private static string? ReadUnicodeText(nint memory)
    {
        nuint length = GlobalSize(memory) / sizeof(char);
        if (length == 0 || length > int.MaxValue)
        {
            return null;
        }

        nint address = GlobalLock(memory);
        if (address == 0)
        {
            return null;
        }

        try
        {
            string? value = Marshal.PtrToStringUni(address, (int)length);
            int end = value?.IndexOf('\0') ?? -1;
            return end >= 0 ? value![..end] : value;
        }
        finally
        {
            GlobalUnlock(memory);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AddClipboardFormatListener(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveClipboardFormatListener(nint window);

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint RegisterClipboardFormat(string format);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenClipboard(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsClipboardFormatAvailable(uint format);

    [DllImport("user32.dll")]
    private static extern nint GetClipboardData(uint format);

    [DllImport("user32.dll")]
    private static extern nint GetClipboardOwner();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    [DllImport("kernel32.dll")]
    private static extern nuint GlobalSize(nint memory);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalLock(nint memory);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(nint memory);
}
