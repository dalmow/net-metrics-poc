# 📊 NetMetrics Demo - OpenTelemetry Métricas Customizadas

Uma aplicação .NET 10 demonstrando o uso de **métricas customizadas** com **OpenTelemetry**, simulando um sistema de e-commerce com diferentes tipos de instrumentos de medição. Utiliza **Podman** para infraestrutura de containers daemonless e rootless.

## 🎯 Objetivo

Esta aplicação demonstra como implementar e configurar métricas customizadas usando OpenTelemetry em .NET, incluindo:

- **Counters** (Contadores) - Para valores que sempre crescem
- **Gauges** (Medidores) - Para valores que podem subir e descer
- **Histograms** (Histogramas) - Para distribuição de valores

## 🏗️ Arquitetura

```
net-metrics/
├── NetMetricsDemo/              # Aplicação .NET principal
│   ├── Models/
│   │   └── ECommerceSimulator.cs    # Simulador de e-commerce
│   ├── Services/
│   │   └── CustomMetricsService.cs  # Definição das métricas customizadas
│   ├── Program.cs               # Configuração OpenTelemetry e execução
│   └── NetMetricsDemo.csproj   # Dependências do projeto
├── docker/                      # Configurações da infraestrutura
│   ├── otel-collector.yml      # OpenTelemetry Collector config
│   ├── prometheus.yml          # Prometheus config
│   ├── alertmanager.yml        # AlertManager config
│   └── grafana/                # Dashboards e datasources
├── podman-compose.yml          # Infraestrutura Podman
├── docker-compose.yml          # Infraestrutura Docker (compatibilidade)
├── start-infrastructure.sh     # Script de inicialização
├── Makefile                    # Comandos automatizados
├── README.md                   # Esta documentação
├── PODMAN_GUIDE.md             # Guia completo do Podman
└── INFRASTRUCTURE.md           # Documentação da infraestrutura
```

## 📈 Métricas Implementadas

### 🔢 Counters (Sempre Crescentes)

| Métrica                  | Descrição                    | Tags                     |
| ------------------------ | ---------------------------- | ------------------------ |
| `orders_processed_total` | Total de pedidos processados | `region`, `status`       |
| `revenue_total`          | Receita total em BRL         | `region`, `currency`     |
| `errors_total`           | Total de erros por tipo      | `error_type`, `severity` |

### 📊 Gauges (Valores Atuais)

| Métrica                      | Descrição                            | Observação                    |
| ---------------------------- | ------------------------------------ | ----------------------------- |
| `orders_active_current`      | Pedidos sendo processados no momento | Simulado com contador interno |
| `memory_usage_bytes`         | Uso atual de memória da aplicação    | `GC.GetTotalMemory()`         |
| `connections_active_current` | Conexões ativas com banco de dados   | Simulado (3-15 conexões)      |

### 📈 Histograms (Distribuição de Valores)

| Métrica                             | Descrição                         | Buckets Customizados                  | Tags                           |
| ----------------------------------- | --------------------------------- | ------------------------------------- | ------------------------------ |
| `order_processing_duration_seconds` | Tempo de processamento de pedidos | [0.1, 0.25, 0.5, 1.0, 2.0, 5.0, 10.0] | `region`, `status`             |
| `order_size_items`                  | Número de itens por pedido        | [1, 2, 3, 5, 10, 20, 50]              | `region`                       |
| `http_request_duration_seconds`     | Latência de APIs externas         | Padrão                                | `endpoint`, `status`, `method` |

## 🚀 Executando com Infraestrutura Completa

### Pré-requisitos

- **.NET 10 SDK** instalado
- **Podman** e **Podman Compose** instalados
- Terminal/PowerShell

### Instalação do Podman

#### macOS

```bash
brew install podman
podman machine init --cpus 2 --memory 4096
podman machine start
```

#### Linux (Fedora/RHEL)

```bash
sudo dnf install podman podman-compose
```

#### Linux (Ubuntu/Debian)

```bash
sudo apt install podman
pip3 install podman-compose
```

### Método 1: Usando Makefile (Recomendado)

```bash
# Ver todos os comandos disponíveis
make help

# Iniciar infraestrutura completa (Prometheus, Grafana, Jaeger, etc.)
make infrastructure

# Executar aplicação (em outro terminal)
make run

# Ou iniciar tudo junto
make demo
```

### Método 2: Passo a Passo Manual

#### 1. Iniciar Infraestrutura de Observabilidade

```bash
# Usar script automatizado
chmod +x start-infrastructure.sh
./start-infrastructure.sh

# OU usar podman-compose diretamente
podman-compose up -d
```

#### 2. Verificar Serviços

```bash
# Verificar status dos containers
make status
# ou
podman-compose ps

# Verificar health dos serviços
make health
```

#### 3. Executar a Aplicação NetMetrics

```bash
# Entrar no diretório da aplicação
cd NetMetricsDemo

# Restaurar dependências
dotnet restore

# Executar a aplicação
dotnet run
```

### 3. Observar as Métricas

A aplicação exibirá:

- ✅ Logs de pedidos processados em tempo real
- 📊 Métricas exportadas no console a cada 3 segundos
- 📈 Estatísticas do sistema a cada 10 segundos

**Exemplo de saída:**

```
🚀 NetMetrics Demo - Aplicação .NET 10 com OpenTelemetry
========================================================

✅ OpenTelemetry configurado com sucesso!
📊 Meter: NetMetricsDemo.ECommerce v1.0.0
📈 Exportando métricas para Console a cada 3 segundos

✅ Pedido processado: order_a1b2c3d4 | Região: SP | Valor: R$ 125,50 | Itens: 3
✅ Pedido processado: order_e5f6g7h8 | Região: RJ | Valor: R$ 89,90 | Itens: 2

Export orders_processed_total, Sum: 2
Export revenue_total, Sum: 215.4
Export orders_active_current, Gauge: 0
Export memory_usage_bytes, Gauge: 12345678
...
```

