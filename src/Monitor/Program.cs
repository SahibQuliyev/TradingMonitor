using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Infrastructure.Loaders;

var testDir = Path.Combine(AppContext.BaseDirectory, "TestFiles");
Directory.CreateDirectory(testDir);

var csvPath = Path.Combine(testDir, "data.csv");
await File.WriteAllTextAsync(csvPath, """
    Date Open High Low Close Volume
    2013-5-20,30.16,30.39,30.02,30.17,1478200
    2013-5-17,29.77,30.26,29.77,30.26,2481400
    """);

var txtPath = Path.Combine(testDir, "data.txt");
await File.WriteAllTextAsync(txtPath, """
    Date;Open;High;Low;Close;Volume
    2013-5-20;30.16;30.39;30.02;30.17;1478200
    2013-5-17;29.77;30.26;29.77;30.26;2481400
    """);

var xmlPath = Path.Combine(testDir, "data.xml");
await File.WriteAllTextAsync(xmlPath, """
    <?xml version="1.0" encoding="utf-8" ?>
    <values>
        <value date="2013-5-20" open="30.16" high="30.39" low="30.02" close="30.17" volume="1478200" />
        <value date="2013-5-17" open="29.77" high="30.26" low="29.77" close="30.26" volume="2481400" />
    </values>
    """);

var loaders = new ITradeFileLoader[]
{
    new CsvTradeFileLoader(),
    new TxtTradeFileLoader(),
    new XmlTradeFileLoader()
};

foreach (var file in Directory.GetFiles(testDir))
{
    var ext = Path.GetExtension(file);
    var loader = loaders.FirstOrDefault(l => l.SupportedExtensions.Contains(ext));

    if (loader != null)
    {
        Console.WriteLine($"\n--- Testing loader for: {Path.GetFileName(file)} ---");
        var items = await loader.LoadAsync(file);

        foreach (var item in items)
        {
            Console.WriteLine($"Date: {item.Date}, Open: {item.Open}, Close: {item.Close}, Volume: {item.Volume}");
        }
    }
}
