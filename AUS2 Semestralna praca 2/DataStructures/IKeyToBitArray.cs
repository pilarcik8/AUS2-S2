using System.Collections;

namespace Data.DataStructures;

// Vygenerované / upravené pomocou AI - Kapitola 1
public interface IKeyToBitArray<TKey>
{
    // Vygenerované / upravené pomocou AI - Kapitola 1
    BitArray ToBitArray(TKey key);

    int KeyBitLength { get; }
}
