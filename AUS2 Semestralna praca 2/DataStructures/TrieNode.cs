namespace AUS2_Semestralna_praca_2.DataStructures;

// Vygenerované / upravené pomocou AI - Kapitola 1
public class TrieNode
{
    public TrieNode? Left { get; set; }  // bit 0
    public TrieNode? Right { get; set; } // bit 1

    public bool IsLeaf => Left == null && Right == null;

    // Adresa bloku v súbore (index bloku od 0), platné iba pre listový uzol
    public long BlockAddress { get; set; } = -1;
}
