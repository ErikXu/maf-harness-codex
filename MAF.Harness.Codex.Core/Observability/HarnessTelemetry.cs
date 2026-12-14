// （第 10 章：全链路可观测性）

using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MAF.Harness.Codex.Core.Observability;

public static class HarnessTelemetry
{
    public const string ServiceName = "MAF.Harness.Codex";
    public const string SourceName = "MAF.Harness.Codex.Telemetry";

    public static (TracerProvider Tracer, MeterProvider Meter) Initialize(string? otlpEndpoint = null)
    {
        var resourceBuilder = ResourceBuilder.CreateDefault()
            .AddService(serviceName: ServiceName, serviceVersion: "1.0.0");

        var tracerBuilder = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(resourceBuilder)
            .AddSource(SourceName)
            .AddSource("Microsoft.Extensions.AI*")
            .AddSource("Microsoft.Agents.AI*");

        var meterBuilder = Sdk.CreateMeterProviderBuilder()
            .SetResourceBuilder(resourceBuilder)
            .AddMeter("Microsoft.Extensions.AI*")
            .AddMeter("Microsoft.Agents.AI*");

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            tracerBuilder.AddOtlpExporter(opt => opt.Endpoint = new Uri(otlpEndpoint));
            meterBuilder.AddOtlpExporter(opt => opt.Endpoint = new Uri(otlpEndpoint));
        }

        return (tracerBuilder.Build(), meterBuilder.Build());
    }
}
