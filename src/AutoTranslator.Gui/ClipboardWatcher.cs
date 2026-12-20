using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AutoTranslator.Gui;

internal sealed class ClipboardWatcher : IDisposable
{
    private const int WmClipboardUpdate = 0x031D;

    private readonly IntPtr _handle;
    private readonly HwndSource _source;

    public ClipboardWatcher(Window window)
    {
        _handle = new WindowInteropHelper(window).Handle;
        _source = HwndSource.FromHwnd(_handle)
            ?? throw new InvalidOperationException("Window handle is not available.");
        _source.AddHook(WndProc);
        if (!AddClipboardFormatListener(_handle))
        {
            throw new InvalidOperationException("Clipboard monitoring could not be started.");
        }
    }

    public event Action<string>? TextCopied;

    public void Dispose()
    {
        RemoveClipboardFormatListener(_handle);
        _source.RemoveHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmClipboardUpdate)
        {
            var text = ReadText();
            if (text is not null)
            {
                TextCopied?.Invoke(text);
            }
        }

        return IntPtr.Zero;
    }

    private static string? ReadText()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                var text = Clipboard.GetText(TextDataFormat.UnicodeText);
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }
            catch (COMException)
            {
                Thread.Sleep(50);
            }
        }

        return null;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
}
