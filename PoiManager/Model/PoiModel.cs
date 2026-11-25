using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Data.DataStructures.DymHashFile;

namespace PoiManager.Model
{
    public class PoiModel
    {
        private DynamicHashFile<long, PointOfInterest>? _dynamicHashFileID;
        private DynamicHashFile<(double, double), PointOfInterest>? _dynamicHashFileCoordinates;

        private long UniqueID = 0;

        // Vygenerovane / upravene pomocou AI - Kapitola 55 
        public PoiModel(
            double minLat, double minLon, 
            double maxLat, double maxLon,
            int maxDepth = int.MaxValue)
        {

        }

        private const string CsvHeader = "id;name;description;lat;lon;address;created_at;updated_at";

        public void ImportPointsOfInterest(string pathToCSV)
        {
            int lineNumber = 0;
            foreach (var line in File.ReadLines(pathToCSV))
            {
                lineNumber++;
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var fields = ParseCsvLine(line);

                // Hlavicku preskocime
                if (lineNumber == 1 && fields[0].Trim().Equals("id", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (fields.Count != 8)
                {
                    throw new FormatException($"Riadok {lineNumber}: ocakavanych 8 stlpcov, najdenych {fields.Count}.");
                }

                if (string.IsNullOrWhiteSpace(fields[2]))
                {
                    throw new FormatException($"Riadok {lineNumber}: opis bodu je povinný.");
                }

                var poi = new PointOfInterest(
                    id: int.Parse(fields[0], CultureInfo.InvariantCulture),
                    latitude: double.Parse(fields[3], CultureInfo.InvariantCulture),
                    longitude: double.Parse(fields[4], CultureInfo.InvariantCulture),
                    name: fields[1],
                    description: fields[2],
                    address: fields[5].Length == 0 ? null : fields[5],
                    createdAt: DateTime.Parse(fields[6], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                    lastUpdatedAt: DateTime.Parse(fields[7], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));

                WritePOI(poi);

                // Nove POI musia dostat id vacsie ako vsetky importovane
                if (poi.Id >= UniqueID)
                {
                    UniqueID = poi.Id + 1;
                }
            }
        }

        public void ExportPointsOfInterest(string pathToCSV)
        {
            var pois = GetAllPointsOfInterest();

            using var writer = new StreamWriter(pathToCSV);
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

        public LinkedList<PointOfInterest> GetAllPointsOfInterest()
        {
            return FindPointsRange(double.MinValue, double.MinValue, double.MaxValue, double.MaxValue);
        }

        private static string EscapeCsv(string value)
        {
            if (value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) < 0)
            {
                return value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static List<string> ParseCsvLine(string line)
        {
            var fields = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        // Zdvojena uvodzovka vo vnutri pola znamena jednu uvodzovku
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ';')
                {
                    fields.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }

            fields.Add(current.ToString());
            return fields;
        }

        public void CreatePOI(string name, double lat, double lon, string desc, string? addr = null, long? id = null)
        {
            ValidateDescription(desc);

            if (id == null)
            {
                id = UniqueID;
                UniqueID++;
            }
            var poi = new PointOfInterest(id: id.Value, latitude: lat, longitude: lon, name: name,
                                        description: desc, address: addr);

            WritePOI(poi);
        }

        private void WritePOI(PointOfInterest poi)
        {
            throw new NotImplementedException("UpdatePOI method is not implemented yet.");
        }

        public PointOfInterest UpdatePOI(PointOfInterest poi, double lat, double lon, string name, string desc, string? addr = null)
        {
            throw new NotImplementedException("UpdatePOI method is not implemented yet.");
        }

        public PointOfInterest UpdatePOI(PointOfInterest poi, string name, double lat, double lon, string desc, string? addr = null)
        {
            return UpdatePOI(poi, lat, lon, name, desc, addr);
        }

        private static void ValidateDescription(string description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new FormatException("Opis bodu je povinný.");
            }
        }

        public void Delete(LinkedList<PointOfInterest> nodes)
        {
            throw new NotImplementedException("Delete method is not implemented yet.");
        }

        public LinkedList<PointOfInterest> FindPointsAroundCentre(double lat, double lon, double radius)
        {
            // 1. Získame kandidátov v ohraničujúcom štvorci cez už existujúci FindPointsRange
            var candidates = FindPointsRange(lat - radius, lon - radius, lat + radius, lon + radius);

            var result = new LinkedList<PointOfInterest>();
            double radiusSquared = radius * radius;

            // 2. Jemný filter – vyberieme len tie, ktoré reálne ležia v kruhu
            foreach (var poi in candidates)
            {
                double dLon = poi.Longitude - lon;
                double dLat = poi.Latitude - lat;

                if ((dLon * dLon) + (dLat * dLat) <= radiusSquared)
                {
                    result.AddLast(poi);
                }
            }

            return result;
        }

        public LinkedList<PointOfInterest> FindPointsRange(double minLat, double minLon, double maxLat, double maxLon)
        {
            throw new NotImplementedException("FindPointsRange method is not implemented yet.");
        }       
    }
}
