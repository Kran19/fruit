#!/usr/bin/env bash
# Configures Nginx on Amazon Linux 2023 to serve the Fruit Slash Unity WebGL build over HTTP (port 80).
# Usage:
#   sudo bash ec2-setup.sh [path-to-webgl-build-dir] [optional-path-to-apk]
set -euo pipefail

SOURCE_DIR="${1:-}"
APK_PATH="${2:-}"
WEB_ROOT="/var/www/fruitslash"

echo "[1/4] Installing and enabling Nginx..."
if ! command -v nginx >/dev/null 2>&1; then
  dnf install -y nginx
fi

echo "[2/4] Preparing web root at ${WEB_ROOT}..."
mkdir -p "${WEB_ROOT}"
if [[ -n "${SOURCE_DIR}" ]]; then
  if [[ ! -f "${SOURCE_DIR}/index.html" ]]; then
    echo "ERROR: ${SOURCE_DIR}/index.html not found." >&2
    exit 1
  fi
  rm -rf "${WEB_ROOT:?}/Build" "${WEB_ROOT:?}/TemplateData" "${WEB_ROOT:?}/StreamingAssets" "${WEB_ROOT:?}/index.html"
  cp -a "${SOURCE_DIR}/." "${WEB_ROOT}/"
fi

if [[ -n "${APK_PATH}" && -f "${APK_PATH}" ]]; then
  mkdir -p "${WEB_ROOT}/downloads"
  cp -f "${APK_PATH}" "${WEB_ROOT}/downloads/"
fi

chown -R ec2-user:nginx "${WEB_ROOT}" || chown -R ec2-user:ec2-user "${WEB_ROOT}"
chmod -R a+rX "${WEB_ROOT}"
restorecon -Rv "${WEB_ROOT}" 2>/dev/null || true

echo "[3/4] Writing Nginx configuration for Unity WebGL (Gzip over HTTP)..."
if [[ -f /etc/nginx/nginx.conf && ! -f /etc/nginx/nginx.conf.orig ]]; then
  cp /etc/nginx/nginx.conf /etc/nginx/nginx.conf.orig
fi

cat >/etc/nginx/nginx.conf <<'EOF'
user nginx;
worker_processes auto;
error_log /var/log/nginx/error.log notice;
pid /run/nginx.pid;

include /usr/share/nginx/modules/*.conf;

events {
    worker_connections 1024;
}

http {
    log_format  main  '$remote_addr - $remote_user [$time_local] "$request" '
                      '$status $body_bytes_sent "$http_referer" '
                      '"$http_user_agent" "$http_x_forwarded_for"';

    access_log  /var/log/nginx/access.log  main;

    sendfile            on;
    tcp_nopush          on;
    keepalive_timeout   65;
    types_hash_max_size 4096;

    include             /etc/nginx/mime.types;
    default_type        application/octet-stream;

    include /etc/nginx/conf.d/*.conf;
}
EOF

cat >/etc/nginx/conf.d/fruitslash.conf <<'EOF'
server {
    listen 80 default_server;
    listen [::]:80 default_server;
    server_name _;

    root /var/www/fruitslash;
    index index.html;

    # Block hidden dotfiles (e.g. .git)
    location ~ /\. {
        deny all;
    }

    # Always fetch fresh index.html on deploy
    location = /index.html {
        add_header Cache-Control "no-cache, no-store, must-revalidate" always;
    }

    # Unity WebGL Gzip-compressed build files (works over both HTTP and HTTPS)
    location ~* \.wasm\.gz$ {
        gzip off;
        types {}
        default_type application/wasm;
        add_header Content-Encoding gzip always;
        add_header Cache-Control "public, max-age=0, must-revalidate" always;
    }

    location ~* \.js\.gz$ {
        gzip off;
        types {}
        default_type application/javascript;
        add_header Content-Encoding gzip always;
        add_header Cache-Control "public, max-age=0, must-revalidate" always;
    }

    location ~* \.data\.gz$ {
        gzip off;
        types {}
        default_type application/octet-stream;
        add_header Content-Encoding gzip always;
        add_header Cache-Control "public, max-age=0, must-revalidate" always;
    }

    location ~* \.symbols\.json\.gz$ {
        gzip off;
        types {}
        default_type application/octet-stream;
        add_header Content-Encoding gzip always;
    }

    # Uncompressed .wasm fallback if ever built without compression
    location ~* \.wasm$ {
        types {}
        default_type application/wasm;
        add_header Cache-Control "public, max-age=0, must-revalidate" always;
    }

    # Optional QA download directory (e.g. Android APK)
    location /downloads/ {
        autoindex on;
        add_header Content-Disposition "attachment";
    }

    location / {
        try_files $uri $uri/ /index.html;
    }
}
EOF

echo "[4/4] Validating and starting Nginx..."
nginx -t
systemctl enable nginx
systemctl restart nginx

# Discover public IP via EC2 IMDSv2 (best-effort)
TOKEN=$(curl -sS --max-time 2 -X PUT "http://169.254.169.254/latest/api/token" -H "X-aws-ec2-metadata-token-ttl-seconds: 60" || true)
PUB_IP=""
if [[ -n "${TOKEN}" ]]; then
  PUB_IP=$(curl -sS --max-time 2 -H "X-aws-ec2-metadata-token: ${TOKEN}" "http://169.254.169.254/latest/meta-data/public-ipv4" || true)
fi

echo ""
echo "=============================================="
echo " Fruit Slash is LIVE on Nginx (port 80)!"
if [[ -n "${PUB_IP}" ]]; then
  echo " URL: http://${PUB_IP}/"
else
  echo " Open: http://<your-ec2-public-ip>/"
fi
echo "=============================================="
