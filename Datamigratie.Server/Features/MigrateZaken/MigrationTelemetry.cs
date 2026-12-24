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
}
