using System.Text.Json.Serialization;
using Claims.Api;
using Claims.Api.Auth;
using Claims.Api.Claims;
using Claims.Api.Data;
using Claims.Api.Notifications;
using Claims.Api.Outbox;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Claims")));
builder.AddTokenAuth();
builder.AddOutbox();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<StaffClaims>();
builder.Services.AddScoped<IClaimStatusChangedHandler, ClaimNotificationHandler>();
builder.Services.Configure<WorkloadOptions>(builder.Configuration.GetSection("Workload"));

builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    // The client calls the API on whatever address serves the web app, so the spec shouldn't name one
    document.Servers?.Clear();
    return Task.CompletedTask;
}));
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
// By default only Development throws for an unreadable request. Doing it everywhere gives one answer everywhere.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // Only accept real JSON numbers, so the OpenAPI spec and generated client say "number", not "number or string"
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapClaimantEndpoints();
app.MapStaffEndpoints();
app.MapNotificationEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    await PrepareDevelopmentDatabase(app);
}

app.Run();

static async Task PrepareDevelopmentDatabase(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ClaimsDbContext>();

    await db.Database.MigrateAsync();
    await DemoData.SeedAsync(
        db,
        services.GetRequiredService<IPasswordHasher<User>>(),
        app.Configuration.GetValue("DemoData:SeedClaims", true),
        services.GetRequiredService<TimeProvider>().GetUtcNow());
}
