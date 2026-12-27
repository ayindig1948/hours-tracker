#!/usr/bin/env bash
# Turns the EF Core migrations into a SQL file that Cloudflare D1 accepts
# (D1 runs each file as a batch and rejects BEGIN TRANSACTION / COMMIT).
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

dotnet tool restore
dotnet ef migrations script --project api/HoursTracker.Api -o db/schema.sql

sed -e '1s/^\xEF\xBB\xBF//' \
    -e '/^BEGIN TRANSACTION;$/d' \
    -e '/^COMMIT;$/d' \
    db/schema.sql > db/d1-schema.sql
echo "Wrote db/schema.sql and db/d1-schema.sql"
