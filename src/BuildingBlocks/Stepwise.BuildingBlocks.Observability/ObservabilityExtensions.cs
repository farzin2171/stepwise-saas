using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

namespace Stepwise.BuildingBlocks.Observability;

/// <summary>
/// The observability wiring shared by all three deployables.
///
/// This feature deliberately contains structured logging and health endpoints
/// only. OpenTelemetry traces and metrics are deferred — see the feature spec's
/// Out of Scope section. That deferral is a recorded obligation, not an
/// omission: the phase that introduces the first cross-process call closes it,
/// and it must be closed before any deployable reaches a shared environment.
/// </summary>
public static class ObservabilityExtensions
{
    /// <summary>Tag marking a health check as part of the liveness probe.</summary>
    public const string LivenessTag = "live";

    /// <summary>Tag marking a health check as part of the readiness probe.</summary>
    public const string ReadinessTag = "ready";

    public static WebApplicationBuilder AddStepwiseObservability(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var logger = StepwiseLogging.CreateLoggerConfiguration(builder.Configuration).CreateLogger();

        builder.Services.AddSerilog(logger, dispose: true);

        builder.Services.AddHealthChecks();

        return builder;
    }

    /// <summary>
    /// Maps the two probes. The distinction matters once a host has
    /// dependencies, and it is written down now so later phases extend the
    /// right one:
    ///
    ///   liveness  — is this process alive and worth keeping? A failing
    ///               liveness probe gets the process restarted.
    ///   readiness — can this process serve traffic right now? A failing
    ///               readiness probe takes it out of rotation but leaves it running.
    ///
    /// Phase 1 of the guide adds the database and signing-key checks to
    /// *readiness* only. Adding a dependency check to liveness would restart a
    /// healthy process because something downstream blinked.
    /// </summary>
    public static WebApplication MapStepwiseHealthChecks(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(LivenessTag),
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(ReadinessTag),

            // Readiness carries the build it is answering for (FR-041). This is
            // the endpoint an operator already reaches for when a deployment
            // looks wrong, and "which build is this?" is almost always the next
            // question - so the answer travels with the first one rather than
            // waiting for someone to go and read a log.
            //
            // Liveness deliberately keeps the default plain-text writer. A
            // liveness probe is polled constantly by the orchestrator and its
            // only job is to say whether the process should be restarted;
            // adding a payload there would cost something on every poll and
            // tell nobody anything.
            ResponseWriter = WriteReadinessResponse,
        });

        return app;
    }

    private static async Task WriteReadinessResponse(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new
        {
            status = report.Status.ToString(),
            version = StepwiseBuild.Version,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
            }),
        };

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(payload, ReadinessJson),
            context.RequestAborted);
    }

    private static readonly JsonSerializerOptions ReadinessJson = new(JsonSerializerDefaults.Web)
    {
        // A version like `0.1.0-7+Branch.master.Sha.abc` contains a `+`, which the
        // default encoder escapes to `+`. Any parser decodes that
        // correctly, but a person reading `curl .../health/ready` should not
        // have to. Relaxed encoding is safe here: this payload is never
        // embedded in HTML, and its only fields are a status, a version and
        // check names.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}
