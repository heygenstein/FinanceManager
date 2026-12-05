using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FinanceManager.Application.News;
using Microsoft.Extensions.Logging;

namespace FinanceManager.Infrastructure.News;

// tools/translator/server.py ile konuşur (yalnızca bu bilgisayarda, 127.0.0.1:5057).
// Sunucu kapalıysa null döner: haberler çevrilmeyi bekler, uygulama çalışmaya devam eder.
public class LocalTranslator(HttpClient http, ILogger<LocalTranslator> logger) : ITranslator
{
    private const int ChunkSize = 50;

    public async Task<IReadOnlyList<string>?> TranslateAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        var result = new List<string>(texts.Count);
        try
        {
            foreach (var chunk in texts.Chunk(ChunkSize))
            {
                // Gövde tek parça ve uzunluğu belli gönderilir: Python'un http.server'ı parça parça (chunked) gövdeyi okumaz.
                using var content = new StringContent(JsonSerializer.Serialize(new { texts = chunk }), Encoding.UTF8, "application/json");
                using var response = await http.PostAsync("translate", content, cancellationToken);
                response.EnsureSuccessStatusCode();
                var body = await response.Content.ReadFromJsonAsync<TranslateResponse>(cancellationToken);
                if (body?.Translations is not { } translations || translations.Count != chunk.Length) return null;
                result.AddRange(translations);
            }
            return result;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogDebug(ex, "Çeviri sunucusu yanıt vermedi");
            return null;
        }
    }

    private sealed record TranslateResponse(List<string> Translations);
}
