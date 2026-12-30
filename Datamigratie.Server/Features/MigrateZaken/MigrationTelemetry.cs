using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Datamigratie.Server.Features.MigrateZaken;

/// <summary>
/// The OpenTelemetry trace source and meter of the migrations, used to research the performance of a migration run.
/// </summary>
public static class MigrationTelemetry
{
    // Registered by name in ServiceDefaults, so its traces and metrics are exported
    public const string Name = "Datamigratie.Server";

    public static readonly ActivitySource ActivitySource = new(Name);
    public static readonly Meter Meter = new(Name);

    /// <summary>
    /// Runs a step of a migration in its own span, which is marked as failed when the step throws.
    /// </summary>
    public static async Task<T> TraceStepAsync<T>(string name, Func<Task<T>> step)
    {
        using var activity = ActivitySource.StartActivity(name);
        try
        {
            return await step();
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }

    /// <inheritdoc cref="TraceStepAsync{T}"/>
    public static Task TraceStepAsync(string name, Func<Task> step) =>
        TraceStepAsync(name, async () =>
        {
            await step();
            return true;
        });
}
