using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Stepwise.BuildingBlocks.Observability;
using Stepwise.Identity;
using Stepwise.Platform.Api;
using Stepwise.Portal.Bff;

namespace Stepwise.UnitTests;

/// <summary>
/// FR-002 and FR-047: every deployable starts and answers separate liveness and
/// readiness checks, even with no features. These run the real host in-process
/// via WebApplicationFactory — no container runtime, so they run anywhere CI
/// runs (clarification 2).
/// </summary>
public abstract class HealthEndpointTests<TEntryPoint> : IClassFixture<WebApplicationFactory<TEntryPoint>>
    where TEntryPoint : class
{
    private readonly WebApplicationFactory<TEntryPoint> _factory;

    protected HealthEndpointTests(WebApplicationFactory<TEntryPoint> factory) => _factory = factory;

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoint_reports_healthy(string path)
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Liveness_stays_a_bare_answer()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Deliberately plain text: an orchestrator polls this constantly and the
        // only question it asks is whether to restart the process.
        Assert.Equal("Healthy", body.Trim());
    }

    [Fact]
    public async Task Readiness_reports_the_version_the_deployable_was_built_from()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(body);

        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());

        var version = document.RootElement.GetProperty("version").GetString();
        Assert.False(string.IsNullOrWhiteSpace(version));

        // FR-041 asks the deployable to report the version it was built from.
        // In a local or test build GitVersion has not run, so the honest answer
        // is the explicit unknown marker - never a plausible-looking number.
        // What this test pins is that the endpoint reports whatever the build
        // actually stamped, and nothing else.
        Assert.Equal(StepwiseBuild.Version, version);
    }
}

public sealed class IdentityHealthEndpointTests(WebApplicationFactory<IdentityHost> factory)
    : HealthEndpointTests<IdentityHost>(factory);

public sealed class PlatformApiHealthEndpointTests(WebApplicationFactory<PlatformApiHost> factory)
    : HealthEndpointTests<PlatformApiHost>(factory);

public sealed class PortalBffHealthEndpointTests(WebApplicationFactory<PortalBffHost> factory)
    : HealthEndpointTests<PortalBffHost>(factory);
