using System.Windows;
using AutoTranslator.Translation;

namespace AutoTranslator.Gui;

public partial class OptionsWindow : Window
{
    private readonly Settings _settings;

    public OptionsWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        TargetBox.Text = settings.TargetLanguage;
        EndpointBox.Text = settings.LibreTranslateEndpoint;
        ModelBox.Text = settings.GeminiModel;
        NotificationsBox.IsChecked = settings.ShowNotifications;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var target = TargetBox.Text.Trim();
        var endpoint = EndpointBox.Text.Trim();
        var model = ModelBox.Text.Trim();
        if (target.Length == 0 || endpoint.Length == 0 || model.Length == 0)
        {
            ErrorText.Text = "Target language, LibreTranslate URL and Gemini model cannot be empty.";
            return;
        }

        try
        {
            _settings.TargetLanguage = target;
            _settings.LibreTranslateEndpoint = endpoint;
            _settings.GeminiModel = model;
            _settings.ShowNotifications = NotificationsBox.IsChecked == true;
            if (!string.IsNullOrWhiteSpace(KeyBox.Password))
            {
                CredentialStore.Write(KeyBox.Password.Trim());
            }
        }
        catch (InvalidOperationException exception)
        {
            ErrorText.Text = exception.Message;
            return;
        }

        DialogResult = true;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => DialogResult = false;
}
