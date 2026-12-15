# =============================================================================
# Backend Dockerfile (ASP.NET Core .NET 10)
# =============================================================================
# Owner: TV2 (Integration, Data & DevOps)
# =============================================================================

# -----------------------------------------------------------------------------
# Stage 1: Build & Publish (.NET 10 SDK)
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first to leverage Docker layer caching on restore.
COPY ["src/Backend/LibraryManagement/LibraryManagement.slnx", "src/Backend/LibraryManagement/"]
COPY ["src/Backend/LibraryManagement/LibraryManagement.csproj", "src/Backend/LibraryManagement/"]

RUN dotnet restore "src/Backend/LibraryManagement/LibraryManagement.csproj"

# Copy remaining source code and publish in Release mode.
COPY . .
WORKDIR "/src/src/Backend/LibraryManagement"
RUN dotnet publish "LibraryManagement.csproj" -c Release -o /app/publish /p:UseAppHost=false

# -----------------------------------------------------------------------------
# Stage 2: Runtime (ASP.NET Core 10.0 Runtime)
# -----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install curl for Docker Compose /health check
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --chown=app:app --from=build /app/publish .
COPY --chown=app:app --from=build /src/schemas/library-catalog.xsd ./Schemas/library-catalog.xsd
COPY --chown=app:app --from=build /src/schemas/library-catalog.xsd ./schemas/library-catalog.xsd
COPY --chown=app:app --from=build /src/src/Backend/LibraryManagement/google_books_dataset.csv ./google_books_dataset.csv

USER app

ENTRYPOINT ["dotnet", "LibraryManagement.dll"]
