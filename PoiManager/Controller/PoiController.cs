using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Bogus;
using PoiManager.Model;

namespace PoiManager.Controller
{
    // Vygenerovane / upravene pomocou AI - Kapitola 9
    // Controller - spracuje vstupy z view (texty z formularov), zvaliduje ich a zavola PoiModel
    public class PoiController : IDisposable
    {
        public const double AreaMinLat = 47.0;
        public const double AreaMinLon = 16.0;
        public const double AreaMaxLat = 50.0;
        public const double AreaMaxLon = 23.0;

        private readonly PoiModel _model;

        // Vygenerovane / upravene pomocou AI - Kapitola 9

        public PoiController(int blockFactor, string dataDirectory)
        {
            _model = new PoiModel(blockFactor, dataDirectory);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 16
        public List<PointOfInterest> FindAtPosition(string lat1, string lon1, string lat2, string lon2)
        {
            long lat = ParseLatitude(lat1), lon = ParseLongitude(lon1);
            return _model.FindByCoords(lat, lon);
        }

        public PointOfInterest Update(PointOfInterest poi, string name, string description, string address)
        {
            return _model.UpdatePOI(poi.Id, name.Trim(), description.Trim(), NullIfEmpty(address));
        }

        public void Delete(long id) 
        {
            _model.DeleteById(id);
        }

        // 1. Vyhladanie POI podla suradnic
        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16
        public List<PointOfInterest> FindByCoords(string latText, string lonText)
        {
            long lat = ParseLatitude(latText);
            long lon = ParseLongitude(lonText);
            return _model.FindByCoords(lat, lon);
        }

        // 2. Vytvorenie noveho POI
        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16
        public void Create(string name, string description, string latText, string lonText, string address)
        {
            ValidateName(name);
            ValidateDescription(description);
            long lat = ParseLatitude(latText);
            long lon = ParseLongitude(lonText);
            _model.CreatePOI(name.Trim(), lat, lon, description.Trim(), NullIfEmpty(address));
        }

        // 3. Editacia POI - meni sa vsetko okrem ID a GPS
        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PointOfInterest Update(long id, string name, string description, string address)
        {
            ValidateName(name);
            ValidateDescription(description);
            return _model.UpdatePOI(id, name.Trim(), description.Trim(), NullIfEmpty(address));
        }

        // 4. Vyhladanie POI podla ID
        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PointOfInterest? FindById(string idText)
        {
            long id = ParseLong(idText, "ID");
            return _model.FindById(id);
        }

        // 5. Vyradenie POI podla ID
        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void Delete(string idText)
        {
            long id = ParseLong(idText, "ID");
            _model.DeleteById(id);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // Vrati textovy vypis obsahu oboch hash suborov pre GUI
        public string GetShowAllInfo()
        {
            return _model.GetShowAllInfo();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void Import(string path)
        {
            _model.ImportPointsOfInterest(path);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void Export(string path)
        {
            _model.ExportPointsOfInterest(path);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 16
        // Generator testovacich dat - vytvori CSV subor s nahodnymi POI
        public static void GenerateTestData(
            string path,
            int count,
            double minLat = AreaMinLat,
            double minLon = AreaMinLon,
            double maxLat = AreaMaxLat,
            double maxLon = AreaMaxLon)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Cesta k suboru je povinna.", nameof(path));
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), "Pocet zaznamov musi byt vacsi ako 0.");

            var faker = new Faker();
            using var writer = new StreamWriter(path);
            writer.WriteLine("id;name;description;lat;lon;created_at;updated_at");

            for (int id = 0; id < count; id++)
            {
                var createdAt = faker.Date.Between(DateTime.UtcNow.AddYears(-5), DateTime.UtcNow);
                var updatedAt = faker.Date.Between(createdAt, DateTime.UtcNow);
                // Name max 10 znakov, Description max 12 znakov
                string name = LimitGeneratedText(faker.Address.City(), 10, "POI");
                string desc = LimitGeneratedText(faker.Lorem.Word(), 12, "Opis");
                string address = id % 5 == 0 ? string.Empty : faker.Address.StreetAddress();

                writer.WriteLine(string.Join(";",
                    id.ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(name),
                    EscapeCsv(desc),
                    FormatCoordinate(faker.Random.Double(minLat, maxLat)),
                    FormatCoordinate(faker.Random.Double(minLon, maxLon)),
                    createdAt.ToString("o", CultureInfo.InvariantCulture),
                    updatedAt.ToString("o", CultureInfo.InvariantCulture)));
            }
        }

        private static string LimitGeneratedText(string value, int maxLength, string fallback)
        {
            string normalized = value.Trim();
            if (normalized.Length > maxLength)
                normalized = normalized[..maxLength].TrimEnd();
            return string.IsNullOrWhiteSpace(normalized) ? fallback : normalized;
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

        private static string? NullIfEmpty(string text)
            => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        // Vygenerovane / upravene pomocou AI - Kapitola 16
        private static long ParseLatitude(string text)
        {
            double v = ParseDouble(text, "Zemepisna sirka");
            if (v < -90 || v > 90)
                throw new FormatException("Zemepisna sirka musi byt v rozsahu -90 az 90.");
            return ScaleCoordinate(v);
        }


        private static long ParseLongitude(string text)
        {
            double v = ParseDouble(text, "Zemepisna dlzka");
            if (v < -180 || v > 180)
                throw new FormatException("Zemepisna dlzka musi byt v rozsahu -180 az 180.");
            return ScaleCoordinate(v);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 16
        private static long ScaleCoordinate(double value)
            => checked((long)Math.Round(value * 100000d, 0, MidpointRounding.AwayFromZero));

        // Vygenerovane / upravene pomocou AI - Kapitola 16
        private static string FormatCoordinate(double value)
            => value.ToString("0.#####", CultureInfo.InvariantCulture);

        private static long ParseLong(string text, string fieldName)
        {
            string normalized = text.Trim();
            if (!long.TryParse(normalized, out long value))
                throw new FormatException($"{fieldName}: '{text}' nie je platne cele cislo.");
            return value;
        }

        private static double ParseDouble(string text, string fieldName)
        {
            string normalized = text.Trim().Replace(',', '.');
            if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                throw new FormatException($"{fieldName}: '{text}' nie je platne cislo.");
            return value;
        }

        private static string EscapeCsv(string value)
        {
            if (value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) < 0)
                return value;
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 28
        public void SaveDatabase()
        {
            _model.SaveDatabase();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9, 28
        public void Dispose()
        {
            _model.Dispose();
        }
    }
}
