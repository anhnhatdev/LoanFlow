# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files for caching
COPY ["src/LoanFlow.Domain/LoanFlow.Domain.csproj", "src/LoanFlow.Domain/"]
COPY ["src/LoanFlow.Application/LoanFlow.Application.csproj", "src/LoanFlow.Application/"]
COPY ["src/LoanFlow.Infrastructure/LoanFlow.Infrastructure.csproj", "src/LoanFlow.Infrastructure/"]
COPY ["src/LoanFlow.Api/LoanFlow.Api.csproj", "src/LoanFlow.Api/"]
COPY ["LoanFlow.sln", "./"]

RUN dotnet restore "src/LoanFlow.Api/LoanFlow.Api.csproj"

# Copy source and publish
COPY . .
WORKDIR "/src/src/LoanFlow.Api"
RUN dotnet publish "LoanFlow.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Environment settings
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000

ENTRYPOINT ["dotnet", "LoanFlow.Api.dll"]
