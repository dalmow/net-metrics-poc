# 🔧 Exemplos de Configuração OpenTelemetry

Este arquivo contém exemplos adicionais de configuração para diferentes cenários de uso do OpenTelemetry com métricas customizadas.

## 📊 Configuração para Produção

```csharp
// Program.cs - Configuração otimizada para produção
using var meterProvider = Sdk.CreateMeterProviderBuilder()
    .ConfigureResource(resource => resource
        .AddService(
            serviceName: Environment.GetEnvironmentVariable("SERVICE_NAME") ?? "NetMetricsDemo",
            serviceVersion: Environment.GetEnvironmentVariable("SERVICE_VERSION") ?? "1.0.0")
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = Environment.GetEnvironmentVariable("ENVIRONMENT") ?? "production",
            ["service.instance.id"] = Environment.MachineName,
            ["k8s.pod.name"] = Environment.GetEnvironmentVariable("HOSTNAME"),
            ["cloud.region"] = Environment.GetEnvironmentVariable("AWS_REGION") ?? "us-east-1"
        }))

    .AddMeter(CustomMetricsService.MeterName)

    // Configuração para alta cardinalidade - use com cuidado
    .SetMaxMetricStreams(5000) // Default: 1000

    // OTLP para OpenTelemetry Collector / Jaeger
    .AddOtlpExporter(options =>
    {
        options.Endpoint = new Uri(Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT") ?? "http://localhost:4317");
        options.Protocol = OtlpExportProtocol.Grpc;
        options.Headers = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_HEADERS");
    })

    // Intervalos otimizados para produção
    .AddReader(new PeriodicExportingMetricReader(
        new ConsoleMetricExporter(),
        new()
        {
            ExportIntervalMilliseconds = 30000, // 30 segundos
            ExportTimeoutMilliseconds = 5000    // 5 segundos timeout
        }))

    .Build();
```

## 🚀 Configuração para Kubernetes

```yaml
# deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: netmetrics-demo
spec:
  replicas: 3
  selector:
    matchLabels:
      app: netmetrics-demo
  template:
    metadata:
      labels:
        app: netmetrics-demo
    spec:
      containers:
        - name: netmetrics-demo
          image: netmetrics-demo:latest
          env:
            - name: SERVICE_NAME
              value: "netmetrics-demo"
            - name: SERVICE_VERSION
              value: "1.0.0"
            - name: ENVIRONMENT
              value: "production"
            - name: OTEL_EXPORTER_OTLP_ENDPOINT
              value: "http://otel-collector:4317"
            - name: OTEL_RESOURCE_ATTRIBUTES
              value: "k8s.namespace.name=default,k8s.deployment.name=netmetrics-demo"
          ports:
            - containerPort: 8080
          resources:
            requests:
              memory: "128Mi"
              cpu: "100m"
            limits:
              memory: "256Mi"
              cpu: "200m"
```

## 📈 Configuração Prometheus + Grafana

### 1. Prometheus Exporter

```csharp
// Adicione ao Program.cs
using OpenTelemetry.Exporter.Prometheus.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddMeter(CustomMetricsService.MeterName)
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddPrometheusExporter());

var app = builder.Build();

// Endpoint para scraping do Prometheus
app.MapPrometheusScrapingEndpoint(); // /metrics

app.Run();
```

### 2. Prometheus Configuration

```yaml
# prometheus.yml
global:
  scrape_interval: 15s
  evaluation_interval: 15s

rule_files:
  - "netmetrics_rules.yml"

scrape_configs:
  - job_name: "netmetrics-demo"
    scrape_interval: 5s
    static_configs:
      - targets: ["netmetrics-demo:8080"]
    metrics_path: /metrics
    scrape_timeout: 10s

alerting:
  alertmanagers:
    - static_configs:
        - targets: ["alertmanager:9093"]
```

### 3. Grafana Dashboard JSON

```json
{
  "dashboard": {
    "title": "NetMetrics Demo - E-Commerce Metrics",
    "panels": [
      {
        "title": "Orders Processed Rate",
        "type": "stat",
        "targets": [
          {
            "expr": "rate(orders_processed_total[1m])",
            "legendFormat": "Orders/sec"
          }
        ]
      },
      {
        "title": "Revenue by Region",
        "type": "piechart",
        "targets": [
          {
            "expr": "revenue_total",
            "legendFormat": "{{region}}"
          }
        ]
      },
      {
        "title": "Order Processing Time",
        "type": "heatmap",
        "targets": [
          {
            "expr": "histogram_quantile(0.95, rate(order_processing_duration_seconds_bucket[5m]))",
            "legendFormat": "95th percentile"
          }
        ]
      }
    ]
  }
}
```

