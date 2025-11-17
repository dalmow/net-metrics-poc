using NetMetricsDemo.Services;
using System.Diagnostics;

namespace NetMetricsDemo.Models;

/// <summary>
/// Modelo de um pedido no sistema de e-commerce
/// </summary>
public record Order(
    string Id,
    string CustomerId,
    string CustomerRegion,
    List<OrderItem> Items,
    DateTime CreatedAt,
    OrderStatus Status = OrderStatus.Pending)
{
    public double TotalValue => Items.Sum(item => item.Price * item.Quantity);
    public int TotalItems => Items.Sum(item => item.Quantity);
}

public record OrderItem(string ProductId, string ProductCategory, double Price, int Quantity);

public enum OrderStatus
{
    Pending,
    Processing,
    Shipped,
    Delivered,
    Cancelled,
    Failed
}

/// <summary>
/// Simulador de sistema de e-commerce para gerar métricas realistas
/// </summary>
public class ECommerceSimulator
{
    private readonly Random _random = new();
    private readonly List<string> _regions = ["SP", "RJ", "MG", "RS", "PR", "SC", "BA", "GO"];
    private readonly List<string> _categories = ["Electronics", "Clothing", "Books", "Home", "Sports", "Beauty"];
    private readonly List<string> _products = [
        "Smartphone", "Laptop", "Headphones", "T-Shirt", "Jeans", "Sneakers",
        "Book", "Chair", "Table", "Ball", "Lipstick", "Perfume"
    ];

    /// <summary>
    /// Simula o processamento de um pedido com métricas detalhadas
    /// </summary>
    public async Task<Order> ProcessOrderAsync()
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Incrementa pedidos ativos
            CustomMetricsService.IncrementActiveOrders();

            // Gera um pedido simulado
            var order = GenerateRandomOrder();

            // Simula tempo de processamento (100ms a 2s)
            var processingTimeMs = _random.Next(100, 2000);
            await Task.Delay(processingTimeMs);

            // Simula possível falha (5% de chance)
            if (_random.NextDouble() < 0.05)
            {
                throw new InvalidOperationException("Payment processing failed");
            }

            // Registra métricas de sucesso
            RecordSuccessMetrics(order, stopwatch.Elapsed);

            return order with { Status = OrderStatus.Processing };
        }
        catch (Exception ex)
        {
            // Registra métricas de erro
            RecordErrorMetrics(ex, stopwatch.Elapsed);
            throw;
        }
        finally
        {
            // Decrementa pedidos ativos
            CustomMetricsService.DecrementActiveOrders();
        }
    }

    /// <summary>
    /// Gera um pedido aleatório para simulação
    /// </summary>
    private Order GenerateRandomOrder()
    {
        var customerId = $"customer_{_random.Next(1000, 9999)}";
        var region = _regions[_random.Next(_regions.Count)];
        var orderId = $"order_{Guid.NewGuid():N}";

        // Gera entre 1 e 5 itens no pedido
        var itemCount = _random.Next(1, 6);
        var items = new List<OrderItem>();

        for (int i = 0; i < itemCount; i++)
        {
            var product = _products[_random.Next(_products.Count)];
            var category = _categories[_random.Next(_categories.Count)];
            var price = Math.Round(_random.NextDouble() * 500 + 10, 2); // R$ 10 a R$ 510
            var quantity = _random.Next(1, 4);

            items.Add(new OrderItem($"prod_{i}", category, price, quantity));
        }

        return new Order(orderId, customerId, region, items, DateTime.UtcNow);
    }

    /// <summary>
    /// Registra métricas para processamento bem-sucedido
    /// </summary>
    private void RecordSuccessMetrics(Order order, TimeSpan processingTime)
    {
        // Counter: Incrementa pedidos processados
        CustomMetricsService.OrdersProcessed.Add(1,
            new("region", order.CustomerRegion),
            new("status", "success"));

        // Counter: Adiciona receita
        CustomMetricsService.RevenueTotal.Add(order.TotalValue,
            new("region", order.CustomerRegion),
            new("currency", "BRL"));

        // Histogram: Tempo de processamento
        CustomMetricsService.OrderProcessingTime.Record(processingTime.TotalSeconds,
            new("region", order.CustomerRegion),
            new("status", "success"));

        // Histogram: Tamanho do pedido
        CustomMetricsService.OrderSize.Record(order.TotalItems,
            new KeyValuePair<string, object?>("region", order.CustomerRegion));

        // Registra métricas por categoria de produto
        foreach (var category in order.Items.GroupBy(i => i.ProductCategory))
        {
            CustomMetricsService.OrdersProcessed.Add(category.Count(),
                new("product_category", category.Key),
                new("metric_type", "category_orders"));
        }
    }

    /// <summary>
    /// Registra métricas para processamento com erro
    /// </summary>
    private void RecordErrorMetrics(Exception ex, TimeSpan processingTime)
    {
        // Counter: Incrementa erros
        CustomMetricsService.ErrorsTotal.Add(1,
            new("error_type", ex.GetType().Name),
            new("severity", "high"));

        // Histogram: Tempo até o erro
        CustomMetricsService.OrderProcessingTime.Record(processingTime.TotalSeconds,
            new("status", "error"),
            new("error_type", ex.GetType().Name));

        Console.WriteLine($"❌ Erro ao processar pedido: {ex.Message}");
    }

    /// <summary>
    /// Simula variação nas conexões do banco de dados
    /// </summary>
    public void SimulateDatabaseLoad()
    {
        // Simula variação entre 3 e 15 conexões
        var connections = _random.Next(3, 16);
        CustomMetricsService.SetActiveConnections(connections);
    }

    /// <summary>
    /// Simula requisição HTTP para API externa
    /// </summary>
    public async Task SimulateExternalApiCallAsync(string endpoint)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Simula latência de API externa (50ms a 1s)
            var latencyMs = _random.Next(50, 1000);
            await Task.Delay(latencyMs);

            // Simula possível timeout (2% de chance)
            if (_random.NextDouble() < 0.02)
            {
                throw new TimeoutException($"Timeout calling {endpoint}");
            }

            // Registra métrica de latência HTTP
            CustomMetricsService.RequestLatency.Record(stopwatch.Elapsed.TotalSeconds,
                new("endpoint", endpoint),
                new("status", "success"),
                new("method", "GET"));
        }
        catch (Exception ex)
        {
            // Registra erro de API
            CustomMetricsService.ErrorsTotal.Add(1,
                new("error_type", "api_timeout"),
                new("endpoint", endpoint),
                new("severity", "medium"));

            CustomMetricsService.RequestLatency.Record(stopwatch.Elapsed.TotalSeconds,
                new("endpoint", endpoint),
                new("status", "error"),
                new("method", "GET"));

            Console.WriteLine($"⚠️  API timeout: {endpoint} - {ex.Message}");
        }
    }
}