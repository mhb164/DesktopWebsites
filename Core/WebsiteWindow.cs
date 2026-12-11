using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace DesktopWebsite;

public class WebsiteWindow : Window
{
    private readonly string? Version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

    private readonly string _appName;
    private readonly string _homeUrl;
    private readonly string[] _excludeRestrictionUrls;
    private readonly WebView2 _webView = new();
    private readonly Border _loadingOverlay;

    public WebsiteWindow(string homeUrl, params string[] excludeRestrictionUrls)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(homeUrl);
        _homeUrl = homeUrl;

        var entryAssemblyName = (Assembly.GetEntryAssembly()?.GetName()?.Name) 
            ?? throw new InvalidOperationException("Could not determine the application assembly name.");

        if (entryAssemblyName.EndsWith("App", StringComparison.Ordinal))
            _appName = entryAssemblyName[..^3];
        else 
            _appName = entryAssemblyName;

        _excludeRestrictionUrls = excludeRestrictionUrls;

        Title = $"{_appName} Wrapper v{Version} [{_homeUrl}]";

        Width = 1100;
        Height = 760;
        WindowState = WindowState.Maximized;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var iconUri = new Uri($"pack://application:,,,/{entryAssemblyName};component/favicon.ico", UriKind.Absolute);
        Icon = BitmapFrame.Create(iconUri);

        _loadingOverlay = CreateLoadingOverlay(_appName);
        var grid = new Grid();
        grid.Children.Add(_webView);
        grid.Children.Add(_loadingOverlay);
        Content = grid;

        Loaded += async (_, _) => await InitializeBrowserAsync();
        Closed += (_, _) => _webView.Dispose();
    }

    private async Task InitializeBrowserAsync()
    {
        try
        {
            var userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"WebsiteWrapperData", _appName);
            Directory.CreateDirectory(userDataFolder);

            var environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await _webView.EnsureCoreWebView2Async(environment);

            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _webView.CoreWebView2.Settings.AreDevToolsEnabled = false;

            _webView.CoreWebView2.NavigationStarting += (_, args) =>
            {
                if (!IsAllowedNavigation(args.Uri))
                {
                    args.Cancel = true;
                    return;
                }
                _loadingOverlay.Visibility = Visibility.Visible;
            };

            _webView.CoreWebView2.NavigationCompleted += (_, args) =>
            {
                _loadingOverlay.Visibility = args.IsSuccess ? Visibility.Collapsed : Visibility.Visible;
                if (!args.IsSuccess)
                {
                    ShowLoadError(args.WebErrorStatus.ToString());
                }
            };

            _webView.CoreWebView2.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (IsAllowedNavigation(args.Uri))
                {
                    _webView.CoreWebView2.Navigate(args.Uri);
                }
            };

            _webView.CoreWebView2.Navigate(_homeUrl);
        }
        catch (Exception exception)
        {
            ShowLoadError(exception.Message);
        }
    }

    private bool IsAllowedNavigation(string address)
    {
        if (address.StartsWith(_homeUrl, StringComparison.InvariantCultureIgnoreCase))
            return true;

        foreach (var excludeRestrictionUrl in _excludeRestrictionUrls)
            if (address.StartsWith(excludeRestrictionUrl, StringComparison.InvariantCultureIgnoreCase))
                return true;

        return false;
    }

    private void ShowLoadError(string message)
    {
        _loadingOverlay.Visibility = Visibility.Visible;
        if (_loadingOverlay.Child is StackPanel stack && stack.Children.OfType<TextBlock>().LastOrDefault() is { } status)
        {
            status.Text = $"Could not load website: {message}";
        }
    }

    private static Border CreateLoadingOverlay(string appName)
    {
        var status = new TextBlock
        {
            Text = "Loading…",
            Margin = new Thickness(0, 15, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = Brushes.White
        };
        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 17, 17)),
            Child = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Children =
                {
                    new TextBlock
                    {
                        Text = appName,
                        Foreground = Brushes.White,
                        FontSize = 30,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 20)
                    },
                    new ProgressBar { Width = 220, Height = 6, IsIndeterminate = true },
                    status
                }
            }
        };
    }
}
