using System.Windows;
using AutoTranslator.Translation;

namespace AutoTranslator.Gui;

public partial class HistoryWindow : Window
{
    private readonly HistoryStore _store;

    public HistoryWindow(HistoryStore store)
    {
        InitializeComponent();
        _store = store;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await RefreshAsync();

    private async void OnClearClick(object sender, RoutedEventArgs e)
    {
        await _store.ClearAsync();
        await RefreshAsync();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private async Task RefreshAsync() => EntriesList.ItemsSource = await _store.LoadAsync();
}
