# =============================================================================
# Frontend Dockerfile (ASP.NET Core MVC / Razor Pages .NET 10)
# =============================================================================
# Owner: TV3 (Frontend Lead) & TV2 (DevOps)
# =============================================================================

# -----------------------------------------------------------------------------
# Stage 1: Build & Publish (.NET 10 SDK)
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy .csproj first to leverage Docker layer caching on restore.
COPY ["src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj", "src/Frontend/LibraryManagement.Web/"]
RUN dotnet restore "src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj"

# Copy remaining source code and publish in Release mode.
COPY src/Frontend/ src/Frontend/
WORKDIR "/src/src/Frontend/LibraryManagement.Web"
RUN dotnet publish "LibraryManagement.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# -----------------------------------------------------------------------------
# Stage 2: Runtime (ASP.NET Core 10.0 Runtime)
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install curl for Docker Compose healthcheck
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --chown=app:app --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "LibraryManagement.Web.dll"]
