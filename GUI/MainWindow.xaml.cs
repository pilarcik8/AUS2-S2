using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PoiManager.Model;
using PoiManager.Controller;
using Microsoft.Win32;

namespace GUI
{
    // Vygenerovane / upravene pomocou AI - Kapitola 67
    // View - iba zbiera vstupy, vola controller a zobrazuje vysledky
    public partial class MainWindow : Window
    {
        private readonly PoiController _controller;
        private readonly ObservableCollection<PointOfInterest> _results = new();
        private PointOfInterest? _editTarget;

        public MainWindow(int blockFactor, string dataDirectory)
        {
            InitializeComponent();

            _controller = new PoiController(blockFactor, dataDirectory);
            TreeTypeText.Text = $"Block factor: {blockFactor}";
            Title = $"POI Manage";
            ResultsGrid.ItemsSource = _results;
            SetStatus($"Nová evidencia.");
        }

        public MainWindow(int blockFactor) : this(blockFactor,
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PoiManager")) { }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void ShowResults(IEnumerable<PointOfInterest> pois, string header)
        {
            _results.Clear();
            foreach (var poi in pois)
            {
                _results.Add(poi);
            }
            ResultsHeader.Text = $"{header} - počet: {_results.Count}";
            SetStatus($"{header}: nájdených {_results.Count} bodov.");
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void ClearResults()
        {
            _results.Clear();
            ResultsHeader.Text = "Výsledky";
            ClearEditForm();
        }

        private void SetStatus(string text)
        {
            StatusText.Text = $"[{DateTime.Now:HH:mm:ss}] {text}";
        }

        // Chyby z controllera (zly vstup, chyba suboru) zobrazime pouzivatelovi
        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Chyba", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void OperationTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Udalost bubla aj z vnorenych ovladacich prvkov
            if (e.OriginalSource != OperationTabs)
            {
                return;
            }

            // Editovat / mazat sa da len z vysledkov vyhladavania v danej zalozke
            if (OperationTabs.SelectedIndex is 3 or 5)
            {
                ClearResults();
            }
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void ResultsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OperationTabs.SelectedIndex != 3)
            {
                return;
            }

            if (ResultsGrid.SelectedItem is not PointOfInterest poi)
            {
                ClearEditForm();
                return;
            }

            _editTarget = poi;
            EditSelectedText.Text = $"Editujete bod ID {poi.Id}.";
            EditNameBox.Text = poi.Name;
            EditDescBox.Text = poi.Description;
            EditPositionText.Text = $"{poi.Latitude:F5}, {poi.Longitude:F5}";
            EditAddrBox.Text = poi.Address ?? string.Empty;
            EditForm.IsEnabled = true;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void ClearEditForm()
        {
            _editTarget = null;
            EditSelectedText.Text = "Vyberte bod v tabuľke výsledkov.";
            EditNameBox.Text = EditDescBox.Text = EditAddrBox.Text = string.Empty;
            EditPositionText.Text = string.Empty;
            EditForm.IsEnabled = false;
        }

        // ---- Panel nastroje ----
        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void Import_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "CSV súbory (*.csv)|*.csv|Všetky súbory (*.*)|*.*" };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            Run(() =>
            {
                _controller.Import(dialog.FileName);
                SetStatus($"Body boli importované z {dialog.FileName}.");
            });
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog { Filter = "CSV súbory (*.csv)|*.csv", FileName = "poi.csv" };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            Run(() =>
            {
                _controller.Export(dialog.FileName);
                SetStatus($"Exportované do {dialog.FileName}.");
            });
        }
        private void Generate_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new GenerateDataWindow { Owner = this };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            Run(() =>
            {
                PoiController.GenerateTestData(
                    dialog.OutputPath,
                    dialog.RecordCount,
                    dialog.MinLatitude,
                    dialog.MinLongitude,
                    dialog.MaxLatitude,
                    dialog.MaxLongitude);
                SetStatus($"Vygenerovaných {dialog.RecordCount} záznamov do {dialog.OutputPath}.");
            });
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void ShowAll_Click(object sender, RoutedEventArgs e)
        {
            Run(() => new DatabaseContentsWindow(_controller) { Owner = this }.ShowDialog());
        }

