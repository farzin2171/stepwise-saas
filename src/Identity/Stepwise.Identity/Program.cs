using Stepwise.BuildingBlocks.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.AddStepwiseObservability();

var app = builder.Build();

app.MapStepwiseHealthChecks();

StepwiseLog.DeployableStarted(
    app.Logger,
    "Stepwise.Identity",
    StepwiseBuild.Version,
    app.Environment.EnvironmentName);

app.Run();

// Top-level statements put the generated Program class in the global
// namespace. Three hosts all called Program would collide in a test project
// that references all three, so each host exposes a named marker instead;
// WebApplicationFactory<T> only needs a public type from the host assembly.
namespace Stepwise.Identity
{
    public sealed class IdentityHost;
}
