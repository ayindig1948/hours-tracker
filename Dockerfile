# One container with the API and the built React site.
# Works on any container host (Azure, Fly.io, Render, a VPS, or Cloudflare Containers).

FROM node:22-alpine AS web
WORKDIR /src/web
COPY web/package*.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api
WORKDIR /src
COPY api/HoursTracker.Api/HoursTracker.Api.csproj api/HoursTracker.Api/
RUN dotnet restore api/HoursTracker.Api/HoursTracker.Api.csproj
COPY api/ api/
COPY --from=web /src/web/dist/ api/HoursTracker.Api/wwwroot/
RUN dotnet publish api/HoursTracker.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=api /app ./
# Keep the database on a mounted volume so it survives restarts.
ENV ConnectionStrings__HoursTracker="Data Source=/data/hours-tracker.db" \
    ASPNETCORE_URLS=http://+:8080
VOLUME /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "HoursTracker.Api.dll"]
