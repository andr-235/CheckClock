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
            
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "MainWindow.xaml.cs:30", message = "Before GetService IAuthService", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                var authService = _serviceProvider.GetService<Services.IAuthService>();

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "MainWindow.xaml.cs:36", message = "AuthService retrieved", data = new { authServiceIsNull = authService == null }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                if (authService != null)
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "MainWindow.xaml.cs:40", message = "Before IsAuthenticated check", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    var isAuthenticated = authService.IsAuthenticated;

                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "MainWindow.xaml.cs:46", message = "IsAuthenticated check result", data = new { isAuthenticated }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    if (!isAuthenticated)
                    {
                        // #region agent log
                        System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:50", message = "Calling ShowLoginPage", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                        // #endregion

                        ShowLoginPage();
                    }
                    else
                    {
                        // #region agent log
                        System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:58", message = "Calling ShowMainContent", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                        // #endregion

                        ShowMainContent();
                    }
                }
                else
                {
                    // #region agent log
                    System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "MainWindow.xaml.cs:66", message = "AuthService is null, calling ShowMainContent", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                    // #endregion

                    ShowMainContent();
                }
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "C", location = "MainWindow.xaml.cs:72", message = "Exception in auth check", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }

            this.Closed += MainWindow_Closed;

            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "G", location = "MainWindow.xaml.cs:28", message = "MainWindow constructor exit", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion
        }

        public void ShowLoginPage()
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:49", message = "ShowLoginPage entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:55", message = "Before GetRequiredService LoginPage", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                var loginPage = _serviceProvider.GetRequiredService<Views.LoginPage>();

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:61", message = "LoginPage created", data = new { loginPageIsNull = loginPage == null }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                NavView.Visibility = Visibility.Collapsed;
                LoginFrame.Visibility = Visibility.Visible;
                LoginFrame.Content = loginPage;

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:67", message = "LoginFrame.Content set, NavView hidden", data = new { loginFrameContent = LoginFrame.Content?.GetType().Name, navViewVisibility = NavView.Visibility.ToString(), loginFrameVisibility = LoginFrame.Visibility.ToString() }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:72", message = "ShowLoginPage completed", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:76", message = "Exception in ShowLoginPage", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
        }

        public void ShowMainContent()
        {
            // #region agent log
            System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:76", message = "ShowMainContent entry", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
            // #endregion

            try
            {
                LoginFrame.Visibility = Visibility.Collapsed;
                LoginFrame.Content = null;
                NavView.Visibility = Visibility.Visible;
                NavView.SelectedItem = HomeNavItem;

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:84", message = "Before NavigateToPage Home", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion

                NavigateToPage("Home");

                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:88", message = "ShowMainContent completed", timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
            catch (Exception ex)
            {
                // #region agent log
                System.IO.File.AppendAllText(@"c:\Users\Andrey\source\repos\CheckClock\.cursor\debug.log", System.Text.Json.JsonSerializer.Serialize(new { sessionId = "debug-session", runId = "run1", hypothesisId = "D", location = "MainWindow.xaml.cs:93", message = "Exception in ShowMainContent", data = new { ex = ex.ToString(), message = ex.Message }, timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }) + "\n");
                // #endregion
            }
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
