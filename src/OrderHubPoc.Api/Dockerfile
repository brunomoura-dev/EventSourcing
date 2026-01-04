FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/OrderHubPoc.Api/OrderHubPoc.Api.csproj", "src/OrderHubPoc.Api/"]
RUN dotnet restore "src/OrderHubPoc.Api/OrderHubPoc.Api.csproj"
COPY . .
WORKDIR "/src/src/OrderHubPoc.Api"
RUN dotnet build "./OrderHubPoc.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./OrderHubPoc.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "OrderHubPoc.Api.dll"]
