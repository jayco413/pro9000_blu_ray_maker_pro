namespace BluRayMakerPro9000.IntegrationPoc
{
    /// <summary>Entry point of the P-04 proof-of-concept disc builder.</summary>
    public static class Program
    {
        /// <summary>Builds the PoC BDMV tree: <c>PocBuilder &lt;media dir&gt; &lt;output dir&gt;</c>.</summary>
        public static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("usage: PocBuilder <media dir> <output dir>");
                return 2;
            }

            PocDiscBuilder builder = new(args[0], args[1]);
            IReadOnlyList<string> report = builder.Build();
            foreach (string line in report)
            {
                Console.WriteLine(line);
            }

            File.WriteAllLines(Path.Combine(args[1], "build-report.txt"), report);
            return 0;
        }
    }
}
