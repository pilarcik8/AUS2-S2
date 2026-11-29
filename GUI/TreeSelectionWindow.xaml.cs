using System.Windows;

namespace GUI
{
    // Dialog pri spusteni - pouzivatel zvoli block factor hash suboru.
    // Vygenerovane / upravene pomocou AI - Kapitola 69
    public partial class TreeSelectionWindow : Window
    {
        public int BlockFactor { get; private set; } = 4;

        public TreeSelectionWindow()
        {
            InitializeComponent();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 69
        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(BlockFactorBox.Text.Trim(), out int value) || value < 1)
            {
                ValidationText.Text = "Block factor musí byť celé číslo väčšie ako 0.";
                BlockFactorBox.Focus();
                BlockFactorBox.SelectAll();
                return;
            }

            BlockFactor = value;

            DialogResult = true;
        }
    }
}
