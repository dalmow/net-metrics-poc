# Makefile for NetMetrics Demo - OpenTelemetry Metrics with Infrastructure
.PHONY: help build run infrastructure up down logs clean install restore

# Default target
help: ## Mostra esta ajuda
	@echo "NetMetrics Demo - Comandos Disponíveis:"
	@echo "======================================"
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | sort | awk 'BEGIN {FS = ":.*?## "}; {printf "\033[36m%-15s\033[0m %s\n", $$1, $$2}'

# Aplicação .NET
install: ## Instalar dependências do projeto .NET
	cd NetMetricsDemo && dotnet restore

build: ## Compilar a aplicação NetMetrics Demo
	cd NetMetricsDemo && dotnet build --no-restore

run: build ## Executar a aplicação NetMetrics Demo
	cd NetMetricsDemo && dotnet run --no-build

clean: ## Limpar arquivos de build
	cd NetMetricsDemo && dotnet clean
	cd NetMetricsDemo && rm -rf bin/ obj/

# Podman Infrastructure
infrastructure: ## Iniciar toda a infraestrutura de observabilidade (Podman)
	@echo "🚀 Iniciando infraestrutura de observabilidade com Podman..."
	chmod +x start-infrastructure.sh
	./start-infrastructure.sh

up: ## Iniciar containers Podman (método alternativo)
	podman-compose up -d

down: ## Parar todos os containers Podman
	podman-compose down

down-volumes: ## Parar containers e remover volumes (CUIDADO: perde dados)
	podman-compose down -v

logs: ## Ver logs de todos os serviços
	podman-compose logs -f

logs-otel: ## Ver logs do OpenTelemetry Collector
	podman-compose logs -f otel-collector

logs-prometheus: ## Ver logs do Prometheus
	podman-compose logs -f prometheus

logs-grafana: ## Ver logs do Grafana
	podman-compose logs -f grafana

# Status e Health Checks
status: ## Verificar status dos containers
	podman-compose ps

health: ## Verificar health dos serviços
	@echo "Verificando health dos serviços..."
	@echo "Prometheus: $$(curl -s -o /dev/null -w '%{http_code}' http://localhost:9090/-/healthy || echo 'DOWN')"
	@echo "Grafana: $$(curl -s -o /dev/null -w '%{http_code}' http://localhost:3000/api/health || echo 'DOWN')"
	@echo "OTel Collector: $$(curl -s -o /dev/null -w '%{http_code}' http://localhost:13133/ || echo 'DOWN')"
	@echo "Jaeger: $$(curl -s -o /dev/null -w '%{http_code}' http://localhost:16686/ || echo 'DOWN')"

# Comandos combinados
demo: infrastructure ## Iniciar infraestrutura e aplicação juntos
	@echo "Aguardando infraestrutura ficar pronta..."
	@sleep 10
	@echo "🎮 Iniciando aplicação NetMetrics Demo..."
	$(MAKE) run

restart: down up ## Reiniciar toda a infraestrutura

# URLs úteis
urls: ## Mostrar URLs dos serviços
	@echo "🌐 URLs dos Serviços:"
	@echo "==================="
	@echo "📊 Grafana:          http://localhost:3000 (admin/admin123)"
	@echo "📈 Prometheus:       http://localhost:9090"  
	@echo "🔍 Jaeger:           http://localhost:16686"
	@echo "🚨 AlertManager:     http://localhost:9093"
	@echo "🔧 OTel Debug:       http://localhost:55679"
	@echo ""
	@echo "📡 OTLP Endpoints:"
	@echo "=================="
	@echo "HTTP Metrics:        http://localhost:4318/v1/metrics"
	@echo "HTTP Traces:         http://localhost:4318/v1/traces"
	@echo "gRPC:                http://localhost:4317"

# Limpeza completa
clean-all: down-volumes clean ## Limpar tudo (containers, volumes, builds)
	podman system prune -f
	podman volume prune -f

# Desenvolvimento
dev: ## Modo desenvolvimento (rebuild + restart)
	make build
	make restart
	make run

# Comandos específicos do Podman
podman-info: ## Informações do Podman
	@echo "📋 Informações do Podman:"
	@echo "========================"
	podman info --format json | jq -r '.version.Version // "N/A"' | sed 's/^/Versão: /'
	podman info --format json | jq -r '.store.rootless // "N/A"' | sed 's/^/Rootless: /'
	@echo "Máquinas:"
	podman machine list 2>/dev/null || echo "  Não aplicável (Linux)"

podman-machine-start: ## Iniciar Podman machine (macOS)
	podman machine start

podman-machine-stop: ## Parar Podman machine (macOS)
	podman machine stop