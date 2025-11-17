# 📊 NetMetrics PoC - Overview do Projeto

Este repositório contém uma **Proof of Concept (PoC)** demonstrando o uso de **OpenTelemetry** com **métricas customizadas** em .NET, utilizando uma stack completa de observabilidade com **Podman**.

## 🎯 Visão Geral

**NetMetrics** é um projeto que simula um sistema de **e-commerce** para demonstrar a implementação e coleta de métricas customizadas usando **OpenTelemetry**, com visualização em **Grafana** e armazenamento no **Prometheus**.

### 🏗️ Arquitetura do Repositório

```
net-metrics/
├── 📂 NetMetricsDemo/           # 🎯 Aplicação .NET Principal
│   ├── Models/                  #     Simuladores e modelos de domínio
│   ├── Services/                #     Serviços de métricas customizadas
│   ├── Program.cs               #     Configuração OpenTelemetry + OTLP
│   └── NetMetricsDemo.csproj    #     Dependências .NET 10
│
├── 📂 docker/                   # ⚙️ Configurações da Infraestrutura
│   ├── otel-collector.yml      #     OpenTelemetry Collector (OTLP → Prometheus)
│   ├── prometheus.yml          #     Prometheus scraping configuration
│   ├── alertmanager.yml        #     AlertManager routing rules
│   └── grafana/                #     Dashboards e datasources Grafana
│       ├── provisioning/        #     Auto-provisioning (datasources/dashboards)
│       └── dashboards/          #     NetMetrics dashboard JSON
│
├── 🐋 podman-compose.yml        # 🚀 Orquestração Podman (6 serviços)
├── 🐳 docker-compose.yml        # 🔄 Compatibilidade Docker
├── 📜 start-infrastructure.sh   # 🎬 Script de inicialização automatizada
├── 🔨 Makefile                  # 🚀 Comandos automatizados
│
├── 📖 README.md                 # 📚 Documentação principal da aplicação
├── 📋 INFRASTRUCTURE.md         # 🏗️ Guia completo da infraestrutura
├── 🔧 PODMAN_GUIDE.md          # 🐋 Guia detalhado Podman vs Docker
└── 🚫 .gitignore               # 📝 Exclusões Git (.NET + containers)
```

## 🚀 Quick Start

### 1️⃣ **Iniciar Infraestrutura Completa**

```bash
# Usar Makefile (recomendado)
make infrastructure

# OU script direto
./start-infrastructure.sh
```

### 2️⃣ **Executar Aplicação NetMetrics**

```bash
# Via Makefile
make run

# OU manualmente
cd NetMetricsDemo
dotnet run
```

### 3️⃣ **Visualizar Métricas**

- **Grafana**: http://localhost:3000 (admin/admin123)
- **Prometheus**: http://localhost:9090
- **Jaeger**: http://localhost:16686

## 🎯 Componentes da Stack

| Componente                  | Função                    | URL               | Descrição                          |
| --------------------------- | ------------------------- | ----------------- | ---------------------------------- |
| **NetMetrics Demo**         | Geração de métricas       | -                 | Aplicação .NET 10 + OpenTelemetry  |
| **OpenTelemetry Collector** | Coleta e roteamento       | :4318 (OTLP HTTP) | Recebe OTLP → exporta Prometheus   |
| **Prometheus**              | Armazenamento time-series | :9090             | Coleta e armazena métricas         |
| **Grafana**                 | Visualização e dashboards | :3000             | Dashboards interativos NetMetrics  |
| **Jaeger**                  | Distributed tracing       | :16686            | Interface de rastreamento (futuro) |
| **AlertManager**            | Gerenciamento de alertas  | :9093             | Routing e notificações de alertas  |

## 📊 Métricas Demonstradas

### 🔢 **Counters** (sempre crescem)

- `orders_processed_total` - Pedidos processados por região
- `revenue_total` - Receita total em BRL por região
- `errors_total` - Erros por tipo e severidade

### 📊 **Gauges** (valores atuais)

- `orders_active_current` - Pedidos em processamento
- `memory_usage_bytes` - Uso de memória da aplicação
- `connections_active_current` - Conexões ativas simuladas

### 📈 **Histograms** (distribuições)

- `order_processing_duration_seconds` - Tempo de processamento
- `order_size_items` - Número de itens por pedido
- `http_request_duration_seconds` - Latência de APIs externas

## 🛠️ Comandos Úteis

```bash
# Ver todos os comandos disponíveis
make help

# Status da infraestrutura
make status
make health

# Logs dos serviços
make logs
make logs-grafana
make logs-prometheus

# Limpeza
make down          # Parar containers
make clean-all     # Limpeza completa
```

## 🔧 Por que Podman?

- **🛡️ Segurança**: Rootless containers (sem privilégios de root)
- **⚡ Performance**: Daemonless (sem daemon sempre ativo)
- **🔄 Compatibilidade**: Drop-in replacement para Docker
- **🚀 CI/CD**: Melhor para pipelines (fork/exec direto)

## 📚 Documentação Detalhada

| Arquivo               | Conteúdo                           |
| --------------------- | ---------------------------------- |
| **README.md**         | Documentação completa da aplicação |
| **INFRASTRUCTURE.md** | Guia detalhado da stack completa   |
| **PODMAN_GUIDE.md**   | Comparação Podman vs Docker        |

## 🎯 Objetivos da PoC

✅ **Demonstrar OpenTelemetry .NET** - Implementação completa de métricas customizadas
✅ **Stack de Observabilidade** - Prometheus + Grafana + Jaeger + AlertManager  
✅ **Podman Production-Ready** - Alternativa segura ao Docker
✅ **Métricas Realistas** - Simulação de e-commerce com diferentes instrumentos
✅ **Dashboards Interativos** - Visualização rica no Grafana
✅ **Alertas Configurados** - Monitoramento proativo com AlertManager

---

🎉 **Developed with ❤️ using .NET 10, OpenTelemetry, and Podman**

_Uma demonstração prática de observabilidade moderna para aplicações .NET_
