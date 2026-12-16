# CorleonMatch

## Project documentation

- [Current project roadmap and session handoff](docs/project-roadmap.md)
- [Operational implementation checkpoint](docs/implementation-progress.md)
- [CS:S match telemetry research and decisions](docs/match-telemetry-research.md)
## Local development

Set CorleonMatch.AppHost as the startup project in Visual Studio and press F5.
Aspire runs ASP.NET Core and Vite as native processes, with PostgreSQL and MinIO
as containers. The frontend uses the fixed address http://localhost:5173 when launched through Aspire.
Keep port 5173 free before starting AppHost. Vite proxies
API calls to Web and provides hot reload. Production Docker builds are not part
of the development startup path.

## Production deployment

Install Docker Engine (or Docker Desktop) with Docker Compose. From the repository
root, copy the example environment file:

    Copy-Item .env.production.example .env.production

Edit .env.production to set POSTGRES_PASSWORD, MINIO_ROOT_PASSWORD and
ADMIN_PASSWORD to separate strong values. Set the desired admin username,
display name and email. The file is ignored by Git. Do not copy development
credentials or commit the production file.

Build and start:

    docker compose --env-file .env.production up -d --build

Open http://localhost:8080 (or the configured WEB_PORT) from the host, or use
the host's LAN address on a trusted network. For Internet-facing deployments,
configure HTTPS with a trusted reverse proxy and appropriate forwarded-header
configuration before exposing the service. PostgreSQL and MinIO have no
published host ports by default.

The image builds the SPA with Node and publishes ASP.NET Core with the compiled
SPA in wwwroot. The final image uses only the ASP.NET Core runtime, running as
a non-root user. The web service applies the existing PostgreSQL migrations
and seeds the administrator on first startup.

The Compose project has separate persistent PostgreSQL, MinIO and Data
Protection volumes; it never reuses Aspire's development volumes. To update,
pull the desired source revision and repeat the up command. To stop without
deleting persistent data:

    docker compose --env-file .env.production down

Do not use down -v unless you intend to permanently delete deployment data.
Changing environment passwords does not reset credentials in existing
PostgreSQL databases or administrator accounts. Back up persistent data before
updates. MinIO_TAG can be pinned to an approved image release for reproducibility.
SQLite migrations and application object-storage integration remain deferred.
