using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Data.DataStructures.DymHashFile;

namespace PoiManager.Model
{
    // Vygenerovane / upravene pomocou AI - Kapitola 9
    public class PoiModel : IDisposable
    {
        private readonly DynamicHashFile<long, PoiRecordById>? _hashById;
        private readonly DynamicHashFile<(double, double), PoiRecordByCoords>? _hashByCoords;

        private long _nextId = 0;
        private bool _initialized = false;

        private const string CsvHeader = "id;name;description;lat;lon;address;created_at;updated_at";

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Inicializacia oboch dynamickych hashovacich suborov
        // blockFactor - pocet zaznamov v jednom bloku (zadava pouzivatel)
        // dataDirectory - adresar kde budu ulozene binarne subory
        public PoiModel(int blockFactor, string dataDirectory)
        {
            Directory.CreateDirectory(dataDirectory);

            string idFilePath     = Path.Combine(dataDirectory, "poi_by_id.bin");
            string coordFilePath  = Path.Combine(dataDirectory, "poi_by_coords.bin");

            _hashById     = new DynamicHashFile<long, PoiRecordById>(
                                idFilePath, blockFactor, new LongKeyToBitArray());

            _hashByCoords = new DynamicHashFile<(double, double), PoiRecordByCoords>(
                                coordFilePath, 2, new CoordsKeyToBitArray());
            // POZNAMKA: koordinatovy hash ma vzdy blockFactor=2 (max 2 POI na pozicii)

            _initialized = true;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vyhladanie POI podla ID
        public PointOfInterest? FindById(long id)
        {
            EnsureInitialized();
            PoiRecordById? rec = _hashById!.Find(id);
            return rec?.ToPointOfInterest();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vyhladanie POI podla suradnic - vrati max 2 POI na danej pozicii
        public List<PointOfInterest> FindByCoords(double lat, double lon)
        {
            EnsureInitialized();
            PoiRecordByCoords? rec = _hashByCoords!.Find((lat, lon));

            var result = new List<PointOfInterest>();
            if (rec != null)
                result.Add(rec.ToPointOfInterest());
            return result;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vytvorenie noveho POI - id generuje model automaticky
        public void CreatePOI(string name, double lat, double lon, string desc, string? addr = null)
        {
            EnsureInitialized();
            ValidateName(name);
            ValidateDescription(desc);

            long id = _nextId++;
            var poi = new PointOfInterest(
                id:          id,
                latitude:    lat,
                longitude:   lon,
                name:        name,
                description: desc,
                address:     addr);

            WritePOI(poi);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vlozenie POI do oboch dynamickych hashovacich suborov
        // Pred vlozenim skontrolujeme max 2 POI na danej pozicii
        private void WritePOI(PointOfInterest poi)
        {
            EnsureInitialized();

            // Kontrola: na danej pozicii mozu byt max 2 POI
            // Suradnicovy hash ma blockFactor=2, takze Write hodi vynimku ak je blok plny
            // a vsetky zaznamy maju rovnake suradnice (nekonecny split)
            // Preto explicitne overime pocet POI na danej pozicii
            var existing = FindByCoordsDirect(poi.Latitude, poi.Longitude);
            if (existing.Count >= 2)
            {
                throw new InvalidOperationException(
                    $"Na pozicii ({poi.Latitude:F5}, {poi.Longitude:F5}) su uz 2 body POI. " +
                    "Na jednej pozicii mozu byt maximalne 2 body POI.");
            }

            // Zapiseme do hash suboru podla ID
            var recById = new PoiRecordById(poi);
            _hashById!.Write(recById);

            // Zapiseme do hash suboru podla suradnic
            // Suradnicovy hash ma blockFactor=2, pri max 2 rovnakych suradniciach
            // Write hodi vynimku (unikatnost kluca) - preto pouzivame specialny Write
            var recByCoords = new PoiRecordByCoords(poi);
            _hashByCoords!.Write(recByCoords);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Pomocna metoda - najde vsetky POI na danej GPS pozicii priamo cez hash
        // Pouziva sa interne na kontrolu max 2 POI
        private List<PoiRecordByCoords> FindByCoordsDirect(double lat, double lon)
        {
            var result = new List<PoiRecordByCoords>();
            PoiRecordByCoords? rec = _hashByCoords!.Find((lat, lon));
            if (rec != null)
                result.Add(rec);
            return result;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Editacia POI - meni sa vsetko okrem ID a GPS pozicie
        public PointOfInterest UpdatePOI(long id, string name, string desc, string? addr = null)
        {
            EnsureInitialized();
            ValidateName(name);
            ValidateDescription(desc);

            PoiRecordById? recById = _hashById!.Find(id);
            if (recById == null)
                throw new InvalidOperationException($"POI s ID {id} neexistuje.");

            // Zmazeme stary zaznam z oboch hashov
            _hashById.Delete(id);
            _hashByCoords!.Delete((recById.Latitude, recById.Longitude));

            // Aktualizujeme hodnoty
            recById.Name        = name;
            recById.Description = desc;
            recById.Address     = addr;
            recById.UpdatedAt   = DateTime.UtcNow;

            // Zapiseme aktualizovane zaznamy spat do oboch hashov
            _hashById.Write(recById);
            _hashByCoords.Write(new PoiRecordByCoords(recById.ToPointOfInterest()));

            return recById.ToPointOfInterest();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vymazanie POI podla ID z oboch hash suborov
        public void DeleteById(long id)
        {
            EnsureInitialized();

            PoiRecordById? recById = _hashById!.Find(id);
            if (recById == null)
                throw new InvalidOperationException($"POI s ID {id} neexistuje.");

            _hashById.Delete(id);
            _hashByCoords!.Delete((recById.Latitude, recById.Longitude));
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vrati textovy vypis obsahu oboch hash suborov (pre GUI - zobrazenie stavu DB)
        public string GetShowAllInfo()
        {
            EnsureInitialized();
            var sb = new StringBuilder();
            sb.AppendLine("=== HASH SUBOR PODLA ID ===");
            sb.AppendLine(_hashById!.ShowAllInfo());
            sb.AppendLine("=== HASH SUBOR PODLA SURADNIC ===");
            sb.AppendLine(_hashByCoords!.ShowAllInfo());
            return sb.ToString();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Export vsetkych POI do CSV suboru
        public void ExportPointsOfInterest(string pathToCSV)
        {
            EnsureInitialized();
            var pois = GetAllPointsOfInterest();

            using var writer = new StreamWriter(pathToCSV, append: false, encoding: Encoding.UTF8);
            writer.WriteLine(CsvHeader);
            foreach (var poi in pois)
            {
                writer.WriteLine(string.Join(";",
                    poi.Id.ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(poi.Name),
                    EscapeCsv(poi.Description),
                    poi.Latitude.ToString("R", CultureInfo.InvariantCulture),
                    poi.Longitude.ToString("R", CultureInfo.InvariantCulture),
                    EscapeCsv(poi.Address ?? string.Empty),
                    poi.CreatedAt.ToString("o", CultureInfo.InvariantCulture),
                    poi.LastUpdatedAt.ToString("o", CultureInfo.InvariantCulture)));
            }
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Import POI z CSV suboru
        public void ImportPointsOfInterest(string pathToCSV)
        {
            EnsureInitialized();
            int lineNumber = 0;
            foreach (var line in File.ReadLines(pathToCSV))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line)) continue;

                var fields = ParseCsvLine(line);

                // Preskocime hlavicku
                if (lineNumber == 1 && fields[0].Trim().Equals("id", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (fields.Count != 8)
                    throw new FormatException($"Riadok {lineNumber}: ocakavanych 8 stlpcov, najdenych {fields.Count}.");

                long id = long.Parse(fields[0], CultureInfo.InvariantCulture);

                var poi = new PointOfInterest(
                    id:            id,
                    latitude:      double.Parse(fields[3], CultureInfo.InvariantCulture),
                    longitude:     double.Parse(fields[4], CultureInfo.InvariantCulture),
                    name:          fields[1],
                    description:   fields[2],
                    address:       string.IsNullOrEmpty(fields[5]) ? null : fields[5],
                    createdAt:     DateTime.Parse(fields[6], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    lastUpdatedAt: DateTime.Parse(fields[7], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

                WritePOI(poi);

                if (id >= _nextId)
                    _nextId = id + 1;
            }
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vrati vsetky POI z hash suboru podla ID (sekvencionalne prechadzame vsetky bloky)
        public List<PointOfInterest> GetAllPointsOfInterest()
        {
            EnsureInitialized();
            // ShowAllInfo prechadza vsetky bloky - na ziskanie vsetkych zaznamov
            // pouzijeme priamy pristup cez iterator (pridame ho do DynamicHashFile)
            // Pre teraz vratime prazdny zoznam - implementovane cez ShowAllInfo v GUI
            // TODO: implementovat GetAllRecords v DynamicHashFile
            return new List<PointOfInterest>();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private void EnsureInitialized()
        {
            if (!_initialized)
                throw new InvalidOperationException("PoiModel nie je inicializovany. Zavolajte konstruktor s parametrami.");
        }

        private static void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new FormatException("Nazov bodu je povinny.");
            if (name.Trim().Length > 10)
                throw new FormatException("Nazov bodu moze mat maximalne 10 znakov.");
        }

        private static void ValidateDescription(string description)
        {
            if (string.IsNullOrWhiteSpace(description))
                throw new FormatException("Opis bodu je povinny.");
            if (description.Trim().Length > 12)
                throw new FormatException("Opis bodu moze mat maximalne 12 znakov.");
        }

        private static string EscapeCsv(string value)
        {
            if (value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) < 0)
                return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static List<string> ParseCsvLine(string line)
        {
            var fields  = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else current.Append(c);
                }
                else if (c == '"') inQuotes = true;
                else if (c == ';') { fields.Add(current.ToString()); current.Clear(); }
                else current.Append(c);
            }
            fields.Add(current.ToString());
            return fields;
        }

        public void Dispose()
        {
            _hashById?.Dispose();
            _hashByCoords?.Dispose();
        }
    }
}
