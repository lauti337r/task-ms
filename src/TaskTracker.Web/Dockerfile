# syntax=docker/dockerfile:1
# Build context: repository root (see docker-compose.yml).

# ---- build the MVC host ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/TaskTracker.Web/TaskTracker.Web.csproj src/TaskTracker.Web/
RUN dotnet restore src/TaskTracker.Web/TaskTracker.Web.csproj
COPY src/TaskTracker.Web/ src/TaskTracker.Web/
RUN dotnet publish src/TaskTracker.Web/TaskTracker.Web.csproj -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskTracker.Web.dll"]
