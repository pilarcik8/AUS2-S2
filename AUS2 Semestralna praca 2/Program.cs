namespace AUS2_Semestralna_praca_2;

using Data.Tester;

class Program
{
    static void Main(string[] args)
    {
        var tester = new DynamicHashFileTester();

        tester.TestDynamicHashFile(
            operationsCount: 100000000,
            writeProbability: 50,
            deleteProbability: 40,
            findProbability: 10,
            seed: 20261201,
            blockFactor: 1,
            checkInterval: 1
        );
    }
}
