using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RwzReader.App.ViewModels;

namespace RwzReader.App;

public partial class MainWindow : Window
{
    private Point _dragStartPoint;
    private bool _isDragging;

    public MainViewModel ViewModel { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = ViewModel;
    }

    private void OnGridMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
        _isDragging = true;
    }

    private void OnGridMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var position = e.GetPosition(null);
        if (Math.Abs(position.X - _dragStartPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(position.Y - _dragStartPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            var selected = ViewModel.ToRuleList(RulesGrid.SelectedItems);
            if (selected.Count == 0)
            {
                return;
            }

            _isDragging = false;
            var data = new DataObject("rwz-rules", selected);
            DragDrop.DoDragDrop(RulesGrid, data, DragDropEffects.Move);
        }
    }

    private void OnGridDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent("rwz-rules") ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnGridDrop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("rwz-rules"))
        {
            return;
        }

        var rules = (List<RuleViewModel>)e.Data.GetData("rwz-rules");
        var targetIndex = GetDropIndex(e);
        if (targetIndex < 0)
        {
            return;
        }

        var sourceIndexes = rules.Select(r => r.Index).Order().ToList();
        int target = targetIndex;
        bool droppingDownwards = targetIndex > sourceIndexes[0];
        if (droppingDownwards)
        {
            target = Math.Max(0, targetIndex - sourceIndexes.Count + 1);
        }

        ViewModel.DropRules(sourceIndexes, target);
        e.Handled = true;
    }

    private int GetDropIndex(DragEventArgs e)
    {
        var item = GetDataGridItem(e);
        if (item is not null)
        {
            return ViewModel.Rules.IndexOf(item);
        }

        return ViewModel.Rules.Count > 0 ? ViewModel.Rules.Count - 1 : -1;
    }

    private RuleViewModel? GetDataGridItem(DragEventArgs e)
    {
        var element = RulesGrid.InputHitTest(e.GetPosition(RulesGrid)) as DependencyObject;
        while (element is not null and not DataGridRow)
        {
            element = System.Windows.Media.VisualTreeHelper.GetParent(element) as DependencyObject;
        }

        if (element is DataGridRow row)
        {
            return row.Item as RuleViewModel;
        }

        return null;
    }
}
