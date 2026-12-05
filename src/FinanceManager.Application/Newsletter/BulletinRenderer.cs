using System.Globalization;
using System.Text;
using FinanceManager.Application.Market;
using FinanceManager.Domain.Market;

namespace FinanceManager.Application.Newsletter;

// Baskıyı e-postaya çevirir: gazete görünümlü HTML + düz metin.
// E-posta istemcileri (Gmail, Outlook) modern CSS'i desteklemez: tablo düzeni, satır içi stiller,
// web fontu yerine Georgia ve sistem tek aralıklı fontları kullanılır.
public static class BulletinRenderer
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private const string Paper = "#f3efe4", Ink = "#26221c", Muted = "#7a7264", Rule = "#d6cfbf", Up = "#2f7d4f", Down = "#b5442f", Brand = "#2f4f8f";
    private const string Serif = "Georgia,'Times New Roman',serif";
    private const string Mono = "Consolas,'Courier New',monospace";
    private const string Sans = "'Segoe UI',Helvetica,Arial,sans-serif";

    // Yalnızca HTML için tehlikeli karakterler kaçışlanır. WebUtility.HtmlEncode "ü, ç, ö" gibi harfleri de
    // "&#252;" biçimine çevirir; bu, e-postayı şişirir ve bazı istemcilerde okunmayı bozar.
    public static string E(string? text) => (text ?? "")
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");

    public static string Subject(BulletinEdition e)
        => $"Sabah Bülteni · {e.Date.ToString("d MMMM dddd", Tr)}: {Truncate(e.Headline, 70)}";

    public static string Html(BulletinEdition e)
    {
        var html = new StringBuilder();
        html.Append($"""
            <!doctype html><html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{E(Subject(e))}</title></head>
            <body style="margin:0;padding:0;background:{Paper};">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Paper};"><tr><td align="center" style="padding:24px 12px;">
            <table role="presentation" width="640" cellpadding="0" cellspacing="0" style="max-width:640px;width:100%;color:{Ink};font-family:{Sans};">
            <tr><td style="font-family:{Mono};font-size:11px;letter-spacing:2px;color:{Muted};text-transform:uppercase;padding-bottom:8px;">
              Sayı {e.IssueNumber} · Arkadaş baskısı<span style="float:right;">{E(e.Date.ToString("d MMMM yyyy, dddd", Tr))}</span></td></tr>
            <tr><td align="center" style="border-top:3px double {Ink};border-bottom:1px solid {Ink};padding:14px 0 10px;">
              <div style="font-family:{Serif};font-size:44px;font-weight:bold;letter-spacing:-1px;line-height:1;">Sabah Bülteni</div>
              <div style="font-family:{Serif};font-style:italic;font-size:13px;color:{Muted};padding-top:6px;">Piyasalar, KAP ve halka arzlar; her sabah</div></td></tr>
            <tr><td style="padding:20px 0 6px;">
              <div style="font-size:11px;font-weight:bold;letter-spacing:2px;color:{Brand};text-transform:uppercase;">Günün manşeti</div>
              <div style="font-family:{Serif};font-size:28px;font-weight:bold;line-height:1.15;padding-top:6px;">{E(e.Headline)}</div>
            """);
        if (e.Paragraph is { Length: > 0 } paragraph)
            html.Append($"""<p style="font-size:15px;line-height:1.6;margin:12px 0 0;border-top:1px solid {Rule};padding-top:12px;">{E(paragraph)}</p>""");
        html.Append("</td></tr>");

        // Piyasalar
        if (e.Quotes.Count > 0)
        {
            html.Append(Section("Piyasalar"));
            html.Append($"""<tr><td><table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="font-size:14px;">""");
            foreach (var q in e.Quotes)
            {
                var up = q.ChangePercent >= 0;
                html.Append($"""
                    <tr><td style="padding:6px 0;border-bottom:1px solid {Rule};">{E(q.Name)}</td>
                    <td align="right" style="padding:6px 0;border-bottom:1px solid {Rule};font-family:{Mono};">{E(Price(q))}</td>
                    <td align="right" width="90" style="padding:6px 0;border-bottom:1px solid {Rule};font-family:{Mono};color:{(up ? Up : Down)};">{(up ? "▲" : "▼")} %{Math.Abs(q.ChangePercent).ToString("0.00", Tr)}</td></tr>
                    """);
            }
            html.Append($"""</table><div style="font-size:11px;font-style:italic;color:{Muted};padding-top:6px;">{E(e.GeneratedAt.ToOffset(TimeSpan.FromHours(3)).ToString("HH:mm", Tr))} itibarıyla. Borsa ve emtia ~15 dk gecikmeli. Kaynak: Yahoo Finance.</div></td></tr>""");
        }

        // TCMB
        if (e.Rates is { } rates && rates.Rates.Count > 0)
        {
            html.Append(Section("TCMB gösterge kurları"));
            html.Append($"""<tr><td><table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="font-size:14px;">""");
            html.Append($"""<tr style="font-size:11px;color:{Muted};"><td>Döviz</td><td align="right">Alış</td><td align="right">Satış</td></tr>""");
            foreach (var r in rates.Rates.Where(r => r.CurrencyCode is "USD" or "EUR" or "GBP" or "CHF"))
                html.Append($"""
                    <tr><td style="padding:5px 0;border-bottom:1px solid {Rule};font-family:{Mono};">{E(r.CurrencyCode)} <span style="font-family:{Sans};color:{Muted};font-size:12px;">{E(r.Name)}</span></td>
                    <td align="right" style="padding:5px 0;border-bottom:1px solid {Rule};font-family:{Mono};">{Rate(r.ForexBuying)}</td>
                    <td align="right" style="padding:5px 0;border-bottom:1px solid {Rule};font-family:{Mono};">{Rate(r.ForexSelling)}</td></tr>
                    """);
            html.Append($"""</table><div style="font-size:11px;font-style:italic;color:{Muted};padding-top:6px;">{E(rates.Date.ToString("d MMMM yyyy", Tr))} tarihli bülten (Sayı {E(rates.BulletinNo)}). Kaynak: TCMB.</div></td></tr>""");
        }

        // KAP
        html.Append(Section("KAP'tan önemli bildirimler"));
        html.Append("<tr><td>");
        if (e.Kap.Count == 0)
            html.Append($"""<div style="font-family:{Serif};font-style:italic;color:{Muted};">Son 24 saatte önemli bildirim yok.</div>""");
        foreach (var d in e.Kap)
            html.Append($"""
                <div style="padding:7px 0;border-bottom:1px solid {Rule};">
                  <span style="font-family:{Mono};font-size:12px;color:{Muted};">{E(d.PublishedAt.ToOffset(TimeSpan.FromHours(3)).ToString("dd.MM HH:mm", Tr))}</span>
                  <span style="font-family:{Mono};font-size:12px;font-weight:bold;">&nbsp;{E(string.Join(" · ", d.StockCodes))}</span>
                  <span style="font-size:13px;">&nbsp;{E(d.Company)}</span><br>
                  <a href="{E(d.Url)}" style="font-family:{Serif};font-size:15px;font-weight:bold;color:{Ink};text-decoration:none;">{E(d.Subject)}</a>
                  {(d.Summary is { Length: > 0 } s ? $"""<div style="font-size:13px;color:{Muted};">{E(Truncate(s, 160))}</div>""" : "")}
                </div>
                """);
        html.Append("</td></tr>");

        // Halka arz
        html.Append(Section("Halka arz"));
        html.Append($"""<tr><td style="font-size:14px;line-height:1.6;">{E($"{e.Ipo.InReview} başvuru SPK incelemesinde.")}""");
        if (e.Ipo.Approvals.Count > 0) html.Append($"<br><b>Yeni onay:</b> {E(string.Join(", ", e.Ipo.Approvals))}");
        if (e.Ipo.NewApplications.Count > 0) html.Append($"<br><b>Yeni başvuru:</b> {E(string.Join(", ", e.Ipo.NewApplications))}");
        if (e.Ipo.Approvals.Count == 0 && e.Ipo.NewApplications.Count == 0)
            html.Append($"""<br><span style="font-style:italic;color:{Muted};">Son günlerde yeni onay ya da başvuru yok.</span>""");
        html.Append("</td></tr>");

        // Haber bandı
        if (e.News.Count > 0)
        {
            html.Append(Section("Haber bandı"));
            html.Append("<tr><td>");
            foreach (var n in e.News.Where(n => IsHttps(n.Url)))
                html.Append($"""
                    <div style="padding:6px 0;border-bottom:1px solid {Rule};">
                      <span style="font-size:11px;letter-spacing:1px;color:{Muted};text-transform:uppercase;">{E(n.PublishedAt.ToOffset(TimeSpan.FromHours(3)).ToString("HH:mm", Tr))} · {E(n.Source)}</span><br>
                      <a href="{E(n.Url)}" style="font-family:{Serif};font-size:15px;color:{Ink};text-decoration:none;">{E(n.Title)}</a>
                    </div>
                    """);
            html.Append("</td></tr>");
        }

        html.Append($"""
            <tr><td style="border-top:3px solid {Ink};margin-top:24px;padding-top:12px;font-size:11px;line-height:1.6;color:{Muted};">
              <b style="color:{Ink};letter-spacing:2px;">KÜNYE ·</b> Sabah Bülteni kişisel bir projedir; veriler herkese açık kaynaklardan (Yahoo Finance, TCMB, KAP, SPK, AA, Bloomberg HT, TRT Haber, Dünya) otomatik derlenir.
              Haberlerin yalnızca başlıkları ve bağlantıları paylaşılır. <b>Bu bülten yatırım tavsiyesi değildir.</b>
              Almak istemiyorsan bu e-postayı yanıtlaman yeterli.
            </td></tr>
            </table></td></tr></table></body></html>
            """);
        return html.ToString();
    }

    public static string Text(BulletinEdition e)
    {
        var t = new StringBuilder();
        t.AppendLine($"SABAH BÜLTENİ · Sayı {e.IssueNumber} · {e.Date.ToString("d MMMM yyyy, dddd", Tr)}");
        t.AppendLine(new string('=', 60)).AppendLine();
        t.AppendLine(e.Headline);
        if (e.Paragraph is { Length: > 0 } p) t.AppendLine().AppendLine(p);

        if (e.Quotes.Count > 0)
        {
            t.AppendLine().AppendLine("PİYASALAR");
            foreach (var q in e.Quotes)
                t.AppendLine($"  {q.Name,-14} {Price(q),14}  {(q.ChangePercent >= 0 ? "▲" : "▼")} %{Math.Abs(q.ChangePercent).ToString("0.00", Tr)}");
        }
        if (e.Rates is { } rates)
        {
            t.AppendLine().AppendLine($"TCMB ({rates.Date.ToString("d MMMM", Tr)})");
            foreach (var r in rates.Rates.Where(r => r.CurrencyCode is "USD" or "EUR" or "GBP" or "CHF"))
                t.AppendLine($"  {r.CurrencyCode}  alış {Rate(r.ForexBuying)}  satış {Rate(r.ForexSelling)}");
        }
        t.AppendLine().AppendLine("KAP'TAN ÖNEMLİ BİLDİRİMLER");
        if (e.Kap.Count == 0) t.AppendLine("  Son 24 saatte önemli bildirim yok.");
        foreach (var d in e.Kap) t.AppendLine($"  {string.Join(", ", d.StockCodes)}: {d.Subject}\n    {d.Url}");
        t.AppendLine().AppendLine("HALKA ARZ").AppendLine($"  {e.Ipo.InReview} başvuru SPK incelemesinde.");
        foreach (var a in e.Ipo.Approvals) t.AppendLine($"  Yeni onay: {a}");
        foreach (var a in e.Ipo.NewApplications) t.AppendLine($"  Yeni başvuru: {a}");
        if (e.News.Count > 0)
        {
            t.AppendLine().AppendLine("HABER BANDI");
            foreach (var n in e.News) t.AppendLine($"  [{n.Source}] {n.Title}\n    {n.Url}");
        }
        t.AppendLine().AppendLine("Bu bülten yatırım tavsiyesi değildir. Almak istemiyorsan bu e-postayı yanıtlaman yeterli.");
        return t.ToString();
    }

    private static string Section(string title)
        => $"""<tr><td style="padding:26px 0 8px;"><div style="border-top:3px solid {Ink};padding-top:6px;font-family:{Serif};font-size:20px;font-weight:bold;">{E(title)}</div></td></tr>""";

    private static string Price(MarketQuote q)
    {
        var digits = q.Price != 0 && Math.Abs(q.Price) < 1 ? "N4" : "N2";
        var number = q.Price.ToString(digits, Tr);
        if (q.AssetClass == MarketAssetClass.Index) return number;
        return q.Currency switch { "TRY" => $"₺{number}", "USD" => $"${number}", "EUR" => $"€{number}", _ => number };
    }

    private static string Rate(decimal? value) => value?.ToString("N4", Tr) ?? "—";

    private static bool IsHttps(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https";

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
}
