# ---- build ----
# SDK pinned to match global.json; the build fails if they disagree.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble AS build
WORKDIR /src

# Restore first, in its own layer, so it is cached until a .csproj changes.
COPY global.json ./
COPY src/Api/Api.csproj src/Api/
RUN dotnet restore src/Api/Api.csproj

COPY src/Api/ src/Api/

ARG SOURCE_COMMIT=""
RUN dotnet publish src/Api/Api.csproj \
      --configuration Release \
      --no-restore \
      --output /app/publish \
      -p:UseAppHost=false \
      -p:SourceRevisionId=${SOURCE_COMMIT}

# ---- runtime ----
# Floating 10.0 tag: every rebuild picks up the latest .NET 10 security patches.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS runtime

# Coolify's healthcheck runs curl inside the container; the base image does not include it.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Non-root user that ships with the .NET images.
USER $APP_UID

ENTRYPOINT ["dotnet", "Api.dll"]
