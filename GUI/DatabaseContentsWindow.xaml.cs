using System.Windows;
using PoiManager.Controller;

namespace GUI
{
    public partial class DatabaseContentsWindow : Window
    {
        private readonly PoiController _controller;

        public DatabaseContentsWindow(PoiController controller)
        {
            InitializeComponent();
            _controller = controller;
            LoadContents();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadContents();

        private void LoadContents()
        {
            ContentsText.Text = _controller.GetShowAllInfo();
            ContentsText.ScrollToHome();
            SummaryText.Text = $"Diagnostický výpis binárnych súborov • {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
        }
    }
}
