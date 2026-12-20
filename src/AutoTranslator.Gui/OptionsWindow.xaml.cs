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
        LanguageChoices.Initialize(TargetBox);
        LanguageChoices.SetCode(TargetBox, settings.TargetLanguage);
        EndpointBox.Text = settings.LibreTranslateEndpoint;
        ModelBox.Text = settings.GeminiModel;
        NotificationsBox.IsChecked = settings.ShowNotifications;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var endpoint = EndpointBox.Text.Trim();
        var model = ModelBox.Text.Trim();
        if (!LanguageChoices.TryGetCode(TargetBox, allowAuto: false, out var target) || model.Length == 0)
        {
            ErrorText.Text = "Preencha um idioma de destino válido e o modelo do Gemini.";
            return;
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https") || uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            ErrorText.Text = "Informe uma URL HTTP ou HTTPS válida para o LibreTranslate.";
            return;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(KeyBox.Password))
            {
                CredentialStore.Write(KeyBox.Password.Trim());
            }

            _settings.TargetLanguage = target!;
            _settings.LibreTranslateEndpoint = endpoint;
            _settings.GeminiModel = model;
            _settings.ShowNotifications = NotificationsBox.IsChecked == true;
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
