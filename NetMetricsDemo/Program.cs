using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Exporter;
using NetMetricsDemo.Services;
using NetMetricsDemo.Models;

Console.WriteLine("🚀 NetMetrics Demo - Aplicação .NET 10 com OpenTelemetry");
Console.WriteLine("========================================================");
Console.WriteLine();

// Configuração do OpenTelemetry com MeterProvider customizado
using var meterProvider = Sdk.CreateMeterProviderBuilder()
    .ConfigureResource(resource => resource
        .AddService(serviceName: "NetMetricsDemo.ECommerce", serviceVersion: "1.0.0")
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = "development",
            ["service.instance.id"] = Environment.MachineName,
            ["application.version"] = "1.0.0"
        }))

    // Adiciona o meter customizado
    .AddMeter(CustomMetricsService.MeterName)

    // Configurações personalizadas usando Views API
    .AddView(
        instrumentName: "orders_processed_total",
        new MetricStreamConfiguration
        {
            Description = "Total orders processed with enhanced tracking"
        }).AddView(
        instrumentName: "order_processing_duration_seconds",
        new ExplicitBucketHistogramConfiguration
        {
            // Buckets personalizados para tempo de processamento (ms convertido para segundos)
            Boundaries = [0.1, 0.25, 0.5, 1.0, 2.0, 5.0, 10.0], // 100ms, 250ms, 500ms, 1s, 2s, 5s, 10s
            Name = "order_processing_duration_seconds_custom"
        })

    .AddView(
        instrumentName: "order_size_items",
        new ExplicitBucketHistogramConfiguration
        {
            // Buckets para número de itens por pedido
            Boundaries = [1, 2, 3, 5, 10, 20, 50],
            Name = "order_size_distribution"
        })

    // Filtrar apenas tags relevantes para receita
    .AddView(
        instrumentName: "revenue_total",
        new MetricStreamConfiguration
        {
            TagKeys = ["region", "currency"], // Só mantém region e currency
            Description = "Revenue aggregated by region and currency only"
        })

    // OTLP Exporter para enviar métricas para OpenTelemetry Collector
    .AddOtlpExporter((exporterOptions, readerOptions) =>
    {
        exporterOptions.Endpoint = new Uri("http://localhost:4318/v1/metrics"); // HTTP/Protobuf endpoint
        exporterOptions.Protocol = OtlpExportProtocol.HttpProtobuf;
        exporterOptions.Headers = ""; // Adicione headers se necessário
        exporterOptions.TimeoutMilliseconds = 15000;

        // Configura intervalo de exportação
        readerOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 5000; // 5 segundos
        readerOptions.PeriodicExportingMetricReaderOptions.ExportTimeoutMilliseconds = 10000; // 10 segundos timeout
    })

    // Console Exporter adicional para debug local (opcional)
    .AddConsoleExporter((exporterOptions, metricReaderOptions) =>
    {
        metricReaderOptions.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 10000; // 10 segundos para console
        metricReaderOptions.PeriodicExportingMetricReaderOptions.ExportTimeoutMilliseconds = 5000;
    }).Build();

Console.WriteLine("✅ OpenTelemetry configurado com sucesso!");
Console.WriteLine($"📊 Meter: {CustomMetricsService.MeterName} v{CustomMetricsService.MeterVersion}");
Console.WriteLine("📈 Exportando métricas via OTLP para http://localhost:4318/v1/metrics");
Console.WriteLine("📊 Console exporter ativo para debug (a cada 10 segundos)");
Console.WriteLine();

// Cria o simulador de e-commerce
var simulator = new ECommerceSimulator();
var cancellationToken = new CancellationTokenSource();

// Captura Ctrl+C para finalizar graciosamente
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellationToken.Cancel();
    Console.WriteLine("\n🛑 Parando simulação...");
};

