using System.Net;
using FinanceManager.Domain.Alerts;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Application.Alerts;

// Henüz dışarı gönderilmemiş bildirimleri ayarlı kanallara (Telegram) iletir.
// Kanal ayarlı değilse bildirimler yalnızca uygulamanın bildirim kutusunda kalır.
public class NotificationDispatcher(
    INotificationRepository notifications,
    IEnumerable<INotificationChannel> channels,
    TimeProvider time,
    ILogger<NotificationDispatcher> logger)
{
    public async Task<int> SendPendingAsync(CancellationToken cancellationToken = default)
    {
        var channel = channels.FirstOrDefault(c => c.IsConfigured);
        if (channel is null) return 0;

        // Bilgisayar günlerce kapalı kaldıysa eski alarmları topluca göndermeyelim: son 12 saat.
        var pending = await notifications.GetUnsentAsync(time.GetUtcNow().AddHours(-12), 20, cancellationToken);
        var sent = 0;
        foreach (var n in pending)
        {
            try
            {
                await channel.SendAsync(Format(n), cancellationToken);
                await notifications.MarkSentAsync(n.Id, time.GetUtcNow(), cancellationToken);
                sent++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bir sonraki çalışmada yeniden denenir; alarm kutusu etkilenmez.
                logger.LogWarning(ex, "Bildirim {Channel} kanalına gönderilemedi: {NotificationId}", channel.Name, n.Id);
                break;
            }
        }
        return sent;
    }

    public async Task SendTestAsync(CancellationToken cancellationToken = default)
    {
        var channel = channels.FirstOrDefault(c => c.IsConfigured)
            ?? throw new Common.BusinessRuleException("Telegram ayarlı değil. Alarmlar sayfasındaki kurulum adımlarına bakın.");
        await channel.SendAsync("<b>Sabah Bülteni</b>\nDeneme mesajı: Telegram bağlantısı çalışıyor.", cancellationToken);
    }

    public IReadOnlyList<ChannelStatus> GetStatuses() => channels.Select(c => new ChannelStatus(c.Name, c.IsConfigured)).ToList();

    // Telegram HTML biçimi: kalın başlık, gövde, varsa bağlantı. Metinler kaçışlanır (< > & karakterleri).
    public static string Format(Notification n)
    {
        var html = $"<b>{WebUtility.HtmlEncode(n.Title)}</b>\n{WebUtility.HtmlEncode(n.Body)}";
        if (n.Url is { Length: > 0 } url && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https")
            html += $"\n<a href=\"{WebUtility.HtmlEncode(url)}\">Ayrıntı</a>";
        return html;
    }
}
