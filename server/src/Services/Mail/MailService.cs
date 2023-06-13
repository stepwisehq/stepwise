using MailKit.Net.Smtp;
using MailKit.Security;
// using MailKitDemo.Configuration;
// using MailKitDemo.Models;
using Microsoft.Extensions.Options;
using MimeKit;
// using RazorEngineCore;

using StepWise.Configuration.Options;

namespace StepWise.Services.Mail;

public record MailData {
    // Receiver
    public List<(string name, string address)> To { get; init; } = new();
    public List<(string name, string address)> Bcc { get; init; } = new();
    public List<(string name, string address)> Cc { get; init; } = new();

    // Sender
    public (string name, string address)? From { get; init; }
    public (string name, string address)? Sender { get; init; }
    public (string name, string address)? ReplyTo { get; init; }

    // Content
    public string Subject { get; init; }
    public string? Body { get; init; }
}

public interface IMailService {
    Task<bool> Send(MimeMessage mail, CancellationToken ct);
    // Task<bool> SendAsync(MailData mailData, CancellationToken ct);
    // Task<bool> SendWithAttachmentsAsync(MailDataWithAttachments mailData, CancellationToken ct);
    // string GetEmailTemplate<T>(string emailTemplate, T emailTemplateModel);
}

public class MailKitMailService : IMailService {
    private readonly MailOptions _settings;

    public MailKitMailService(IOptions<MailOptions> settings)
    {
        _settings = settings.Value;
    }

    public async Task<bool> Send(MimeMessage mail, CancellationToken ct) {
        if (mail.From.Count == 0)
            mail.From.Add(new MailboxAddress(_settings.DefaultFromName, _settings.DefaultFromAddress));
        if (mail.ReplyTo.Count == 0)
            mail.ReplyTo.Add(new MailboxAddress(_settings.DefaultReplyName, _settings.DefaultReplyAddress));

        return await SendRaw(mail, ct);
    }

    public async Task<bool> SendRaw(MimeMessage mail, CancellationToken ct) {
        using var smtp = new SmtpClient();

        if (_settings.Smtp.UseTls)
        {
            await smtp.ConnectAsync(_settings.Smtp.Host, _settings.Smtp.Port, SecureSocketOptions.SslOnConnect, ct);
        }
        else if (_settings.Smtp.UseStartTls)
        {
            await smtp.ConnectAsync(_settings.Smtp.Host, _settings.Smtp.Port, SecureSocketOptions.StartTls, ct);
        }
        else {
        Console.WriteLine($"Connecting to {_settings.Smtp.Host}:{_settings.Smtp.Port}");
            await smtp.ConnectAsync(_settings.Smtp.Host, _settings.Smtp.Port, SecureSocketOptions.None, ct);
        }

        if (_settings.Smtp.Username is not null)
            await smtp.AuthenticateAsync(_settings.Smtp.Username, _settings.Smtp.Password, ct);

        await smtp.SendAsync(mail, ct);
        await smtp.DisconnectAsync(true, ct);

        return true;
    }

