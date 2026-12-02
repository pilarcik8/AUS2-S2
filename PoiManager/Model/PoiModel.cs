using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Data.DataStructures.DymHashFile;

namespace PoiManager.Model
{
    // Vygenerovane / upravene pomocou AI - Kapitola 9, 16
    public class PoiModel : IDisposable
    {
        private readonly DynamicHashFile<long, PoiRecordById>? _hashById;
        private readonly DynamicHashFile<(long, long), PoiRecordByCoords>? _hashByCoords;

        private long _nextId = 0;
        private const string CsvHeader = "id;name;description;lat;lon;created_at;updated_at";

        
        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16, 55
        public PoiModel(int blockFactor, string dataDirectory)
        {
            Directory.CreateDirectory(dataDirectory);

            string idFilePath     = Path.Combine(dataDirectory, "poi_by_id.bin");
            string coordFilePath  = Path.Combine(dataDirectory, "poi_by_coords.bin");

            _hashById     = new DynamicHashFile<long, PoiRecordById>(
                                idFilePath, blockFactor, new LongKeyToBitArray());

            _hashByCoords = new DynamicHashFile<(long, long), PoiRecordByCoords>(
                                coordFilePath, blockFactor, new CoordsKeyToBitArray());

            // Po reštarte pokračujeme za najvyšším existujúcim ID, aby sa ID neopakovali.
            long maxId = _hashById.GetAllRecords()
                .Select(record => record.Key)
                .DefaultIfEmpty(-1)
                .Max();
            _nextId = maxId + 1;
        }


        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PointOfInterest? FindById(long id)
        {
            PoiRecordById? rec = _hashById!.Find(id);
            return rec?.ToPointOfInterest();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16
        public List<PointOfInterest> FindByCoords(long lat, long lon)
        {            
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

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16, 55
        public void CreatePOI(string name, long lat, long lon, string desc, string? addr = null)
        {
            ValidateName(name);
            ValidateDescription(desc);

            long id = _nextId++;
            var poi = new PointOfInterest(
                id:          id,
                latitude:    lat,
                longitude:   lon,
                name:        name,
                description: desc,
                    address:     addr,
                    createdAt:   DateTime.Now,
                    lastUpdatedAt: DateTime.Now);

            WritePOI(poi);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private void WritePOI(PointOfInterest poi)
        {         
            // Zadanie povoľuje najviac dva POI na jednej pozícii.
            var existing = FindByCoordsDirect(poi.Latitude, poi.Longitude);
            if (existing.Count > 0 && existing[0].SecondId >= 0)
            {
                throw new InvalidOperationException(
                    $"Na pozicii ({FormatCoordinate(poi.Latitude)}, {FormatCoordinate(poi.Longitude)}) su uz 2 body POI. " +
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
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16
        private List<PoiRecordByCoords> FindByCoordsDirect(long lat, long lon)
        {
            var result = new List<PoiRecordByCoords>();
            PoiRecordByCoords? rec = _hashByCoords!.Find((lat, lon));
            if (rec != null)
                result.Add(rec);
            return result;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 18, 20
        public PointOfInterest UpdatePOI(long id, string name, string desc, string? addr = null)
        {
            ValidateName(name);
            ValidateDescription(desc);

            PoiRecordById? recById = _hashById!.Find(id);
            if (recById == null)
                throw new InvalidOperationException($"POI s ID {id} neexistuje.");

            recById.Name        = name;
            recById.Description = desc;
            recById.Address     = addr;
            recById.UpdatedAt   = DateTime.UtcNow;

            _hashById!.Update(recById);

            return recById.ToPointOfInterest();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 17
        public void DeleteById(long id)
        {
            // Kontrola spravnosti appky
            PoiRecordById? recById = _hashById!.Find(id);

            if (recById == null)
                throw new InvalidOperationException($"POI s ID {id} neexistuje.");

            PoiRecordByCoords? coordinateRecord =
                _hashByCoords!.Find((recById.Latitude, recById.Longitude));

            if (coordinateRecord == null)
            {
                throw new InvalidOperationException(
                    $"FATAL ERROR: POI s ID {id} existuje v hash súbore podľa ID, " +
                    "ale chýba v hash súbore podľa súradníc.");
            }

            bool isFirst = coordinateRecord.Id == id;
            bool isSecond = coordinateRecord.SecondId == id;

            if (!isFirst && !isSecond)
            {
                throw new InvalidOperationException(
                    $"FATAL ERROR: POI s ID {id} má v hash súbore podľa ID súradnice " +
                    $"({recById.Latitude}, {recById.Longitude}), ale koordinátový index " +
                    "na týchto súradniciach obsahuje iné ID.");
            }

            // Najprv odstránime záznam z hash súboru podľa ID.
            _hashById.Delete(id);

            if (isFirst && coordinateRecord.SecondId >= 0)
            {
                // Druhý POI sa stane prvým.
                coordinateRecord.Id = coordinateRecord.SecondId;
                coordinateRecord.SecondId = -1;

                _hashByCoords.Delete(coordinateRecord.Key);
                _hashByCoords.Write(coordinateRecord);
            }
            else if (isSecond)
            {
                // Na pozícii zostáva iba prvý POI.
                coordinateRecord.SecondId = -1;

                _hashByCoords.Delete(coordinateRecord.Key);
                _hashByCoords.Write(coordinateRecord);
            }
            else
            {
                // Na pozícii neostal žiadny POI.
                _hashByCoords.Delete(coordinateRecord.Key);
            }
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vrati textovy vypis obsahu oboch hash suborov (pre GUI - zobrazenie stavu DB)
        public string GetShowAllInfo()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== HASH SUBOR PODLA ID ===");
            sb.AppendLine(_hashById!.ShowAllInfo());
            sb.AppendLine("=== HASH SUBOR PODLA SURADNIC ===");
            sb.AppendLine(_hashByCoords!.ShowAllInfo());

            sb.AppendLine("=== KOMPLETNE POI PODLA SURADNIC ===");
            foreach (PoiRecordByCoords coordinateRecord in _hashByCoords.GetAllRecords())
            {
                sb.AppendLine($"Súradnice: {FormatCoordinate(coordinateRecord.Latitude)}, " +
                              $"{FormatCoordinate(coordinateRecord.Longitude)}");

                PoiRecordById? first = _hashById.Find(coordinateRecord.Id);
                if (first != null)
                {
                    sb.AppendLine("  Prvý POI:");
                    sb.AppendLine(FormatPoiRecord(first));
                }

                if (coordinateRecord.SecondId >= 0)
                {
                    PoiRecordById? second = _hashById.Find(coordinateRecord.SecondId);
                    if (second != null)
                    {
                        sb.AppendLine("  Druhý POI:");
                        sb.AppendLine(FormatPoiRecord(second));
                    }
                }
            }

            return sb.ToString();
        }

        private static string FormatPoiRecord(PoiRecordById record)
        {
            return
                $"    ID: {record.Id}\n" +
                $"    Meno: {record.Name}\n" +
                $"    Opis: {record.Description}\n" +
                $"    Zemepisná šírka: {FormatCoordinate(record.Latitude)}\n" +
                $"    Zemepisná dĺžka: {FormatCoordinate(record.Longitude)}\n" +
                $"    Adresa: {record.Address ?? "žiadna"}\n" +
                $"    Vytvorené: {record.CreatedAt:O}\n" +
                $"    Upravené: {record.UpdatedAt:O}";
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16, 66
        // Export vsetkych POI do CSV suboru
        public void ExportPointsOfInterest(string pathToCSV)
        {
            var pois = GetAllPointsOfInterest();

            using var writer = new StreamWriter(pathToCSV, append: false, encoding: Encoding.UTF8);
            writer.WriteLine(CsvHeader);
            foreach (var poi in pois)
            {
                writer.WriteLine(string.Join(";",
                    poi.Id.ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(poi.Name),
                    EscapeCsv(poi.Description),
                    FormatCoordinate(poi.Latitude),
                    FormatCoordinate(poi.Longitude),
                    poi.CreatedAt.ToString("o", CultureInfo.InvariantCulture),
                    poi.LastUpdatedAt.ToString("o", CultureInfo.InvariantCulture)));
            }
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16, 66
        // Import POI z CSV suboru
        public void ImportPointsOfInterest(string pathToCSV)
        {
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
                    latitude:      ParseCoordinate(fields[3]),
                    longitude:     ParseCoordinate(fields[4]),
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

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16, 67
        // Vrati vsetky POI z hash suboru podla ID (sekvencionalne prechadzame vsetky bloky)
        public List<PointOfInterest> GetAllPointsOfInterest()
        {
            return _hashById!.GetAllRecords().Select(r => r.ToPointOfInterest()).ToList();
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

        // Vygenerovane / upravene pomocou AI - Kapitola 16
        private static long ParseCoordinate(string text)
        {
            double value = double.Parse(text, CultureInfo.InvariantCulture);
            return checked((long)Math.Round(value * 100000d, 0, MidpointRounding.AwayFromZero));
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 16
        private static string FormatCoordinate(long value)
        {
            return (value / 100000d).ToString("0.#####", CultureInfo.InvariantCulture);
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

        // Vygenerovane / upravene pomocou AI - Kapitola 28
        public void SaveDatabase()
        {
            _hashById!.SaveStateToDisk();
            _hashByCoords!.SaveStateToDisk();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 28
        public void Dispose()
        {
            _hashById?.Dispose();
            _hashByCoords?.Dispose();
        }
    }
}