Console.WriteLine("🎮 Simulação iniciada! Pressione Ctrl+C para parar.");
Console.WriteLine("📊 Métricas sendo coletadas:");
Console.WriteLine("   • orders_processed_total - Contador de pedidos processados");
Console.WriteLine("   • revenue_total - Receita total gerada");
Console.WriteLine("   • orders_active_current - Pedidos ativos (gauge)");
Console.WriteLine("   • memory_usage_bytes - Uso de memória (gauge)");
Console.WriteLine("   • connections_active_current - Conexões ativas (gauge)");
Console.WriteLine("   • order_processing_duration_seconds - Tempo de processamento (histogram)");
Console.WriteLine("   • order_size_items - Tamanho dos pedidos (histogram)");
Console.WriteLine("   • http_request_duration_seconds - Latência de APIs (histogram)");
Console.WriteLine("   • errors_total - Total de erros por tipo");
Console.WriteLine();

var tasks = new List<Task>();

// Task 1: Processamento de pedidos
tasks.Add(Task.Run(async () =>
{
    while (!cancellationToken.Token.IsCancellationRequested)
    {
        try
        {
            var order = await simulator.ProcessOrderAsync();
            Console.WriteLine($"✅ Pedido processado: {order.Id} | Região: {order.CustomerRegion} | Valor: R$ {order.TotalValue:F2} | Itens: {order.TotalItems}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Falha no processamento: {ex.Message}");
        }

        // Intervalo entre pedidos (500ms a 2s)
        await Task.Delay(Random.Shared.Next(500, 2000), cancellationToken.Token);
    }
}));

// Task 2: Simulação de carga no banco de dados
tasks.Add(Task.Run(async () =>
{
    while (!cancellationToken.Token.IsCancellationRequested)
    {
        simulator.SimulateDatabaseLoad();
        await Task.Delay(5000, cancellationToken.Token); // A cada 5 segundos
    }
}));

// Task 3: Chamadas para APIs externas
tasks.Add(Task.Run(async () =>
{
    var endpoints = new[] { "/api/payment", "/api/inventory", "/api/shipping", "/api/notifications" };

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        var endpoint = endpoints[Random.Shared.Next(endpoints.Length)];
        await simulator.SimulateExternalApiCallAsync(endpoint);
        await Task.Delay(Random.Shared.Next(1000, 3000), cancellationToken.Token);
    }
}));

// Task 4: Estatísticas periódicas
tasks.Add(Task.Run(async () =>
{
    var startTime = DateTime.UtcNow;

    while (!cancellationToken.Token.IsCancellationRequested)
    {
        await Task.Delay(10000, cancellationToken.Token); // A cada 10 segundos

        var uptime = DateTime.UtcNow - startTime;
        Console.WriteLine($"\n📈 Estatísticas - Uptime: {uptime:hh\\:mm\\:ss}");
        Console.WriteLine($"🧠 Memória: {GC.GetTotalMemory(false) / 1024 / 1024} MB");
        Console.WriteLine($"🗑️  GC Collections: Gen0={GC.CollectionCount(0)}, Gen1={GC.CollectionCount(1)}, Gen2={GC.CollectionCount(2)}");
        Console.WriteLine();
    }
}));

try
{
    // Aguarda todas as tasks ou cancelamento
    await Task.WhenAll(tasks);
}
catch (OperationCanceledException)
{
    Console.WriteLine("✅ Simulação finalizada com sucesso!");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erro durante simulação: {ex.Message}");
}

Console.WriteLine("\n📊 Finalizando coleta de métricas...");
meterProvider.ForceFlush(5000); // 5 segundos em milissegundos
Console.WriteLine("🎯 Aplicação finalizada!");
Console.WriteLine("\n💡 Para visualizar métricas em ferramentas externas:");
Console.WriteLine("   • Jaeger: http://localhost:16686");
Console.WriteLine("   • Prometheus: Configure scraping endpoint");
Console.WriteLine("   • Grafana: Conecte com fonte de dados OpenTelemetry");
