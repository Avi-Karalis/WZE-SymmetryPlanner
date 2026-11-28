# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and all project files first (for layer caching)
COPY ["WZE-Symmetry-Planner.sln", "."]
COPY ["WZE-Symmetry-Planner/WZE-Symmetry-Planner.csproj", "WZE-Symmetry-Planner/"]
COPY ["Application/Application.csproj", "Application/"]
COPY ["Domain/Domain.csproj", "Domain/"]
COPY ["Infrastructure/Infrastructure.csproj", "Infrastructure/"]

RUN dotnet restore "WZE-Symmetry-Planner/WZE-Symmetry-Planner.csproj"

# Copy all source
COPY . .

RUN dotnet publish "WZE-Symmetry-Planner/WZE-Symmetry-Planner.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Copy published app
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "WZE-Symmetry-Planner.dll"]
