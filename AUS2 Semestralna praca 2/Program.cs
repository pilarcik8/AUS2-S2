namespace AUS2_Semestralna_praca_2;

using Data.Tester;

class Program
{
    static void Main(string[] args)
    {
        var tester = new DynamicHashFileTester();

        tester.TestDynamicHashFile(
            operationsCount: 100,
            writeProbability: 50,
            deleteProbability: 40,
            findProbability: 10,
            seed: 1,
            blockFactor: 50,
            checkInterval: 1
        );
    }
}