## 🔍 Configuração com Jaeger

```csharp
// Para correlacionar métricas com traces
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddSource("NetMetricsDemo.ECommerce")
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddJaegerExporter())

    .WithMetrics(metrics => metrics
        .AddMeter(CustomMetricsService.MeterName)
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter());

var app = builder.Build();
```

## 🚨 Alertas Prometheus

```yaml
# netmetrics_rules.yml
groups:
  - name: netmetrics.rules
    rules:
      # Alta taxa de erro
      - alert: HighErrorRate
        expr: rate(errors_total[5m]) > 0.1
        for: 2m
        labels:
          severity: warning
        annotations:
          summary: "Alta taxa de erro detectada"
          description: "Taxa de erro é {{ $value }} erros/segundo nos últimos 5 minutos"

      # Tempo de processamento alto
      - alert: HighProcessingTime
        expr: histogram_quantile(0.95, rate(order_processing_duration_seconds_bucket[5m])) > 5
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "Tempo de processamento muito alto"
          description: "95% dos pedidos levam mais de 5 segundos para processar"

      # Muitos pedidos ativos
      - alert: TooManyActiveOrders
        expr: orders_active_current > 100
        for: 30s
        labels:
          severity: warning
        annotations:
          summary: "Muitos pedidos ativos"
          description: "{{ $value }} pedidos ativos simultâneos"

      # Uso de memória alto
      - alert: HighMemoryUsage
        expr: memory_usage_bytes > 500000000 # 500MB
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "Alto uso de memória"
          description: "Aplicação usando {{ $value | humanizeBytes }} de memória"
```

## 🔧 Configuração Avançada de Views

```csharp
// Views API - Exemplos avançados
var meterProvider = Sdk.CreateMeterProviderBuilder()
    .AddMeter(CustomMetricsService.MeterName)

    // 1. Criar múltiplas métricas a partir de uma
    .AddView("order_processing_duration_seconds", new ExplicitBucketHistogramConfiguration
    {
        Name = "order_processing_fast", // Renomeia
        Boundaries = [0.1, 0.5, 1.0], // Buckets para processos rápidos
        TagKeys = ["region"] // Remove outras tags
    })

    .AddView("order_processing_duration_seconds", new ExplicitBucketHistogramConfiguration
    {
        Name = "order_processing_slow",
        Boundaries = [1.0, 5.0, 10.0, 30.0], // Buckets para processos lentos
        TagKeys = ["status", "error_type"] // Tags diferentes
    })

    // 2. Agregação apenas por soma e contagem (sem buckets)
    .AddView("order_size_items", new ExplicitBucketHistogramConfiguration
    {
        Boundaries = Array.Empty<double>() // Apenas sum/count/min/max
    })

    // 3. Filtrar tags por padrão
    .AddView(instrument =>
    {
        // Aplica para todos os instrumentos de uma biblioteca específica
        if (instrument.Meter.Name == CustomMetricsService.MeterName)
        {
            return new MetricStreamConfiguration
            {
                TagKeys = ["region", "status"] // Padroniza tags
            };
        }
        return null; // Usa configuração padrão
    })

    // 4. Exponential Histogram para alta precisão
    .AddView("http_request_duration_seconds",
        new Base2ExponentialBucketHistogramConfiguration
        {
            MaxSize = 160, // Máximo de buckets
            MaxScale = 20  // Escala máxima
        })

    .Build();
```

## 📊 Métricas de Infraestrutura

