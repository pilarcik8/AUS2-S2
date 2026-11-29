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
        private const double EarthRadiusMeters = 6_371_000.0;

        public const double AreaMinLat = 47.0;
        public const double AreaMinLon = 16.0;
        public const double AreaMaxLat = 50.0;
        public const double AreaMaxLon = 23.0;

        private readonly PoiModel _model;

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        // blockFactor - zadava pouzivatel pred inicializaciou
        // dataDirectory - adresar pre binarne subory
        public PoiController(int blockFactor, string dataDirectory)
        {
            _model = new PoiModel(blockFactor, dataDirectory);
        }

        public List<PointOfInterest> GetAll() => _model.GetAllPointsOfInterest();

        public List<PointOfInterest> FindAtPosition(string lat1, string lon1, string lat2, string lon2)
        {
            double lat = ParseLatitude(lat1), lon = ParseLongitude(lon1);
            return _model.FindByCoords(lat, lon);
        }

        public List<PointOfInterest> FindAround(string latText, string lonText, string radiusText)
        {
            double lat = ParseLatitude(latText), lon = ParseLongitude(lonText);
            double radius = ParseDouble(radiusText, "Polomer");
            if (radius < 0) throw new FormatException("Polomer nesmie byt zaporny.");
            return _model.GetAllPointsOfInterest().FindAll(p => DistanceMeters(lat, lon, p.Latitude, p.Longitude) <= radius);
        }

        public PointOfInterest Update(PointOfInterest poi, string name, string description, string address)
        {
            return _model.UpdatePOI(poi.Id, name.Trim(), description.Trim(), NullIfEmpty(address));
        }

        public void Delete(PointOfInterest poi) => _model.DeleteById(poi.Id);

        public List<PointOfInterest> FindByName(string lat1, string lon1, string lat2, string lon2, string name)
            => FindAtPosition(lat1, lon1, lat2, lon2).FindAll(p => p.Name.Contains(name, StringComparison.OrdinalIgnoreCase));

        // 1. Vyhladanie POI podla suradnic
        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public List<PointOfInterest> FindByCoords(string latText, string lonText)
        {
            double lat = ParseLatitude(latText);
            double lon = ParseLongitude(lonText);
            return _model.FindByCoords(lat, lon);
        }

        // 2. Vytvorenie noveho POI
        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void Create(string name, string description, string latText, string lonText, string address)
        {
            ValidateName(name);
            ValidateDescription(description);
            double lat = ParseLatitude(latText);
            double lon = ParseLongitude(lonText);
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

        // Vygenerovane / upravene pomocou AI - Kapitola 9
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
                    faker.Random.Double(minLat, maxLat).ToString("R", CultureInfo.InvariantCulture),
                    faker.Random.Double(minLon, maxLon).ToString("R", CultureInfo.InvariantCulture),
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

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public static double DistanceMeters(double lat1, double lon1, double lat2, double lon2)
        {
            double toRad = Math.PI / 180.0;
            double dLat  = (lat2 - lat1) * toRad;
            double dLon  = (lon2 - lon1) * toRad;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                     + Math.Cos(lat1 * toRad) * Math.Cos(lat2 * toRad)
                     * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return 2 * EarthRadiusMeters * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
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

        private static double ParseLatitude(string text)
        {
            double v = ParseDouble(text, "Zemepisna sirka");
            if (v < -90 || v > 90)
                throw new FormatException("Zemepisna sirka musi byt v rozsahu -90 az 90.");
            return v;
        }

        private static double ParseLongitude(string text)
        {
            double v = ParseDouble(text, "Zemepisna dlzka");
            if (v < -180 || v > 180)
                throw new FormatException("Zemepisna dlzka musi byt v rozsahu -180 az 180.");
            return v;
        }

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

        public void Dispose()
        {
            _model?.Dispose();
        }
    }
}
