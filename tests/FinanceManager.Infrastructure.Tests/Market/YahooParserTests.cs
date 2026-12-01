using System.Text.Json;
using FinanceManager.Domain.Market;
using FinanceManager.Infrastructure.Market;

namespace FinanceManager.Infrastructure.Tests.Market;

public class YahooParserTests
{
    // Yahoo chart yanıtının kısaltılmış hali: 3 gün, ortadaki gün işlem yok (null).
    // gmtoffset = 10800 (UTC+3, İstanbul): 1796020200 = 30.11.2026 07:30 UTC = 10:30 İstanbul.
    private const string DailyJson = """
        {"chart":{"result":[{
          "meta":{"currency":"TRY","symbol":"THYAO.IS","fullExchangeName":"Istanbul","instrumentType":"EQUITY",
                  "longName":"Türk Hava Yollari Anonim Ortakligi","shortName":"TURK HAVA YOLLARI","gmtoffset":10800},
          "timestamp":[1795933800,1796020200,1796106600],
          "indicators":{"quote":[{
            "open":[310.0,null,316.0],"high":[312.5,null,320.0],"low":[309.0,null,315.0],
            "close":[311.5,null,319.25],"volume":[1000,null,2500]}]}
        }],"error":null}}
        """;

    private const string SearchJson = """
        {"quotes":[
          {"symbol":"ASELS.IS","shortname":"ASELSAN","longname":"ASELSAN Elektronik Sanayi ve Ticaret Anonim Sirketi","quoteType":"EQUITY","exchDisp":"IST"},
          {"symbol":"ASLN","shortname":"Aslan Inc","quoteType":"EQUITY","exchDisp":"NASDAQ"},
          {"symbol":"ASELS.IS260C","shortname":"Opsiyon","quoteType":"OPTION","exchDisp":"IST"}
        ]}
        """;

    [Fact]
    public void ParseDaily_ReadsBarsAndSkipsEmptyDays()
    {
        var history = YahooParser.ParseDaily(JsonDocument.Parse(DailyJson).RootElement);

        Assert.Equal(2, history.Bars.Count);
        Assert.Equal(new DateOnly(2026, 11, 29), history.Bars[0].Date);
        Assert.Equal(311.5m, history.Bars[0].Close);
        Assert.Equal(new DateOnly(2026, 12, 1), history.Bars[1].Date);
        Assert.Equal(2500, history.Bars[1].Volume);
    }

    [Fact]
    public void ParseDaily_ReadsInstrumentInfoWithCleanName()
    {
        var info = YahooParser.ParseDaily(JsonDocument.Parse(DailyJson).RootElement).Instrument;

        Assert.Equal("THYAO.IS", info.Symbol);
        Assert.Equal("Türk Hava Yollari", info.Name);
        Assert.Equal(MarketAssetClass.Equity, info.AssetClass);
        Assert.Equal("TRY", info.Currency);
    }

    [Fact]
    public void ParseSearch_PutsBorsaIstanbulFirstAndDropsOptions()
    {
        var results = YahooParser.ParseSearch(JsonDocument.Parse(SearchJson).RootElement);

        Assert.Equal(["ASELS.IS", "ASLN"], results.Select(r => r.Symbol));
        Assert.Equal("ASELSAN Elektronik", results[0].Name);
    }

    [Theory]
    [InlineData("INDEX", MarketAssetClass.Index)]
    [InlineData("CURRENCY", MarketAssetClass.Currency)]
    [InlineData("FUTURE", MarketAssetClass.Commodity)]
    [InlineData("CRYPTOCURRENCY", MarketAssetClass.Crypto)]
    [InlineData("ETF", MarketAssetClass.Fund)]
    [InlineData("EQUITY", MarketAssetClass.Equity)]
    public void MapAssetClass_MapsYahooTypes(string yahooType, MarketAssetClass expected)
    {
        Assert.Equal(expected, YahooParser.MapAssetClass(yahooType));
    }

    [Theory]
    [InlineData("Koç Holding A.S.", "Koç Holding")]
    [InlineData("BIM Birlesik Magazalar A.S.", "BIM Birlesik Magazalar")]
    [InlineData("Bitcoin USD", "Bitcoin USD")]
    public void CleanName_RemovesLegalSuffixes(string raw, string expected)
    {
        Assert.Equal(expected, YahooParser.CleanName(raw));
    }
}
