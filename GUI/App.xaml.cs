using System.Configuration;
using System.Data;
using System.Windows;

namespace GUI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        // Vygenerovane / upravene pomocou AI - Kapitatila 69, 28
        private void App_Startup(object sender, StartupEventArgs e)
        {
            // Kym je otvoreny dialog, aplikacia sa nesmie ukoncit po zatvoreni posledneho okna
            var selection = new BlockCountSelectionWindow();
            if (selection.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            var dataDirectory = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PoiManager");
            var mainWindow = new MainWindow(selection.BlockFactor, dataDirectory);
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            mainWindow.Show();
        }
    }

}
