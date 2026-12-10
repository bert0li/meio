using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Tests;

[TestClass]
public sealed class ApiTests
{
    [TestMethod]
    public async Task AnnualDeclarationPreviewUsesTheConfiguredRevisionAndDeadline()
    {
        using var factory = CreateApi("Development", ("BusinessRules:Revision", "test-override"),
            ("BusinessRules:AnnualDeclarationDueDay", "30"));
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/development/rule-previews/annual-declaration",
            new { referenceYear = 2027 });
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("test-override", result.GetProperty("revision").GetString());
        Assert.AreEqual("2028-05-30", result.GetProperty("ordinaryDueDate").GetString());
    }

    [TestMethod]
    public async Task InvalidDateAndSelectedDayReturnValidationProblems()
    {
        using var factory = CreateApi("Development");
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/development/rule-previews/recurring-invoice",
            new
            {
                month = "2027-02-05",
                asOf = "2027-02-28",
                paused = false,
                authorizationConfirmed = true,
                accountAllowsIssuance = true,
                dayOfMonth = 31
            });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsTrue(problem.TryGetProperty("errors", out var errors));
        Assert.IsTrue(errors.EnumerateObject().Any(e => e.Name.Contains("dayOfMonth", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public async Task MissingRequiredInputIsNotSilentlyTreatedAsFalse()
    {
        using var factory = CreateApi("Development");
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/development/rule-previews/subscription",
            new { paymentStatus = "None", asOf = "2027-02-01" });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task OpenApiListsPreviewEndpointsInDevelopment()
    {
        using var factory = CreateApi("Development");
        using var client = factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.IsTrue(document.GetProperty("paths").TryGetProperty("/api/development/rule-previews/das", out _));
    }

    [TestMethod]
    public async Task ProductionExposesHealthWithoutExposingPreviewsOrOpenApi()
    {
        using var factory = CreateApi("Production");
        using var client = factory.CreateClient();

        using var live = await client.GetAsync("/health/live");
        using var ready = await client.GetAsync("/health/ready");
        using var openApi = await client.GetAsync("/openapi/v1.json");
        using var preview = await client.PostAsJsonAsync("/api/development/rule-previews/annual-declaration",
            new { referenceYear = 2027 });

        Assert.AreEqual(HttpStatusCode.OK, live.StatusCode);
        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, openApi.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, preview.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateApi(string environment, params (string Key, string Value)[] overrides)
    {
        var settings = overrides.ToDictionary(entry => entry.Key, entry => (string?)entry.Value);
        settings["ConnectionStrings:DefaultConnection"] = "";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
        });
    }
}
