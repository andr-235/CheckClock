using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using CheckClock.Services;
using CheckClock.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Storage.Pickers;

namespace CheckClock.Views
{
    public sealed partial class HomePage : Page
    {
        public MainViewModel ViewModel { get; }
        private readonly IHolidayService _holidayService;
        private DateTime _lastLoadedMonth = DateTime.MinValue;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<DateTime, System.Threading.SemaphoreSlim> _monthLoadingSemaphores = new();
        private static readonly Microsoft.UI.Xaml.Media.SolidColorBrush _holidayBrush = new(Microsoft.UI.Colors.Orange);
        private static readonly Microsoft.UI.Xaml.Media.SolidColorBrush _weekendBrush = new(Microsoft.UI.Colors.LightGray);
        private static readonly Microsoft.UI.Xaml.Media.SolidColorBrush _hasEntriesBrush = new(Microsoft.UI.Colors.LightGreen);

        public HomePage(MainViewModel viewModel, IHolidayService holidayService)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "J", location = "HomePage.xaml.cs:27", message = "HomePage constructor entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            InitializeComponent();

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "J", location = "HomePage.xaml.cs:32", message = "After InitializeComponent", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _holidayService = holidayService ?? throw new ArgumentNullException(nameof(holidayService));
            
            RootGrid.DataContext = ViewModel;

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "J", location = "HomePage.xaml.cs:40", message = "After setting DataContext", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            CalendarView.SelectedDates.Add(ViewModel.SelectedDate);
            
            CalendarView.CalendarViewDayItemChanging += CalendarView_CalendarViewDayItemChanging;
            ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            
            _ = ViewModel.RefreshDatesWithEntriesForMonthAsync(ViewModel.SelectedDate);
            _lastLoadedMonth = new DateTime(ViewModel.SelectedDate.Year, ViewModel.SelectedDate.Month, 1);

            this.KeyDown += HomePage_KeyDown;
        }

