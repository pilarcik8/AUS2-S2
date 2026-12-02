using System;
using System.Collections;
using System.Text;
using Data.DataStructures;
using Data.DataStructures.DymHashFile;

namespace PoiManager.Model
{
    // Vygenerovane / upravene pomocou AI - Kapitola 9
    // Wrapper - umoznuje ulozit PointOfInterest do DynamicHashFile s klucom (long Lat, long Lon)
    public class PoiRecordByCoords : IRecord<(long Lat, long Lon)>
    {
        // Rovnake konstanty ako PoiRecordById - rovnaka binarna velkost zaznamu
        public const int MaxNameChars        = 10;
        public const int MaxDescriptionChars = 12;
        public const int MaxAddressChars     = 50;

        public long     Id          { get; set; }
        public long     SecondId    { get; set; } = -1;
        public long     Latitude    { get; set; }
        public long     Longitude   { get; set; }
        public string   Name        { get; set; } = string.Empty;
        public string   Description { get; set; } = string.Empty;
        public string?  Address     { get; set; }
        public DateTime CreatedAt   { get; set; }
        public DateTime UpdatedAt   { get; set; }

        // IRecord<(long,long)> - kluc su suradnice
        public (long Lat, long Lon) Key => (Latitude, Longitude);

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PoiRecordByCoords() { }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PoiRecordByCoords(PointOfInterest poi)
        {
            Id          = poi.Id;
            Latitude    = poi.Latitude;
            Longitude   = poi.Longitude;
            Name        = poi.Name;
            Description = poi.Description;
            Address     = poi.Address;
            CreatedAt   = poi.CreatedAt;
            UpdatedAt   = poi.LastUpdatedAt;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PointOfInterest ToPointOfInterest()
        {
            return new PointOfInterest(
                id:            Id,
                latitude:      Latitude,
                longitude:     Longitude,
                name:          Name,
                description:   Description,
                address:       Address,
                createdAt:     CreatedAt,
                lastUpdatedAt: UpdatedAt);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public int GetByteSize()
        {
            return sizeof(long)   // Id
                 + sizeof(long)   // optional second POI ID
                 + sizeof(long)   // Latitude * 100000
                 + sizeof(long)   // Longitude * 100000
                 + MaxNameChars        * sizeof(char)
                 + MaxDescriptionChars * sizeof(char)
                 + MaxAddressChars     * sizeof(char)
                 + sizeof(long)   // CreatedAt Ticks
                 + sizeof(long)   // UpdatedAt Ticks
                 + sizeof(byte);  // HasAddress flag
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public byte[] ToBytes()
        {
            byte[] buf = new byte[GetByteSize()];
            int offset = 0;

            Array.Copy(BitConverter.GetBytes(Id), 0, buf, offset, sizeof(long));
            offset += sizeof(long);
            Array.Copy(BitConverter.GetBytes(SecondId), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            Array.Copy(BitConverter.GetBytes(Latitude), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            Array.Copy(BitConverter.GetBytes(Longitude), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            WriteFixedString(buf, ref offset, Name, MaxNameChars);
            WriteFixedString(buf, ref offset, Description, MaxDescriptionChars);
            WriteFixedString(buf, ref offset, Address ?? string.Empty, MaxAddressChars);

            Array.Copy(BitConverter.GetBytes(CreatedAt.Ticks), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            Array.Copy(BitConverter.GetBytes(UpdatedAt.Ticks), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            buf[offset] = Address != null ? (byte)1 : (byte)0;

            return buf;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void FromBytes(byte[] bytes)
        {
            int offset = 0;

            Id        = BitConverter.ToInt64(bytes, offset);  offset += sizeof(long);
            SecondId  = BitConverter.ToInt64(bytes, offset);  offset += sizeof(long);
            Latitude  = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);
            Longitude = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);

            Name        = ReadFixedString(bytes, ref offset, MaxNameChars);
            Description = ReadFixedString(bytes, ref offset, MaxDescriptionChars);
            string addrRaw = ReadFixedString(bytes, ref offset, MaxAddressChars);

            long createdTicks = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);
            long updatedTicks = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);
            bool hasAddress   = bytes[offset] == 1;

            CreatedAt = new DateTime(createdTicks, DateTimeKind.Utc);
            UpdatedAt = new DateTime(updatedTicks, DateTimeKind.Utc);
            Address   = hasAddress ? addrRaw : null;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private static void WriteFixedString(byte[] buf, ref int offset, string value, int maxChars)
        {
            string padded = value.Length > maxChars
                ? value.Substring(0, maxChars)
                : value.PadRight(maxChars);
            byte[] encoded = Encoding.Unicode.GetBytes(padded);
            Array.Copy(encoded, 0, buf, offset, encoded.Length);
            offset += maxChars * sizeof(char);
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        private static string ReadFixedString(byte[] bytes, ref int offset, int maxChars)
        {
            string raw = Encoding.Unicode.GetString(bytes, offset, maxChars * sizeof(char));
            offset += maxChars * sizeof(char);
            return raw.TrimEnd();
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public override string ToString()
            => $"[Súradnicový index: prvé ID={Id}, druhé ID={(SecondId >= 0 ? SecondId : "žiadne")}] " +
               $"({Latitude / 100000d:0.#####},{Longitude / 100000d:0.#####}) " +
               $"'{Name}'";
    }

    // Vygenerovane / upravene pomocou AI - Kapitola 9
    // Konvertor suradnicoveho kluca (long Lat, long Lon) na BitArray
    // Prekladame bity lat a lon pre rovnomerne rozlozenie v trie
    public class CoordsKeyToBitArray : IKeyToBitArray<(long Lat, long Lon)>
    {
        public int KeyBitLength => 128; // 64 bitov lat + 64 bitov lon prekladane

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public BitArray ToBitArray((long Lat, long Lon) key)
        {
            long latBits = key.Lat;
            long lonBits = key.Lon;

            // Prekladame bity lat a lon: lat0,lon0,lat1,lon1,...,lat63,lon63
            BitArray result = new BitArray(128);
            for (int i = 0; i < 64; i++)
            {
                result[i * 2]     = ((latBits >> (63 - i)) & 1L) == 1L;
                result[i * 2 + 1] = ((lonBits >> (63 - i)) & 1L) == 1L;
            }
            return result;
        }
    }
}
