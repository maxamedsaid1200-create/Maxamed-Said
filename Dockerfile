# DSMNETWORK — container image for hosting (e.g. Render, Fly.io, Azure Container Apps).
# Build:  docker build -t dsmnetwork .
# Run:    docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="..." dsmnetwork

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached between builds.
COPY dsmnetwork/dsmnetwork.csproj dsmnetwork/
RUN dotnet restore dsmnetwork/dsmnetwork.csproj

COPY dsmnetwork/ dsmnetwork/
RUN dotnet publish dsmnetwork/dsmnetwork.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# The app listens on port 8080 inside the container (set PORT=8080 on Render).
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .

# Run as the image's non-root "app" user; it only needs to write uploaded images.
RUN mkdir -p /app/wwwroot/uploads && chown -R $APP_UID /app/wwwroot/uploads
USER $APP_UID

ENTRYPOINT ["dotnet", "dsmnetwork.dll"]
