using System.Diagnostics.Metrics;

namespace NetMetricsDemo.Services;

/// <summary>
/// Serviço responsável por definir e gerenciar métricas customizadas do OpenTelemetry
/// </summary>
public class CustomMetricsService
{
    // Nome do Meter - identifica o conjunto de métricas desta aplicação
    public const string MeterName = "NetMetricsDemo.ECommerce";
    public const string MeterVersion = "1.0.0";

    // Meter principal - factory para criar instrumentos de métricas
    private static readonly Meter _meter = new(MeterName, MeterVersion);

    // === COUNTERS - Contadores incrementais ===

    /// <summary>
    /// Contador de pedidos processados (sempre crescente)
    /// </summary>
    public static readonly Counter<long> OrdersProcessed = _meter.CreateCounter<long>(
        name: "orders_processed_total",
        unit: "orders",
        description: "Total number of orders processed by the system");

    /// <summary>
    /// Contador de receita total (valor monetário)
    /// </summary>
    public static readonly Counter<double> RevenueTotal = _meter.CreateCounter<double>(
        name: "revenue_total",
        unit: "BRL",
        description: "Total revenue generated from orders");

    /// <summary>
    /// Contador de erros por tipo
    /// </summary>
    public static readonly Counter<long> ErrorsTotal = _meter.CreateCounter<long>(
        name: "errors_total",
        unit: "errors",
        description: "Total number of errors by type and severity");

    // === GAUGES - Valores que podem subir e descer ===
    // Valores internos para simular estados do sistema
    private static int _activeOrdersCount = 0;
    private static int _activeConnectionsCount = 5; // Simulando 5 conexões iniciais

    /// <summary>
    /// Gauge para número atual de pedidos ativos
    /// </summary>
    public static readonly ObservableGauge<int> ActiveOrders = _meter.CreateObservableGauge<int>(
        name: "orders_active_current",
        unit: "orders",
        description: "Current number of active orders being processed",
        observeValue: () => _activeOrdersCount);

    /// <summary>
    /// Gauge para uso de memória
    /// </summary>
    public static readonly ObservableGauge<long> MemoryUsage = _meter.CreateObservableGauge<long>(
        name: "memory_usage_bytes",
        unit: "bytes",
        description: "Current memory usage of the application",
        observeValue: () => GC.GetTotalMemory(false));

    /// <summary>
    /// Gauge para número de conexões ativas
    /// </summary>
    public static readonly ObservableGauge<int> ActiveConnections = _meter.CreateObservableGauge<int>(
        name: "connections_active_current",
        unit: "connections",
        description: "Current number of active database connections",
        observeValue: () => _activeConnectionsCount);

    // Métodos para simular mudanças nos gauges
    public static void IncrementActiveOrders() => Interlocked.Increment(ref _activeOrdersCount);
    public static void DecrementActiveOrders() => Interlocked.Decrement(ref _activeOrdersCount);
    public static void SetActiveConnections(int count) => Interlocked.Exchange(ref _activeConnectionsCount, count);

    // === HISTOGRAMS - Distribuição de valores ===

    /// <summary>
    /// Histogram para tempo de processamento de pedidos
    /// </summary>
    public static readonly Histogram<double> OrderProcessingTime = _meter.CreateHistogram<double>(
        name: "order_processing_duration_seconds",
        unit: "s",
        description: "Time spent processing orders");

    /// <summary>
    /// Histogram para tamanho dos pedidos
    /// </summary>
    public static readonly Histogram<double> OrderSize = _meter.CreateHistogram<double>(
        name: "order_size_items",
        unit: "items",
        description: "Number of items per order");

    /// <summary>
    /// Histogram para latência de requisições
    /// </summary>
    public static readonly Histogram<double> RequestLatency = _meter.CreateHistogram<double>(
        name: "http_request_duration_seconds",
        unit: "s",
        description: "HTTP request latency in seconds");
}