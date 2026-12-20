using System.Windows;
using AutoTranslator.Translation;
using System.Windows.Threading;

namespace AutoTranslator.Gui;

public partial class HistoryWindow : Window
{
    private readonly HistoryStore _store;
    private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromSeconds(15) };

    public HistoryWindow(HistoryStore store)
    {
        InitializeComponent();
        _store = store;
        Loaded += OnLoaded;
        _refresh.Tick += async (_, _) => await RefreshAsync();
        Closed += (_, _) => _refresh.Stop();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
        if (IsLoaded)
        {
            _refresh.Start();
        }
    }

    private async void OnClearClick(object sender, RoutedEventArgs e)
    {
        await _store.ClearAsync();
        await RefreshAsync();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private async Task RefreshAsync() => EntriesList.ItemsSource = await _store.LoadAsync();
}
