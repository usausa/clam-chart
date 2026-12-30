namespace Example.Modules.Chart;

using System.Globalization;

using Example.Models;

public sealed partial class ChartRangeAreaViewModel : ChartViewModelBase
{
    private const int DayCount = 30;

    public ObservableCollection<DailyTemperature> Year { get; } = [];

    public ObservableCollection<DailyTemperature> Month { get; } = [];

    [ObservableProperty]
    public partial ChartLineInterpolation Interpolation { get; set; }

    [ObservableProperty]
    public partial bool ConnectNulls { get; set; }

    public IObserveCommand SelectInterpolationCommand { get; }

    public IObserveCommand SelectConnectNullsCommand { get; }

    public ChartRangeAreaViewModel()
    {
        for (var i = 0; i < SampleData.Months.Length; i++)
        {
            Year.Add(CreateMonth(i));
        }

        for (var i = 0; i < DayCount; i++)
        {
            Month.Add(CreateDay(i));
        }

        SelectInterpolationCommand = MakeDelegateCommand<ChartLineInterpolation>(x => Interpolation = x);
        SelectConnectNullsCommand = MakeDelegateCommand<bool>(x => ConnectNulls = x);
    }

    protected override Task OnNotifyFunction4()
    {
        for (var i = 0; i < Year.Count; i++)
        {
            Year[i] = CreateMonth(i);
        }

        for (var i = 0; i < Month.Count; i++)
        {
            Month[i] = CreateDay(i);
        }

        return Task.CompletedTask;
    }

    private static DailyTemperature CreateMonth(int month)
    {
        var center = 15 - (11 * Math.Cos((month - 0.5) * Math.PI / 6));
        return new DailyTemperature { Day = SampleData.Months[month], Low = Math.Round(center - SampleData.Next(3, 6)), High = Math.Round(center + SampleData.Next(3, 6)) };
    }

    private static DailyTemperature CreateDay(int day)
    {
        var missing = day is >= 11 and <= 13;
        var center = 18 + (4 * Math.Sin(day * Math.PI / 9));
        return new DailyTemperature { Day = (day + 1).ToString(CultureInfo.InvariantCulture), Low = missing ? Double.NaN : Math.Round(center - SampleData.Next(3, 6)), High = missing ? Double.NaN : Math.Round(center + SampleData.Next(3, 6)) };
    }
}
