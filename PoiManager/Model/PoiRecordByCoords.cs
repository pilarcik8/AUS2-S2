using System;
using System.Collections;
using System.Text;
using Data.DataStructures;
using Data.DataStructures.DymHashFile;

namespace PoiManager.Model
{
    // Súradnicový záznam uchováva kompletné údaje jedného alebo dvoch POI na pozícii.
    public class PoiRecordByCoords : IRecord<(int Lat, int Lon)>
    {
        public const int MaxNameChars = 10;
        public const int MaxDescriptionChars = 12;
        public const int MaxAddressChars = 50;

        public long Id { get; set; }
        public int Latitude { get; set; }
        public int Longitude { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Address { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public bool HasSecondPoi { get; set; }
        public long SecondId { get; set; } = -1;
        public string SecondName { get; set; } = string.Empty;
        public string SecondDescription { get; set; } = string.Empty;
        public string? SecondAddress { get; set; }
        public DateTime SecondCreatedAt { get; set; }
        public DateTime SecondUpdatedAt { get; set; }

        public (int Lat, int Lon) Key => (Latitude, Longitude);

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PoiRecordByCoords() { }

        public PoiRecordByCoords(PointOfInterest poi) => SetFirst(poi);

        public void SetFirst(PointOfInterest poi)
        {
            Id = poi.Id;
            Latitude = poi.Latitude;
            Longitude = poi.Longitude;
            Name = poi.Name;
            Description = poi.Description;
            Address = poi.Address;
            CreatedAt = poi.CreatedAt;
            UpdatedAt = poi.LastUpdatedAt;
        }

        public void SetSecond(PointOfInterest poi)
        {
            if (poi.Latitude != Latitude || poi.Longitude != Longitude)
                throw new InvalidOperationException("Druhý POI musí mať rovnaké súradnice.");
            HasSecondPoi = true;
            SecondId = poi.Id;
            SecondName = poi.Name;
            SecondDescription = poi.Description;
            SecondAddress = poi.Address;
            SecondCreatedAt = poi.CreatedAt;
            SecondUpdatedAt = poi.LastUpdatedAt;
        }

        public void ClearSecond()
        {
            HasSecondPoi = false;
            SecondId = -1;
            SecondName = string.Empty;
            SecondDescription = string.Empty;
            SecondAddress = null;
            SecondCreatedAt = default;
            SecondUpdatedAt = default;
        }

        public PointOfInterest ToFirstPointOfInterest() => new(
            Id, Latitude, Longitude, Name, Description, Address, CreatedAt, UpdatedAt);

        public PointOfInterest ToSecondPointOfInterest()
        {
            if (!HasSecondPoi) throw new InvalidOperationException("Záznam neobsahuje druhý POI.");
            return new PointOfInterest(SecondId, Latitude, Longitude, SecondName, SecondDescription,
                SecondAddress, SecondCreatedAt, SecondUpdatedAt);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public int GetByteSize() =>
            2 * sizeof(long) + // ID prvého a druhého POI
            2 * sizeof(int) + // zemepisná šírka a dĺžka
            2 * MaxNameChars * sizeof(char) +
            2 * MaxDescriptionChars * sizeof(char) +
            2 * MaxAddressChars * sizeof(char) +
            4 * sizeof(long) + // časy vytvorenia a úpravy oboch POI
            2; // príznaky adries

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public byte[] ToBytes()
        {
            byte[] buffer = new byte[GetByteSize()];
            int offset = 0;
            WriteLong(buffer, ref offset, Id);
            WriteInt(buffer, ref offset, Latitude);
            WriteInt(buffer, ref offset, Longitude);
            WriteFixedString(buffer, ref offset, Name, MaxNameChars);
            WriteFixedString(buffer, ref offset, Description, MaxDescriptionChars);
            WriteFixedString(buffer, ref offset, Address ?? string.Empty, MaxAddressChars);
            WriteLong(buffer, ref offset, CreatedAt.Ticks);
            WriteLong(buffer, ref offset, UpdatedAt.Ticks);
            buffer[offset++] = Address != null ? (byte)1 : (byte)0;

            WriteLong(buffer, ref offset, HasSecondPoi ? SecondId : -1);
            WriteFixedString(buffer, ref offset, SecondName, MaxNameChars);
            WriteFixedString(buffer, ref offset, SecondDescription, MaxDescriptionChars);
            WriteFixedString(buffer, ref offset, SecondAddress ?? string.Empty, MaxAddressChars);
            WriteLong(buffer, ref offset, HasSecondPoi ? SecondCreatedAt.Ticks : 0);
            WriteLong(buffer, ref offset, HasSecondPoi ? SecondUpdatedAt.Ticks : 0);
            buffer[offset] = HasSecondPoi && SecondAddress != null ? (byte)1 : (byte)0;
            return buffer;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void FromBytes(byte[] bytes)
        {
            int offset = 0;
            Id = ReadLong(bytes, ref offset);
            Latitude = ReadInt(bytes, ref offset);
            Longitude = ReadInt(bytes, ref offset);
            Name = ReadFixedString(bytes, ref offset, MaxNameChars);
            Description = ReadFixedString(bytes, ref offset, MaxDescriptionChars);
            string address = ReadFixedString(bytes, ref offset, MaxAddressChars);
            CreatedAt = new DateTime(ReadLong(bytes, ref offset), DateTimeKind.Utc);
            UpdatedAt = new DateTime(ReadLong(bytes, ref offset), DateTimeKind.Utc);
            Address = bytes[offset++] == 1 ? address : null;

            SecondId = ReadLong(bytes, ref offset);
            HasSecondPoi = SecondId >= 0;
            SecondName = ReadFixedString(bytes, ref offset, MaxNameChars);
            SecondDescription = ReadFixedString(bytes, ref offset, MaxDescriptionChars);
            string secondAddress = ReadFixedString(bytes, ref offset, MaxAddressChars);
            long secondCreated = ReadLong(bytes, ref offset);
            long secondUpdated = ReadLong(bytes, ref offset);
            bool hasSecondAddress = bytes[offset] == 1;
            SecondAddress = HasSecondPoi && hasSecondAddress ? secondAddress : null;
            SecondCreatedAt = HasSecondPoi ? new DateTime(secondCreated, DateTimeKind.Utc) : default;
            SecondUpdatedAt = HasSecondPoi ? new DateTime(secondUpdated, DateTimeKind.Utc) : default;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private static void WriteLong(byte[] buffer, ref int offset, long value)
        {
            Array.Copy(BitConverter.GetBytes(value), 0, buffer, offset, sizeof(long));
            offset += sizeof(long);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private static long ReadLong(byte[] buffer, ref int offset)
        {
            long value = BitConverter.ToInt64(buffer, offset);
            offset += sizeof(long);
            return value;
        }

    private static void WriteInt(byte[] buffer, ref int offset, int value)
    {
        Array.Copy(BitConverter.GetBytes(value), 0, buffer, offset, sizeof(int));
        offset += sizeof(int);
    }

    private static int ReadInt(byte[] buffer, ref int offset)
    {
        int value = BitConverter.ToInt32(buffer, offset);
        offset += sizeof(int);
        return value;
    }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private static void WriteFixedString(byte[] buffer, ref int offset, string value, int maxChars)
        {
            string padded = value.Length > maxChars ? value[..maxChars] : value.PadRight(maxChars);
            byte[] encoded = Encoding.Unicode.GetBytes(padded);
            Array.Copy(encoded, 0, buffer, offset, encoded.Length);
            offset += maxChars * sizeof(char);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private static string ReadFixedString(byte[] buffer, ref int offset, int maxChars)
        {
            string value = Encoding.Unicode.GetString(buffer, offset, maxChars * sizeof(char));
            offset += maxChars * sizeof(char);
            return value.TrimEnd();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public override string ToString()
        {
            string first = string.Join(";", Id.ToString(System.Globalization.CultureInfo.InvariantCulture), Name,
                Description, (Latitude / 100000d).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture),
                (Longitude / 100000d).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture),
                Address ?? string.Empty, CreatedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
                UpdatedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            if (!HasSecondPoi) return first;

            string second = string.Join(";", SecondId.ToString(System.Globalization.CultureInfo.InvariantCulture), SecondName,
                SecondDescription, (Latitude / 100000d).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture),
                (Longitude / 100000d).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture),
                SecondAddress ?? string.Empty, SecondCreatedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
                SecondUpdatedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            return first + Environment.NewLine + "    " + second;
        }
    }

    public class CoordsKeyToBitArray : IKeyToBitArray<(int Lat, int Lon)>
    {
        public int KeyBitLength => 64;

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public BitArray ToBitArray((int Lat, int Lon) key)
        {
            BitArray result = new(64);
            for (int i = 0; i < 32; i++)
            {
                result[i * 2] = ((key.Lat >> (31 - i)) & 1) == 1;
                result[i * 2 + 1] = ((key.Lon >> (31 - i)) & 1) == 1;
            }
            return result;
        }
    }
}
