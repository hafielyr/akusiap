# The app image for Cloudflare Containers (CF-03, D-150). `wrangler deploy` builds it from cloudflare/wrangler.jsonc;
# CI builds it on every pull request. Cloudflare runs linux/amd64 images.

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, from the project files only, so code changes reuse the cached packages.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Akusiap.Domain/Akusiap.Domain.csproj src/Akusiap.Domain/
COPY src/Akusiap.Application/Akusiap.Application.csproj src/Akusiap.Application/
COPY src/Akusiap.Infrastructure/Akusiap.Infrastructure.csproj src/Akusiap.Infrastructure/
COPY src/Akusiap.Web/Akusiap.Web.csproj src/Akusiap.Web/
RUN dotnet restore src/Akusiap.Web/Akusiap.Web.csproj -r linux-x64 -p:PublishReadyToRun=true

COPY src/ src/
# ReadyToRun shortens the cold start when the container wakes; the compiled CSS is committed (no Tailwind step).
RUN dotnet publish src/Akusiap.Web/Akusiap.Web.csproj -c Release -r linux-x64 --self-contained false --no-restore \
    -p:PublishReadyToRun=true -o /app

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Settings come from the Worker at start (cloudflare/src/index.ts); these are the container's own.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_gcServer=0 \
    DOTNET_TieredPGO=1
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Akusiap.Web.dll"]
