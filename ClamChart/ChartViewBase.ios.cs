namespace ClamChart;

using ClamChart.Platform;

public abstract partial class ChartViewBase
{
    partial void AttachPlatform()
    {
        if (!disposed && (Handler?.PlatformView is UIKit.UIView view))
        {
            platform = new ChartPlatformBridge(view, () => CancelInput(true));
        }
    }
}
