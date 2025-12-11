using CheckClock.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace CheckClock.Views
{
    public sealed partial class StatisticsPage : Page
    {
        public StatisticsViewModel ViewModel { get; }

        public StatisticsPage(StatisticsViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;
        }
    }
}

