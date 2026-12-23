# The room service with its match servers, for any Linux host on x64 (docs/design/HOSTING.md). From the root of the repo:
#   docker build -f deploy/Dockerfile -t relay .
# This release image refuses to start until it can tell who a player is, and until matches have a network that may leave the machine. Both come with Steam.
# To try the box itself there is the debug build. It answers only inside of its own container, whatever ports are opened:
#   docker build -f deploy/Dockerfile -t relay-dev --build-arg CONFIGURATION=Debug .
#   docker run --rm --name relay-dev relay-dev --identity stand-in --port 47700
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG CONFIGURATION=Release
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY Core Core
COPY Game/Packages Game/Packages
COPY Server Server
# Compiled ahead for the most part, or each new match would take seconds of a core for itself while others are played.
RUN dotnet publish Server/Relay.Service -c "$CONFIGURATION" -p:Optimize=true -r linux-x64 --self-contained false -p:PublishReadyToRun=true -p:DebugType=None -o /app --nologo -v quiet

FROM mcr.microsoft.com/dotnet/aspnet:10.0
COPY --from=build /app /app
COPY deploy/start.sh deploy/healthy.sh /box/
# Many matches share a core here. With this each of them starts with less work and needs less memory, and is as fast (measured, docs/design/HOSTING.md).
ENV DOTNET_gcServer=0 DOTNET_gcConcurrent=0 DOTNET_TieredPGO=0 DOTNET_EnableDiagnostics=0 RELAY_PORT=47700
WORKDIR /app
# The user that .NET's images bring along. He owns nothing in here.
USER $APP_UID
HEALTHCHECK --interval=10s --timeout=5s --start-period=20s --retries=3 CMD ["/bin/bash", "/box/healthy.sh"]
STOPSIGNAL SIGTERM
ENTRYPOINT ["/bin/bash", "/box/start.sh"]
CMD ["--port", "47700"]
