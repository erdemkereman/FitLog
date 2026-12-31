FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/FitLog.Api/FitLog.Api.csproj", "src/FitLog.Api/"]
RUN dotnet restore "src/FitLog.Api/FitLog.Api.csproj"
COPY . .
RUN dotnet publish "src/FitLog.Api/FitLog.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
USER root
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
LABEL org.opencontainers.image.source="https://github.com/erdemkereman/FitLog"
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=30s --timeout=8s --start-period=30s --retries=3 CMD curl -fsS --max-time 6 http://127.0.0.1:8080/health/ready || exit 1
ENTRYPOINT ["dotnet", "FitLog.Api.dll"]
