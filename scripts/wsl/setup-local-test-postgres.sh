#!/usr/bin/env bash
# Prepares a local Ubuntu/Debian PostgreSQL server (WSL Ubuntu on Windows, or the PostgreSQL preinstalled on GitHub's
# ubuntu-latest runners) for the Blu Ray Maker Pro 9000 database and UI integration tests.
# Run as root. From Windows:  wsl -d Ubuntu -u root -- bash scripts/wsl/setup-local-test-postgres.sh
# On Linux:                  sudo bash scripts/wsl/setup-local-test-postgres.sh
#
# Creates the login role bdstudio_test (LOGIN CREATEDB, not a superuser, no password) and lets it in from 127.0.0.1
# with trust authentication. The tests reach the server on 127.0.0.1:5432 through WSL2 localhost forwarding, create a
# throwaway database per run (bdstudio_test_<timestamp>_<random>) and drop it afterwards. Only loopback is trusted;
# WSL's NAT networking does not expose 5432 beyond this machine. Idempotent: safe to run again (also after a reboot,
# to start the server).
set -euo pipefail
ROLE=bdstudio_test
LINE="host    all             ${ROLE}    127.0.0.1/32            trust"

service postgresql start >/dev/null
HBA=$(sudo -u postgres psql -Atc 'SHOW hba_file')

if ! sudo -u postgres psql -Atc "SELECT 1 FROM pg_roles WHERE rolname = '${ROLE}'" | grep -q 1; then
    sudo -u postgres psql -qc "CREATE ROLE ${ROLE} LOGIN CREATEDB NOSUPERUSER NOCREATEROLE"
    echo "created role ${ROLE}"
fi

if ! grep -qE "^host\s+all\s+${ROLE}\s+127\.0\.0\.1/32\s+trust" "$HBA"; then
    cp "$HBA" "${HBA}.bak-$(date +%Y%m%d%H%M%S)"
    # The trust line must come before the generic scram-sha-256 host lines, which would otherwise match first.
    awk -v line="$LINE" 'BEGIN { done = 0 } /^host/ && !done { print line; done = 1 } { print }' "$HBA" > "${HBA}.new"
    mv "${HBA}.new" "$HBA"
    chown postgres:postgres "$HBA"
    chmod 640 "$HBA"
    sudo -u postgres psql -qc 'SELECT pg_reload_conf()' >/dev/null
    echo "added trust line for ${ROLE} on 127.0.0.1"
fi

pg_lsclusters
echo "ready: Host=127.0.0.1;Port=5432;Username=${ROLE};Database=postgres"
