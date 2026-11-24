# syntax=docker/dockerfile:1
# All-in-one image for Render free: migrator + API + web + workers behind Caddy.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-noble AS dotnet-build
ARG TARGETARCH
WORKDIR /src
COPY Directory.Packages.props Directory.Build.props global.json ./
COPY src ./src
RUN RID="$(case "$TARGETARCH" in amd64) echo x64 ;; arm64) echo arm64 ;; *) echo "$TARGETARCH" ;; esac)" \
 && dotnet publish src/Qubell.API/Qubell.API.csproj -c Release -a "$RID" -o /out/api --no-self-contained \
 && dotnet publish src/Tools/Qubell.Migrator/Qubell.Migrator.csproj -c Release -a "$RID" -o /out/migrator --no-self-contained \
 && dotnet publish src/Workers/Qubell.NotificationWorker/Qubell.NotificationWorker.csproj -c Release -a "$RID" -o /out/notification --no-self-contained \
 && dotnet publish src/Workers/Qubell.MaintenanceWorker/Qubell.MaintenanceWorker.csproj -c Release -a "$RID" -o /out/maintenance --no-self-contained

FROM --platform=$BUILDPLATFORM node:26.13.0-bookworm-slim AS web-build
WORKDIR /web
COPY web/package.json web/pnpm-lock.yaml ./
RUN npm i -g pnpm@12.16.1 \
 && pnpm install --frozen-lockfile --allow-build=@swc/core --allow-build=@parcel/watcher --allow-build=esbuild --allow-build=sharp --allow-build=unrs-resolver
COPY web ./
RUN pnpm build \
 && cp -R public .next/standalone/public \
 && cp -R .next/static .next/standalone/.next/static

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS final
ARG TARGETARCH
USER root
RUN apt-get update \
 && apt-get install -y --no-install-recommends ca-certificates curl postgresql-client libatomic1 \
 && curl -fsSL "https://github.com/caddyserver/caddy/releases/download/v2.10.2/caddy_2.10.2_linux_${TARGETARCH}.tar.gz" \
      | tar -xz -C /usr/local/bin caddy \
 && chmod +x /usr/local/bin/caddy \
 && rm -rf /var/lib/apt/lists/*

COPY --from=node:26.13.0-bookworm-slim /usr/local /usr/local
RUN node --version && caddy version
WORKDIR /app
COPY --from=dotnet-build /out/api /app/api
COPY --from=dotnet-build /out/migrator /app/migrator
COPY --from=dotnet-build /out/notification /app/notification
COPY --from=dotnet-build /out/maintenance /app/maintenance
COPY --from=web-build /web/.next/standalone /app/web
COPY deploy/render/Caddyfile /etc/caddy/Caddyfile
COPY deploy/render/entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh \
 && mkdir -p /data \
 && chown -R app:app /app /data /etc/caddy

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    NODE_ENV=production \
    PORT=8080 \
    ROOT_DOMAIN=qubell.onrender.com \
    App__RootDomain=qubell.onrender.com \
    App__PublicHttpsPort=443 \
    API_INTERNAL_URL=http://127.0.0.1:8081

USER app
EXPOSE 8080
ENTRYPOINT ["/entrypoint.sh"]
