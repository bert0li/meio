using System.Diagnostics;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Meio.Api;
using Meio.Api.Endpoints;
using Meio.Application.Rules;
using Meio.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
});
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
});

builder.Services.AddOptions<BusinessRuleSet>()
    .BindConfiguration("BusinessRules")
    .Validate(rules => rules.IsValid(), "A revisão ou os parâmetros das regras de negócio são inválidos.")
    .ValidateOnStart();
builder.Services.AddSingleton(services => services.GetRequiredService<IOptions<BusinessRuleSet>>().Value);
builder.Services.AddSingleton<FiscalRulePreview>();
builder.Services.AddSingleton<OperationalRulePreview>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
    builder.Services.AddDbContext<MeioDbContext>(options => options.UseMySQL(connectionString));

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessCheck>("mysql", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapRulePreviews();
}

app.Run();

/// <summary>Entry point for the Meio API host and HTTP integration tests.</summary>
public partial class Program;
