FROM gcc:13-bookworm AS native-extractor
WORKDIR /native
COPY src/CorleonMatch.NativeExtractor/ ./extractor/
RUN git init demogobbler && git -C demogobbler remote add origin https://github.com/lipsanen/demogobbler.git && git -C demogobbler fetch --depth 1 origin 1774b5c1097e31c5baff9dd0d824f725acba75f5 && git -C demogobbler checkout --detach FETCH_HEAD && sh /native/extractor/build.sh /native/demogobbler /native/output && /native/output/corleon-extractor --version
FROM mirror-docker.runflare.com/library/node:24-bookworm-slim AS frontend
WORKDIR /client
COPY src/CorleonMatch.Web/ClientApp/package.json src/CorleonMatch.Web/ClientApp/package-lock.json ./
COPY src/CorleonMatch.Web/ClientApp/scripts/patch-gdr.mjs ./scripts/
RUN npm ci
COPY src/CorleonMatch.Web/ClientApp/ ./
RUN npm run build

FROM mirror-docker.runflare.com/dotnet/sdk:10.0 AS publish
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY src/CorleonMatch.Domain/CorleonMatch.Domain.csproj src/CorleonMatch.Domain/
COPY src/CorleonMatch.Application/CorleonMatch.Application.csproj src/CorleonMatch.Application/
COPY src/CorleonMatch.Contracts/CorleonMatch.Contracts.csproj src/CorleonMatch.Contracts/
COPY src/CorleonMatch.Realtime.Contracts/CorleonMatch.Realtime.Contracts.csproj src/CorleonMatch.Realtime.Contracts/
COPY src/CorleonMatch.Infrastructure/CorleonMatch.Infrastructure.csproj src/CorleonMatch.Infrastructure/
COPY src/CorleonMatch.Web/CorleonMatch.Web.csproj src/CorleonMatch.Web/
RUN dotnet restore src/CorleonMatch.Web/CorleonMatch.Web.csproj
COPY src/CorleonMatch.Domain/ src/CorleonMatch.Domain/
COPY src/CorleonMatch.Application/ src/CorleonMatch.Application/
COPY src/CorleonMatch.Contracts/ src/CorleonMatch.Contracts/
COPY src/CorleonMatch.Realtime.Contracts/ src/CorleonMatch.Realtime.Contracts/
COPY src/CorleonMatch.Infrastructure/ src/CorleonMatch.Infrastructure/
COPY src/CorleonMatch.Web/ src/CorleonMatch.Web/
COPY --from=frontend /client/dist/ src/CorleonMatch.Web/wwwroot/
RUN dotnet publish src/CorleonMatch.Web/CorleonMatch.Web.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mirror-docker.runflare.com/dotnet/aspnet:10.0 AS runtime
# Unprivileged namespace sandbox; extraction stays disabled until host acceptance.
RUN sed -i 's|http://|https://|g' /etc/apt/sources.list.d/ubuntu.sources \
    && apt-get -o Acquire::Retries=3 update \
    && apt-get -o Acquire::Retries=3 install -y --no-install-recommends bubblewrap util-linux ca-certificates curl \
    && curl --fail --silent --show-error --retry 3 https://www.postgresql.org/media/keys/ACCC4CF8.asc -o /usr/share/keyrings/postgresql.asc \
    && . /etc/os-release \
    && printf 'deb [signed-by=/usr/share/keyrings/postgresql.asc] https://apt.postgresql.org/pub/repos/apt %s-pgdg main\n' "$VERSION_CODENAME" > /etc/apt/sources.list.d/postgresql.list \
    && apt-get -o Acquire::Retries=3 update \
    && apt-get -o Acquire::Retries=3 install -y --no-install-recommends postgresql-client-17 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=publish /app/publish/ ./
COPY --from=native-extractor /native/output/corleon-extractor /app/native/corleon-extractor
ENV Telemetry__ExtractorPath=/app/native/corleon-extractor \
    Telemetry__ExtractorRuntime=bubblewrap \
    Telemetry__EnableIsolatedExtraction=false
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys /app/ReplayAssetUploads /app/Backups \
    && chown -R app:app /home/app/.aspnet /app/ReplayAssetUploads /app/Backups
USER $APP_UID
ENTRYPOINT ["dotnet", "CorleonMatch.Web.dll"]
