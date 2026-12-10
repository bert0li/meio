FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props ./
COPY src/backend/Meio.Api/Meio.Api.csproj src/backend/Meio.Api/
COPY src/backend/Meio.Application/Meio.Application.csproj src/backend/Meio.Application/
COPY src/backend/Meio.Domain/Meio.Domain.csproj src/backend/Meio.Domain/
COPY src/backend/Meio.Infrastructure/Meio.Infrastructure.csproj src/backend/Meio.Infrastructure/
COPY src/frontend/Meio.Web/Meio.Web.csproj src/frontend/Meio.Web/
RUN dotnet restore src/backend/Meio.Api/Meio.Api.csproj
COPY src/backend/ src/backend/
COPY src/frontend/ src/frontend/
ARG TARGETARCH
RUN dotnet tool install --tool-path /ferramentas dotnet-ef --version 10.0.16
RUN case "$TARGETARCH" in amd64) plataforma=linux-x64 ;; arm64) plataforma=linux-arm64 ;; *) exit 1 ;; esac \
    && ConnectionStrings__DefaultConnection='Server=localhost;Database=meio' \
    /ferramentas/dotnet-ef migrations bundle \
    --project src/backend/Meio.Api --startup-project src/backend/Meio.Api \
    --configuration Release --target-runtime "$plataforma" --output /artefatos/migrar-meio
RUN dotnet publish src/backend/Meio.Api/Meio.Api.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /publish .
COPY --from=build /artefatos/migrar-meio .
COPY --from=build /source/src/backend/Meio.Api/Migracoes/riscos-migracoes.json .
ARG MEIO_REVISAO=local
ENV MEIO_REVISAO_IMAGEM=$MEIO_REVISAO
RUN install -d -m 700 -o "$APP_UID" /chaves
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Meio.Api.dll"]
