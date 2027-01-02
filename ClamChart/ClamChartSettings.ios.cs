namespace ClamChart;

using UIKit;

public static partial class ClamChartSettings
{
    static partial void ApplySystemAnimationScale(ref double scale)
    {
        if (UIAccessibility.IsReduceMotionEnabled)
        {
            scale = 0;
        }
    }
}
