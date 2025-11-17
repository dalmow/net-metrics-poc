# 🏗️ Infraestrutura de Observabilidade - NetMetrics Demo

Esta configuração fornece uma **stack completa de observabilidade** usando **OpenTelemetry**, **Prometheus**, **Grafana** e **Jaeger** para monitorar as métricas customizadas da aplicação NetMetrics Demo. Utiliza **Podman** para execução de containers rootless e daemonless, oferecendo maior segurança que Docker.

## 🎯 Componentes da Stack

### 📊 Coleta e Processamento

- **OpenTelemetry Collector**: Recebe telemetria via OTLP e distribui para backends
- **Prometheus**: Armazena métricas time-series coletadas do OTel Collector

### 📈 Visualização e Análise

- **Grafana**: Dashboards interativos para visualização de métricas
- **Jaeger**: Interface para distributed tracing (preparado para futuro uso)

### 🚨 Alertas e Monitoramento

- **AlertManager**: Gerenciamento e roteamento de alertas
- **Redis**: Dependência externa para testes (opcional)

## 🔧 Por que Podman?

### 🛡️ **Segurança Aprimorada**

- **Rootless containers**: Execução sem privilégios de root
- **Daemonless**: Sem daemon centralizado vulnerável
- **User namespaces**: Isolamento completo por usuário

### ⚡ **Performance**

- **Menor overhead**: Sem daemon sempre ativo
- **Fork/exec direto**: Melhor para CI/CD
- **Menos processos**: Containers como processos filhos

### 🔄 **Compatibilidade**

- **Drop-in replacement**: `alias docker=podman`
- **Mesmo compose file**: docker-compose.yml funciona
- **API compatível**: Ferramentas existentes funcionam

## 🚀 Iniciando a Infraestrutura

### Método 1: Script Automatizado (Recomendado)

```bash
# Torna o script executável
chmod +x start-infrastructure.sh

# Executa toda a infraestrutura
./start-infrastructure.sh
```

### Método 2: Podman Compose Manual

```bash
# No diretório raiz do projeto
cd /caminho/para/net-metrics

# Iniciar todos os serviços
podman-compose up -d

# Verificar status dos containers
podman-compose ps

# Ver logs de um serviço específico
podman-compose logs -f otel-collector
```

## 🌐 URLs dos Serviços

| Serviço                  | URL                    | Credenciais    | Descrição                         |
| ------------------------ | ---------------------- | -------------- | --------------------------------- |
| **Grafana**              | http://localhost:3000  | admin/admin123 | Dashboards e visualizações        |
| **Prometheus**           | http://localhost:9090  | -              | Interface de consulta de métricas |
| **Jaeger**               | http://localhost:16686 | -              | Interface de tracing distribuído  |
| **AlertManager**         | http://localhost:9093  | -              | Gerenciamento de alertas          |
| **OTel Collector Debug** | http://localhost:55679 | -              | Informações de debug do collector |

## 📊 Endpoints OTLP

| Protocol                  | URL                              | Uso                       |
| ------------------------- | -------------------------------- | ------------------------- |
| **HTTP/Protobuf Metrics** | http://localhost:4318/v1/metrics | Aplicação NetMetrics Demo |
| **HTTP/Protobuf Traces**  | http://localhost:4318/v1/traces  | Futuro tracing            |
| **gRPC Metrics**          | http://localhost:4317            | Alternativa gRPC          |
| **gRPC Traces**           | http://localhost:4317            | Alternativa gRPC          |

## 📈 Dashboard do Grafana

### Acessando o Dashboard

1. **Abra o Grafana**: http://localhost:3000
2. **Login**: admin / admin123
3. **Navegue**: Dashboards → Browse → NetMetrics Demo
4. **Abra**: "NetMetrics Demo - E-commerce Metrics"

### Métricas Visualizadas

| Painel                    | Métrica                                    | Descrição                           |
| ------------------------- | ------------------------------------------ | ----------------------------------- |
| **Taxa de Pedidos**       | `rate(orders_processed_total[1m])`         | Pedidos processados por minuto      |
| **Receita por Região**    | `revenue_total`                            | Distribuição de receita (pie chart) |
| **Pedidos Ativos**        | `orders_active_current`                    | Gauge de pedidos em processamento   |
| **Uso de Memória**        | `memory_usage_bytes`                       | Memória da aplicação .NET           |
| **Conexões DB**           | `connections_active_current`               | Conexões ativas simuladas           |
| **Taxa de Erros**         | `rate(errors_total[5m])`                   | Erros por 5 minutos                 |
| **Heatmap Processamento** | `order_processing_duration_seconds_bucket` | Distribuição de latência            |
| **Tamanho Pedidos**       | `order_size_distribution_bucket`           | Percentis de itens por pedido       |
| **Latência APIs**         | `http_request_duration_seconds_bucket`     | Performance de APIs externas        |

## 🔧 Configuração Detalhada

### Estrutura dos Arquivos

