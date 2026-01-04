FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/OrderHubPoc.EventConsumer/OrderHubPoc.EventConsumer.csproj", "src/OrderHubPoc.EventConsumer/"]
RUN dotnet restore "src/OrderHubPoc.EventConsumer/OrderHubPoc.EventConsumer.csproj"
COPY . .
WORKDIR "/src/src/OrderHubPoc.EventConsumer"
RUN dotnet build "./OrderHubPoc.EventConsumer.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./OrderHubPoc.EventConsumer.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "OrderHubPoc.EventConsumer.dll"]
