using System.IO;
using System.Windows;

namespace GUI
{
    public partial class BlockCountSelectionWindow : Window
    {
        public int BlockFactor { get; private set; } = 4;
        public bool CreateNewDatabase { get; private set; } = true;

        public BlockCountSelectionWindow()
        {
            InitializeComponent();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 28
        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(BlockFactorBox.Text.Trim(), out int value) || value < 1)
            {
                ValidationText.Text = "Block factor musí byť celé číslo väčšie ako 0.";
                BlockFactorBox.Focus();
                BlockFactorBox.SelectAll();
                return;
            }

            string dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PoiManager");
            string[] fileNames =
            {
                "poi_by_id.bin", "poi_by_id.bin.meta",
                "poi_by_coords.bin", "poi_by_coords.bin.meta"
            };

            CreateNewDatabase = NewDatabaseRadio.IsChecked == true;
            if (CreateNewDatabase)
            {
                foreach (string fileName in fileNames)
                {
                    string path = Path.Combine(dataDirectory, fileName);
                    if (File.Exists(path))
                        File.Delete(path);
                }
            }
            else
            {
                foreach (string fileName in fileNames)
                {
                    if (!File.Exists(Path.Combine(dataDirectory, fileName)))
                    {
                        ValidationText.Text = $"Chýba súbor databázy: {fileName}";
                        return;
                    }
                }
            }

            BlockFactor = value;
            DialogResult = true;
        }
    }
}
