#!/usr/bin/env bash
# Checks a PostgreSQL login over TLS with the password read from a file (the password is never on the command line
# and never printed). Prints the current user, the database and whether the session uses TLS.
#   Test-PostgresLogin.sh <host> <database> <user> <password-file> [port, default 5432]
set -euo pipefail
if [ $# -lt 4 ]; then
  echo "usage: $(basename "$0") <host> <database> <user> <password-file> [port]" >&2
  exit 2
fi
HOST=$1; DB=$2; USER_NAME=$3; PWFILE=$4; PORT=${5:-5432}
f=$(mktemp); trap 'rm -f "$f"' EXIT
chmod 600 "$f"
printf '%s:%s:%s:%s:%s\n' "$HOST" "$PORT" "$DB" "$USER_NAME" "$(cat "$PWFILE")" > "$f"
PGPASSFILE="$f" psql "host=$HOST port=$PORT dbname=$DB user=$USER_NAME sslmode=require" \
  -Atc "select current_user, current_database(), (select ssl from pg_stat_ssl where pid=pg_backend_pid())"
