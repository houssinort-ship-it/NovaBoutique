# --- Build stage -------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY ProductManagement_DB/ProductManagement_DB.csproj ProductManagement_DB/
RUN dotnet restore ProductManagement_DB/ProductManagement_DB.csproj

COPY ProductManagement_DB/ ProductManagement_DB/
WORKDIR /src/ProductManagement_DB
RUN dotnet publish ProductManagement_DB.csproj -c Release -o /app/publish /p:UseAppHost=false

# --- Runtime stage -----------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000

ENTRYPOINT ["dotnet", "ProductManagement_DB.dll"]
