using Microsoft.Web.WebView2.Core;
using System;
using System.Windows;

namespace CareTrackDesktop
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            InitializeWebView();
        }

        private async void InitializeWebView()
        {
            // Initialize the WebView2 environment
            await webView.EnsureCoreWebView2Async();

            // Navigate to your deployed Vue SPA URL
            webView.CoreWebView2.Navigate("https://caretrackkhealth-001-site1.site4future.com/");
        }
    }
}


























//using Microsoft.Web.WebView2.Core;
//using System;
//using System.Windows;

//namespace CareTrackDesktop
//{
//    public partial class MainWindow : Window
//    {
//        private const string SPA_URL = "https://caretrackkhealth-001-site1.site4future.com/";

//        public MainWindow()
//        {
//            InitializeComponent();
//            InitializeWebView();
//        }

//        private async void InitializeWebView()
//        {
//            try
//            {
//                // Initialize WebView2
//                await webView.EnsureCoreWebView2Async();

//                // Subscribe to navigation events
//                webView.NavigationStarting += WebView_NavigationStarting;
//                webView.NavigationCompleted += WebView_NavigationCompleted;

//                // Navigate to your SPA
//                webView.CoreWebView2.Navigate(SPA_URL);
//            }
//            catch (Exception ex)
//            {
//                MessageBox.Show("Error initializing WebView2: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
//            }
//        }

//        private void WebView_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
//        {
//            // Show loading text
//            loadingText.Visibility = Visibility.Visible;
//            webView.Visibility = Visibility.Hidden;
//        }

//        private void WebView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
//        {
//            if (e.IsSuccess)
//            {
//                // Hide loading text and show WebView2
//                loadingText.Visibility = Visibility.Hidden;
//                webView.Visibility = Visibility.Visible;
//            }
//            else
//            {
//                loadingText.Text = $"Failed to load SPA. Error: {e.WebErrorStatus}";
//            }
//        }
//    }
//}




