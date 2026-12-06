# ── Stage 1: restore & build ──────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files first (layer-cache friendly)
COPY eSign.Domain/eSign.Domain.csproj                               eSign.Domain/
COPY eSign.Application/eSign.Application.csproj                     eSign.Application/
COPY eSign.Infrastructure/eSign.Infrastructure.csproj               eSign.Infrastructure/
COPY eSign.Presentation.API/eSign.Presentation.API.csproj           eSign.Presentation.API/

RUN dotnet restore eSign.Presentation.API/eSign.Presentation.API.csproj

# Copy remaining source
COPY . .

RUN dotnet publish eSign.Presentation.API/eSign.Presentation.API.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ── Stage 2: runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Non-root user (security best practice)
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

# ASP.NET Core listens on 8080 inside the container (default non-root port)
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "eSign.Presentation.API.dll"]
