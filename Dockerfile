# One image holds the API and the built Angular app. CI builds it once, tests that exact image,
# and the same image is what gets deployed.

FROM node:26-slim AS web
WORKDIR /repo
COPY package.json package-lock.json ./
COPY src/web/package.json src/web/
COPY tests/e2e/package.json tests/e2e/
RUN npm ci --workspace src/web --no-audit --no-fund
COPY src/web src/web
RUN npm run build --workspace src/web

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS api
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/api src/api
RUN dotnet publish src/api/Shop.Api --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=api /app .
COPY --from=web /repo/src/web/dist/web/browser wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
