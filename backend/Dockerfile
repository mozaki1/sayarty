FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/Sayarty.Domain/Sayarty.Domain.csproj src/Sayarty.Domain/
COPY src/Sayarty.Application/Sayarty.Application.csproj src/Sayarty.Application/
COPY src/Sayarty.Infrastructure/Sayarty.Infrastructure.csproj src/Sayarty.Infrastructure/
COPY src/Sayarty.Api/Sayarty.Api.csproj src/Sayarty.Api/
RUN dotnet restore src/Sayarty.Api/Sayarty.Api.csproj

COPY src/ src/
RUN dotnet publish src/Sayarty.Api/Sayarty.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Sayarty.Api.dll"]
