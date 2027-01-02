namespace ClamChart;

using ClamChart.Platform;

public abstract partial class ChartViewBase
{
    static ChartViewBase() => ChartCanvasView.Register();

    partial void AttachPlatform()
    {
        if (!disposed && (Handler?.PlatformView is UIKit.UIView view))
        {
            platform = new ChartPlatformBridge(view, () => CancelInput(true));
        }
    }
}
