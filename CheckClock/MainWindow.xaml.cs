using System;
using System.IO;
using System.Text.Json;
using CheckClock.Services;
using CheckClock.ViewModels;
using CheckClock.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace CheckClock
{
    public sealed partial class MainWindow : Window
    {
        private readonly IServiceProvider _serviceProvider;

        public MainWindow(IServiceProvider serviceProvider)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "G", location = "MainWindow.xaml.cs:16", message = "MainWindow constructor entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            InitializeComponent();

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "G", location = "MainWindow.xaml.cs:22", message = "After InitializeComponent", data = new { hasContent = Content != null }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            
            var authService = _serviceProvider.GetService<Services.IAuthService>();
            if (authService != null && !authService.IsAuthenticated)
            {
                ShowLoginPage();
            }
            else
            {
                ShowMainContent();
            }

            this.Closed += MainWindow_Closed;

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "G", location = "MainWindow.xaml.cs:28", message = "MainWindow constructor exit", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion
        }

        public void ShowLoginPage()
        {
            NavView.Visibility = Visibility.Collapsed;
            var loginPage = _serviceProvider.GetRequiredService<Views.LoginPage>();
            ContentFrame.Content = loginPage;
        }

        public void ShowMainContent()
        {
            NavView.Visibility = Visibility.Visible;
            NavView.SelectedItem = HomeNavItem;
            NavigateToPage("Home");
        }

        public void ShowLoginPage()
        {
            NavView.Visibility = Visibility.Collapsed;
            var loginPage = _serviceProvider.GetRequiredService<Views.LoginPage>();
            ContentFrame.Content = loginPage;
        }

        private void MainWindow_Closed(object sender, WindowEventArgs args)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "K", location = "MainWindow.xaml.cs:67", message = "MainWindow Closed event", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "K", location = "MainWindow.xaml.cs:72", message = "Before cleanup", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                NavView.SelectionChanged -= NavView_SelectionChanged;

                var currentPage = ContentFrame.Content as Page;
                if (currentPage != null)
                {
                    if (currentPage is HomePage homePage)
                    {
                        homePage.Unload();
                    }
                    ContentFrame.Content = null;
                }

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "K", location = "MainWindow.xaml.cs:90", message = "After cleanup", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "K", location = "MainWindow.xaml.cs:95", message = "Exception in Closed handler", data = new { ex = ex.ToString() }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            {
                NavigateToPage(tag);
            }
        }

        private void NavigateToPage(string pageTag)
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "I", location = "MainWindow.xaml.cs:33", message = "NavigateToPage entry", data = new { pageTag }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            Type pageType = pageTag switch
            {
                "Home" => typeof(HomePage),
                "Statistics" => typeof(StatisticsPage),
                "Settings" => typeof(SettingsPage),
                "Templates" => typeof(ShiftTemplatesPage),
                _ => typeof(HomePage)
            };

            var currentPage = ContentFrame.Content as Page;
            if (currentPage?.GetType() != pageType)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "I", location = "MainWindow.xaml.cs:45", message = "Before GetRequiredService", data = new { pageType = pageType.Name }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var page = _serviceProvider.GetRequiredService(pageType) as Page;

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "I", location = "MainWindow.xaml.cs:49", message = "Before setting ContentFrame.Content", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                ContentFrame.Content = page;

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "I", location = "MainWindow.xaml.cs:53", message = "After setting ContentFrame.Content", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
        }
    }
}
