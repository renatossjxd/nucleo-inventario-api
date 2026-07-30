FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY ["src/NucleoInventario.Api/NucleoInventario.Api.csproj", "src/NucleoInventario.Api/"]
RUN dotnet restore "src/NucleoInventario.Api/NucleoInventario.Api.csproj"
COPY . .
RUN dotnet publish "src/NucleoInventario.Api/NucleoInventario.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "NucleoInventario.Api.dll"]
