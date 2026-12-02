# syntax=docker/dockerfile:1
# Build context: repository root (see docker-compose.yml).

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/TaskTracker.Domain/TaskTracker.Domain.csproj src/TaskTracker.Domain/
COPY src/TaskTracker.Application/TaskTracker.Application.csproj src/TaskTracker.Application/
COPY src/TaskTracker.Infrastructure/TaskTracker.Infrastructure.csproj src/TaskTracker.Infrastructure/
COPY src/TaskTracker.Auth.Api/TaskTracker.Auth.Api.csproj src/TaskTracker.Auth.Api/
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore src/TaskTracker.Auth.Api/TaskTracker.Auth.Api.csproj
COPY db/migrations db/migrations
# Only this service's projects, so edits to the other services don't bust this layer.
COPY src/TaskTracker.Domain/ src/TaskTracker.Domain/
COPY src/TaskTracker.Application/ src/TaskTracker.Application/
COPY src/TaskTracker.Infrastructure/ src/TaskTracker.Infrastructure/
COPY src/TaskTracker.Auth.Api/ src/TaskTracker.Auth.Api/
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/TaskTracker.Auth.Api/TaskTracker.Auth.Api.csproj -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# Non-root user shipped with the official image.
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskTracker.Auth.Api.dll"]
