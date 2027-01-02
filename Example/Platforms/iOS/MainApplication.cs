#pragma warning disable IDE0130
// ReSharper disable once CheckNamespace
namespace Example;

using Foundation;

[Register("AppDelegate")]
public sealed class MainApplication : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
