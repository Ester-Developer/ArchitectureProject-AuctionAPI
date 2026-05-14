# Backend multi-stage Dockerfile for .NET 8.0
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# copy csproj and restore first for better caching
COPY ["ChineseSaleApi.csproj", "./"]
RUN dotnet restore "ChineseSaleApi.csproj"

# copy remaining files and publish
COPY . .
RUN dotnet publish "ChineseSaleApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# Listen on port 80
ENV ASPNETCORE_URLS=http://+:80
EXPOSE 80

# Create a non-root user for security
RUN addgroup -S appgroup && adduser -S appuser -G appgroup
USER appuser

ENTRYPOINT ["dotnet", "ChineseSaleApi.dll"]
