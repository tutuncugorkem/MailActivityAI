using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using MailToActivityLog2.Core.Abstractions;
using MailToActivityLog2.Core.Mail;

namespace MailToActivityLog2.Infrastructure.Mail;

internal sealed partial class MailCleaner : IMailCleaner
{
    // ~1500-2000 token (İngilizce ~4, Almanca/Türkçe ~3 karakter/token).
    // System prompt + şema için yer bırakıyoruz.
    private const int MaxChars = 6000;

    public CleanedMail Clean(IncomingMail mail)
    {
        var text = mail.BodyType == MailBodyType.Html ? HtmlToText(mail.Body) : mail.Body;

        text = Normalize(text);
        text = QuotedLineRegex().Replace(text, string.Empty);   // "> eski mesaj" satırları
        text = CutAtFirstMatch(text, ReplyHeaderRegex(), SeparatorRegex(), OutlookHeaderRegex());
        text = CutAtFirstMatch(text, DisclaimerRegex());
        text = MobileFooterRegex().Replace(text, string.Empty);
        text = BlankLinesRegex().Replace(text, "\n\n").Trim();

        var truncated = text.Length > MaxChars;
        if (truncated)
            text = text[..MaxChars] + "\n[...truncated]";

        return new CleanedMail(text, mail.Body.Length, truncated);
    }

    private static string HtmlToText(string html)
    {
        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(html);

        // Görünmeyen içerik ve HTML seviyesinde işaretlenmiş alıntılar
        foreach (var el in doc.QuerySelectorAll("script, style, head, blockquote, .gmail_quote"))
            el.Remove();

        // TextContent satır sonlarını kaybeder; blok elemanlara elle ekliyoruz
        foreach (var br in doc.QuerySelectorAll("br"))
            br.Replace(doc.CreateTextNode("\n"));
        foreach (var block in doc.QuerySelectorAll("p, div, li, tr, h1, h2, h3, h4, h5, h6"))
            block.Append(doc.CreateTextNode("\n"));

        return doc.Body?.TextContent ?? string.Empty;
    }

    private static string Normalize(string text) =>
        TrailingWhitespaceRegex().Replace(
            text.Replace("\r\n", "\n").Replace('\u00A0', ' '),
            string.Empty);

    private static string CutAtFirstMatch(string text, params Regex[] patterns)
    {
        var cutAt = patterns
            .Select(p => p.Match(text))
            .Where(m => m.Success)
            .Select(m => m.Index)
            .DefaultIfEmpty(text.Length)
            .Min();

        return text[..cutAt];
    }

    // --- Pattern'ler: [GeneratedRegex] derleme zamanında kod üretir (reflection yok, AOT uyumlu, hızlı)

    [GeneratedRegex(@"^>.*\n?", RegexOptions.Multiline)]
    private static partial Regex QuotedLineRegex();

    // EN: "On Mon, 23 Nov 2026, X wrote:"  DE: "Am 23.11.2026 schrieb X:"  TR: "... tarihinde ... yazdı:"
    [GeneratedRegex(@"^(On\s.+wrote:|Am\s.+schrieb.*:|.+\starihinde\s.+yazdı:)\s*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex ReplyHeaderRegex();

    [GeneratedRegex(@"^-{2,}\s*(Original Message|Ursprüngliche Nachricht|Orijinal İleti)\s*-{2,}",
        RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex SeparatorRegex();

    // Outlook: "From: X" ardından 0-3 satır içinde "Sent:" / "Gesendet:" / "Gönderildi:"
    [GeneratedRegex(@"^(From|Von|Kimden):.*\n(?:.*\n){0,3}?(Sent|Gesendet|Gönderildi|Date|Datum|Tarih):",
        RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex OutlookHeaderRegex();

    [GeneratedRegex(@"^(This (e-?mail|message)\b.{0,40}\bconfidential|Diese (E-Mail|Nachricht)\b.{0,40}\bvertraulich|Bu (e-?posta|ileti)\b.{0,40}\bgizli)",
        RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex DisclaimerRegex();

    [GeneratedRegex(@"^(Sent from my \w+|Von meinem \w+ gesendet|\w+ cihazımdan gönderildi)\s*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex MobileFooterRegex();

    [GeneratedRegex(@"[ \t]+$", RegexOptions.Multiline)]
    private static partial Regex TrailingWhitespaceRegex();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLinesRegex();
}