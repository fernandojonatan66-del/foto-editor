using Foundation;
using UIKit;

namespace FotoEditor.Mobile;

[Register("AppDelegate")]
public class AppDelegate : UIApplicationDelegate
{
    public override UIWindow Window { get; set; }

    public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
    {
        Window = new UIWindow(UIScreen.MainScreen.Bounds)
        {
            OverrideUserInterfaceStyle = UIUserInterfaceStyle.Dark,
            TintColor = UIColor.FromRGB(255, 214, 10)
        };
        var tabs = new UITabBarController();
        tabs.ViewControllers = new UIViewController[]
        {
            Tab(new GridController("Galeri", PhotoLibrary.All), "Galeri", "photo"),
            Tab(new AlbumController(), "Album", "rectangle.stack"),
            Tab(new GridController("Ekspor", PhotoLibrary.Exports), "Ekspor", "square.and.arrow.up")
        };
        Window.RootViewController = tabs;
        Window.MakeKeyAndVisible();
        return true;
    }

    static UINavigationController Tab(UIViewController page, string title, string icon)
    {
        var nav = new UINavigationController(page);
        nav.TabBarItem = new UITabBarItem(title, UIImage.GetSystemImage(icon), 0);
        return nav;
    }
}
