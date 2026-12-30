FROM node:22-bookworm-slim AS web
WORKDIR /build
COPY src/QueryShield.Web/ ./
RUN npm install --no-audit --no-fund && npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/ ./src/
RUN dotnet publish src/QueryShield.Api/QueryShield.Api.csproj -c Release -o /publish/api \
 && dotnet publish src/QueryShield.Cli/QueryShield.Cli.csproj -c Release -o /publish/worker

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /publish/api ./
COPY --from=build /publish/worker ./worker/
COPY --from=web /build/dist ./wwwroot/
ENV ASPNETCORE_URLS=http://+:10000
ENV QUERYSHIELD_PUBLIC_DEMO=true
EXPOSE 10000
USER app
ENTRYPOINT ["dotnet", "QueryShield.Api.dll"]