### 4. Parar a Aplicação

Pressione `Ctrl+C` para finalizar graciosamente.

## 🔧 Configurações Personalizadas

### MeterProvider Configuration

```csharp
var meterProvider = Sdk.CreateMeterProviderBuilder()
    .ConfigureResource(resource => resource
        .AddService("NetMetricsDemo.ECommerce", "1.0.0")
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = "development",
            ["service.instance.id"] = Environment.MachineName
        }))
    .AddMeter(CustomMetricsService.MeterName)
    // ... configurações de Views
    .Build();
```

### Views API - Configurações Avançadas

```csharp
// Buckets personalizados para histograma de tempo
.AddView(
    instrumentName: "order_processing_duration_seconds",
    new ExplicitBucketHistogramConfiguration
    {
        Boundaries = [0.1, 0.25, 0.5, 1.0, 2.0, 5.0, 10.0]
    })

// Filtrar tags específicas
.AddView(
    instrumentName: "revenue_total",
    new MetricStreamConfiguration
    {
        TagKeys = ["region", "currency"] // Só mantém estas tags
    })
```

## 🌟 Funcionalidades Demonstradas

### 1. **Simulação Realista de E-commerce**

- Processamento de pedidos com diferentes regiões
- Produtos de múltiplas categorias
- Valores monetários variados
- Falhas simuladas (5% dos pedidos)

### 2. **Métricas Multidimensionais**

- Tags contextuais (`region`, `category`, `status`)
- Agregação por diferentes dimensões
- Cardinalidade controlada

### 3. **Instrumentos Observáveis**

- Gauges que atualizam automaticamente
- Coleta de métricas do sistema (.NET GC)
- Valores simulados em tempo real

### 4. **Processamento Assíncrono**

- Múltiplas tasks simultâneas
- Simulação de carga realista
- Cancelamento gracioso

## 🔍 Cenários de Teste

### Teste 1: Volume Normal

- 1-2 pedidos por segundo
- Tempo de processamento: 100ms-2s
- Taxa de erro: 5%

### Teste 2: Picos de Tráfego

- Múltiplos pedidos simultâneos
- Conexões de banco variando (3-15)
- APIs externas com timeout (2%)

### Teste 3: Análise por Região

- Pedidos distribuídos por 8 regiões brasileiras
- Receita agregada por região
- Performance regional comparativa

## 📊 Integração com Ferramentas de Observabilidade

### Jaeger (Tracing)

```csharp
// Descomente no Program.cs para habilitar OTLP
.AddOtlpExporter(options =>
{
    options.Endpoint = new Uri("http://localhost:4317");
    options.Protocol = OtlpExportProtocol.Grpc;
})
```

### Prometheus (Metrics)

```csharp
// Adicione o exporter Prometheus
.AddPrometheusExporter()
```

### Grafana (Dashboards)

- Configure fonte de dados OpenTelemetry
- Importe dashboards para métricas .NET
- Visualize trends e alertas

## 🎓 Conceitos OpenTelemetry Demonstrados

### 1. **Instrumentação Manual**

```csharp
// Counter - sempre cresce
OrdersProcessed.Add(1, new("region", "SP"), new("status", "success"));

// Histogram - distribuição
OrderProcessingTime.Record(processingTime.TotalSeconds, new("region", "SP"));

// Observable Gauge - valor atual
CreateObservableGauge("memory_usage", () => GC.GetTotalMemory(false));
```

### 2. **Resource Configuration**

```csharp
.ConfigureResource(resource => resource
    .AddService("NetMetricsDemo.ECommerce", "1.0.0")
    .AddAttributes(new Dictionary<string, object>
    {
        ["deployment.environment"] = "development"
    }))
```

### 3. **Views API**

- Buckets customizados para histogramas
- Filtros de tags para reduzir cardinalidade
- Renomeação de métricas
- Configurações de agregação

## 🚨 Boas Práticas Implementadas

### ✅ **Nomenclatura de Métricas**

- Seguindo convenções OpenTelemetry
- Nomes descritivos com unidades
- Sufixos padronizados (`_total`, `_current`, `_seconds`)

### ✅ **Gestão de Cardinalidade**

- Tags limitadas e relevantes
- Valores de tag controlados
- Views para filtrar dimensões

### ✅ **Performance**

- Instrumentos estáticos reutilizáveis
- Coleta assíncrona não-bloqueante
- Intervalos de exportação otimizados

### ✅ **Observabilidade**

- Logs estruturados com contexto
- Métricas de erro detalhadas
- Rastreamento de recursos do sistema

## 🎯 Próximos Passos

1. **Adicionar Tracing**: Correlacionar métricas com traces
2. **Logs Estruturados**: Integrar logging com OpenTelemetry
3. **Alertas**: Configurar alertas baseados nas métricas
4. **Dashboards**: Criar visualizações no Grafana
5. **Testes de Carga**: Validar comportamento sob stress

## 📚 Referências

- [OpenTelemetry .NET Documentation](https://opentelemetry.io/docs/languages/net/)
- [.NET Metrics API](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/metrics)
- [OpenTelemetry Semantic Conventions](https://opentelemetry.io/docs/specs/semconv/)

---

**Desenvolvido com ❤️ usando .NET 10 e OpenTelemetry**
