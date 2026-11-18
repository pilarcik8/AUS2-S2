namespace AUS2_Semestralna_praca_2.DataStructures;

// Vygenerované / upravené pomocou AI - Kapitola 1
public interface IRecord<TKey>
{
    TKey Key { get; }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    int GetByteSize();

    // Vygenerované / upravené pomocou AI - Kapitola 1
    byte[] ToBytes();

    // Vygenerované / upravené pomocou AI - Kapitola 1
    void FromBytes(byte[] bytes);
}
