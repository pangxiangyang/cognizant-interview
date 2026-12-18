namespace Claims.Api.Outbox;

public static class OutboxSetup
{
    public static void AddOutbox(this WebApplicationBuilder builder)
    {
        builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection("Outbox"));
        builder.Services.AddSingleton<IEventPublisher, InProcessEventPublisher>();
        builder.Services.AddScoped<OutboxProcessor>();
        builder.Services.AddHostedService<OutboxWorker>();
    }
}
