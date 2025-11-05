FROM mcr.microsoft.com/dotnet/runtime:9.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["FinancierTelegramBot/FinancierTelegramBot.csproj", "FinancierTelegramBot/"]
COPY ["FinancierTelegramBot.Persistence/FinancierTelegramBot.Persistence.csproj", "FinancierTelegramBot.Persistence/"]
COPY ["FinancierTelegramBot.Domain/FinancierTelegramBot.Domain.csproj", "FinancierTelegramBot.Domain/"]
RUN dotnet restore "FinancierTelegramBot/FinancierTelegramBot.csproj"
COPY . .
WORKDIR "/src/FinancierTelegramBot"
RUN dotnet build "./FinancierTelegramBot.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./FinancierTelegramBot.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FinancierTelegramBot.dll"]
