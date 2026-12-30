namespace Example.Modules.Chart;

using Example.Models;

public sealed partial class ChartTimeSeriesViewModel : ChartViewModelBase
{
    private const int Days = 30;

    private const int DaySamples = 48;

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    private readonly DateTime end = DateTime.Today.AddHours(DateTime.Now.Hour);

    public IReadOnlyList<WeatherSample> Samples { get; }

    [ObservableProperty]
    public partial DateTime? Minimum { get; set; }

    [ObservableProperty]
    public partial DateTime? Maximum { get; set; }

    [ObservableProperty]
    public partial int RangeIndex { get; set; }

    [ObservableProperty]
    public partial bool ConnectNulls { get; set; }

    [ObservableProperty]
    public partial TimeSpan? MaxGap { get; set; }

    [ObservableProperty]
    public partial int GapIndex { get; set; }

    public IObserveCommand SelectRangeCommand { get; }

    public IObserveCommand SelectGapCommand { get; }

    public ChartTimeSeriesViewModel()
    {
        var count = Days * DaySamples;
        var start = end - (Interval * count);
        var drift = 0d;
        var samples = new WeatherSample[count + 1];
        for (var i = 0; i <= count; i++)
        {
            var time = start + (Interval * i);
            drift = Math.Clamp(drift + SampleData.Next(-0.3, 0.3), -4, 4);
            var daily = Math.Sin((time.TimeOfDay.TotalHours - 9) * Math.PI / 12) * 5;
            samples[i] = new WeatherSample { Time = time, Temperature = IsMissing(count - i) ? Double.NaN : Math.Round(18 + daily + drift + SampleData.Next(-0.5, 0.5), 1) };
        }

        Samples = samples;
        SelectRangeCommand = MakeDelegateCommand<int>(SelectRange);
        SelectGapCommand = MakeDelegateCommand<int>(SelectGap);
        ShowRange(TimeSpan.FromDays(1));
    }

    private static bool IsMissing(int fromEnd) =>
        fromEnd is 10 or 18 or (>= 27 and <= 32) or (>= 150 and <= 170) or (>= 700 and <= 760);

    private void SelectRange(int index)
    {
        RangeIndex = index;
        ShowRange(TimeSpan.FromDays(index switch { 0 => 1, 1 => 7, _ => Days }));
    }

    private void SelectGap(int index)
    {
        GapIndex = index;
        ConnectNulls = index is not 0;
        MaxGap = index is 2 ? TimeSpan.FromHours(1) : null;
    }

    private void ShowRange(TimeSpan span)
    {
        Minimum = end - span;
        Maximum = end;
    }
}
