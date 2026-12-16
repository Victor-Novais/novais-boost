using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class OpenApiContractTests
{
    [Fact]
    public async Task OpenApiTestEnvironmentDocumentsBearerRoutesAndProductionDoesNotExposeTheDocument()
    {
        using var openApiFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("OpenApiTests"));
        using var openApiClient = openApiFactory.CreateClient();
        using var documentResponse = await openApiClient.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, documentResponse.StatusCode);

        using var document = JsonDocument.Parse(await documentResponse.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.StartsWith("3.1.", root.GetProperty("openapi").GetString());
        Assert.True(root.GetProperty("components").GetProperty("securitySchemes")
            .TryGetProperty("InstallationBearer", out _));
        Assert.True(root.GetProperty("components").GetProperty("securitySchemes")
            .TryGetProperty("AdminSession", out _));
        var reportOperation = root.GetProperty("paths").GetProperty("/v1/reports").GetProperty("post");
        Assert.Contains(reportOperation.GetProperty("security").EnumerateArray(), requirement =>
            requirement.TryGetProperty("InstallationBearer", out _));
        Assert.False(root.GetProperty("paths").GetProperty("/health").GetProperty("get")
            .TryGetProperty("security", out _));
        var overviewOperation = root.GetProperty("paths").GetProperty("/api/overview").GetProperty("get");
        Assert.Contains(overviewOperation.GetProperty("security").EnumerateArray(), requirement =>
            requirement.TryGetProperty("AdminSession", out _));
        var dashboardLoginOperation = root.GetProperty("paths").GetProperty("/api/auth/login").GetProperty("post");
        Assert.False(dashboardLoginOperation.TryGetProperty("security", out _));

        using var productionFactory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production"));
        using var productionClient = productionFactory.CreateClient();
        using var productionResponse = await productionClient.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.NotFound, productionResponse.StatusCode);
    }
}
