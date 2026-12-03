using AUS2_Semestralna_praca_2.DataStructures;
using System.Collections;

namespace Data.DataStructures.DymHashFile;

// Vygenerované / upravené pomocou AI - Kapitola 1
public class DynamicHashFile<TKey, TRecord> : IDisposable 
    where TKey : notnull
    where TRecord : IRecord<TKey>, new()
{
    private readonly string _filePath;
    private readonly string _metadataPath;
    private readonly int _blockFactor;
    private readonly IKeyToBitArray<TKey> _keyConverter;
    private readonly int _recordSize;
    private readonly int _blockSize;
    private FileStream _fileStream;

    private TrieNode _trieRoot = new();
    private long _blockCount = 0;
    private readonly LinkedList<long> _freeBlocks = new LinkedList<long>();

    // Vygenerované / upravené pomocou AI - Kapitola 1, 28
    public DynamicHashFile(string filePath, int blockFactor, IKeyToBitArray<TKey> keyConverter)
    {
        _filePath = filePath;
        _metadataPath = filePath + ".meta";
        _keyConverter = keyConverter;

        TRecord sample = new TRecord();
        _recordSize = sample.GetByteSize();

        string? directoryPath = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directoryPath) && !Directory.Exists(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }

        bool existingFile = File.Exists(_filePath) && new FileInfo(_filePath).Length > 0;

        if (existingFile)
        {
            if (!File.Exists(_metadataPath))
                throw new InvalidDataException($"Chýba metadata súbor pre hash súbor '{_filePath}'.");

            try
            {
                using FileStream metadataStream = new FileStream(_metadataPath, FileMode.Open, FileAccess.Read, FileShare.Read); // Prístup k súboru: načítanie uloženého block faktora z meta súboru.
                using BinaryReader reader = new BinaryReader(metadataStream);
                _blockFactor = reader.ReadInt32();
            }
            catch (EndOfStreamException exception)
            {
                throw new InvalidDataException($"Meta dáta hash súboru '{_filePath}' sú neúplné. Vymažte súbory databázy v priečinku Database a vytvorte ju znova.", exception);
            }
        }
        else
        {
            _blockFactor = blockFactor;
        }

        _blockSize = sizeof(int) + (_blockFactor * _recordSize);
        _fileStream = new FileStream(_filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); // Prístup k súboru: otvorenie binárneho hash súboru na čítanie a zápis.

        if (existingFile)
        {
            LoadStateFromDisk();
        }
        else
        {
            _trieRoot = new TrieNode { BlockAddress = 0 };
            _blockCount = 1;
            _fileStream.SetLength(_blockSize); // Prístup k súboru: vytvorenie priestoru pre prvý blok.
            WriteBlockToFile(0, new Block<TKey, TRecord>(_blockFactor));
        }
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1, 4
    public TRecord? Find(TKey key)
    {
        BitArray bits = _keyConverter.ToBitArray(key);
        TrieNode current = _trieRoot;
        int depth = 0;

        while (!current.IsLeaf)
        {
            if (depth >= bits.Length)
                break;

            bool bit = bits[depth++];
            TrieNode? next = bit ? current.Right : current.Left;
            if (next == null)
            {
                // Daná vetva v trie zatiaľ vôbec neexistuje -> záznam tam nemôže byť
                return default;
            }
            current = next;
        }

        if (current.BlockAddress < 0)
            return default;

        Block<TKey, TRecord> block = ReadBlockFromFile(current.BlockAddress);
        for (int i = 0; i < block.ValidCount; i++)
        {
            if (EqualityComparer<TKey>.Default.Equals(block.Records[i].Key, key))
            {
                return block.Records[i];
            }
        }

        return default;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1, 4
    public void Write(TRecord record)
    {
        if (Find(record.Key) != null)
        {
            throw new InvalidOperationException($"Zaznam s klucom '{record.Key}' uz v subore existuje. Kluc musi byt unikatny.");
        }

        BitArray bits = _keyConverter.ToBitArray(record.Key);
        TrieNode current = _trieRoot;
        int depth = 0;

        // Iteratívne nájdeme príslušný listový uzol v trie
        while (!current.IsLeaf)
        {
            bool bit = depth < bits.Length ? bits[depth++] : false;
            if (bit)
            {
                if (current.Right == null)
                {
                    // Vetva zatiaľ nemala blok -> alokujeme nový blok
                    current.Right = new TrieNode { BlockAddress = AllocateBlockAddress() };
                    Block<TKey, TRecord> newEmptyBlock = new Block<TKey, TRecord>(_blockFactor);
                    WriteBlockToFile(current.Right.BlockAddress, newEmptyBlock);
                }
                current = current.Right;
            }
            else
            {
                if (current.Left == null)
                {
                    // Vetva zatiaľ nemala blok -> alokujeme nový blok
                    current.Left = new TrieNode { BlockAddress = AllocateBlockAddress() };
                    Block<TKey, TRecord> newEmptyBlock = new Block<TKey, TRecord>(_blockFactor);
                    WriteBlockToFile(current.Left.BlockAddress, newEmptyBlock);
                }
                current = current.Left;
            }
        }

        Block<TKey, TRecord> block = ReadBlockFromFile(current.BlockAddress);

        if (!block.IsFull)
        {
            block.AddRecord(record);
            WriteBlockToFile(current.BlockAddress, block);
            return;
        }

        // Blok je plný -> iteratívne štiepenie (split) bez rekurzie
        SplitBlockIterative(current, block, depth, record);
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1, 2, 4
    private void SplitBlockIterative(TrieNode leafToSplit, Block<TKey, TRecord> fullBlock, int startDepth, TRecord newRecord)
    {
        List<TRecord> pendingRecords = new List<TRecord>(fullBlock.Records);
        pendingRecords.Add(newRecord);

        long originalAddress = leafToSplit.BlockAddress;
        TrieNode currentLeaf = leafToSplit;
        int depth = startDepth;

        // Iteratívne prehlbujeme trie strom bez zbytočnej alokácie prázdnych blokov na disku
        while (true)
        {
            List<TRecord> leftList = new List<TRecord>();
            List<TRecord> rightList = new List<TRecord>();

            foreach (var rec in pendingRecords)
            {
                BitArray b = _keyConverter.ToBitArray(rec.Key);
                bool bitAtDepth = depth < b.Length ? b[depth] : false;

                if (bitAtDepth)
                {
                    rightList.Add(rec);
                }
                else
                {
                    leftList.Add(rec);
                }
            }

            // Prípad A: VŠETKY záznamy padli doľava (pravá vetva je prázdna)
            // ŽIADNY nový blok sa na disku nealokuje!
            if (rightList.Count == 0)
            {
                currentLeaf.BlockAddress = -1; // Už to nie je listový uzol
                currentLeaf.Left = new TrieNode { BlockAddress = originalAddress };
                currentLeaf.Right = null; // Pravá vetva zatiaľ neexistuje na disku

                currentLeaf = currentLeaf.Left;
                depth++;
                continue;
            }

            // Prípad B: VŠETKY záznamy padli doprava (ľavá vetva je prázdna)
            // ŽIADNY nový blok sa na disku nealokuje!
            if (leftList.Count == 0)
            {
                currentLeaf.BlockAddress = -1; // Už to nie je listový uzol
                currentLeaf.Left = null; // Ľavá vetva zatiaľ neexistuje na disku
                currentLeaf.Right = new TrieNode { BlockAddress = originalAddress };

                currentLeaf = currentLeaf.Right;
                depth++;
                continue;
            }

            // Prípad C: Došlo k REÁLNEMU rozdeleniu záznamov na dve neprázdne skupiny!
            // AŽ TERAZ vzniká druhý diskový blok (alokujeme presne JEDEN nový blok).
            long newAddress = AllocateBlockAddress();

            currentLeaf.BlockAddress = -1; // Už to nie je listový uzol
            currentLeaf.Left = new TrieNode { BlockAddress = originalAddress };
            currentLeaf.Right = new TrieNode { BlockAddress = newAddress };

            // C1: Obe skupiny sa zmestia do kapacity bloku
            if (leftList.Count <= _blockFactor && rightList.Count <= _blockFactor)
            {
                Block<TKey, TRecord> leftBlock = new Block<TKey, TRecord>(_blockFactor);
                foreach (var r in leftList) leftBlock.AddRecord(r);
                WriteBlockToFile(originalAddress, leftBlock);

                Block<TKey, TRecord> rightBlock = new Block<TKey, TRecord>(_blockFactor);
                foreach (var r in rightList) rightBlock.AddRecord(r);
                WriteBlockToFile(newAddress, rightBlock);

                break;
            }

            // C2: Ľavá strana sa nezmestila (pravá sa zmestila)
            if (leftList.Count > _blockFactor && rightList.Count <= _blockFactor)
            {
                Block<TKey, TRecord> rightBlock = new Block<TKey, TRecord>(_blockFactor);
                foreach (var r in rightList) rightBlock.AddRecord(r);
                WriteBlockToFile(newAddress, rightBlock);

                pendingRecords = leftList;
                currentLeaf = currentLeaf.Left;
                depth++;
                continue;
            }

            // C3: Pravá strana sa nezmestila (ľavá sa zmestila)
            if (rightList.Count > _blockFactor && leftList.Count <= _blockFactor)
            {
                Block<TKey, TRecord> leftBlock = new Block<TKey, TRecord>(_blockFactor);
                foreach (var r in leftList) leftBlock.AddRecord(r);
                WriteBlockToFile(originalAddress, leftBlock);

                originalAddress = newAddress;
                pendingRecords = rightList;
                currentLeaf = currentLeaf.Right;
                depth++;
                continue;
            }

            // C4: Obe strany presahujú kapacitu
            Block<TKey, TRecord> leftB = new Block<TKey, TRecord>(_blockFactor);
            for (int i = 0; i < Math.Min(leftList.Count, _blockFactor); i++) leftB.AddRecord(leftList[i]);
            WriteBlockToFile(originalAddress, leftB);

            Block<TKey, TRecord> rightB = new Block<TKey, TRecord>(_blockFactor);
            for (int i = 0; i < Math.Min(rightList.Count, _blockFactor); i++) rightB.AddRecord(rightList[i]);
            WriteBlockToFile(newAddress, rightB);

            List<TRecord> overflow = new List<TRecord>();
            for (int i = _blockFactor; i < leftList.Count; i++) overflow.Add(leftList[i]);
            for (int i = _blockFactor; i < rightList.Count; i++) overflow.Add(rightList[i]);

            foreach (var rec in overflow)
            {
                Write(rec);
            }
            break;
        }
    }

    // Vygenerované / upravené pomocou AI - Kapitola 6
    public void Delete(TKey key)
    {
        BitArray bits = _keyConverter.ToBitArray(key);

        // Každá položka: (rodičovský uzol, smeroval som doprava?)
        List<(TrieNode Parent, bool WentRight)> path = new List<(TrieNode, bool)>();

        TrieNode current = _trieRoot;
        int depth = 0;

        while (!current.IsLeaf)
        {
            if (depth >= bits.Length)
                break;

            bool bit = bits[depth++];
            TrieNode? next = bit ? current.Right : current.Left;

            if (next == null)
            {
                // Vetva v trie neexistuje -> záznam nemôže byť prítomný
                throw new InvalidOperationException($"Zaznam s klucom '{key}' neexistuje.");
            }

            path.Add((current, bit));
            current = next;
        }

        if (current.BlockAddress < 0)
            throw new InvalidOperationException($"Zaznam s klucom '{key}' neexistuje.");

        // Načítame blok a nájdeme záznam
        Block<TKey, TRecord> block = ReadBlockFromFile(current.BlockAddress);

        int foundIndex = -1;
        for (int i = 0; i < block.ValidCount; i++)
        {
            if (EqualityComparer<TKey>.Default.Equals(block.Records[i].Key, key))
            {
                foundIndex = i;
                break;
            }
        }

        if (foundIndex < 0)
            throw new InvalidOperationException($"Zaznam s klucom '{key}' neexistuje.");

        // Lokálne zmazanie O(1): náhrada posledným záznamom
        block.Records[foundIndex] = block.Records[block.ValidCount - 1];
        block.ValidCount--;
        WriteBlockToFile(current.BlockAddress, block);

        // Merge & Collapse: iteratívne prechod rodičmi smerom nahor
        int pathIndex = path.Count - 1;

        MergeAndCollapse(current, block, pathIndex, path);
    }

    // Vygenerované / upravené pomocou AI - Kapitola 6,7, 12
    private void MergeAndCollapse(TrieNode current, Block<TKey, TRecord> block, int pathIndex, List<(TrieNode Parent, bool WentRight)> path)
    {
        while (pathIndex >= 0)
        {
            var (parent, wentRight) = path[pathIndex];

            // Rodič musí mať oboch synov-listy aby sme mohli mergovat
            TrieNode? leftChild = parent.Left;
            TrieNode? rightChild = parent.Right;

            if (leftChild == null || rightChild == null)
                break;

            if (!leftChild.IsLeaf || !rightChild.IsLeaf)
                break;

            // Načítame oba bloky a overíme podmienku zlúčenia
            Block<TKey, TRecord> leftBlock = ReadBlockFromFile(leftChild.BlockAddress);
            Block<TKey, TRecord> rightBlock = ReadBlockFromFile(rightChild.BlockAddress);

            if (leftBlock.ValidCount + rightBlock.ValidCount > _blockFactor)
                break; // Kapacita presiahnutá -> nemôžeme zlúčiť

            // Zlúčime: všetky záznamy dáme do ľavého bloku (pôvodná adresa)
            for (int i = 0; i < rightBlock.ValidCount; i++)
                leftBlock.AddRecord(rightBlock.Records[i]);

            long leftAddress = leftChild.BlockAddress;
            long rightAddress = rightChild.BlockAddress;

            WriteBlockToFile(leftAddress, leftBlock);

            // Rodič sa stane listom s adresou ľavého bloku
            parent.BlockAddress = leftAddress;
            parent.Left = null;
            parent.Right = null;

            // Pravý blok už nie je referencovaný trie, preto ho uvoľníme.
            // Pri ďalšom Write sa jeho adresa môže znovu použiť.
            ReleaseBlockAddress(rightAddress);

            pathIndex--;
        }
    }

    // Vygenerované / upravené pomocou AI - Kapitola 12
    private long AllocateBlockAddress()
    {
        if (_freeBlocks.Count > 0)
        {
            long address = _freeBlocks.Last!.Value;
            _freeBlocks.RemoveLast();
            return address;
        }

        return _blockCount++;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 12, 13
    private void ReleaseBlockAddress(long address)
    {
        if (address < 0 || address >= _blockCount)
            return;

        if (!_freeBlocks.Contains(address))
            _freeBlocks.AddLast(address);

        // Zbavíme sa prázdnych blokov na konci súboru
        while (_blockCount > 1 && _freeBlocks.Contains(_blockCount - 1))
        {
            _freeBlocks.Remove(_blockCount - 1);
            _blockCount--;
        }

        _fileStream.SetLength(_blockCount * _blockSize); // Prístup k súboru: zmenšenie alebo nastavenie veľkosti binárneho súboru.
        _fileStream.Flush(); // Prístup k súboru: zapísanie zmien do binárneho súboru.
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    private Block<TKey, TRecord> ReadBlockFromFile(long blockAddress)
    {
        _fileStream.Seek(blockAddress * _blockSize, SeekOrigin.Begin); // Prístup k súboru: presun na začiatok požadovaného bloku.
        byte[] buffer = new byte[_blockSize];
        int readBytes = _fileStream.Read(buffer, 0, _blockSize); // Prístup k súboru: načítanie bloku z binárneho súboru.
        if (readBytes < _blockSize)
        {
            Array.Clear(buffer, readBytes, _blockSize - readBytes);
        }

        Block<TKey, TRecord> block = new Block<TKey, TRecord>(_blockFactor);
        block.FromBytes(buffer, _recordSize);
        return block;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    private void WriteBlockToFile(long blockAddress, Block<TKey, TRecord> block)
    {
        _fileStream.Seek(blockAddress * _blockSize, SeekOrigin.Begin); // Prístup k súboru: presun na začiatok zapisovaného bloku.
        byte[] buffer = block.ToBytes(_recordSize);
        _fileStream.Write(buffer, 0, buffer.Length); // Prístup k súboru: zápis bloku do binárneho súboru.
        _fileStream.Flush(); // Prístup k súboru: potvrdenie zápisu bloku na disk.
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1
    public string ShowAllInfo()
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine(new string('=', 65));
        sb.AppendLine($"Dynamicky hesovaci subor: '{_filePath}'");
        sb.AppendLine($"Faktor blokovania: {_blockFactor}, Velkost zaznamu: {_recordSize} B, Velkost bloku: {_blockSize} B");
        sb.AppendLine($"Celkovy pocet alokovanych blokov: {_blockCount}");
        sb.AppendLine($"Pocet volnych blokov: {_freeBlocks.Count}");
        sb.AppendLine($"Volne bloky: {(_freeBlocks.Count == 0 ? "ziadne" : string.Join(", ", _freeBlocks))}");
        sb.AppendLine(new string('-', 65));
        
        // Listy trie a ich mapovanie
        List<(string Prefix, long Address)> leaves = new List<(string, long)>();
        CollectLeavesIterative(_trieRoot, leaves);

        sb.AppendLine("Mapovanie trie (prefixy klucov -> adresa bloku):");
        foreach (var leaf in leaves)
        {
            string prefix = string.IsNullOrEmpty(leaf.Prefix) ? "[koren]" : leaf.Prefix;
            sb.AppendLine($"  Prefix '{prefix}' -> Blok #{leaf.Address}");
        }
        sb.AppendLine(new string('-', 65));
        
        for (long address = 0; address < _blockCount; address++)
        {
            if (_freeBlocks.Contains(address))
            {
                sb.AppendLine($"Blok #{address} (voľný):");
                sb.AppendLine("  -- starý obsah bloku sa nepoužíva --");
                continue;
            }

            Block<TKey, TRecord> block = ReadBlockFromFile(address);
            sb.AppendLine($"Blok #{address} (Pocet platnych zaznamov: {block.ValidCount}/{block.BlockFactor}):");
            if (block.ValidCount == 0)
            {
                sb.AppendLine("  -- prazdny blok --");
            }
            else
            {
                for (int i = 0; i < block.ValidCount; i++)
                {
                    sb.AppendLine($"  [{i}] {block.Records[i]}");
                }
            }
        }
        sb.AppendLine(new string('=', 65));

        return sb.ToString();
    }

    public List<TRecord> GetAllRecords()
    {
        var records = new List<TRecord>();
        var leaves = new List<(TrieNode Node, string Prefix)>();
        var pending = new LinkedList<(TrieNode Node, string Prefix)>();
        pending.AddLast((_trieRoot, string.Empty));

        while (pending.Count > 0)
        {
            var current = pending.First!.Value;
            pending.RemoveFirst();

            if (current.Node.IsLeaf)
            {
                if (current.Node.BlockAddress >= 0)
                    leaves.Add(current);
                continue;
            }

            if (current.Node.Left != null)
                pending.AddLast((current.Node.Left, current.Prefix + "0"));
            if (current.Node.Right != null)
                pending.AddLast((current.Node.Right, current.Prefix + "1"));
        }

        foreach (var leaf in leaves)
        {
            var block = ReadBlockFromFile(leaf.Node.BlockAddress);
            for (int i = 0; i < block.ValidCount; i++)
                records.Add(block.Records[i]);
        }

        return records;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1, 2, 3, 4
    private void CollectLeavesIterative(TrieNode root, List<(string Prefix, long Address)> leaves)
    {
        // Iteratívny prechod trie pomocou LinkedList
        LinkedList<(TrieNode Node, string Prefix)> stack = new LinkedList<(TrieNode, string)>();
        stack.AddLast((root, ""));

        while (stack.Count > 0)
        {
            var item = stack.Last!.Value;
            stack.RemoveLast();

            if (item.Node.IsLeaf)
            {
                if (item.Node.BlockAddress >= 0)
                {
                    leaves.Add((item.Prefix, item.Node.BlockAddress));
                }
                continue;
            }

            if (item.Node.Right != null)
                stack.AddLast((item.Node.Right, item.Prefix + "1"));
            if (item.Node.Left != null)
                stack.AddLast((item.Node.Left, item.Prefix + "0"));
        }
    }

    // Vygenerované / upravené pomocou AI - Kapitola 1, 28
    public void Dispose()
    {
        SaveStateToDisk();
        _fileStream.Dispose();
    }

    // Vygenerované / upravené pomocou AI - Kapitola 20
    public void Update(TRecord record)
    {
        BitArray bits = _keyConverter.ToBitArray(record.Key);
        TrieNode current = _trieRoot;
        int depth = 0;

        while (!current.IsLeaf)
        {
            if (depth >= bits.Length)
                break;

            bool bit = bits[depth++];
            TrieNode? next = bit ? current.Right : current.Left;
            if (next == null)
                throw new InvalidOperationException($"Zaznam s klucom '{record.Key}' neexistuje.");

            current = next;
        }

        if (current.BlockAddress < 0)
            throw new InvalidOperationException($"Zaznam s klucom '{record.Key}' neexistuje.");

        Block<TKey, TRecord> block = ReadBlockFromFile(current.BlockAddress);
        for (int i = 0; i < block.ValidCount; i++)
        {
            if (EqualityComparer<TKey>.Default.Equals(block.Records[i].Key, record.Key))
            {
                block.Records[i] = record;
                WriteBlockToFile(current.BlockAddress, block);
                return;
            }
        }

        throw new InvalidOperationException($"Zaznam s klucom '{record.Key}' neexistuje.");
    }

    // Vygenerované / upravené pomocou AI - Kapitola 28
    public void SaveStateToDisk()
    {
        _fileStream.Flush(true); // Prístup k súboru: najprv bezpečne uložiť binárne bloky pred uložením ich meta dát.

        string temporaryMetadataPath = _metadataPath + ".tmp";
        using (FileStream metadataStream = new FileStream(temporaryMetadataPath, FileMode.Create, FileAccess.Write, FileShare.None)) // Prístup k súboru: zápis meta dát do dočasného súboru.
        using (BinaryWriter writer = new BinaryWriter(metadataStream))
        {
            writer.Write(_blockFactor);
            writer.Write(_blockCount);
            writer.Write(_freeBlocks.Count);
            foreach (long address in _freeBlocks)
                writer.Write(address);

            LinkedList<TrieNode> pending = new LinkedList<TrieNode>();
            pending.AddLast(_trieRoot);
            while (pending.Count > 0)
            {
                TrieNode node = pending.Last!.Value;
                pending.RemoveLast();

                writer.Write(node.BlockAddress);
                writer.Write(node.Left != null);
                writer.Write(node.Right != null);

                if (node.Right != null)
                    pending.AddLast(node.Right);
                if (node.Left != null)
                    pending.AddLast(node.Left);
            }

            writer.Flush();
            metadataStream.Flush(true); // Prístup k súboru: fyzické uloženie kompletných meta dát pred ich nahradením.
        }

        try
        {
            File.Move(temporaryMetadataPath, _metadataPath, true); // Prístup k súboru: nahradenie meta súboru dokončenými meta dátami.
        }
        finally
        {
            if (File.Exists(temporaryMetadataPath))
                File.Delete(temporaryMetadataPath);
        }

    }

    // Vygenerované / upravené pomocou AI - Kapitola 28, 30
    private void LoadStateFromDisk()
    {
        using FileStream metadataStream = new FileStream(_metadataPath, FileMode.Open, FileAccess.Read, FileShare.Read); // Prístup k súboru: otvorenie meta súboru na čítanie.
        using BinaryReader reader = new BinaryReader(metadataStream);

        int storedBlockFactor = reader.ReadInt32();
        if (storedBlockFactor != _blockFactor)
            throw new InvalidDataException($"Meta dáta hash súboru '{_filePath}' sa zmenili počas načítania.");
        if (_fileStream.Length == 0)
            throw new InvalidDataException($"Hash súbor '{_filePath}' má neplatnú veľkosť {_fileStream.Length} B pre block size {_blockSize} B.");

        _blockCount = reader.ReadInt64();
        if (_blockCount < 1 || _blockCount * _blockSize != _fileStream.Length)
            throw new InvalidDataException($"Meta dáta hash súboru '{_filePath}' obsahujú neplatný počet blokov: uložené={_blockCount}, veľkosť súboru={_fileStream.Length} B, block size={_blockSize} B.");

        _freeBlocks.Clear();
        int freeBlockCount = reader.ReadInt32();
        for (int i = 0; i < freeBlockCount; i++)
        {
            long address = reader.ReadInt64();
            if (address < 0 || address >= _blockCount || _freeBlocks.Contains(address))
                throw new InvalidDataException($"Metadata hash súboru '{_filePath}' obsahujú neplatný free-list.");
            _freeBlocks.AddLast(address);
        }
        _trieRoot = ReadTrieNode(reader);
    }

    // Vygenerované / upravené pomocou AI - Kapitola 28
    private TrieNode ReadTrieNode(BinaryReader reader)
    {
        (TrieNode Node, bool HasLeft, bool HasRight) rootData = ReadSerializedTrieNode(reader);
        TrieNode root = rootData.Node;
        LinkedList<(TrieNode Node, bool HasLeft, bool HasRight, bool LeftAssigned, bool RightAssigned)> pending =
            new LinkedList<(TrieNode, bool, bool, bool, bool)>();
        if (rootData.HasLeft || rootData.HasRight)
            pending.AddLast((root, rootData.HasLeft, rootData.HasRight, false, false));

        while (pending.Count > 0)
        {
            LinkedListNode<(TrieNode Node, bool HasLeft, bool HasRight, bool LeftAssigned, bool RightAssigned)> frame = pending.Last!;
            (TrieNode Node, bool HasLeft, bool HasRight) childData = ReadSerializedTrieNode(reader);
            TrieNode child = childData.Node;

            if (frame.Value.HasLeft && !frame.Value.LeftAssigned)
            {
                frame.Value.Node.Left = child;
                frame.Value = (frame.Value.Node, frame.Value.HasLeft, frame.Value.HasRight, true, frame.Value.RightAssigned);
                // Uzol s iba ľavým potomkom je po jeho priradení kompletný.
                // Odstráň rodičovský rámec ešte pred vložením rámca podstromu potomka.
                if (!frame.Value.HasRight)
                    pending.RemoveLast();
            }
            else if (frame.Value.HasRight && !frame.Value.RightAssigned)
            {
                frame.Value.Node.Right = child;
                pending.RemoveLast();
            }
            else
            {
                throw new InvalidDataException("Trie metadata obsahujú viac potomkov, ako uvádza hlavička uzla.");
            }

            if (childData.HasLeft || childData.HasRight)
                pending.AddLast((child, childData.HasLeft, childData.HasRight, false, false));
        }

        return root;
    }

    // Vygenerované / upravené pomocou AI - Kapitola 28
    private static (TrieNode Node, bool HasLeft, bool HasRight) ReadSerializedTrieNode(BinaryReader reader)
    {
        long address = reader.ReadInt64();
        bool hasLeft = reader.ReadBoolean();
        bool hasRight = reader.ReadBoolean();
        TrieNode node = new TrieNode { BlockAddress = hasLeft || hasRight ? -1 : address };
        return (node, hasLeft, hasRight);
    }
}
