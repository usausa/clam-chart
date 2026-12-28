namespace ClamChart;

using System.Windows.Input;

using ClamChart.Data;
using ClamChart.Platform;

public partial class ClamRadialBarView
{
    public static readonly BindableProperty SelectionModeProperty = BindableProperty.Create(nameof(SelectionMode), typeof(ChartSelectionMode), typeof(ClamRadialBarView), ChartSelectionMode.None, propertyChanged: OnSelectionModeChanged);
    public static readonly BindableProperty MultiSelectEnabledProperty = BindableProperty.Create(nameof(MultiSelectEnabled), typeof(bool), typeof(ClamRadialBarView), false, propertyChanged: OnMultiSelectEnabledChanged);
    public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(nameof(SelectedItem), typeof(object), typeof(ClamRadialBarView), defaultBindingMode: BindingMode.TwoWay, propertyChanged: OnSelectedItemChanged);
    public static readonly BindableProperty SelectedItemsProperty = BindableProperty.Create(nameof(SelectedItems), typeof(IReadOnlyList<object>), typeof(ClamRadialBarView), Array.Empty<object>(), BindingMode.TwoWay, propertyChanged: OnSelectedItemsChanged, coerceValue: static (_, value) => value ?? Array.Empty<object>());
    public static readonly BindableProperty SelectionChangedCommandProperty = BindableProperty.Create(nameof(SelectionChangedCommand), typeof(ICommand), typeof(ClamRadialBarView));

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

    public IReadOnlyList<object> SelectedItems
    {
        get => (IReadOnlyList<object>)GetValue(SelectedItemsProperty);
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
        var view = (ClamRadialBarView)bindable;
        if ((ChartSelectionMode)newValue == ChartSelectionMode.None)
        {
            view.ClearSelection();
        }
        else
        {
            view.ResolveSelection(true);
        }

        view.InvalidateLayout();
    }

    private static void OnMultiSelectEnabledChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamRadialBarView)bindable;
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
        var view = (ClamRadialBarView)bindable;
        if (!view.synchronizingSelection)
        {
            view.selection.Set(newValue);
            view.ResolveSelection(true);
        }
    }

    private static void OnSelectedItemsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (ClamRadialBarView)bindable;
        if (!view.synchronizingSelection)
        {
            view.selection.Set((IReadOnlyList<object>)newValue, view.MultiSelectEnabled);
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
            selection.Resolve(snapshot);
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
        if (interaction.Select(SelectionMode == ChartSelectionMode.None ? null : selection, false))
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

    private void ToggleSelection(int index)
    {
        if (!RemoveSelection(index))
        {
            selection.Add(null, snapshot.GetItem(index), null, new SelectionPoint(0, index), MultiSelectEnabled);
            PerformHaptic(ChartHaptic.Selection);
        }

        UpdateSelection(true, true);
    }

    private bool RemoveSelection(int index)
    {
        for (var i = 0; i < selection.Count; i++)
        {
            if (selection[i].IsFound && (selection[i].Point.Index == index))
            {
                selection.RemoveAt(i);
                return true;
            }
        }

        return false;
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
                SelectedItems = selection.CreateItems();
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
                SelectedItems = selection.CreateItems();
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