```csharp
// CustomMetricsService.cs - Adicione métricas de sistema
public static class InfrastructureMetrics
{
    private static readonly Meter _infrastructureMeter = new("Infrastructure.System", "1.0.0");

    // CPU Usage
    public static readonly ObservableGauge<double> CpuUsage = _infrastructureMeter.CreateObservableGauge<double>(
        "system_cpu_usage_percent",
        "%",
        "Current CPU usage percentage",
        () => GetCpuUsage());

    // Disk Usage
    public static readonly ObservableGauge<long> DiskUsage = _infrastructureMeter.CreateObservableGauge<long>(
        "system_disk_usage_bytes",
        "bytes",
        "Current disk usage in bytes",
        () => GetDiskUsage());

    // Network I/O
    public static readonly Counter<long> NetworkBytesReceived = _infrastructureMeter.CreateCounter<long>(
        "system_network_bytes_received_total",
        "bytes",
        "Total bytes received over network");

    public static readonly Counter<long> NetworkBytesSent = _infrastructureMeter.CreateCounter<long>(
        "system_network_bytes_sent_total",
        "bytes",
        "Total bytes sent over network");

    // GC Metrics
    public static readonly ObservableCounter<long> GcCollections = _infrastructureMeter.CreateObservableCounter<long>(
        "dotnet_gc_collections_total",
        "collections",
        "Total number of garbage collections",
        () => new[]
        {
            new Measurement<long>(GC.CollectionCount(0), new("generation", "0")),
            new Measurement<long>(GC.CollectionCount(1), new("generation", "1")),
            new Measurement<long>(GC.CollectionCount(2), new("generation", "2"))
        });

    private static double GetCpuUsage()
    {
        // Implementação simplificada - use PerformanceCounter para precisão
        return Random.Shared.NextDouble() * 100;
    }

    private static long GetDiskUsage()
    {
        var drives = DriveInfo.GetDrives();
        return drives.Where(d => d.IsReady).Sum(d => d.TotalSize - d.AvailableFreeSpace);
    }
}
```

## 🎯 Configuração de Performance

```csharp
// Program.cs - Otimizações de performance
var meterProvider = Sdk.CreateMeterProviderBuilder()
    .ConfigureResource(resource => resource
        .AddService("netmetrics-demo", "1.0.0"))

    .AddMeter(CustomMetricsService.MeterName)
    .AddMeter("Infrastructure.System")

    // Limitar streams para evitar memory leak
    .SetMaxMetricStreams(2000)

    // Configurar leitores com intervalos otimizados
    .AddReader(new PeriodicExportingMetricReader(
        new OtlpMetricExporter(new OtlpExporterOptions
        {
            Endpoint = new Uri("http://otel-collector:4317"),
            Protocol = OtlpExportProtocol.Grpc,
            BatchExportProcessorOptions = new BatchExportProcessorOptions<Metric>
            {
                MaxQueueSize = 2048,
                ScheduledDelayMilliseconds = 5000,
                ExporterTimeoutMilliseconds = 30000,
                MaxExportBatchSize = 512
            }
        }),
        new PeriodicExportingMetricReaderOptions
        {
            ExportIntervalMilliseconds = 15000, // 15 segundos
            ExportTimeoutMilliseconds = 10000   // 10 segundos timeout
        }))

    .Build();
```

## 📝 Exemplo de Uso com Dependency Injection

```csharp
// Services/MetricsCollectionService.cs
public interface IMetricsCollectionService
{
    void RecordOrderProcessed(string region, double revenue, int items);
    void RecordError(string errorType, string severity);
    void RecordApiCall(string endpoint, TimeSpan duration, bool success);
}

public class MetricsCollectionService : IMetricsCollectionService
{
    public void RecordOrderProcessed(string region, double revenue, int items)
    {
        CustomMetricsService.OrdersProcessed.Add(1,
            new("region", region),
            new("status", "success"));

        CustomMetricsService.RevenueTotal.Add(revenue,
            new("region", region),
            new("currency", "BRL"));

        CustomMetricsService.OrderSize.Record(items,
            new KeyValuePair<string, object?>("region", region));
    }

    public void RecordError(string errorType, string severity)
    {
        CustomMetricsService.ErrorsTotal.Add(1,
            new("error_type", errorType),
            new("severity", severity));
    }

    public void RecordApiCall(string endpoint, TimeSpan duration, bool success)
    {
        CustomMetricsService.RequestLatency.Record(duration.TotalSeconds,
            new("endpoint", endpoint),
            new("status", success ? "success" : "error"),
            new("method", "GET"));
    }
}

// Program.cs - Registro no DI
builder.Services.AddSingleton<IMetricsCollectionService, MetricsCollectionService>();
```

---

💡 **Dica**: Use essas configurações como base e adapte conforme suas necessidades específicas de observabilidade!
