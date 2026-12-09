using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;
using Stepwise.BuildingBlocks.Observability;

namespace Stepwise.UnitTests;

/// <summary>
/// FR-046: every deployable emits structured log events — machine-readable
/// fields, not formatted message strings. The difference is invisible in
/// console output and obvious here: a structured event keeps the message
/// template and the named properties separately, so a log viewer can filter on
/// them. A `$"..."` interpolated string would produce neither.
/// </summary>
public sealed class StructuredLoggingTests
{
    private sealed class CapturingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private static IConfiguration EmptyConfiguration() =>
        new ConfigurationBuilder().AddInMemoryCollection([]).Build();

    [Fact]
    public void Logger_keeps_named_properties_rather_than_a_formatted_string()
    {
        var sink = new CapturingSink();

        using var logger = StepwiseLogging
            .CreateLoggerConfiguration(EmptyConfiguration())
            .WriteTo.Sink(sink)
            .CreateLogger();

        // The real source-generated message, not a hand-written template that
        // happens to look like it. A copy would keep passing after the actual
        // event changed, which is the failure this test exists to prevent.
        StepwiseLog.DeployableStarted(
            new SerilogLoggerFactory(logger).CreateLogger("test"),
            "Stepwise.Identity",
            "1.2.3-local",
            "Development");

        var logEvent = Assert.Single(sink.Events);
        Assert.Equal(
            "Started {Deployable} version {Version} in {EnvironmentName}",
            logEvent.MessageTemplate.Text);
        Assert.Equal("Stepwise.Identity", logEvent.Properties["Deployable"].ToString().Trim('"'));
        Assert.Equal("1.2.3-local", logEvent.Properties["Version"].ToString().Trim('"'));
        Assert.Equal("Development", logEvent.Properties["EnvironmentName"].ToString().Trim('"'));
    }

    [Fact]
    public void Logger_configuration_is_usable_without_a_Seq_url_configured()
    {
        var sink = new CapturingSink();

        using var logger = StepwiseLogging
            .CreateLoggerConfiguration(EmptyConfiguration())
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information("No Seq configured {Case}", "local");

        Assert.Single(sink.Events);
    }
}
