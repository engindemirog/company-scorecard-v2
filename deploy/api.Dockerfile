# Karne.Api imajı — derleme ve çalışma ayrı katmanlar; paket ağacı kilit dosyalarıyla sabit (--locked-mode).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore src/Karne.Api/Karne.Api.csproj --locked-mode \
 && dotnet publish src/Karne.Api/Karne.Api.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Karne.Api.dll"]
