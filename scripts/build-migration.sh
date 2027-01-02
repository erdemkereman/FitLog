#!/usr/bin/env bash
set -euo pipefail

mkdir -p artifacts/migration/postgres

dotnet tool restore

export ASPNETCORE_ENVIRONMENT=Production
export DOTNET_ENVIRONMENT=Production

export Jwt__Key
Jwt__Key=$(printf '%s' 'fitlog-build-only-placeholder-key-32-bytes' | base64 -w 0)

# SQL Server migrations

export Database__Provider=SqlServer

export ConnectionStrings__DefaultConnection='Server=localhost;Database=FitLogBuildOnly;Integrated Security=True;TrustServerCertificate=True;'

dotnet ef migrations script --idempotent \
    --project src/FitLog.Api \
    --startup-project src/FitLog.Api \
    --context FitLogDbContext \
    --configuration Release \
    --output artifacts/migration/migrations.sql

dotnet ef migrations bundle \
    --project src/FitLog.Api \
    --startup-project src/FitLog.Api \
    --context FitLogDbContext \
    --configuration Release \
    --self-contained -r linux-x64 \
    --output artifacts/migration/efbundle --force

cp src/FitLog.Api/appsettings.json artifacts/migration/
cp src/FitLog.Api/appsettings.Production.json artifacts/migration/

chmod +x artifacts/migration/efbundle

(
    cd artifacts/migration
    sha256sum efbundle migrations.sql appsettings.json appsettings.Production.json > SHA256SUMS
)

# PostgreSQL migrations

export Database__Provider=PostgreSql

export ConnectionStrings__PostgresConnection='Host=localhost;Database=fitlog;Username=placeholder;Password=placeholder'

dotnet ef migrations script --idempotent \
    --project src/FitLog.Api \
    --startup-project src/FitLog.Api \
    --context PostgresFitLogDbContext \
    --configuration Release \
    --output artifacts/migration/postgres/migrations.sql

dotnet ef migrations bundle \
    --project src/FitLog.Api \
    --startup-project src/FitLog.Api \
    --context PostgresFitLogDbContext \
    --configuration Release \
    --self-contained -r linux-x64 \
    --output artifacts/migration/postgres/efbundle --force

cp src/FitLog.Api/appsettings.json artifacts/migration/postgres/
cp src/FitLog.Api/appsettings.Production.json artifacts/migration/postgres/

chmod +x artifacts/migration/postgres/efbundle

(
    cd artifacts/migration/postgres
    sha256sum efbundle migrations.sql appsettings.json appsettings.Production.json > SHA256SUMS
)