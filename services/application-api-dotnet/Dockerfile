FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY packages/protobuf packages/protobuf
COPY services/application-api-dotnet/src/Strike.csproj services/application-api-dotnet/src/
RUN dotnet restore services/application-api-dotnet/src
COPY services/application-api-dotnet/src services/application-api-dotnet/src
RUN dotnet publish services/application-api-dotnet/src -c Release --no-restore -o /app
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet","Strike.dll"]
