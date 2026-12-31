#!/usr/bin/env bash
set -euo pipefail
mkdir -p artifacts/migration
dotnet tool restore
# These values exist only to let Program.cs validate configuration during design time.
# The bundle runs with the real migration connection supplied on the target.
export ASPNETCORE_ENVIRONMENT=Production DOTNET_ENVIRONMENT=Production
export Jwt__Key
Jwt__Key=$(printf '%s' 'fitlog-build-only-placeholder-key-32-bytes' | base64 -w 0)
export ConnectionStrings__DefaultConnection='Server=localhost;Database=FitLogBuildOnly;Integrated Security=True;TrustServerCertificate=True;'
dotnet ef migrations script --idempotent --project src/FitLog.Api --startup-project src/FitLog.Api --configuration Release --output artifacts/migration/migrations.sql
dotnet ef migrations bundle --project src/FitLog.Api --startup-project src/FitLog.Api --configuration Release --self-contained -r linux-x64 --output artifacts/migration/efbundle --force
cp src/FitLog.Api/appsettings.json artifacts/migration/
cp src/FitLog.Api/appsettings.Production.json artifacts/migration/
chmod +x artifacts/migration/efbundle
(cd artifacts/migration && sha256sum efbundle migrations.sql appsettings.json appsettings.Production.json > SHA256SUMS)
