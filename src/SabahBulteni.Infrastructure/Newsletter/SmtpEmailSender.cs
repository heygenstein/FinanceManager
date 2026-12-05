using SabahBulteni.Application.Newsletter;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace SabahBulteni.Infrastructure.Newsletter;

// SMTP ile e-posta gönderir (varsayılan: Gmail). Ayarlar user-secrets'tan gelir, repoya girmez:
//   Email:Username  gönderen Gmail adresi
//   Email:Password  Gmail "uygulama şifresi" (normal şifre DEĞİL; 2 adımlı doğrulama açıkken oluşturulur)
//   Email:FromName  (isteğe bağlı) gönderen adı, varsayılan "Sabah Bülteni"
//   Email:Host / Email:Port  (isteğe bağlı) varsayılan smtp.gmail.com / 587
public class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    private string? Username => configuration["Email:Username"];
    private string? Password => configuration["Email:Password"];
    private string Host => configuration["Email:Host"] ?? "smtp.gmail.com";
    private int Port => int.TryParse(configuration["Email:Port"], out var port) ? port : 587;
    private string FromName => configuration["Email:FromName"] ?? "Sabah Bülteni";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
    public string? FromAddress => IsConfigured ? Username : null;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (Username is not { Length: > 0 } username || string.IsNullOrWhiteSpace(username)
            || Password is not { Length: > 0 } password || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("E-posta ayarlı değil.");

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(FromName, username));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        // Hem HTML hem düz metin: HTML göstermeyen istemcilerde de okunur, spam filtreleri de bunu sever.
        mime.Body = new BodyBuilder { HtmlBody = message.Html, TextBody = message.Text }.ToMessageBody();

        // Protokol günlüğü (ProtocolLogger) bilerek kullanılmıyor: kimlik doğrulama satırları log'a düşmesin.
        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(Host, Port, SecureSocketOptions.StartTls, cancellationToken);
        await smtp.AuthenticateAsync(username, password, cancellationToken);
        await smtp.SendAsync(new SendRequest(mime), cancellationToken);   // MailKit 5: gönderim isteği nesnesi
        await smtp.DisconnectAsync(true, cancellationToken);
    }
}
