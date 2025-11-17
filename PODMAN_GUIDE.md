# 🔧 Podman vs Docker - Por que usar Podman?

## 🎯 Vantagens do Podman sobre Docker

### 🛡️ **Segurança**

#### Execução Rootless

- **Podman**: Executa containers sem privilégios de root por padrão
- **Docker**: Requer daemon rodando como root (risco de segurança)

```bash
# Podman - containers executam como usuário normal
podman run --rm -it alpine whoami
# Output: usuário atual (não root)

# Docker - containers podem escapar para root do host
docker run --rm -it alpine whoami
# Output: root (risco de segurança)
```

#### Daemonless Architecture

- **Podman**: Não usa daemon, cada comando é um processo independente
- **Docker**: Daemon centralizado com privilégios elevados

### ⚡ **Performance e Recursos**

#### Menor Consumo de Recursos

```bash
# Verificar processos do Podman (apenas quando executando containers)
ps aux | grep podman

# Verificar processos do Docker (daemon sempre ativo)
ps aux | grep docker
```

#### Fork/Exec Model

- **Podman**: Processo pai-filho direto, melhor para CI/CD
- **Docker**: Comunicação via API com daemon

### 🔄 **Compatibilidade**

#### Drop-in Replacement

```bash
# Podman é compatível com comandos Docker
alias docker=podman

# Todos os comandos Docker funcionam
podman run -d nginx
podman ps
podman images
```

#### Compose Support

```bash
# Docker Compose
docker-compose up -d

# Podman Compose (mesmo arquivo!)
podman-compose up -d
```

## 🚀 Instalação e Configuração

### macOS

```bash
# Instalar via Homebrew
brew install podman

# Inicializar e configurar machine
podman machine init --cpus 2 --memory 4096 --disk-size 50
podman machine start

# Verificar instalação
podman info
```

### Linux (Fedora/RHEL)

```bash
# Instalar Podman e Compose
sudo dnf install podman podman-compose

# Habilitar socket para usuário (opcional)
systemctl --user enable --now podman.socket

# Verificar instalação
podman info
```

### Linux (Ubuntu/Debian)

```bash
# Adicionar repositório
. /etc/os-release
echo "deb https://download.opensuse.org/repositories/devel:/kubic:/libcontainers:/stable/x${NAME}_${VERSION_ID}/ /" | sudo tee /etc/apt/sources.list.d/devel:kubic:libcontainers:stable.list

# Instalar Podman
sudo apt update
sudo apt install podman

# Instalar Compose via pip
pip3 install podman-compose
```

## 📊 Comparação de Comandos

| Operação               | Docker                  | Podman                  |
| ---------------------- | ----------------------- | ----------------------- |
| **Executar container** | `docker run nginx`      | `podman run nginx`      |
| **Listar containers**  | `docker ps`             | `podman ps`             |
| **Compose up**         | `docker-compose up`     | `podman-compose up`     |
| **Ver imagens**        | `docker images`         | `podman images`         |
| **Build imagem**       | `docker build -t app .` | `podman build -t app .` |
| **Logs**               | `docker logs container` | `podman logs container` |

## 🔧 Configuração NetMetrics Demo

### Estrutura do Projeto com Podman

```
net-metrics/
├── NetMetricsDemo/              # Aplicação .NET
│   ├── Models/
│   ├── Services/
│   ├── Program.cs
│   └── NetMetricsDemo.csproj
├── docker/                      # Configurações dos serviços
│   ├── otel-collector.yml
│   ├── prometheus.yml
│   ├── alertmanager.yml
│   └── grafana/
│       ├── provisioning/
│       └── dashboards/
├── podman-compose.yml          # Compose file para Podman
├── docker-compose.yml          # Mantido para compatibilidade Docker
├── start-infrastructure.sh     # Script de inicialização (Podman)
└── Makefile                    # Comandos automatizados
```

### Comandos Específicos do Projeto

```bash
# Verificar pré-requisitos
make podman-info

# Iniciar machine no macOS
make podman-machine-start

# Iniciar infraestrutura
make infrastructure
# ou
./start-infrastructure.sh

# Executar aplicação
make run
```

## 🔍 Monitoramento e Debug

### Logs dos Serviços

```bash
# Ver logs de todos os serviços
make logs

# Logs específicos
make logs-grafana
make logs-prometheus
make logs-otel

# Ou diretamente
podman-compose logs -f grafana
```

### Status dos Containers

```bash
# Status via Makefile
make status

# Status detalhado
podman-compose ps
podman ps -a

# Informações do sistema
podman info
podman system df
```

## 🛠️ Troubleshooting Podman

### Problemas Comuns

#### 1. **Machine não iniciada (macOS)**

```bash
# Verificar status
podman machine list

# Iniciar machine
podman machine start

# Recriar machine se necessário
podman machine rm
podman machine init --cpus 2 --memory 4096
podman machine start
```

#### 2. **Permissões no Linux**

```bash
# Adicionar usuário ao grupo
sudo usermod -aG podman $USER
newgrp podman

# Ou configurar socket
systemctl --user enable --now podman.socket
```

#### 3. **Portas ocupadas**

```bash
# Verificar processos usando portas
lsof -i :3000  # Grafana
lsof -i :9090  # Prometheus

# Parar containers conflitantes
podman-compose down
```

#### 4. **Volumes com permissões**

```bash
# Ajustar SELinux contexts (Fedora/RHEL)
sudo setsebool -P container_manage_cgroup true

# Verificar contextos
ls -lZ docker/
```

### Comandos de Diagnóstico

```bash
# Informações detalhadas do Podman
podman info

# Verificar conectividade de rede
podman network ls
podman network inspect observability-network

# Logs do sistema (Linux)
journalctl --user -u podman.service

# Limpar recursos
podman system prune -f
podman volume prune -f
```

## 🎯 Migração Docker → Podman

### Checklist de Migração

- ✅ **Instalar Podman**: `brew install podman` (macOS) ou `sudo dnf install podman`
- ✅ **Instalar Podman Compose**: `pip3 install podman-compose`
- ✅ **Configurar alias**: `alias docker=podman` (opcional)
- ✅ **Testar comandos**: `podman run hello-world`
- ✅ **Migrar compose**: usar `podman-compose` em vez de `docker-compose`

### Mantendo Compatibilidade

```bash
# No ~/.bashrc ou ~/.zshrc (opcional)
alias docker=podman
alias docker-compose=podman-compose

# Ou usar ambos lado a lado
# docker → Docker Engine
# podman → Podman Engine
```

## 📚 Recursos Adicionais

### Documentação Oficial

- [Podman Official Docs](https://docs.podman.io/)
- [Podman Compose](https://github.com/containers/podman-compose)
- [Podman Desktop GUI](https://podman-desktop.io/)

### Comparações Detalhadas

- [Podman vs Docker Security](https://developers.redhat.com/blog/2020/09/25/rootless-containers-with-podman-the-basics)
- [Rootless Containers](https://rootlesscontaine.rs/)

---

🔧 **Podman oferece uma alternativa mais segura e eficiente ao Docker, mantendo total compatibilidade com ecossistema existente!**
