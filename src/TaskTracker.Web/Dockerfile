# syntax=docker/dockerfile:1
# Build context: repository root (see docker-compose.yml).

# ---- build the Angular app ----
FROM node:24-alpine AS client
WORKDIR /client
COPY client/package.json client/package-lock.json ./
RUN --mount=type=cache,id=npm,target=/root/.npm,sharing=locked \
    npm ci --no-audit --no-fund
COPY client/ ./
RUN npx ng build --configuration production

# ---- build the MVC host ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/TaskTracker.Web/TaskTracker.Web.csproj src/TaskTracker.Web/
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore src/TaskTracker.Web/TaskTracker.Web.csproj
COPY src/TaskTracker.Web/ src/TaskTracker.Web/
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/TaskTracker.Web/TaskTracker.Web.csproj -c Release -o /app --no-restore

# ---- runtime: MVC host + Angular build in wwwroot ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
RUN rm -rf wwwroot
COPY --from=client /client/dist/client/browser ./wwwroot
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskTracker.Web.dll"]
