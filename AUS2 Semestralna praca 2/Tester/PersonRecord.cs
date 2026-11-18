using System.Collections;
using System.Text;
using AUS2_Semestralna_praca_2.DataStructures;

namespace AUS2_Semestralna_praca_2;

// Vygenerované / upravené pomocou AI - Kapitola 1
public class IntKeyToBitArray : IKeyToBitArray<int>
{
    public int KeyBitLength => 32;

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public BitArray ToBitArray(int key)
    {
        BitArray bitArray = new BitArray(32);
        for (int i = 0; i < 32; i++)
        {
            // Smerujeme od najvýznamnejšieho bitu (MSB) po najmenej významný (LSB)
            bitArray[i] = ((key >> (31 - i)) & 1) == 1;
        }
        return bitArray;
    }
}

// Vygenerované / upravené pomocou AI - Kapitola 1
public class PersonRecord : IRecord<int>
{
    public const int MaxNameLength = 20;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Salary { get; set; }

    public int Key => Id;

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public PersonRecord() { }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public PersonRecord(int id, string name, double salary)
    {
        Id = id;
        Name = name;
        Salary = salary;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public int GetByteSize()
    {
        return sizeof(int) + (MaxNameLength * sizeof(char)) + sizeof(double);
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public byte[] ToBytes()
    {
        byte[] buffer = new byte[GetByteSize()];
        int offset = 0;

        // Id
        byte[] idBytes = BitConverter.GetBytes(Id);
        Array.Copy(idBytes, 0, buffer, offset, sizeof(int));
        offset += sizeof(int);

        // Name (pevná dĺžka 20 char = 40 bajtov UTF-16)
        byte[] nameBytes = Encoding.Unicode.GetBytes(Name.PadRight(MaxNameLength).Substring(0, MaxNameLength));
        Array.Copy(nameBytes, 0, buffer, offset, nameBytes.Length);
        offset += nameBytes.Length;

        // Salary
        byte[] salBytes = BitConverter.GetBytes(Salary);
        Array.Copy(salBytes, 0, buffer, offset, sizeof(double));

        return buffer;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public void FromBytes(byte[] bytes)
    {
        int offset = 0;

        Id = BitConverter.ToInt32(bytes, offset);
        offset += sizeof(int);

        string rawName = Encoding.Unicode.GetString(bytes, offset, MaxNameLength * sizeof(char));
        Name = rawName.TrimEnd();
        offset += MaxNameLength * sizeof(char);

        Salary = BitConverter.ToDouble(bytes, offset);
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public override string ToString()
    {
        return $"[Person] Id: {Id}, Name: '{Name}', Salary: {Salary:F2} €";
    }
}
