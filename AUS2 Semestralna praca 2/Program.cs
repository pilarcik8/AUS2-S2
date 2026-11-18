namespace AUS2_Semestralna_praca_2;

using AUS2_Semestralna_praca_2.Tester;

class Program
{
    static void Main(string[] args)
    {
        var tester = new DynamicHashFileTester();

        tester.TestDynamicHashFile(
            operationsCount: 10000,
            writeProbability: 60,
            seed: 420,
            blockFactor: 500,
            checkInterval: 1000,
            outputFileName: "vystupnySlovnikkk"
        );
    }
}