        // ---- 1. Vyhladanie v hraniciach ----
        // Vygenerovane / upravene pomocou AI - Kapitola 67

        private void FindAtPosition_Click(object sender, RoutedEventArgs e)
        {
            Run(() => ShowResults(
                _controller.FindAtPosition(PosLat1Box.Text, PosLon1Box.Text, "", ""),
                "Body na pozícii"));
        }

        private void FindById_Click(object sender, RoutedEventArgs e)
        {
            Run(() =>
            {
                var poi = _controller.FindById(FindByIdBox.Text);
                ShowResults(poi is null ? Array.Empty<PointOfInterest>() : new[] { poi }, "Výsledok vyhľadávania podľa ID");
            });
        }

        // ---- 2. Vyhladanie v okoli ----
        // Vygenerovane / upravene pomocou AI - Kapitola 67

        private void FindAround_Click(object sender, RoutedEventArgs e)
        {
            Run(() => ShowResults(
                _controller.FindAround(AroundLatBox.Text, AroundLonBox.Text, AroundRadiusBox.Text),
                "Body v okolí"));
        }

        // ---- 3. Novy bod ----
        // Vygenerovane / upravene pomocou AI - Kapitola 67

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            Run(() =>
            {
                _controller.Create(CreateNameBox.Text, CreateDescBox.Text, CreateLatBox.Text, CreateLonBox.Text,
                    CreateAddrBox.Text);
                CreateNameBox.Text = CreateDescBox.Text = CreateLatBox.Text = CreateLonBox.Text = CreateAddrBox.Text =
                    string.Empty;
                SetStatus("Bod bol vytvorený.");
            });
        }

        // ---- 4. Editacia ----
        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void EditSearch_Click(object sender, RoutedEventArgs e)
        {
            Run(() =>
            {
                ClearEditForm();
                ShowResults(
                    _controller.FindByCoords(EditSearchLatBox.Text, EditSearchLonBox.Text),
                    "Body na editáciu");
            });
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void EditSave_Click(object sender, RoutedEventArgs e)
        {
            if (_editTarget == null)
            {
                return;
            }

            Run(() =>
            {
                var updatedPoi = _controller.Update(_editTarget, EditNameBox.Text, EditDescBox.Text,
                    EditAddrBox.Text);
                for (var index = 0; index < _results.Count; index++)
                {
                    if (_results[index].Id == updatedPoi.Id)
                    {
                        _results[index] = updatedPoi;
                        ResultsGrid.SelectedItem = updatedPoi;
                        break;
                    }
                }
                SetStatus($"Bod ID {updatedPoi.Id} bol upravený.");
            });
        }

        // ---- 6. Vyradenie ----
        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void DeleteSearch_Click(object sender, RoutedEventArgs e)
        {
            Run(() => ShowResults(
                _controller.FindAround(DeleteLatBox.Text, DeleteLonBox.Text, DeleteRadiusBox.Text),
                "Body na vyradenie"));
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 67
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (ResultsGrid.SelectedItem is not PointOfInterest poi)
            {
                MessageBox.Show(this, "Najprv vyberte bod v tabuľke.", "Vyradenie", MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var answer = MessageBox.Show(this, $"Naozaj vymazať bod ID {poi.Id} '{poi.Name}'?", "Vyradenie",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            Run(() =>
            {
                _controller.Delete(poi);
                _results.Remove(poi);
                ResultsHeader.Text = $"Body na vyradenie - počet: {_results.Count}";
                SetStatus($"Bod ID {poi.Id} bol vymazaný.");
            });
        }

        protected override void OnClosed(EventArgs e)
        {
            _controller.Dispose();
            base.OnClosed(e);
        }
    }
}
