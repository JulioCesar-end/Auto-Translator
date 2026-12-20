using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace AutoTranslator.Gui;

public partial class MainWindow
{
    private void OnEditorKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.V &&
            System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
        {
            e.Handled = PasteImage(showMissing: false);
        }
        else if (_image is not null && e.Key == System.Windows.Input.Key.Back &&
                 System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
        {
            OnRemoveImageClick(sender, e);
            e.Handled = true;
        }
    }

    private void OnPasteImageClick(object sender, RoutedEventArgs e) => PasteImage(showMissing: true);

    private bool PasteImage(bool showMissing)
    {
        try
        {
            var image = Clipboard.GetImage();
            if (image is null)
            {
                if (showMissing)
                {
                    StatusText.Text = "A área de transferência não contém uma imagem.";
                }

                return false;
            }

            image.Freeze();
            ShowImage(image);
            StatusText.Text = "Imagem colada. Use Extrair texto (OCR) para traduzir.";
            return true;
        }
        catch (ExternalException)
        {
            StatusText.Text = "A área de transferência está ocupada. Tente colar novamente.";
            return true;
        }
    }

    private void OnOpenImageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Imagens|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Todos os arquivos|*.*",
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            ShowImage(DecodeImage(File.ReadAllBytes(dialog.FileName)));
            StatusText.Text = $"Imagem aberta. Use Extrair texto (OCR). {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or NotSupportedException or FormatException or ArgumentException)
        {
            StatusText.Text = $"Não foi possível abrir a imagem. {exception.Message}";
        }
    }

    private static BitmapImage DecodeImage(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void OnRemoveImageClick(object sender, RoutedEventArgs e)
    {
        SetTextInput(OriginalBox.Text);
        OriginalBox.Focus();
        StatusText.Text = "Imagem removida.";
    }
}
