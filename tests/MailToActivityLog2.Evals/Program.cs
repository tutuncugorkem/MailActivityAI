using System.Text.Encodings.Web;
using System.Text.Json;
using MailToActivityLog2.Core.Abstractions;
using MailToActivityLog2.Core.Mail;
using MailToActivityLog2.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,                                  // girintili, okunabilir çıktı
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping  // "M\u00FCller" yerine "Müller"
};

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory   // appsettings.json'u bin klasöründen okusun
});
builder.Services.AddActivityExtraction();

using var host = builder.Build();
var extractor = host.Services.GetRequiredService<IActivityExtractor>();

var mail = new IncomingMail(
    MessageId: "test-002",
    From: "Thomas Becker <t.becker@mueller-logistik.de>",
    Subject: "RE: Delivery delays - urgent",
    Body: """
          <html><head><style>p{margin:0}</style></head><body>
          <p>Hello,</p>
          <p>thanks for the quick reply. The proposed call on Thursday at 14:00 works for us.</p>
          <p>Best regards,<br>Thomas Becker<br>Head of Procurement, Müller Logistik GmbH</p>
          <p>Sent from my iPhone</p>
          <div id="divRplyFwdMsg">
          <p>From: Sarah Klein<br>Sent: Monday, November 23, 2026 11:00<br>To: Thomas Becker<br>Subject: RE: Delivery delays</p>
          </div>
          <p>Dear Mr. Becker, we apologize for the delays. Would Thursday 14:00 work for a call?</p>
          <p>This e-mail and any attachments are confidential and intended solely for the addressee.</p>
          </body></html>
          """,
    ReceivedAt: new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.FromHours(1)),
    BodyType: MailBodyType.Html);

try
{
    var result = await extractor.ExtractAsync(mail);

    Console.WriteLine($"Valid: {result.IsValid}, attempts: {result.Attempts}");
    foreach (var error in result.ValidationErrors)
        Console.WriteLine($"  ✗ {error}");
    Console.WriteLine(JsonSerializer.Serialize(result.Draft, jsonOptions));
    
}
catch (ExtractionFailedException ex)
{
    Console.WriteLine($"FAILED. Raw output:\n{ex.RawOutput}");
}