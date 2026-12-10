FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["src/FitLog.Api/FitLog.Api.csproj", "src/FitLog.Api/"]

RUN dotnet restore "src/FitLog.Api/FitLog.Api.csproj"

COPY . .

RUN dotnet publish "src/FitLog.Api/FitLog.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "FitLog.Api.dll"]