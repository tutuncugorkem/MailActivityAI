using MailToActivityLog2.Infrastructure.Llm;
using MailToActivityLog2.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.Services
    .AddOptions<LlmOptions>()
    .BindConfiguration(LlmOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();   // key eksikse uygulama ilk LLM çağrısında değil, açılışta patlar
var host = builder.Build();
host.Run();
