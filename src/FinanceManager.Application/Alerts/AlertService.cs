using FinanceManager.Application.Common;
using FinanceManager.Application.Ipo;
using FinanceManager.Application.Market;
using FinanceManager.Application.News;
using FinanceManager.Domain.Alerts;
using FinanceManager.Domain.News;

namespace FinanceManager.Application.Alerts;

public class AlertService(
    IAlertRepository rules,
    INotificationRepository notifications,
    IInstrumentRepository instruments,
    PriceHistoryService history,
    IMarketDataProvider market,
    IDisclosureRepository disclosures,
    IIpoRepository ipo,
    NotificationDispatcher dispatcher,
    TimeProvider time)
{
    public const int MaxRules = 50;

    private static bool IsPriceRule(AlertType type) => type is AlertType.PriceAbove or AlertType.PriceBelow or AlertType.DailyMoveAbove;

    // --- Kurallar ---

    public async Task<IReadOnlyList<AlertRuleView>> GetRulesAsync(CancellationToken cancellationToken = default)
    {
        var list = await rules.GetRulesAsync(cancellationToken);
        var views = new List<AlertRuleView>(list.Count);
        foreach (var r in list)
        {
            var instrument = r.Symbol is null ? null : await instruments.GetBySymbolAsync(r.Symbol, cancellationToken);
            var name = instrument?.Name ?? r.Symbol;
            views.Add(new AlertRuleView(r.Id, r.Type, r.Symbol, name, r.Threshold, r.IsActive, r.CreatedAt, r.LastTriggeredAt,
                AlertEvaluator.Describe(r.Type, name, r.Threshold, instrument?.Currency ?? "TRY")));
        }
        return views;
    }

    public async Task<int> CreateRuleAsync(CreateAlertRule request, CancellationToken cancellationToken = default)
    {
        var existing = await rules.GetRulesAsync(cancellationToken);
        if (existing.Count >= MaxRules) throw new BusinessRuleException($"En fazla {MaxRules} alarm kurulabilir.");

        string? symbol = null;
        decimal? threshold = null;

        if (IsPriceRule(request.Type))
        {
            if (string.IsNullOrWhiteSpace(request.Symbol)) throw new BusinessRuleException("Fiyat alarmı için bir menkul seçin.");
            if (request.Threshold is not > 0) throw new BusinessRuleException("Eşik sıfırdan büyük olmalı.");
            if (request.Type == AlertType.DailyMoveAbove && request.Threshold > 50)
                throw new BusinessRuleException("Günlük hareket eşiği en fazla %50 olabilir.");

            symbol = WatchlistService.NormalizeSymbol(request.Symbol);
            // Sembol kaynakta doğrulanır; araç kayıtlı değilse geçmişiyle birlikte kaydedilir.
            var instrument = await instruments.GetBySymbolAsync(symbol, cancellationToken)
                             ?? await history.CreateFromSourceAsync(symbol, cancellationToken)
                             ?? throw new BusinessRuleException($"“{symbol}” sembolü veri kaynağında bulunamadı.");
            symbol = instrument.Symbol;
            threshold = request.Threshold;
        }
        else if (existing.Any(r => r.Type == request.Type))
        {
            throw new BusinessRuleException("Bu alarm zaten kurulu.");
        }

        var rule = await rules.AddRuleAsync(new AlertRule
        {
            Type = request.Type, Symbol = symbol, Threshold = threshold, IsActive = true, CreatedAt = time.GetUtcNow()
        }, cancellationToken);
        return rule.Id;
    }

    public async Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var rule = await rules.GetRuleAsync(id, cancellationToken) ?? throw new BusinessRuleException("Alarm bulunamadı.");
        rule.IsActive = isActive;
        await rules.UpdateRuleAsync(rule, cancellationToken);
    }

    public async Task DeleteRuleAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await rules.DeleteRuleAsync(id, cancellationToken)) throw new BusinessRuleException("Alarm bulunamadı.");
    }

    // --- Değerlendirme (zamanlanmış iş) ---

    public async Task<int> EvaluateAsync(CancellationToken cancellationToken = default)
    {
        var active = (await rules.GetRulesAsync(cancellationToken)).Where(r => r.IsActive).ToList();
        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var created = 0;

        async Task Raise(AlertRule rule, AlertMessage message)
        {
            var isNew = await notifications.AddIfNewAsync(new Notification
            {
                AlertRuleId = rule.Id, Kind = NotificationKind.Alert, Title = message.Title, Body = message.Body,
                Url = message.Url, CreatedAt = now, DedupKey = message.DedupKey
            }, cancellationToken);
            if (!isNew) return;
            created++;
            rule.LastTriggeredAt = now;
            await rules.UpdateRuleAsync(rule, cancellationToken);
        }

        // Fiyat kuralları: aynı sembol için tek fiyat isteği.
        foreach (var group in active.Where(r => IsPriceRule(r.Type) && r.Symbol is not null).GroupBy(r => r.Symbol!))
        {
            var instrument = await instruments.GetBySymbolAsync(group.Key, cancellationToken);
            if (instrument is null) continue;
            var quote = await market.GetQuoteAsync(instrument.Symbol, instrument.Name, instrument.AssetClass, cancellationToken);
            if (quote is null) continue;
            foreach (var rule in group)
                if (AlertEvaluator.EvaluatePrice(rule, quote, today) is { } message)
                    await Raise(rule, message);
        }

        // KAP: takip listesindeki şirketler (son 1 gün).
        var kapRule = active.FirstOrDefault(r => r.Type == AlertType.WatchlistDisclosure);
        if (kapRule is not null)
        {
            var codes = (await instruments.GetWatchlistAsync(cancellationToken))
                .Select(w => w.Instrument!.Symbol)
                .Where(s => s.EndsWith(".IS", StringComparison.OrdinalIgnoreCase))
                .Select(s => s[..^3].ToUpperInvariant())
                .ToHashSet();
            var recent = await disclosures.GetSinceAsync(now.AddDays(-1), DisclosureImportance.Normal, cancellationToken);
            foreach (var message in AlertEvaluator.EvaluateDisclosures(kapRule, recent.Select(d => (d, d.Codes.Any(codes.Contains)))))
                await Raise(kapRule, message);
        }

        // Halka arz
        var ipoRules = active.Where(r => r.Type is AlertType.IpoApproved or AlertType.IpoApplication).ToList();
        if (ipoRules.Count > 0)
        {
            var applications = await ipo.GetAllAsync(cancellationToken);
            foreach (var rule in ipoRules)
                foreach (var message in AlertEvaluator.EvaluateIpo(rule, applications))
                    await Raise(rule, message);
        }

        await dispatcher.SendPendingAsync(cancellationToken);
        return created;
    }

    // --- Bildirim kutusu ---

    public async Task<IReadOnlyList<NotificationView>> GetNotificationsAsync(int limit, CancellationToken cancellationToken = default)
        => (await notifications.GetLatestAsync(Math.Clamp(limit, 1, 200), cancellationToken))
            .Select(n => new NotificationView(n.Id, n.Kind, n.Title, n.Body, n.Url, n.CreatedAt, n.ReadAt is not null, n.SentToTelegramAt is not null))
            .ToList();

    public Task<int> CountUnreadAsync(CancellationToken cancellationToken = default) => notifications.CountUnreadAsync(cancellationToken);

    public Task MarkAllReadAsync(CancellationToken cancellationToken = default) => notifications.MarkAllReadAsync(time.GetUtcNow(), cancellationToken);
}