    // public async Task<bool> SendWithAttachmentsAsync(MailDataWithAttachments mailData, CancellationToken ct = default)
    // {
    //     try
    //     {
    //         // Initialize a new instance of the MimeKit.MimeMessage class
    //         var mail = new MimeMessage();
    //
    //         #region Sender / Receiver
    //         // Sender
    //         mail.From.Add(new MailboxAddress(_settings.DisplayName, mailData.From ?? _settings.From));
    //         mail.Sender = new MailboxAddress(mailData.DisplayName ?? _settings.DisplayName, mailData.From ?? _settings.From);
    //
    //         // Receiver
    //         foreach (string mailAddress in mailData.To)
    //             mail.To.Add(MailboxAddress.Parse(mailAddress));
    //
    //         // Set Reply to if specified in mail data
    //         if (!string.IsNullOrEmpty(mailData.ReplyTo))
    //             mail.ReplyTo.Add(new MailboxAddress(mailData.ReplyToName, mailData.ReplyTo));
    //
    //         // BCC
    //         // Check if a BCC was supplied in the request
    //         if (mailData.Bcc != null)
    //         {
    //             // Get only addresses where value is not null or with whitespace. x = value of address
    //             foreach (string mailAddress in mailData.Bcc.Where(x => !string.IsNullOrWhiteSpace(x)))
    //                 mail.Bcc.Add(MailboxAddress.Parse(mailAddress.Trim()));
    //         }
    //
    //         // CC
    //         // Check if a CC address was supplied in the request
    //         if (mailData.Cc != null)
    //         {
    //             foreach (string mailAddress in mailData.Cc.Where(x => !string.IsNullOrWhiteSpace(x)))
    //                 mail.Cc.Add(MailboxAddress.Parse(mailAddress.Trim()));
    //         }
    //         #endregion
    //
    //         #region Content
    //
    //         // Add Content to Mime Message
    //         var body = new BodyBuilder();
    //         mail.Subject = mailData.Subject;
    //
    //         // Check if we got any attachments and add the to the builder for our message
    //         if (mailData.Attachments != null)
    //         {
    //             byte[] attachmentFileByteArray;
    //             foreach (IFormFile attachment in mailData.Attachments)
    //             {
    //                 if (attachment.Length > 0)
    //                 {
    //                     using (MemoryStream memoryStream = new MemoryStream())
    //                     {
    //                         attachment.CopyTo(memoryStream);
    //                         attachmentFileByteArray = memoryStream.ToArray();
    //                     }
    //                     body.Attachments.Add(attachment.FileName, attachmentFileByteArray, ContentType.Parse(attachment.ContentType));
    //                 }
    //             }
    //         }
    //         body.HtmlBody = mailData.Body;
    //         mail.Body = body.ToMessageBody();
    //
    //         #endregion
    //
    //         #region Send Mail
    //
    //         using var smtp = new SmtpClient();
    //
    //         if (_settings.UseSSL)
    //         {
    //             await smtp.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.SslOnConnect, ct);
    //         }
    //         else if (_settings.UseStartTls)
    //         {
    //             await smtp.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls, ct);
    //         }
    //
    //         await smtp.AuthenticateAsync(_settings.UserName, _settings.Password, ct);
    //         await smtp.SendAsync(mail, ct);
    //         await smtp.DisconnectAsync(true, ct);
    //
    //         return true;
    //         #endregion
    //
    //     }
    //     catch (Exception)
    //     {
    //         return false;
    //     }
    // }

    // public async Task<bool> SendAsync(MailData mailData, CancellationToken ct = default)
    // {
    //     try
    //     {
    //         // Initialize a new instance of the MimeKit.MimeMessage class
    //         var mail = new MimeMessage();
    //
    //         #region Sender / Receiver
    //         // Sender
    //         mail.From.Add(new MailboxAddress(mailData.From?.name ?? _settings.DefaultFromName, mailData.From?.address ?? _settings.DefaultFromAddress));
    //         mail.Sender = new MailboxAddress(mailData.Sender?.name ?? _settings.DefaultSenderName, mailData.Sender?.address ?? _settings.DefaultSenderAddress);
    //
    //         // Receiver
    //         foreach (var mailBox in mailData.To)
    //             mail.To.Add(new MailboxAddress(mailBox.name, mailBox.address));
    //
    //         // Set Reply to if specified in mail data
    //         if(mailData.ReplyTo is not null)
    //             mail.ReplyTo.Add(new MailboxAddress(mailData.ReplyTo?.name, mailData.ReplyTo?.address));
    //
    //
    //             foreach (var mailAddress in mailData.Bcc)
    //                 mail.Bcc.Add(new MailboxAddress());
    //
    //         // CC
    //         // Check if a CC address was supplied in the request
    //         if (mailData.Cc != null)
    //         {
    //             foreach (string mailAddress in mailData.Cc.Where(x => !string.IsNullOrWhiteSpace(x)))
    //                 mail.Cc.Add(MailboxAddress.Parse(mailAddress.Trim()));
    //         }
    //         #endregion
    //
    //         #region Content
    //
    //         // Add Content to Mime Message
    //         var body = new BodyBuilder();
    //         mail.Subject = mailData.Subject;
    //         body.HtmlBody = mailData.Body;
    //         mail.Body = body.ToMessageBody();
    //
    //         #endregion
    //
    //         #region Send Mail
    //
    //         using var smtp = new SmtpClient();
    //
    //         if (_settings.UseSSL)
    //         {
    //             await smtp.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.SslOnConnect, ct);
    //         }
    //         else if (_settings.UseStartTls)
    //         {
    //             await smtp.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls, ct);
    //         }
    //
    //         await smtp.AuthenticateAsync(_settings.UserName, _settings.Password, ct);
    //         await smtp.SendAsync(mail, ct);
    //         await smtp.DisconnectAsync(true, ct);
    //
    //         return true;
    //         #endregion
    //
    //     }
    //     catch (Exception)
    //     {
    //         return false;
    //     }
    // }
}