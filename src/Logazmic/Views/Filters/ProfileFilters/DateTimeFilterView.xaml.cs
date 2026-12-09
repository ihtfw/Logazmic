using System.Windows.Controls;
using System.Windows.Input;
using Logazmic.ViewModels.Filters;

namespace Logazmic.Views.Filters.ProfileFilters
{
    public partial class DateTimeFilterView : UserControl
    {
        public DateTimeFilterView()
        {
            InitializeComponent();
        }

        private void OnFieldLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            // DateTimeTextBox flushes the delayed binding before raising this event.
            (DataContext as TimeFilterViewModel)?.Validate();
        }
    }
}
