using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Logazmic.Utils;

namespace Logazmic.Views
{
    using Caliburn.Micro;

    /// <summary>
    /// Interaction logic for LogPaneView.xaml
    /// </summary>
    public partial class LogPaneView
    {
        private ThrottleHelper _throttleHelper;

        public LogPaneView()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            InitializeComponent();
        }

        private void OnUnloaded(object sender, RoutedEventArgs routedEventArgs)
        {
            _throttleHelper?.Dispose();
        }

        private void OnLoaded(object sender, RoutedEventArgs routedEventArgs)
        {
            _throttleHelper?.Dispose();
            _throttleHelper = new ThrottleHelper(150, ScrollIntoSelectedInternal);
        }

        public void ScrollIntoSelected()
        {
            _throttleHelper?.Do();
        }

        private void ScrollIntoSelectedInternal(List<object> objects)
        {
            Execute.OnUIThread(() =>
            {
                if (LogDataGrid.SelectedItem == null)
                    return;
                LogDataGrid.ScrollIntoView(LogDataGrid.SelectedItem);
            });
        }

        /// <summary>
        /// Three-state column sorting: ascending -> descending -> unsorted (original arrival order).
        /// The built-in DataGrid sorting only toggles between ascending and descending; clearing the
        /// view's sort descriptions restores the source collection order exactly, since sorting never
        /// reorders <see cref="ViewModels.LogPaneViewModel.LogMessages"/> itself.
        /// Shift+click is left to the built-in handler so additive multi-column sorting keeps working.
        /// </summary>
        private void OnLogDataGridSorting(object sender, DataGridSortingEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
            {
                return;
            }

            e.Handled = true;
            var grid = (DataGrid)sender;
            ListSortDirection? nextDirection = e.Column.SortDirection switch
            {
                null => ListSortDirection.Ascending,
                ListSortDirection.Ascending => ListSortDirection.Descending,
                _ => null,
            };

            foreach (var column in grid.Columns)
            {
                column.SortDirection = null;
            }

            var view = CollectionViewSource.GetDefaultView(grid.ItemsSource);
            if (view == null)
            {
                return;
            }

            using (view.DeferRefresh())
            {
                view.SortDescriptions.Clear();
                if (nextDirection.HasValue && !string.IsNullOrEmpty(e.Column.SortMemberPath))
                {
                    e.Column.SortDirection = nextDirection.Value;
                    view.SortDescriptions.Add(new SortDescription(e.Column.SortMemberPath, nextDirection.Value));
                }
            }
        }

        private void TreeViewSelectedItemChanged(object sender, RoutedEventArgs e)
        {
            if (sender is TreeViewItem item)
            {
                item.BringIntoView();
                e.Handled = true;
            }
        }
    }
}
