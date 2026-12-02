using System;
using System.Collections;
using System.Text;
using Data.DataStructures;
using Data.DataStructures.DymHashFile;

namespace PoiManager.Model
{
    // Vygenerovane / upravene pomocou AI - Kapitola 9
    // Wrapper - umoznuje ulozit PointOfInterest do DynamicHashFile s klucom long (ID)
    public class PoiRecordById : IRecord<long>
    {
        // Maximalny pocet znakov pre Name a Description (pevna dlzka v bajtoch)
        public const int MaxNameChars        = 10;
        public const int MaxDescriptionChars = 12;
        public const int MaxAddressChars     = 50;

        // Pocet bajtov na disk:
        // long Id         = 8
        // long Lat * 100000 = 8
        // long Lon * 100000 = 8
        // Name            = MaxNameChars * 2         (UTF-16)
        // Description     = MaxDescriptionChars * 2  (UTF-16)
        // Address         = MaxAddressChars * 2      (UTF-16)
        // long CreatedAt  = 8  (Ticks)
        // long UpdatedAt  = 8  (Ticks)
        // byte HasAddress = 1
        // ---------------------
        // Total = 8+8+8 + 20+24+100 + 8+8+1 = 185 bajtov

        public long     Id          { get; set; }
        public long     Latitude    { get; set; }
        public long     Longitude   { get; set; }
        public string   Name        { get; set; } = string.Empty;
        public string   Description { get; set; } = string.Empty;
        public string?  Address     { get; set; }
        public DateTime CreatedAt   { get; set; }
        public DateTime UpdatedAt   { get; set; }

        // IRecord<long> - kluc je ID
        public long Key => Id;

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PoiRecordById() { }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public PoiRecordById(PointOfInterest poi)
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
                 + sizeof(long)   // Latitude * 100000
                 + sizeof(long)   // Longitude * 100000
                 + MaxNameChars        * sizeof(char) // Name UTF-16
                 + MaxDescriptionChars * sizeof(char) // Description UTF-16
                 + MaxAddressChars     * sizeof(char) // Address UTF-16
                 + sizeof(long)   // CreatedAt Ticks
                 + sizeof(long)   // UpdatedAt Ticks
                 + sizeof(byte);  // HasAddress flag
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public byte[] ToBytes()
        {
            byte[] buf = new byte[GetByteSize()];
            int offset = 0;

            // Id
            Array.Copy(BitConverter.GetBytes(Id), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            // Latitude
            Array.Copy(BitConverter.GetBytes(Latitude), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            // Longitude
            Array.Copy(BitConverter.GetBytes(Longitude), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            // Name (pevna dlzka)
            WriteFixedString(buf, ref offset, Name, MaxNameChars);

            // Description (pevna dlzka)
            WriteFixedString(buf, ref offset, Description, MaxDescriptionChars);

            // Address (pevna dlzka)
            WriteFixedString(buf, ref offset, Address ?? string.Empty, MaxAddressChars);

            // CreatedAt Ticks
            Array.Copy(BitConverter.GetBytes(CreatedAt.Ticks), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            // UpdatedAt Ticks
            Array.Copy(BitConverter.GetBytes(UpdatedAt.Ticks), 0, buf, offset, sizeof(long));
            offset += sizeof(long);

            // HasAddress flag
            buf[offset] = Address != null ? (byte)1 : (byte)0;

            return buf;
        }

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public void FromBytes(byte[] bytes)
        {
            int offset = 0;

            Id      = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);
            Latitude  = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);
            Longitude = BitConverter.ToInt64(bytes, offset); offset += sizeof(long);

            Name        = ReadFixedString(bytes, ref offset, MaxNameChars);
            Description = ReadFixedString(bytes, ref offset, MaxDescriptionChars);
            string addrRaw = ReadFixedString(bytes, ref offset, MaxAddressChars);

            long createdTicks = BitConverter.ToInt64(bytes, offset); 
            offset += sizeof(long);

            long updatedTicks = BitConverter.ToInt64(bytes, offset); 
            offset += sizeof(long);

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
            => string.Join(";", Id.ToString(System.Globalization.CultureInfo.InvariantCulture), Name,
                Description, (Latitude / 100000d).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture),
                (Longitude / 100000d).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture),
                Address ?? string.Empty, CreatedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
                UpdatedAt.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
    }

    // Vygenerovane / upravene pomocou AI - Kapitola 9
    // Konvertor dlheho kluca (long ID) na BitArray pre DynamicHashFile
    public class LongKeyToBitArray : IKeyToBitArray<long>
    {
        public int KeyBitLength => 64;

        // Vygenerovane / upravene pomocou AI - Kapitola 9
        public BitArray ToBitArray(long key)
        {
            BitArray bits = new BitArray(64);
            for (int i = 0; i < 64; i++)
            {
                bits[i] = ((key >> (63 - i)) & 1L) == 1L;
            }
            return bits;
        }
    }
}
