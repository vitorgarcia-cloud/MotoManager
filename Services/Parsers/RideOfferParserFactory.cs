namespace MotoManager.Services.Parsers;

public class RideOfferParserFactory
{
    private readonly Dictionary<string, IRideOfferParser> _parsers;

    public RideOfferParserFactory(IEnumerable<IRideOfferParser> parsers)
    {
        _parsers = parsers.ToDictionary(p => p.PackageName, StringComparer.OrdinalIgnoreCase);
    }

    public IRideOfferParser? GetParser(string packageName)
    {
        if (string.IsNullOrWhiteSpace(packageName)) return null;
        return _parsers.TryGetValue(packageName, out var parser) ? parser : null;
    }

    public static RideOfferParserFactory CreateDefault()
    {
        return new RideOfferParserFactory(
        [
            new UberParser(),
            new NineNineParser(),
            new InDriveParser()
        ]);
    }
}
