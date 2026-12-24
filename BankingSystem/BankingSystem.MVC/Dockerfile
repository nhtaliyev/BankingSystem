# Build from the folder that contains BankingSystem.slnx:
#   docker build -f BankingSystem.MVC/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY BankingSystem.MVC/BankingSystem.MVC.csproj BankingSystem.MVC/
RUN dotnet restore BankingSystem.MVC/BankingSystem.MVC.csproj

COPY BankingSystem.MVC/ BankingSystem.MVC/
RUN dotnet publish BankingSystem.MVC/BankingSystem.MVC.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "BankingSystem.MVC.dll"]
