using System.Windows;

namespace DesktopWebsite;

internal sealed class MainWindow : WebsiteWindow
{
    private static readonly string HomeUrl = "https://jvfgcham-my.sharepoint.com/";
    private static readonly string[] ExcludeRestrictionUrls = ["https://login.microsoftonline.com/"];

    public MainWindow() : base(HomeUrl, ExcludeRestrictionUrls) { }

    [STAThread] private static void Main() { new Application().Run(new MainWindow()); }
}
