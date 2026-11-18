using System.Collections;

namespace AUS2_Semestralna_praca_2.DataStructures;

// Vygenerované / upravené pomocou AI - Kapitola 1
public interface IKeyToBitArray<TKey>
{
    // Vygenerované / upravené pomocou AI - Kapitola 1
    BitArray ToBitArray(TKey key);

    int KeyBitLength { get; }
}