```
net-metrics/
├── NetMetricsDemo/           # Aplicação .NET
├── docker/                   # Configurações da infraestrutura
│   ├── otel-collector.yml   # OpenTelemetry Collector
│   ├── prometheus.yml       # Prometheus scraping config
│   ├── alertmanager.yml     # AlertManager routing
│   └── grafana/
│       ├── provisioning/
│       │   ├── datasources/ # Prometheus, Jaeger datasources
│       │   └── dashboards/  # Dashboard provisioning
│       └── dashboards/      # JSON dashboard files
├── podman-compose.yml       # Orquestração Podman
└── start-infrastructure.sh  # Script de inicialização
```

### OpenTelemetry Collector (`docker/otel-collector.yml`)

```yaml
# Recebe telemetria via OTLP (HTTP/gRPC)
receivers:
  otlp:
    protocols:
      grpc: # localhost:4317
      http: # localhost:4318

# Processa e enriquece dados
processors:
  - batch # Agrupa para performance
  - memory_limiter # Previne OOM
  - resource # Adiciona attributes
  - attributes/metrics # Processa métricas

# Exporta para Prometheus, Jaeger, etc.
exporters:
  - prometheus # :8889
  - jaeger # distributed tracing
  - logging # debug
```

### Prometheus (`docker/prometheus.yml`)

```yaml
scrape_configs:
  # Coleta métricas do OpenTelemetry Collector
  - job_name: "otel-collector"
    static_configs:
      - targets: ["otel-collector:8889"]
    scrape_interval: 10s

  # Métricas internas do Collector
  - job_name: "otel-collector-internal"
    static_configs:
      - targets: ["otel-collector:8888"]
```

### Grafana Datasources

- **Prometheus**: http://prometheus:9090 (padrão)
- **Jaeger**: http://jaeger:16686 (traces)
- **Auto-provisioning**: Configurado via `/etc/grafana/provisioning/`

## 🚨 Alertas Configurados

### Regras de Alerta (Prometheus)

```yaml
# Alta taxa de erro
- alert: HighErrorRate
  expr: rate(errors_total[5m]) > 0.1
  for: 2m

# Tempo de processamento alto
- alert: HighProcessingTime
  expr: histogram_quantile(0.95, rate(order_processing_duration_seconds_bucket[5m])) > 5
  for: 1m

# Muitos pedidos ativos
- alert: TooManyActiveOrders
  expr: orders_active_current > 100
  for: 30s
```

## 🔍 Troubleshooting

### Verificar Status dos Serviços

```bash
# Status de todos os containers
podman-compose ps

# Logs específicos
podman-compose logs otel-collector
podman-compose logs prometheus
podman-compose logs grafana

# Health checks
curl http://localhost:13133/  # OTel Collector
curl http://localhost:9090/-/healthy  # Prometheus
curl http://localhost:3000/api/health  # Grafana
```

### Problemas Comuns

#### 1. **Porta já em uso**

```bash
# Verificar portas ocupadas
lsof -i :3000  # Grafana
lsof -i :9090  # Prometheus
lsof -i :4318  # OTLP HTTP

# Parar containers conflitantes
podman-compose down
```

#### 2. **Métricas não aparecem no Grafana**

```bash
# Verificar se OTel Collector está recebendo dados
curl http://localhost:4318/v1/metrics -X POST -H "Content-Type: application/x-protobuf"

# Verificar Prometheus targets
# Acesse: http://localhost:9090/targets

# Verificar métricas no Prometheus
# Acesse: http://localhost:9090/graph
# Query: orders_processed_total
```

#### 3. **Dashboard não carrega**

```bash
# Recarregar provisioning do Grafana
podman-compose restart grafana

# Verificar logs do Grafana
podman-compose logs grafana
```

## 🧹 Limpeza

### Parar Todos os Serviços

```bash
# Parar containers mantendo dados
podman-compose down

# Parar e remover volumes (CUIDADO: perde dados)
podman-compose down -v

# Limpar tudo (containers, redes, imagens)
podman-compose down -v --rmi all --remove-orphans
```

### Remover Rede

```bash
# Remover rede de observabilidade
docker network rm observability-network
```

## 📊 Volumes de Dados

```yaml
volumes:
  prometheus_data: # Dados históricos do Prometheus
  grafana_data: # Dashboards e configurações
  alertmanager_data: # Estado dos alertas
```

**⚠️ Importante**: Use `podman-compose down` (sem `-v`) para preservar dados históricos.

## 🔄 Atualizações

### Atualizar Imagens

```bash
# Baixar versões mais recentes
podman-compose pull

# Recriar containers com novas imagens
podman-compose up -d --force-recreate
```

## 📚 Recursos Adicionais

### Documentação Oficial

- [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/)
- [Prometheus Configuration](https://prometheus.io/docs/prometheus/latest/configuration/configuration/)
- [Grafana Provisioning](https://grafana.com/docs/grafana/latest/administration/provisioning/)
- [Jaeger Deployment](https://www.jaegertracing.io/docs/1.50/deployment/)

### Queries Úteis (Prometheus/Grafana)

```promql
# Taxa de pedidos por minuto
rate(orders_processed_total[1m])

# Percentil 95 de latência
histogram_quantile(0.95, rate(order_processing_duration_seconds_bucket[5m]))

# Receita total por região
sum by (region) (revenue_total)

# Erros por tipo nos últimos 5 minutos
increase(errors_total[5m])
```

---

🎉 **Stack completa configurada!** Execute `./start-infrastructure.sh` e comece a monitorar suas métricas OpenTelemetry!
