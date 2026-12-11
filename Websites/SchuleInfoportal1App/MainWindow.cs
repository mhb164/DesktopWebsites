using System.Windows;

namespace DesktopWebsite;

internal sealed class MainWindow : WebsiteWindow
{
    private static readonly string HomeUrl = "https://schueler.schule-infoportal.de";
    private static readonly string[] ExcludeRestrictionUrls = [];

    public MainWindow() : base(HomeUrl, ExcludeRestrictionUrls) { }

    [STAThread] private static void Main() { new Application().Run(new MainWindow()); }
}
