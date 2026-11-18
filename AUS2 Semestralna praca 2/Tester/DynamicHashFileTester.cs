using AUS2_Semestralna_praca_2.DataStructures;

namespace AUS2_Semestralna_praca_2.Tester;

// Vygenerované / upravené pomocou AI - Kapitola 5
public class DynamicHashFileTester
{
    private int _operationsCount;
    private int _writeProbability;
    private int _seed;
    private int _checkInterval;
    private int _blockFactor;
    private string _outputFileName;

    // Vygenerované / upravené pomocou AI - Kapitola 5
    public void TestDynamicHashFile(
        int operationsCount,
        int writeProbability,
        int seed,
        int blockFactor = 5,
        int checkInterval = 50,
        string outputFileName = "test_hashfile.bin")
    {
        _operationsCount = operationsCount;
        _writeProbability = writeProbability;
        _seed = seed;
        _blockFactor = blockFactor;
        _checkInterval = checkInterval;
        _outputFileName = outputFileName;

        RunDynamicHashFileTest();
    }

    // Vygenerované / upravené pomocou AI - Kapitola 5
    private void RunDynamicHashFileTest()
    {
        var random = new Random(_seed);

        var referenceList = new List<PersonRecord>();
        int nextId = 1;

        string outputFullPath = Path.Combine(Environment.CurrentDirectory, "output", Path.GetFileNameWithoutExtension(_outputFileName) + ".bin");
        if (File.Exists(outputFullPath))
        {
            File.Delete(outputFullPath);
        }

        var keyConverter = new IntKeyToBitArray();

        using (var hashFile = new DynamicHashFile<int, PersonRecord>(outputFullPath, _blockFactor, keyConverter))
        {
            Console.WriteLine($"Spustam test dynamickeho hesovacieho suboru...");
            Console.WriteLine($"Operacii: {_operationsCount}, Pravdepodobnost vlozenia: {_writeProbability}%, Seed: {_seed}, Faktor blokovania: {_blockFactor}, Interval kontroly: {_checkInterval}");
            Console.WriteLine("--------------------------------------------------");

            int writeCount = 0;
            int seekFoundCount = 0;
            int seekNotFoundCount = 0;

            for (int operationNumber = 1; operationNumber <= _operationsCount; operationNumber++)
            {
                bool doWrite = random.Next(100) < _writeProbability || referenceList.Count == 0;

                // 1. Operácia Write
                if (doWrite)
                {
                    int id = nextId++;
                    string name = $"Person_{id}_{random.Next(1000, 9999)}";
                    double salary = Math.Round(500.0 + (random.NextDouble() * 4500.0), 2);

                    var item = new PersonRecord(id, name, salary);
                    hashFile.Write(item);
                    referenceList.Add(item);
                    writeCount++;
                }
                // 2. Operácia Seek
                else
                {
                    // Rozhodneme sa, či budeme hľadať existujúci kľúč (70% pravdepodobnosť) alebo neexistujúci (30%)
                    bool seekExisting = random.Next(100) < 70;

                    if (seekExisting && referenceList.Count > 0)
                    {
                        // Náhodne vyberieme záznam z referenčného zoznamu
                        int randomIndex = random.Next(referenceList.Count);
                        var expectedItem = referenceList[randomIndex];

                        var actualItem = hashFile.Seek(expectedItem.Id);
                        if (actualItem == null)
                        {
                            throw new InvalidOperationException($"Chyba Seek v operácii #{operationNumber}: Záznam s kľúčom {expectedItem.Id} sa mal nájsť, ale hashFile vrátil null.");
                        }

                        if (actualItem.Id != expectedItem.Id || actualItem.Name != expectedItem.Name || Math.Abs(actualItem.Salary - expectedItem.Salary) > 0.001)
                        {
                            throw new InvalidOperationException($"Chyba dát v operácii #{operationNumber}: Hodnoty atribútov nájdeného záznamu nesedia s referenciou. Očakávané: {expectedItem}, Nájdené: {actualItem}");
                        }

                        seekFoundCount++;
                    }
                    else
                    {
                        // Hľadáme neexistujúci kľúč (väčší ako akékoľvek doteraz vygenerované ID)
                        int nonExistingId = nextId + random.Next(100, 100000);
                        var actualItem = hashFile.Seek(nonExistingId);

                        if (actualItem != null)
                        {
                            throw new InvalidOperationException($"Chyba Seek v operácii #{operationNumber}: Záznam s neexistujúcim kľúčom {nonExistingId} bol nesprávne nájdený!");
                        }

                        seekNotFoundCount++;
                    }
                }

                // 3. Kontrola celkovej integrity každých _checkInterval operácií alebo na konci
                if (operationNumber % _checkInterval == 0 || operationNumber == _operationsCount)
                {
                    // Overíme VŠETKY doteraz vložené záznamy
                    foreach (var refItem in referenceList)
                    {
                        var foundItem = hashFile.Seek(refItem.Id);
                        if (foundItem == null)
                        {
                            throw new InvalidOperationException($"Chyba integrity po operácii #{operationNumber}: Vložený záznam s kľúčom {refItem.Id} sa v dynamickom hešovacom súbore nenašiel.");
                        }

                        if (foundItem.Id != refItem.Id || foundItem.Name != refItem.Name || Math.Abs(foundItem.Salary - refItem.Salary) > 0.001)
                        {
                            throw new InvalidOperationException($"Chyba integrity po operácii #{operationNumber}: Záznam s kľúčom {refItem.Id} má poškodené dáta.");
                        }
                    }

                    Console.WriteLine($"[Op {operationNumber,5}/{_operationsCount}] Kontrola integrity OK (prvkov v subore: {referenceList.Count,4}, Vlozene: {writeCount,4}, Najdene: {seekFoundCount,4}, Nenajdene: {seekNotFoundCount,4})");
                }
            }

            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine("VSETKY OPERACIE A KONTROLY INTEGRITY PREBEHLI USPESNE!");
            Console.WriteLine($"Celkovo vykonane vlozenia: {writeCount}, uspesne hladania: {seekFoundCount}, overene nenajdenia: {seekNotFoundCount}");
            Console.WriteLine("--------------------------------------------------");

            // Ziskanie textoveho vypisu zo ShowAllInfo()
            string showAllOutput = hashFile.ShowAllInfo();

            // Ulozenie vystupu do vysledkoveho suboru
            string outputDir = Path.Combine(Environment.CurrentDirectory, "output");
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string resultTextFile = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(_outputFileName) + ".txt");

            if (File.Exists(resultTextFile))
            {
                File.Delete(resultTextFile);
            }

            File.WriteAllText(resultTextFile, showAllOutput, System.Text.Encoding.UTF8);
            Console.WriteLine($"Vystup ShowAllInfo bol uspesne ulozeny do suboru: {resultTextFile}");
        }
    }
}
