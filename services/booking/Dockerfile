# Build context is the repo root:  docker build -f services/booking/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY services/booking/Booking.Api/Booking.Api.csproj services/booking/Booking.Api/
RUN dotnet restore services/booking/Booking.Api/Booking.Api.csproj
COPY services/booking/Booking.Api/ services/booking/Booking.Api/
RUN dotnet publish services/booking/Booking.Api/Booking.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Booking.Api.dll"]
