ARG SERVER_VERSION=0.1.0
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:8e275ae10c1e25bad09a33afd15ae38a96fb8c7b7183b3a158a35d58e4dd46da AS build
ARG SERVER_VERSION
WORKDIR /src

COPY Directory.Build.props ./Directory.Build.props
COPY src/NovaisBoost.Contracts/ src/NovaisBoost.Contracts/
COPY server/Directory.Build.props server/Directory.Build.props
COPY server/src/NovaisBoost.Server.Data/ server/src/NovaisBoost.Server.Data/
COPY server/src/NovaisBoost.Server.Api/ server/src/NovaisBoost.Server.Api/
COPY server/src/NovaisBoost.Server.Cli/ server/src/NovaisBoost.Server.Cli/
RUN dotnet publish server/src/NovaisBoost.Server.Api/NovaisBoost.Server.Api.csproj \
    --configuration Release \
    --output /out \
    --no-self-contained \
    -p:Version=${SERVER_VERSION} \
    -p:UseAppHost=false
RUN dotnet publish server/src/NovaisBoost.Server.Cli/NovaisBoost.Server.Cli.csproj \
    --configuration Release \
    --output /out-cli \
    --no-self-contained \
    -p:Version=${SERVER_VERSION} \
    -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:70aed2775011f119f2f2cca25a498b252db7bd67e6a683fd2b76ac729c21e784
WORKDIR /app
COPY --from=build /out/ ./
COPY --from=build /out-cli/ /app/tools/novais-server/
COPY server/src/NovaisBoost.Server.Api/novais-server /usr/local/bin/novais-server
RUN chmod 0555 /usr/local/bin/novais-server
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "NovaisBoost.Server.Api.dll"]
