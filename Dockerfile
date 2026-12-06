# Application image (ARCHITECTURE 13). Build: docker build -t coffee-loyalty-bot .
# Tests are not run here: CI runs them before the image is built.

# ---- build: restore and publish with the full SDK ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files and shared build settings first: this layer and the restore below stay cached
# until a dependency changes, so a code-only change does not download packages again.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/CoffeeLoyaltyBot.Domain/CoffeeLoyaltyBot.Domain.csproj src/CoffeeLoyaltyBot.Domain/
COPY src/CoffeeLoyaltyBot.QuickResto/CoffeeLoyaltyBot.QuickResto.csproj src/CoffeeLoyaltyBot.QuickResto/
COPY src/CoffeeLoyaltyBot.App/CoffeeLoyaltyBot.App.csproj src/CoffeeLoyaltyBot.App/
RUN dotnet restore src/CoffeeLoyaltyBot.App/CoffeeLoyaltyBot.App.csproj

COPY src/ src/
RUN dotnet publish src/CoffeeLoyaltyBot.App/CoffeeLoyaltyBot.App.csproj \
    --configuration Release \
    --no-restore \
    --output /app \
    -p:UseAppHost=false

# ---- runtime: no shell, no package manager, a non-root user ----
# "-extra" adds tzdata (Cafe:TimeZone is validated at startup) and ICU (Russian culture for dates and amounts).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app
COPY --from=build /app .

# The image already runs as the built-in non-root user "app"; stated explicitly so it is not lost.
USER $APP_UID

# ASP.NET Core in the official images listens on 8080 (ASPNETCORE_HTTP_PORTS): /health and /legal.
EXPOSE 8080

ENTRYPOINT ["dotnet", "CoffeeLoyaltyBot.App.dll"]
