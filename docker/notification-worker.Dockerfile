# syntax=docker/dockerfile:1
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG TARGETARCH
WORKDIR /src
COPY Directory.Packages.props Directory.Build.props global.json ./
COPY src ./src
RUN RID="$(case "$TARGETARCH" in amd64) echo x64 ;; arm64) echo arm64 ;; *) echo "$TARGETARCH" ;; esac)" \
 && dotnet publish src/Workers/Qubell.NotificationWorker/Qubell.NotificationWorker.csproj -c Release -a "$RID" -o /out --no-self-contained

FROM mcr.microsoft.com/dotnet/aspnet:10.0.14-noble-chiseled-extra AS final
WORKDIR /app
COPY --from=build /out .
USER app
ENTRYPOINT ["dotnet", "Qubell.NotificationWorker.dll"]
