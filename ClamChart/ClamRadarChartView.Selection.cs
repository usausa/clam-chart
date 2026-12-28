namespace ClamChart;

using System.Windows.Input;

using ClamChart.Data;
using ClamChart.Platform;

public partial class ClamRadarChartView
{
    public static readonly BindableProperty SelectionModeProperty = BindableProperty.Create(nameof(SelectionMode), typeof(ChartSelectionMode), typeof(ClamRadarChartView), ChartSelectionMode.None, propertyChanged: OnSelectionModeChanged);
    public static readonly BindableProperty MultiSelectEnabledProperty = BindableProperty.Create(nameof(MultiSelectEnabled), typeof(bool), typeof(ClamRadarChartView), false, propertyChanged: OnMultiSelectEnabledChanged);
    public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(ClamRadarChartView), defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnSelectedItemChanged);
    public static readonly BindableProperty SelectedItemsProperty = BindableProperty.Create(nameof(SelectedItems), typeof(IReadOnlyList<ChartSelection>), typeof(ClamRadarChartView), Array.Empty<ChartSelection>(), BindingMode.TwoWay, propertyChanged: OnSelectedItemsChanged, coerceValue: static (_, value) => value ?? Array.Empty<ChartSelection>());
    public static readonly BindableProperty SelectionChangedCommandProperty = BindableProperty.Create(nameof(SelectionChangedCommand), typeof(ICommand), typeof(ClamRadarChartView));

    private readonly SelectionTracker selection = new();
    private bool synchronizingSelection;

    public event EventHandler<ChartSelectionChangedEventArgs>? SelectionChanged;

    public ChartSelectionMode SelectionMode
    {
        get => (ChartSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public bool MultiSelectEnabled
    {
        get => (bool)GetValue(MultiSelectEnabledProperty);
        set => SetValue(MultiSelectEnabledProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public IReadOnlyList<ChartSelection> SelectedItems
    {
        get => (IReadOnlyList<ChartSelection>)GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    public ICommand? SelectionChangedCommand
    {
        get => (ICommand?)GetValue(SelectionChangedCommandProperty);
        set => SetValue(SelectionChangedCommandProperty, value);
    }

    internal SelectionPoints SelectedPoints => interaction.Selected;

    private static void OnSelectionModeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamRadarChartView)bindable;
        if ((ChartSelectionMode)newValue == ChartSelectionMode.None)
        {
            view.ClearSelection();
        }
        else
        {
            view.ResolveSelection(true);
        }
    }

    private static void OnMultiSelectEnabledChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamRadarChartView)bindable;
        var multiple = (bool)newValue;
        view.selection.Set(view.SelectedItems, multiple);
        view.ResolveSelection(true);
        if (!multiple)
        {
            view.SynchronizeSelection(true);
        }
    }

    private static void OnSelectedItemChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamRadarChartView)bindable;
        if (!view.synchronizingSelection)
        {
            view.selection.Set(newValue);
            view.ResolveSelection(true);
        }
    }

    private static void OnSelectedItemsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamRadarChartView)bindable;
        if (!view.synchronizingSelection)
        {
            view.selection.Set((IReadOnlyList<ChartSelection>)newValue, view.MultiSelectEnabled);
            view.ResolveSelection(true);
        }
    }

    private void ResolveSelection(bool render)
    {
        FindSelection();
        UpdateSelection(render, false);
    }

    private void FindSelection()
    {
        if (SelectionMode != ChartSelectionMode.None)
        {
            selection.Resolve(attached, SelectionMode == ChartSelectionMode.Category);
        }
    }

    private void UpdateSelection(bool render, bool always)
    {
        var oldItems = selection.Items;
        var changed = selection.Publish() || always;
        if (SynchronizeSelection(MultiSelectEnabled))
        {
            changed = !oldItems.SequenceEqual(selection.Items);
        }
        if (interaction.Select(SelectionMode == ChartSelectionMode.None ? null : selection, SelectionMode == ChartSelectionMode.Category))
        {
            AnimateSelection(render);
        }

        if (render)
        {
            InvalidateRender();
        }

        if (changed)
        {
            NotifySelection(oldItems);
        }
    }

    private void ToggleSelection(int seriesIndex, int index)
    {
        if (SelectionMode == ChartSelectionMode.Category)
        {
            var axis = ChartLayout.FindAxis(seriesIndex, index);
            (seriesIndex, index) = axis >= 0 ? FindLeadPoint(axis) : (-1, -1);
            if (seriesIndex < 0)
            {
                return;
            }
        }

        if (!RemoveSelection(seriesIndex, index))
        {
            var series = attached[seriesIndex];
            selection.Add(SelectionMode == ChartSelectionMode.Item ? series : null, series.Snapshot.GetItem(index), series, new SelectionPoint(seriesIndex, index), MultiSelectEnabled);
            PerformHaptic(ChartHaptic.Selection);
        }

        UpdateSelection(true, true);
    }

    private bool RemoveSelection(int seriesIndex, int index)
    {
        var removed = false;
        for (var i = selection.Count - 1; i >= 0; i--)
        {
            if (selection[i].IsFound && IsSelected(selection[i].Point, seriesIndex, index))
            {
                selection.RemoveAt(i);
                removed = true;
            }
        }

        return removed;
    }

    private bool IsSelected(SelectionPoint selected, int seriesIndex, int index)
    {
        if (SelectionMode == ChartSelectionMode.Item)
        {
            return (selected.Series == seriesIndex) && (selected.Index == index);
        }

        var axis = selected.Series < ChartLayout.SeriesCount ? ChartLayout.FindAxis(selected.Series, selected.Index) : -1;
        return (axis >= 0) && (axis == ChartLayout.FindAxis(seriesIndex, index));
    }

    private void ClearSelection()
    {
        if ((selection.Count == 0) && !interaction.HasSelection)
        {
            return;
        }

        selection.Clear();
        UpdateSelection(true, false);
    }

    private bool SynchronizeSelection(bool multiple)
    {
        var isReplaced = false;
        synchronizingSelection = true;
        try
        {
            if (!selection.Matches(SelectedItems, multiple))
            {
                SelectedItems = selection.Items;
                if (!selection.Matches(SelectedItems, MultiSelectEnabled))
                {
                    selection.Set(SelectedItems, MultiSelectEnabled);
                    FindSelection();
                    selection.Publish();
                    isReplaced = true;
                }
            }

            var item = selection.Items.Count > 0 ? selection.Items[0].Item : null;
            SelectedItem = item;
            if (!Equals(SelectedItem, item))
            {
                selection.Set(SelectedItem);
                FindSelection();
                selection.Publish();
                SelectedItems = selection.Items;
                isReplaced = true;
            }
        }
        finally
        {
            synchronizingSelection = false;
        }

        return isReplaced;
    }

    private void NotifySelection(IReadOnlyList<ChartSelection> oldItems)
    {
        if ((SelectionChanged is null) && (SelectionChangedCommand is null))
        {
            return;
        }

        var args = new ChartSelectionChangedEventArgs(oldItems, selection.Items);
        SelectionChanged?.Invoke(this, args);
        ExecuteCommand(SelectionChangedCommand, args);
    }
}
