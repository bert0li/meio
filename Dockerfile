FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props ./
COPY src/backend/Meio.Api/Meio.Api.csproj src/backend/Meio.Api/
COPY src/backend/Meio.Application/Meio.Application.csproj src/backend/Meio.Application/
COPY src/backend/Meio.Domain/Meio.Domain.csproj src/backend/Meio.Domain/
COPY src/backend/Meio.Infrastructure/Meio.Infrastructure.csproj src/backend/Meio.Infrastructure/
RUN dotnet restore src/backend/Meio.Api/Meio.Api.csproj
COPY src/backend/ src/backend/
RUN dotnet publish src/backend/Meio.Api/Meio.Api.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
RUN mkdir /chaves && chown "$APP_UID" /chaves
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Meio.Api.dll"]
