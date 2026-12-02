using Data.DataStructures;
using Data.DataStructures.DymHashFile;

namespace Data.Tester;

// Vygenerované / upravené pomocou AI - Kapitola 5
public class DynamicHashFileTester
{
    private int _operationsCount;
    private int _writeProbability;  
    private int _deleteProbability;
    private int _findProbability;
    private int _seed;
    private int _checkInterval;
    private int _blockFactor;
    private string? _outputFileName;

    private bool _outputSequenceSnapshot;

    // Vygenerované / upravené pomocou AI - Kapitola 5
    public void TestDynamicHashFile(
        int operationsCount,
        int seed,
        int writeProbability,  
        int deleteProbability,
        int findProbability,  
        int blockFactor = 5,
        int checkInterval = 50,
        string outputFileName = "test.bin",
        bool outputSequenceSnapshot = false)
    {
        _operationsCount = operationsCount;
        _writeProbability = writeProbability;
        _deleteProbability = deleteProbability;
        _findProbability = findProbability;
        _seed = seed;
        _blockFactor = blockFactor;
        _checkInterval = checkInterval;
        _outputFileName = outputFileName;
        _outputSequenceSnapshot = outputSequenceSnapshot;

        if (_writeProbability + _deleteProbability + _findProbability != 100)
        {
            throw new InvalidOperationException("Suma pravdepodobnosti musi byt 100%!");
        }

        RunDynamicHashFileTest();
    }

    // Vygenerované / upravené pomocou AI - Kapitola 5, 7, 31
    private void RunDynamicHashFileTest()
    {
        var random = new Random(_seed);

        var referenceList = new List<PersonRecord>();
        var activeIds = new HashSet<int>();

        string outputDir = Path.Combine(Environment.CurrentDirectory, "output");
        string snapshotsDir = Path.Combine(outputDir, "snapshots");
        string binFullPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(_outputFileName) + ".bin");

