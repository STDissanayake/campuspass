# Build context is the repo root:  docker build -f services/event/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY services/event/Event.Api/Event.Api.csproj services/event/Event.Api/
RUN dotnet restore services/event/Event.Api/Event.Api.csproj
COPY services/event/Event.Api/ services/event/Event.Api/
RUN dotnet publish services/event/Event.Api/Event.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Event.Api.dll"]
