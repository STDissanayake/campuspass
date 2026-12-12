# Build context is the repo root:  docker build -f services/identity/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY services/identity/Identity.Api/Identity.Api.csproj services/identity/Identity.Api/
RUN dotnet restore services/identity/Identity.Api/Identity.Api.csproj
COPY services/identity/Identity.Api/ services/identity/Identity.Api/
RUN dotnet publish services/identity/Identity.Api/Identity.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Identity.Api.dll"]
