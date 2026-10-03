# Build from the repository root (the folder containing ShopProject.slnx):
#   docker build -t shopproject -f ShopProject.Web/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore ShopProject.Web/ShopProject.Web.csproj
RUN dotnet publish ShopProject.Web/ShopProject.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
# HTTPS should normally be terminated by the reverse proxy/load balancer in production.
ENV DisableHttpsRedirection=true
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ShopProject.Web.dll"]
