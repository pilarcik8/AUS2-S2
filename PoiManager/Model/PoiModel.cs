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
        private readonly List<PointOfInterest> _points = new();
        private bool _initialized = false;

        private const string CsvHeader = "id;name;description;lat;lon;created_at;updated_at";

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
                                coordFilePath, blockFactor, new CoordsKeyToBitArray());

            _initialized = true;
            foreach (var record in _hashById.GetAllRecords())
            {
                _points.Add(record.ToPointOfInterest());
                if (record.Id >= _nextId) _nextId = record.Id + 1;
            }
        }


        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vyhladanie POI podla ID
        public PointOfInterest? FindById(long id)
        {
            EnsureInitialized();
            PoiRecordById? rec = _hashById!.Find(id);
            if (rec != null && !_points.Any(p => p.Id == id)) _points.Add(rec.ToPointOfInterest());
            return rec?.ToPointOfInterest();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Koordinatový hash je index pozícií; pri zhode vrátime POI z hlavného hash súboru.
        public List<PointOfInterest> FindByCoords(double lat, double lon)
        {
            EnsureInitialized();
            PoiRecordByCoords? indexRecord = _hashByCoords!.Find((lat, lon));
            if (indexRecord == null) return new List<PointOfInterest>();

            var result = new List<PointOfInterest>(2);
            var first = _hashById!.Find(indexRecord.Id);
            if (first != null) result.Add(first.ToPointOfInterest());
            if (indexRecord.SecondId >= 0)
            {
                var second = _hashById.Find(indexRecord.SecondId);
                if (second != null) result.Add(second.ToPointOfInterest());
            }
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
        // POI sa uklada do hash súboru podľa ID; koordinátový súbor obsahuje index unikátnych pozícií.
        private void WritePOI(PointOfInterest poi)
        {
            EnsureInitialized();

            // Zadanie povoľuje najviac dva POI na jednej pozícii.
            var existing = FindByCoordsDirect(poi.Latitude, poi.Longitude);
            if (existing.Count > 0 && existing[0].SecondId >= 0)
            {
                throw new InvalidOperationException(
                    $"Na pozicii ({poi.Latitude:F5}, {poi.Longitude:F5}) su uz 2 body POI. " +
                    "Na jednej pozicii mozu byt maximalne 2 body POI.");
            }

            // Zapiseme do hash suboru podla ID
            var recById = new PoiRecordById(poi);
            _hashById!.Write(recById);

            // Koordinátový kľúč je unikátny: druhý POI na rovnakej pozícii má vlastný ID záznam,
            // no ďalší indexový záznam nevkladáme.
            if (existing.Count == 0)
                _hashByCoords!.Write(new PoiRecordByCoords(poi));
            else
            {
                _hashByCoords!.Delete((poi.Latitude, poi.Longitude));
                existing[0].SecondId = poi.Id;
                _hashByCoords.Write(existing[0]);
            }
            if (!_points.Any(p => p.Id == poi.Id)) _points.Add(poi);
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
            var remainingAtPosition = _points.Where(p => p.Id != id && p.Latitude == recById.Latitude && p.Longitude == recById.Longitude).ToList();
            _hashByCoords!.Delete((recById.Latitude, recById.Longitude));

            // Aktualizujeme hodnoty
            recById.Name        = name;
            recById.Description = desc;
            recById.Address     = addr;
            recById.UpdatedAt   = DateTime.UtcNow;

            // Zapiseme aktualizovane zaznamy spat do oboch hashov
            _hashById.Write(recById);
            _points.RemoveAll(p => p.Id == id);
            _points.Add(recById.ToPointOfInterest());
            RebuildCoordsIndex(recById.Latitude, recById.Longitude);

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
            _points.RemoveAll(p => p.Id == id);
            RebuildCoordsIndex(recById.Latitude, recById.Longitude);
        }

        private void RebuildCoordsIndex(double lat, double lon)
        {
            var key = (lat, lon);
            if (_hashByCoords!.Find(key) != null) _hashByCoords.Delete(key);
            var remaining = _points.Where(p => p.Latitude == lat && p.Longitude == lon).Take(2).ToList();
            if (remaining.Count == 0) return;
            var index = new PoiRecordByCoords(remaining[0]);
            if (remaining.Count == 2) index.SecondId = remaining[1].Id;
            _hashByCoords.Write(index);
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

                if (fields.Count != 7)
                    throw new FormatException($"Riadok {lineNumber}: ocakavanych 7 stlpcov, najdenych {fields.Count}.");

                long id = long.Parse(fields[0], CultureInfo.InvariantCulture);

                var poi = new PointOfInterest(
                    id:            id,
                    latitude:      double.Parse(fields[3], CultureInfo.InvariantCulture),
                    longitude:     double.Parse(fields[4], CultureInfo.InvariantCulture),
                    name:          fields[1],
                    description:   fields[2],
                    address:       null,
                    createdAt:     DateTime.Parse(fields[5], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    lastUpdatedAt: DateTime.Parse(fields[6], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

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
            return _hashById!.GetAllRecords().Select(r => r.ToPointOfInterest()).ToList();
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
