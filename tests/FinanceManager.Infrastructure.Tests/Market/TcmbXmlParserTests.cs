using System.Xml.Linq;
using FinanceManager.Infrastructure.Market;

namespace FinanceManager.Infrastructure.Tests.Market;

public class TcmbXmlParserTests
{
    // TCMB'nin gerçek bülten biçiminden kısaltılmış örnek (USD, JPY: 100 birim, XDR: alış/satış yok).
    private const string SampleXml = """
        <?xml version="1.0" encoding="UTF-8"?>
        <Tarih_Date Tarih="27.11.2026" Date="11/27/2026" Bulten_No="2026/224">
          <Currency CrossOrder="0" Kod="USD" CurrencyCode="USD">
            <Unit>1</Unit>
            <Isim>ABD DOLARI</Isim>
            <CurrencyName>US DOLLAR</CurrencyName>
            <ForexBuying>50.7466</ForexBuying>
            <ForexSelling>50.8380</ForexSelling>
            <BanknoteBuying>50.7111</BanknoteBuying>
            <BanknoteSelling>50.9143</BanknoteSelling>
          </Currency>
          <Currency CrossOrder="5" Kod="JPY" CurrencyCode="JPY">
            <Unit>100</Unit>
            <Isim>JAPON YENİ</Isim>
            <ForexBuying>31.6647</ForexBuying>
            <ForexSelling>31.8744</ForexSelling>
            <BanknoteBuying/>
            <BanknoteSelling/>
          </Currency>
          <Currency CrossOrder="18" Kod="XDR" CurrencyCode="XDR">
            <Unit>1</Unit>
            <Isim>ÖZEL ÇEKME HAKKI (SDR)</Isim>
            <ForexBuying/>
            <ForexSelling/>
          </Currency>
        </Tarih_Date>
        """;

    private static readonly FinanceManager.Application.Market.TcmbBulletin Bulletin = TcmbXmlParser.Parse(XDocument.Parse(SampleXml));

    [Fact]
    public void Parse_ReadsDateAndBulletinNumber()
    {
        Assert.Equal(new DateOnly(2026, 11, 27), Bulletin.Date);
        Assert.Equal("2026/224", Bulletin.BulletinNo);
    }

    [Fact]
    public void Parse_ReadsRatesWithInvariantDecimalPoint()
    {
        var usd = Bulletin.Rates.Single(r => r.CurrencyCode == "USD");
        Assert.Equal(50.7466m, usd.ForexBuying);
        Assert.Equal(50.9143m, usd.BanknoteSelling);
        Assert.Equal("ABD Doları", usd.Name);
    }

    [Fact]
    public void Parse_KeepsUnitAndTreatsEmptyElementsAsNull()
    {
        var jpy = Bulletin.Rates.Single(r => r.CurrencyCode == "JPY");
        Assert.Equal(100, jpy.Unit);
        Assert.Null(jpy.BanknoteBuying);
    }

    [Fact]
    public void Parse_SkipsRowsWithoutPrices()
    {
        Assert.DoesNotContain(Bulletin.Rates, r => r.CurrencyCode == "XDR");
    }
}
