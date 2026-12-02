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

        private void LoadContents()
        {
            const string coordsHeader = "=== HASH SUBOR PODLA SURADNIC ===";
            string contents = _controller.GetShowAllInfo();
            int coordsStart = contents.IndexOf(coordsHeader, StringComparison.Ordinal);

            if (coordsStart >= 0)
            {
                IdContentsText.Text = contents[..coordsStart].TrimEnd();
                CoordsContentsText.Text = contents[coordsStart..].TrimStart();
            }
            else
            {
                IdContentsText.Text = contents;
                CoordsContentsText.Clear();
            }

            IdContentsText.ScrollToHome();
            CoordsContentsText.ScrollToHome();
            SummaryText.Text = $"Diagnostický výpis binárnych súborov • {DateTime.Now:dd.MM.yyyy HH:mm:ss}";
        }
    }
}
