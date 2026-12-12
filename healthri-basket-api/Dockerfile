# Build context is this folder (healthri-basket-api/).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Restore in its own layer: it is only rebuilt when the csproj changes,
# so source-only changes reuse the cached packages.
COPY healthri-basket-api.csproj .
RUN dotnet restore healthri-basket-api.csproj

COPY . .
RUN dotnet publish healthri-basket-api.csproj \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-azurelinux3.0-distroless AS final
USER $APP_UID
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "healthri-basket-api.dll"]
