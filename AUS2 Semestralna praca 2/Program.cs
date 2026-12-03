namespace AUS2_Semestralna_praca_2;

using Data.DataStructures.DymHashFile;
using Data.Tester;

class Program
{
    static void Main(string[] args)
    {
        var tester = new DynamicHashFileTester();

        TestMergeTailBlockRegression();

        int[] blockFactors = { 1, 2, 3, 5, 8 };

        for (int seed = 20261201; seed <= 20261205; seed++)
        {
            foreach (int blockFactor in blockFactors)
            {
                tester.TestDynamicHashFile(
                    operationsCount: 100000000,
                    writeProbability: 50,
                    deleteProbability: 40,
                    findProbability: 10,
                    seed: seed,
                    blockFactor: blockFactor,
                    checkInterval: 1
                );
            }
        }
    }

    private static void TestMergeTailBlockRegression()
    {
        const int blockFactor = 1;
        var operations = new (bool Insert, int Id, string Name)[]
        {
            (true,  -723761286, "First"),
            (true,  -687499769, "Second"),
            (false, -723761286, string.Empty),
            (true,  -778408791, "Third"),
            (false, -687499769, string.Empty)
        };

        string testDirectory = Path.Combine(
            Path.GetTempPath(), "dynamic-hash-merge-regression-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(testDirectory);

        try
        {
            using var hashFile = new DynamicHashFile<int, PersonRecord>(
                Path.Combine(testDirectory, "regression.bin"), blockFactor, new IntKeyToBitArray());
            var expected = new Dictionary<int, PersonRecord>();
            var deletedIds = new HashSet<int>();

            foreach (var operation in operations)
            {
                if (operation.Insert)
                {
                    var record = new PersonRecord(operation.Id, operation.Name, 77);
                    hashFile.Write(record);
                    expected.Add(operation.Id, record);
                }
                else
                {
                    hashFile.Delete(operation.Id);
                    expected.Remove(operation.Id);
                    deletedIds.Add(operation.Id);
                }

                foreach (var pair in expected)
                {
                    PersonRecord? actual = hashFile.Find(pair.Key);
                    if (actual == null || actual.Id != pair.Value.Id || actual.Name != pair.Value.Name ||
                        Math.Abs(actual.Salary - pair.Value.Salary) > 0.001)
                    {
                        throw new InvalidOperationException(
                            $"Merge regression failed after {(operation.Insert ? "Write" : "Delete")}({operation.Id}): " +
                            $"expected record {pair.Key} was missing or corrupted.");
                    }
                }

                foreach (int deletedId in deletedIds)
                {
                    if (hashFile.Find(deletedId) != null)
                    {
                        throw new InvalidOperationException(
                            $"Merge regression failed: deleted record {deletedId} was still found.");
                    }
                }
            }
        }
        finally
        {
            if (Directory.Exists(testDirectory))
                Directory.Delete(testDirectory, recursive: true);
        }

        Console.WriteLine("Merge/collapse regression passed (5 operations, block factor 1).");
    }
}
