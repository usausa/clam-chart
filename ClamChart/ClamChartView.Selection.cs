namespace ClamChart;

using System.Windows.Input;

using ClamChart.Data;
using ClamChart.Platform;

public partial class ClamChartView
{
    public static readonly BindableProperty SelectionModeProperty = BindableProperty.Create(nameof(SelectionMode), typeof(ChartSelectionMode), typeof(ClamChartView), ChartSelectionMode.None, propertyChanged: OnSelectionModeChanged);
    public static readonly BindableProperty MultiSelectEnabledProperty = BindableProperty.Create(nameof(MultiSelectEnabled), typeof(bool), typeof(ClamChartView), false, propertyChanged: OnMultiSelectEnabledChanged);
    public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(ClamChartView), defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnSelectedItemChanged);
    public static readonly BindableProperty SelectedItemsProperty = BindableProperty.Create(nameof(SelectedItems), typeof(IReadOnlyList<ChartSelection>), typeof(ClamChartView), Array.Empty<ChartSelection>(), BindingMode.TwoWay, propertyChanged: OnSelectedItemsChanged, coerceValue: static (_, value) => value ?? Array.Empty<ChartSelection>());
    public static readonly BindableProperty SelectionChangedCommandProperty = BindableProperty.Create(nameof(SelectionChangedCommand), typeof(ICommand), typeof(ClamChartView));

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
        var view = (ClamChartView)bindable;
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
        var view = (ClamChartView)bindable;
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
        var view = (ClamChartView)bindable;
        if (!view.synchronizingSelection)
        {
            view.selection.Set(newValue);
            view.ResolveSelection(true);
        }
    }

    private static void OnSelectedItemsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamChartView)bindable;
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
            (seriesIndex, index) = FindSnapPoint(ChartLayout.Geometries[seriesIndex].X[index]);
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

        var geometries = ChartLayout.Geometries;
        return (selected.Series < geometries.Count) && (selected.Index < geometries[selected.Series].Count) && geometries[selected.Series].X[selected.Index].Equals(geometries[seriesIndex].X[index]);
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
