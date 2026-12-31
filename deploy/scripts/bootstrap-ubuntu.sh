#!/usr/bin/env bash
set -euo pipefail
# Run once as root on a new Ubuntu 24.04/26.04 amd64 VPS.
[[ $EUID -eq 0 ]] || { echo 'Run with sudo on the selected VPS.' >&2; exit 1; }
source /etc/os-release
[[ "$ID" == ubuntu && "$(dpkg --print-architecture)" == amd64 ]] || {
    echo 'This bootstrap targets Ubuntu amd64. Use an equivalent verified setup for other systems.' >&2; exit 1;
}
apt-get update
apt-get install -y ca-certificates curl openssh-server ufw python3
install -m 0755 -d /etc/apt/keyrings
curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
chmod a+r /etc/apt/keyrings/docker.asc
cat > /etc/apt/sources.list.d/docker.sources <<APT
Types: deb
URIs: https://download.docker.com/linux/ubuntu
Suites: ${UBUNTU_CODENAME:-$VERSION_CODENAME}
Components: stable
Architectures: $(dpkg --print-architecture)
Signed-By: /etc/apt/keyrings/docker.asc
APT
apt-get update
apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
systemctl enable --now docker
if ! id fitlog >/dev/null 2>&1; then
    useradd -m -s /bin/bash fitlog
fi
usermod -aG docker fitlog
install -d -m 0750 -o fitlog -g fitlog /opt/fitlog
install -d -m 0700 -o fitlog -g fitlog /opt/fitlog/state
docker version
docker compose version
echo 'Add a verified SSH public key to fitlog account, test a second session, then configure the firewall as documented.'
echo 'Docker group has root-equivalent privileges. Use a dedicated FitLog VPS.'
