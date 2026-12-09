using Microsoft.Extensions.Configuration;
using Serilog;

namespace Stepwise.BuildingBlocks.Observability;

/// <summary>
/// Builds the one logging configuration every deployable uses (FR-046). It is
/// public and takes <see cref="IConfiguration"/> so it can be exercised in a
/// test without starting a web host.
/// </summary>
public static class StepwiseLogging
{
    /// <summary>Configuration key holding the Seq ingestion URL. Empty means "no Seq".</summary>
    public const string SeqServerUrlKey = "Seq:ServerUrl";

    public static LoggerConfiguration CreateLoggerConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var loggerConfiguration = new LoggerConfiguration()
            .Enrich.FromLogContext()
            // Human-readable on the console, structured underneath: the event
            // keeps its template and named properties either way, which is what
            // FR-046 is about. Phase 5 of the guide adds tenant enrichment here
            // (Principle V), which is why enrichment is centralised.
            .WriteTo.Console();

        var seqServerUrl = configuration[SeqServerUrlKey];

        if (!string.IsNullOrWhiteSpace(seqServerUrl))
        {
            // FR-048: when the local environment is running, every deployable's
            // logs land in the viewer with no per-host configuration.
            loggerConfiguration.WriteTo.Seq(seqServerUrl);
        }

        return loggerConfiguration;
    }
}
