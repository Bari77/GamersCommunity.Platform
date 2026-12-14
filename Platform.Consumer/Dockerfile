# syntax=docker/dockerfile:1
# Platform consumer image. Build context: the repository root.
#   docker build --secret id=github_token,env=GITHUB_TOKEN -f Platform.Consumer/Dockerfile -t gamerscommunity/platform-consumer .
# The token (read:packages) restores GamersCommunity.Core from GitHub Packages; it never lands in a layer.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY nuget.config Directory.Build.props stylecop.json .editorconfig ./
COPY Platform.Consumer/Platform.Consumer.csproj Platform.Consumer/
COPY Platform.Database/Platform.Database.csproj Platform.Database/
RUN --mount=type=secret,id=github_token,env=GITHUB_TOKEN \
    if [ -n "$GITHUB_TOKEN" ]; then \
      dotnet nuget update source github --configfile nuget.config \
        --username x-access-token --password "$GITHUB_TOKEN" --store-password-in-clear-text; \
    fi \
    && dotnet restore Platform.Consumer/Platform.Consumer.csproj \
    && rm -f nuget.config

COPY Platform.Consumer/ Platform.Consumer/
COPY Platform.Database/ Platform.Database/
RUN dotnet publish Platform.Consumer/Platform.Consumer.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG VERSION=
LABEL org.opencontainers.image.title="gamerscommunity-platform-consumer" org.opencontainers.image.version="${VERSION}"
ENV APP_VERSION="${VERSION}" \
    DOTNET_ENVIRONMENT=Docker
WORKDIR /app
RUN chown app:app /app
COPY --from=build --chown=app:app /app/publish .
USER app
ENTRYPOINT ["dotnet", "Platform.Consumer.dll"]
