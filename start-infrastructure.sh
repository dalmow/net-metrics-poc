#!/bin/bash

# Script de inicialização da infraestrutura NetMetrics Demo
# Este script configura e inicia todos os serviços necessários para observabilidade
# Usando Podman e Podman Compose (daemonless e rootless containers)

set -e

echo "🚀 Iniciando NetMetrics Demo - Infraestrutura de Observabilidade (Podman)"
echo "========================================================================="

# Cores para output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Função para imprimir mensagens coloridas
print_status() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

print_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Verificar se Podman está disponível
if ! command -v podman >/dev/null 2>&1; then
    print_error "Podman não está disponível. Por favor, instale o Podman."
    print_status "Instalação no macOS: brew install podman"
    print_status "Instalação no Linux: sudo dnf install podman (Fedora/RHEL) ou sudo apt install podman (Ubuntu)"
    exit 1
fi

print_success "Podman está disponível ✅"

# Verificar se podman-compose está disponível
if ! command -v podman-compose >/dev/null 2>&1; then
    print_error "podman-compose não está disponível. Por favor, instale o Podman Compose."
    print_status "Instalação: pip3 install podman-compose"
    print_status "Ou no Fedora: sudo dnf install podman-compose"
    exit 1
fi

print_success "Podman Compose está disponível ✅"

# Verificar se Podman machine está rodando (necessário no macOS)
if [[ "$OSTYPE" == "darwin"* ]]; then
    if ! podman machine info >/dev/null 2>&1; then
        print_warning "Podman machine não está inicializada. Iniciando..."
        podman machine init --cpus 2 --memory 4096 --disk-size 50 2>/dev/null || true
        podman machine start || {
            print_error "Falha ao iniciar Podman machine. Tente manualmente: podman machine start"
            exit 1
        }
    fi
    
    if ! podman machine list --format json | jq -r '.[0].Running' | grep -q true 2>/dev/null; then
        print_status "Iniciando Podman machine..."
        podman machine start || {
            print_error "Falha ao iniciar Podman machine. Tente manualmente: podman machine start"
            exit 1
        }
    fi
    
    print_success "Podman machine está rodando ✅"
else
    # No Linux, verificar se Podman daemon está acessível
    if ! podman info >/dev/null 2>&1; then
        print_error "Podman não está acessível. Verifique a instalação e permissões."
        print_status "Pode ser necessário executar: systemctl --user enable --now podman.socket"
        exit 1
    fi
    
    print_success "Podman está rodando ✅"
fi

# Limpar containers antigos se existirem
print_status "Limpando containers antigos..."
podman-compose down -v 2>/dev/null || true

# Criar rede se não existir
print_status "Criando rede de observabilidade..."
podman network create observability-network 2>/dev/null || print_warning "Rede já existe"

# Iniciar infraestrutura
print_status "Iniciando serviços de infraestrutura..."
print_status "Isso pode levar alguns minutos na primeira execução..."

# Iniciar serviços em ordem específica
print_status "1. Iniciando Jaeger..."
podman-compose up -d jaeger

print_status "2. Iniciando Prometheus..."
podman-compose up -d prometheus

print_status "3. Iniciando AlertManager..."
podman-compose up -d alertmanager

print_status "4. Iniciando OpenTelemetry Collector..."
podman-compose up -d otel-collector

print_status "5. Iniciando Grafana..."
podman-compose up -d grafana

print_status "6. Iniciando Redis (opcional)..."
podman-compose up -d redis

# Aguardar serviços ficarem saudáveis
print_status "Aguardando serviços ficarem prontos..."

# Função para aguardar serviço ficar saudável
wait_for_service() {
    local service=$1
    local url=$2
    local max_attempts=30
    local attempt=1
    
    print_status "Aguardando $service ficar saudável..."
    
    while [ $attempt -le $max_attempts ]; do
        if curl -f -s "$url" > /dev/null 2>&1; then
            print_success "$service está saudável ✅"
            return 0
        fi
        
        printf "."
        sleep 2
        attempt=$((attempt + 1))
    done
    
    print_warning "$service pode não estar completamente pronto"
    return 1
}

# Aguardar cada serviço
wait_for_service "Prometheus" "http://localhost:9090/-/healthy"
wait_for_service "Grafana" "http://localhost:3000/api/health"
wait_for_service "Jaeger" "http://localhost:16686/"
wait_for_service "OpenTelemetry Collector" "http://localhost:13133/"

print_success "Todos os serviços foram iniciados!"

echo ""
echo "🎯 URLs dos Serviços:"
echo "=================================="
echo "📊 Grafana Dashboard:    http://localhost:3000"
echo "   └── Usuário: admin / Senha: admin123"
echo ""
echo "📈 Prometheus:           http://localhost:9090"
echo "🔍 Jaeger UI:            http://localhost:16686"
echo "🚨 AlertManager:         http://localhost:9093"
echo "🔧 OTEL Collector:       http://localhost:55679/debug/servicez"
echo "📡 OTLP Metrics Endpoint: http://localhost:4318/v1/metrics"
echo "📡 OTLP Traces Endpoint:  http://localhost:4318/v1/traces"

echo ""
echo "🎮 Para executar a aplicação NetMetrics Demo:"
echo "=============================================="
echo "cd NetMetricsDemo"
echo "dotnet run"
echo ""
echo "🔧 Ou use os comandos do Makefile:"
echo "make run    # Executar aplicação"
echo "make demo   # Iniciar infraestrutura + aplicação"

echo ""
echo "📊 Dashboard do Grafana:"
echo "========================"
echo "• Acesse: http://localhost:3000"
echo "• Faça login (admin/admin123)"
echo "• Vá para 'Dashboards' → 'NetMetrics Demo'"
echo "• O dashboard 'NetMetrics Demo - E-commerce Metrics' estará disponível"

echo ""
echo "🔍 Monitoramento:"
echo "=================="
echo "• Métricas: Prometheus coleta via OpenTelemetry Collector"
echo "• Visualização: Grafana com dashboards pré-configurados"  
echo "• Traces: Jaeger para distributed tracing (futuro)"
echo "• Alertas: AlertManager para notificações"

echo ""
echo "🛑 Para parar todos os serviços:"
echo "================================"
echo "podman-compose down -v"

echo ""
echo "💡 Comandos úteis do Podman:"
echo "============================"
echo "• Listar containers: podman ps -a"
echo "• Listar imagens: podman images"
echo "• Ver logs: podman-compose logs -f [serviço]"
echo "• Status: podman-compose ps"

echo ""
print_success "Infraestrutura Podman pronta! 🎉"
print_status "Execute a aplicação NetMetrics Demo para ver as métricas em ação!"
print_status "Podman oferece execução rootless e daemonless para maior segurança!"