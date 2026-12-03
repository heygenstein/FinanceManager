using System.Net.Http.Json;
using FinanceManager.Application.Alerts;
using Microsoft.Extensions.Configuration;

namespace FinanceManager.Infrastructure.Alerts;

// Telegram Bot API ile mesaj gönderir. Ayarlar user-secrets'tan gelir (repoya hiç girmez):
//   Telegram:BotToken  BotFather'ın verdiği anahtar
//   Telegram:ChatId    mesajların gideceği sohbet (senin kullanıcı kimliğin)
// İkisinden biri yoksa kanal "ayarlı değil" sayılır ve hiçbir şey gönderilmez.
public class TelegramChannel(HttpClient http, IConfiguration configuration) : INotificationChannel
{
    private string? Token => configuration["Telegram:BotToken"];
    private string? ChatId => configuration["Telegram:ChatId"];

    public string Name => "Telegram";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Token) && !string.IsNullOrWhiteSpace(ChatId);

    public async Task SendAsync(string html, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured) throw new InvalidOperationException("Telegram ayarlı değil.");

        // Anahtar adresin içinde: bu istemcinin istek logları kapalı (DependencyInjection.cs), hata mesajına da konmaz.
        // Adres mutlak kurulur: anahtar "123456:ABC..." biçiminde olduğu için göreli "bot123456:ABC.../sendMessage"
        // adresi, "bot123456:" şemalı mutlak bir adres sanılır ve istek Telegram'a hiç gitmez.
        var url = new Uri($"{http.BaseAddress!.AbsoluteUri.TrimEnd('/')}/bot{Token}/sendMessage");
        using var response = await http.PostAsJsonAsync(url, new
        {
            chat_id = ChatId,
            text = html.Length > 4000 ? html[..4000] : html,   // Telegram sınırı 4096 karakter
            parse_mode = "HTML",
            disable_web_page_preview = true
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            // Telegram'ın kendi açıklaması anahtarı içermez ("chat not found", "Unauthorized" gibi).
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Telegram {(int)response.StatusCode}: {(detail.Length > 300 ? detail[..300] : detail)}");
        }
    }
}
