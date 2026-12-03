#!/bin/bash
# Prepara un Ubuntu 24.04 limpio para el SIGH: Docker, memoria de intercambio, Fail2ban y el repositorio.
# Lo ejecuta la pila de CloudFormation al crear la instancia; se puede repetir.
set -euo pipefail
export DEBIAN_FRONTEND=noninteractive
REPOSITORIO="${1:-https://github.com/rogerrodriguez27/SIGH-arquitSoft.git}"
RAMA="${2:-main}"

apt-get update
apt-get install -y docker.io docker-compose-v2 docker-buildx fail2ban git nodejs unattended-upgrades

# Logs de contenedores con tamaño limitado.
echo '{ "log-driver": "json-file", "log-opts": { "max-size": "10m", "max-file": "3" } }' > /etc/docker/daemon.json
systemctl enable --now docker && systemctl restart docker

# 2 GB de intercambio: evita que una compilación agote la memoria.
if [ ! -f /swapfile ]; then
    fallocate -l 2G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile
    echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi

[ -d /opt/sigh ] || git clone --branch "$RAMA" "$REPOSITORIO" /opt/sigh
chown -R ubuntu:ubuntu /opt/sigh && usermod -aG docker ubuntu

install -d /var/log/sigh && touch /var/log/sigh/acceso.log
cp /opt/sigh/tecnologia/operacion/fail2ban/filtro-sigh.conf /etc/fail2ban/filter.d/
cp /opt/sigh/tecnologia/operacion/fail2ban/sigh.local /etc/fail2ban/jail.d/
systemctl enable --now fail2ban && systemctl restart fail2ban
