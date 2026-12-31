## Docker Deployment (Local)



FitLog API and SQL Server can run together using Docker Compose.



### Prerequisites



- Docker Desktop

- Docker Compose

- .NET 10 SDK and EF Core CLI for migration bundle generation



### Configuration



Copy `.env.example` to `.env` and configure the JWT signing key, SQL Server password, and database connection string.



### Start the application



```bash

docker compose up -d --build

```



### Database migrations



For a new database, generate and apply the EF Core Migration Bundle before using the API.



### API address



`http://localhost:5108`



### Stop the application



```bash

docker compose down

```



Database records are persisted using the external `fitlog-sql-data` Docker volume. Create this volume with `docker volume create fitlog-sql-data` before the first startup.



This configuration is intended for local development and testing. Production deployment requires additional security configuration.

## CI/CD, production ve mobil altyapı (FIT-053–060)

[Kurulum ve teslim rehberi (Türkçe)](docs/FIT-053-060.md). Mevcut local Docker Compose akışı korunur. Production yapılandırması ayrıdır; VPS, domain, registry ve gerçek SQL Server doğrulaması gerekir.