        if (!Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        if (_outputSequenceSnapshot)
        {
            if (!Directory.Exists(snapshotsDir))
            {
                Directory.CreateDirectory(snapshotsDir);
            }
            else
            {
                foreach (string snapshotPath in Directory.GetFiles(snapshotsDir))
                    File.Delete(snapshotPath);
            }
        }

        if (File.Exists(binFullPath))
        {
            File.Delete(binFullPath);
        }

        var keyConverter = new IntKeyToBitArray();

        using (var hashFile = new DynamicHashFile<int, PersonRecord>(binFullPath, _blockFactor, keyConverter))
        {
            Console.WriteLine($"Spustam test dynamickeho hesovacieho suboru...");
            Console.WriteLine($"Operacii: {_operationsCount}, Pravdepodobnost vlozenia: {_writeProbability}%, Seed: {_seed}, Faktor blokovania: {_blockFactor}, Interval kontroly: {_checkInterval}");
            Console.WriteLine("--------------------------------------------------");

            int writeCount = 0;
            int findFoundCount = 0;
            int findNotFoundCount = 0;
            int deleteCount = 0;
            int deleteNotFoundCount = 0;

            for (int operationNumber = 1; operationNumber <= _operationsCount; operationNumber++)
            {
                int roll = random.Next(100);

                // Ak je referenceList prazdny, vzdy Write
                bool forceWrite = referenceList.Count == 0;
                bool doWriter  = forceWrite || roll < _writeProbability;
                bool doDelete = !doWriter && roll < _writeProbability + _deleteProbability;

                // 1. Operacia Write
                if (doWriter)
                {                    
                    int id = NextUnusedId(random, activeIds);
                    string name = $"P{id}";
                    double salary = Math.Round(500.0 + (random.NextDouble() * 4500.0), 2);

                    var item = new PersonRecord(id, name, salary);
                    hashFile.Write(item);
                    referenceList.Add(item);
                    activeIds.Add(id);
                    writeCount++;
                }
                // 2. Operacia Delete
                else if (doDelete)
                {
                    // 70%: zmaz existujuci zaznam, 30%: pokus o zmazanie neexistujuceho
                    bool deleteExisting = random.Next(100) < 70 && referenceList.Count > 0;

                    if (deleteExisting)
                    {
                        int randomIndex = random.Next(referenceList.Count);
                        var itemToDelete = referenceList[randomIndex];

                        hashFile.Delete(itemToDelete.Id);
                        referenceList.RemoveAt(randomIndex);
                        activeIds.Remove(itemToDelete.Id);
                        deleteCount++;

                        // Overime ze Find vracia null pre zmazany kluc
                        var shouldBeNull = hashFile.Find(itemToDelete.Id);
                        if (shouldBeNull != null)
                        {
                            throw new InvalidOperationException($"Chyba Delete v operacii #{operationNumber}: Zmazany zaznam s klucom {itemToDelete.Id} bol stale najdeny!");
                        }
                    }
                    else
                    {
                        // Pokusime sa zmazat neexistujuci kluc -> musi hodit vynimku
                        int nonExistingId = NextUnusedId(random, activeIds);
                        bool exceptionThrown = false;
                        try
                        {
                            hashFile.Delete(nonExistingId);
                        }
                        catch (InvalidOperationException)
                        {
                            exceptionThrown = true;
                        }

                        if (!exceptionThrown)
                        {
                            throw new InvalidOperationException($"Chyba Delete v operacii #{operationNumber}: Delete pre neexistujuci kluc {nonExistingId} nehodil vynimku!");
                        }

                        deleteNotFoundCount++;
                    }
                }
                // 3. Operacia Find
                else
                {
                    // Rozhodneme sa, ci budeme hladat existujuci kluc (70%) alebo neexistujuci (30%)
                    bool findExisting = random.Next(100) < 70;

                    if (findExisting && referenceList.Count > 0)
                    {
                        int randomIndex = random.Next(referenceList.Count);
                        var expectedItem = referenceList[randomIndex];

                        var actualItem = hashFile.Find(expectedItem.Id);
                        if (actualItem == null)
                        {
                            throw new InvalidOperationException($"Chyba Find v operacii #{operationNumber}: Zaznam s klucom {expectedItem.Id} sa mal najst, ale hashFile vratil null.");
                        }

                        if (actualItem.Id != expectedItem.Id || actualItem.Name != expectedItem.Name || Math.Abs(actualItem.Salary - expectedItem.Salary) > 0.001)
                        {
                            throw new InvalidOperationException($"Chyba dat v operacii #{operationNumber}: Hodnoty atributov najdeneho zaznamu nesedia s referenciou. Ocakavane: {expectedItem}, Najdene: {actualItem}");
                        }

                        findFoundCount++;
                    }
                    else
                    {
                        // Hladame neexistujuci kluc (vacsi ako akekolvek doteraz vygenerovane ID)
                        int nonExistingId = NextUnusedId(random, activeIds);
                        var actualItem = hashFile.Find(nonExistingId);

                        if (actualItem != null)
                        {
                            throw new InvalidOperationException($"Chyba Find v operacii #{operationNumber}: Zaznam s neexistujucim klucom {nonExistingId} bol nespravne najdeny!");
                        }

                        findNotFoundCount++;
                    }
                }

                // 4. Kontrola celkovej integrity kazdy _checkInterval operacii alebo na konci
                if (operationNumber % _checkInterval == 0 || operationNumber == _operationsCount)
                {
                    // Overime VSETKY doteraz vlozene (a nevymazane) zaznamy
                    foreach (var refItem in referenceList)
                    {
                        var foundItem = hashFile.Find(refItem.Id);
                        if (foundItem == null)
                        {
                            throw new InvalidOperationException($"Chyba integrity po operacii #{operationNumber}: Vlozeny zaznam s klucom {refItem.Id} sa v dynamickom hesovacom subore nenasiel.");
                        }

                        if (foundItem.Id != refItem.Id || foundItem.Name != refItem.Name || Math.Abs(foundItem.Salary - refItem.Salary) > 0.001)
                        {
                            throw new InvalidOperationException($"Chyba integrity po operacii #{operationNumber}: Zaznam s klucom {refItem.Id} ma poskodene data.");
                        }
                    }

                    Console.WriteLine($"[Op {operationNumber,5}/{_operationsCount}] Kontrola integrity OK (v subore: {referenceList.Count,4} | W:{writeCount,4} D:{deleteCount,4} F+:{findFoundCount,4} F-:{findNotFoundCount,4} D-:{deleteNotFoundCount,3})");

                    if (_outputSequenceSnapshot)
                    {
                        WriteSequenceSnapshot(hashFile, snapshotsDir, operationNumber);
                    }
                }
            }

            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine("VSETKY OPERACIE A KONTROLY INTEGRITY PREBEHLI USPESNE!");
            Console.WriteLine($"Celkovo: Vlozenia={writeCount}, Zmazania={deleteCount}, Hladania+={findFoundCount}, Hladania-={findNotFoundCount}, Zmazania-neexist={deleteNotFoundCount}");
            Console.WriteLine("--------------------------------------------------");

            // Ziskanie textoveho vypisu zo ShowAllInfo()
            string showAllOutput = hashFile.ShowAllInfo();

            string resultTextFile = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(_outputFileName) + ".txt");

            if (File.Exists(resultTextFile))
            {
                File.Delete(resultTextFile);
            }

            File.WriteAllText(resultTextFile, showAllOutput, System.Text.Encoding.UTF8);
            Console.WriteLine($"Vystup ShowAllInfo bol uspesne ulozeny do suboru: {resultTextFile}");
        }
    }

    private static int NextUnusedId(Random random, HashSet<int> activeIds)
    {
        while (true)
        {
            int candidate = (int)random.NextInt64(int.MinValue, (long)int.MaxValue + 1);
            if (activeIds.Contains(candidate))
                continue;
            return candidate;
        }
    }

    // Vygenerované / upravené pomocou AI - Kapitola 31
    private static void WriteSequenceSnapshot(
        DynamicHashFile<int, PersonRecord> hashFile,
        string snapshotsDir,
        int operationNumber)
    {
        if (!Directory.Exists(snapshotsDir))
            Directory.CreateDirectory(snapshotsDir);

        string snapshotPath = Path.Combine(
            snapshotsDir,
            $"snapshot_{operationNumber:D8}.txt");
        File.WriteAllText(snapshotPath, hashFile.ShowAllInfo(), System.Text.Encoding.UTF8);
    }
}
