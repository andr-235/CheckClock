using System;
using System.Threading.Tasks;
using CheckClock.ViewModels;
using CheckClock.Models;
using Microsoft.UI.Xaml.Controls;

namespace CheckClock.Views
{
    public sealed partial class ShiftTemplatesPage : Page
    {
        public ShiftTemplatesViewModel ViewModel { get; }

        public ShiftTemplatesPage(ShiftTemplatesViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel;
            DataContext = ViewModel;
        }

        private void EditMenuFlyoutItem_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem item && item.Tag is ShiftTemplate template)
            {
                ViewModel.EditTemplateCommand.Execute(template);
            }
        }

        private async void DeleteMenuFlyoutItem_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem item && item.Tag is ShiftTemplate template)
            {
                var dialog = new ContentDialog
                {
                    Title = "Подтверждение удаления",
                    Content = $"Вы уверены, что хотите удалить шаблон \"{template.Name}\"?",
                    PrimaryButtonText = "Удалить",
                    SecondaryButtonText = "Отмена",
                    DefaultButton = ContentDialogButton.Secondary,
                    XamlRoot = Content.XamlRoot
                };

                var result = await dialog.ShowAsync();
                if (result == ContentDialogResult.Primary)
                {
                    ViewModel.DeleteTemplateCommand.Execute(template);
                }
            }
        }
    }
}

