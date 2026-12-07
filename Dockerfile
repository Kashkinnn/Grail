# Stage 1: Build & Publish .NET 10 Blazor Web App
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TheGrail.slnx ./
COPY src/Grail.Core/Grail.Core.csproj src/Grail.Core/
COPY src/Grail.Application/Grail.Application.csproj src/Grail.Application/
COPY src/Grail.Infrastructure/Grail.Infrastructure.csproj src/Grail.Infrastructure/
COPY src/Grail.Web/Grail.Web.csproj src/Grail.Web/

RUN dotnet restore src/Grail.Web/Grail.Web.csproj

COPY src/ src/
RUN dotnet publish src/Grail.Web/Grail.Web.csproj -c Release -o /app/publish --no-restore

# Stage 2: Minimal ASP.NET Core 10 Runtime Image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=10000
EXPOSE 10000

COPY --from=build /app/publish .
RUN chown -R app:app /app
USER app

ENTRYPOINT ["dotnet", "Grail.Web.dll"]
