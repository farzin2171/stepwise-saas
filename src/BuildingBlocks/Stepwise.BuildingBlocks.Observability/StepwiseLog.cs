using Microsoft.Extensions.Logging;

namespace Stepwise.BuildingBlocks.Observability;

/// <summary>
/// Source-generated log messages shared by the deployables.
///
/// These exist because the analyzer rule CA1848 asks for them, and the rule is
/// right about the mechanism even when it is wrong about the stakes: a startup
/// message logged once does not need the performance. The reason to use them
/// anyway is that the generator makes the event id, level and message template
/// part of the API, so a log event cannot drift from its template by accident —
/// which is the habit FR-046 is really protecting.
/// </summary>
public static partial class StepwiseLog
{
    [LoggerMessage(
        EventId = 1000,
        Level = LogLevel.Information,
        Message = "Started {Deployable} version {Version} in {EnvironmentName}")]
    public static partial void DeployableStarted(
        ILogger logger,
        string deployable,
        string version,
        string environmentName);
}
