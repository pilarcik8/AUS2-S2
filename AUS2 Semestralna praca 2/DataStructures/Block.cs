namespace AUS2_Semestralna_praca_2.DataStructures;

// Vygenerované / upravené pomocou AI - Kapitola 1
public class Block<TKey, TRecord> where TRecord : IRecord<TKey>, new()
{
    public int ValidCount { get; set; }
    public int BlockFactor { get; }
    public List<TRecord> Records { get; }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public Block(int blockFactor)
    {
        BlockFactor = blockFactor;
        ValidCount = 0;
        Records = new List<TRecord>(blockFactor);
    }

    public bool IsFull => ValidCount >= BlockFactor;

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public void AddRecord(TRecord record)
    {
        if (IsFull)
            throw new InvalidOperationException("Blok je plný.");

        if (ValidCount < Records.Count)
        {
            Records[ValidCount] = record;
        }
        else
        {
            Records.Add(record);
        }
        ValidCount++;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public byte[] ToBytes(int recordSize)
    {
        int totalSize = GetByteSize(recordSize);
        byte[] buffer = new byte[totalSize];

        // ValidCount (4 bajty)
        byte[] countBytes = BitConverter.GetBytes(ValidCount);
        Array.Copy(countBytes, 0, buffer, 0, sizeof(int));

        int offset = sizeof(int);
        for (int i = 0; i < BlockFactor; i++)
        {
            if (i < ValidCount)
            {
                byte[] recBytes = Records[i].ToBytes();
                Array.Copy(recBytes, 0, buffer, offset, recordSize);
            }
            else
            {
                // Prázdne/neobsadené miesto vypolstrujeme nulami
                Array.Clear(buffer, offset, recordSize);
            }
            offset += recordSize;
        }

        return buffer;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public void FromBytes(byte[] buffer, int recordSize)
    {
        ValidCount = BitConverter.ToInt32(buffer, 0);
        Records.Clear();

        int offset = sizeof(int);
        for (int i = 0; i < ValidCount; i++)
        {
            byte[] recBytes = new byte[recordSize];
            Array.Copy(buffer, offset, recBytes, 0, recordSize);
            TRecord rec = new TRecord();
            rec.FromBytes(recBytes);
            Records.Add(rec);
            offset += recordSize;
        }
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public int GetByteSize(int recordSize)
    {
        return sizeof(int) + (BlockFactor * recordSize);
    }
}
