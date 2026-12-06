# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG VERSION=0.0.0-dev
WORKDIR /src

# Copy only project files first so the restore layer is cached
COPY DevFest.Api/DevFest.Api.csproj DevFest.Api/
COPY DevFest.Application/DevFest.Application.csproj DevFest.Application/
COPY DevFest.Domain/DevFest.Domain.csproj DevFest.Domain/
COPY DevFest.Firebase/DevFest.Firebase.csproj DevFest.Firebase/
COPY DevFest.Infrastructure/DevFest.Infrastructure.csproj DevFest.Infrastructure/
COPY DevFest.Redis/DevFest.Redis.csproj DevFest.Redis/
COPY DevFest.Storage/DevFest.Storage.csproj DevFest.Storage/
RUN dotnet restore DevFest.Api/DevFest.Api.csproj

COPY . .
RUN dotnet publish DevFest.Api/DevFest.Api.csproj -c Release -o /app/publish --no-restore -p:Version=${VERSION}

# ---------- Production stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS production
WORKDIR /app
RUN mkdir -p /app/uploads && chown "$APP_UID" /app/uploads
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "DevFest.Api.dll"]