        private void HomePage_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            var ctrl = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            
            if (ctrl && e.Key == Windows.System.VirtualKey.S)
            {
                if (ViewModel.SaveCommand.CanExecute(null))
                {
                    ViewModel.SaveCommand.Execute(null);
                    e.Handled = true;
                }
            }
            else if (ctrl && e.Key == Windows.System.VirtualKey.N)
            {
                ViewModel.CancelEditCommand.Execute(null);
                e.Handled = true;
            }
        }

        private void CalendarView_SelectedDatesChanged(CalendarView sender, CalendarViewSelectedDatesChangedEventArgs args)
        {
            if (args.AddedDates.Count > 0)
            {
                var selectedDate = args.AddedDates[0].DateTime;
                ViewModel.SelectedDate = selectedDate;
                DatePicker.Date = new DateTimeOffset(selectedDate);
            }
        }

        private void StartTimePicker_SelectedTimeChanged(TimePicker sender, TimePickerSelectedValueChangedEventArgs args)
        {
            ViewModel.StartTime = args.NewTime;
        }

        private void EndTimePicker_SelectedTimeChanged(TimePicker sender, TimePickerSelectedValueChangedEventArgs args)
        {
            ViewModel.EndTime = args.NewTime;
        }

        private void TemplateComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox comboBox && comboBox.SelectedItem is Models.ShiftTemplate template)
            {
                ViewModel.ApplyTemplateCommand.Execute(template);
            }
        }

        private void EditButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Models.WorkEntry entry)
            {
                ViewModel.EditEntryCommand.Execute(entry);
            }
        }

        private void EditMenuFlyoutItem_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem item && item.Tag is Models.WorkEntry entry)
            {
                ViewModel.EditEntryCommand.Execute(entry);
            }
        }

        private async void DeleteButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Models.WorkEntry entry)
            {
                var dialog = new ContentDialog
                {
                    Title = "Подтверждение удаления",
                    Content = $"Вы уверены, что хотите удалить запись за {entry.Start:hh\\:mm} - {entry.End:hh\\:mm}?",
                    PrimaryButtonText = "Удалить",
                    SecondaryButtonText = "Отмена",
                    DefaultButton = ContentDialogButton.Secondary,
                    XamlRoot = Content.XamlRoot
                };

                var result = await dialog.ShowAsync();
                if (result == ContentDialogResult.Primary)
                {
                    ViewModel.DeleteEntryCommand.Execute(entry);
                }
            }
        }

        private async void DeleteMenuFlyoutItem_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem item && item.Tag is Models.WorkEntry entry)
            {
                var dialog = new ContentDialog
                {
                    Title = "Подтверждение удаления",
                    Content = $"Вы уверены, что хотите удалить запись за {entry.Start:hh\\:mm} - {entry.End:hh\\:mm}?",
                    PrimaryButtonText = "Удалить",
                    SecondaryButtonText = "Отмена",
                    DefaultButton = ContentDialogButton.Secondary,
                    XamlRoot = Content.XamlRoot
                };

                var result = await dialog.ShowAsync();
                if (result == ContentDialogResult.Primary)
                {
                    ViewModel.DeleteEntryCommand.Execute(entry);
                }
            }
        }

        private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModel.DatesWithEntries))
            {
                // Принудительно обновляем видимые элементы календаря
                RefreshVisibleCalendarDays();
            }
            else if (e.PropertyName == nameof(ViewModel.StartTime))
            {
                if (ViewModel.StartTime.HasValue)
                {
                    StartTimePicker.SelectedTime = ViewModel.StartTime.Value;
                }
            }
            else if (e.PropertyName == nameof(ViewModel.EndTime))
            {
                if (ViewModel.EndTime.HasValue)
                {
                    EndTimePicker.SelectedTime = ViewModel.EndTime.Value;
                }
            }
        }

        private void CalendarView_CalendarViewDayItemChanging(CalendarView sender, CalendarViewDayItemChangingEventArgs args)
        {
            var date = args.Item.Date.Date;
            var dayItem = args.Item;
            var currentMonth = new DateTime(date.Year, date.Month, 1);

            // Загружаем данные для нового месяца асинхронно без блокировки
            if (currentMonth != _lastLoadedMonth)
            {
                var semaphore = _monthLoadingSemaphores.GetOrAdd(currentMonth, _ => new System.Threading.SemaphoreSlim(1, 1));
                if (semaphore.Wait(0))
                {
                    try
                    {
                        if (currentMonth != _lastLoadedMonth)
                        {
                            _lastLoadedMonth = currentMonth;
                            // Загружаем данные асинхронно без блокировки UI
                            _ = ViewModel.RefreshDatesWithEntriesForMonthAsync(date, CancellationToken.None);
                        }
                    }
                    finally
                    {
                        semaphore.Release();
                        _monthLoadingSemaphores.TryRemove(currentMonth, out _);
                    }
                }
            }

            // Обновляем фон только в фазе 0 для производительности
            if (args.Phase == 0)
            {
                // Обновляем фон немедленно для быстрого отклика
                UpdateDayItemBackgroundFast(dayItem, date);
                
                // Отложенное обновление с проверкой DatesWithEntries выполняется синхронно на UI потоке
                // для избежания создания множества Task.Run
                var dispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
                if (dispatcherQueue != null)
                {
                    dispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                    {
                        UpdateDayItemBackground(dayItem, date);
                    });
                }
                
                args.RegisterUpdateCallback(CalendarView_CalendarViewDayItemChanging);
            }
        }
        
        private void UpdateDayItemBackgroundFast(CalendarViewDayItem dayItem, DateTime date)
        {
            // Быстрая проверка только праздников и выходных
            if (_holidayService.IsHoliday(date))
            {
                dayItem.Background = _holidayBrush;
            }
            else if (_holidayService.IsWeekend(date))
            {
                dayItem.Background = _weekendBrush;
            }
            else
            {
                // Временно не устанавливаем фон, полная проверка будет позже
                dayItem.Background = null;
            }
        }

        private void UpdateDayItemBackground(CalendarViewDayItem dayItem, DateTime date)
        {
            // Проверяем праздники и выходные первыми (быстрее)
            if (_holidayService.IsHoliday(date))
            {
                dayItem.Background = _holidayBrush;
                return;
            }
            
            if (_holidayService.IsWeekend(date))
            {
                dayItem.Background = _weekendBrush;
                return;
            }
            
            // Проверяем наличие записей только если это не праздник и не выходной
            // Используем метод HasEntriesForDate который проверяет данные для конкретного месяца
            var hasEntries = ViewModel.HasEntriesForDate(date);
            if (hasEntries)
            {
                dayItem.Background = _hasEntriesBrush;
            }
            else
            {
                dayItem.Background = null;
            }
        }

        private async void ExportButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            var dialog = new ContentDialog
            {
                Title = "Экспорт данных",
                Content = "Выберите формат экспорта",
                PrimaryButtonText = "CSV",
                SecondaryButtonText = "JSON",
                CloseButtonText = "Отмена",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot
            };

            dialog.PrimaryButtonClick += async (s, args) =>
            {
                await ExportData("csv");
                dialog.Hide();
            };

            var moreButton = new Button
            {
                Content = "Excel",
                Margin = new Microsoft.UI.Xaml.Thickness(0, 8, 0, 0)
            };
            moreButton.Click += async (s, args) =>
            {
                await ExportData("excel");
                dialog.Hide();
            };

            var pdfButton = new Button
            {
                Content = "PDF",
                Margin = new Microsoft.UI.Xaml.Thickness(0, 8, 0, 0)
            };
            pdfButton.Click += async (s, args) =>
            {
                await ExportData("pdf");
                dialog.Hide();
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(moreButton);
            stackPanel.Children.Add(pdfButton);
            dialog.Content = stackPanel;

            dialog.SecondaryButtonClick += async (s, args) =>
            {
                await ExportData("json");
                dialog.Hide();
            };

            await dialog.ShowAsync();
        }

        private async System.Threading.Tasks.Task ExportData(string format)
        {
            var picker = new FileSavePicker();
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

            picker.SuggestedFileName = $"checkclock_export_{DateTime.Now:yyyyMMdd}";
            picker.FileTypeChoices.Add(format.ToUpperInvariant(), new[] { $".{format.ToLowerInvariant()}" });

            var file = await picker.PickSaveFileAsync();
            if (file != null)
            {
                await ViewModel.ExportDataAsync(format, file.Path);
            }
        }

        private async void ImportButton_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
        {
            var picker = new FileOpenPicker();
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

            picker.FileTypeFilter.Add(".csv");
            picker.FileTypeFilter.Add(".json");

            var file = await picker.PickSingleFileAsync();
            if (file != null)
            {
                var format = file.FileType.ToLowerInvariant();
                await ViewModel.ImportDataAsync(file.Path, format);
            }
        }

        private void RefreshVisibleCalendarDays()
        {
            // Обновляем визуальное дерево календаря
            // При следующем рендеринге элементов (при прокрутке, изменении месяца)
            // UpdateDayItemBackground будет использовать HasEntriesForDate,
            // который проверяет данные из словаря по месяцам
            CalendarView.UpdateLayout();
        }

        public void Unload()
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "L", location = "HomePage.xaml.cs:376", message = "HomePage Unload", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                CalendarView.CalendarViewDayItemChanging -= CalendarView_CalendarViewDayItemChanging;
                if (ViewModel != null)
                {
                    ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
                }
                this.KeyDown -= HomePage_KeyDown;

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "L", location = "HomePage.xaml.cs:388", message = "HomePage Unload completed", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "L", location = "HomePage.xaml.cs:393", message = "Exception in Unload", data = new { ex = ex.ToString() }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
        }

        public void RefreshTemplates()
        {
            ViewModel?.LoadShiftTemplatesAsync();
        }
    }
}

