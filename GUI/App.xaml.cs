using System.Configuration;
using System.Data;
using System.IO;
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

            try
            {
                var dataDirectory = GetDatabaseDirectory();
                var mainWindow = new MainWindow(selection.BlockFactor, dataDirectory);
                MainWindow = mainWindow;
                ShutdownMode = ShutdownMode.OnMainWindowClose;
                mainWindow.Show();
            }
            catch (InvalidDataException exception)
            {
                MessageBox.Show(
                    exception.Message,
                    "Databáza sa nedá načítať",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
            }
            catch (IOException exception)
            {
                MessageBox.Show(
                    $"Databázové súbory sa nedajú otvoriť: {exception.Message}",
                    "Chyba databázy",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
            }
        }

        public static string GetDatabaseDirectory()
        {
            string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string dataDirectory = System.IO.Path.GetFullPath(
                System.IO.Path.Combine(documentsPath, "Database"));
            System.IO.Directory.CreateDirectory(dataDirectory);
            return dataDirectory;
        }

    }
}
