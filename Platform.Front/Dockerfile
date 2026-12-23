# syntax=docker/dockerfile:1
# Shell front (Platform.Front) image: the Angular build (one folder per language) served by nginx on port 80.
# Build context: this folder. APP_ENV picks src/environments/environment.<APP_ENV>.ts (staging or prod).
#   docker build --build-arg APP_ENV=staging --secret id=github_token,env=GITHUB_TOKEN -t gamerscommunity/platform-front .
# The token (read:packages) installs the @gamerscommunity-dev packages from GitHub Packages; it never lands in a layer.

FROM node:22-slim AS build
WORKDIR /app
ARG APP_ENV=prod

COPY package.json package-lock.json .npmrc ./
# Same install as the CI: re-resolve @gamerscommunity-dev integrity from the registry, then a clean install.
RUN --mount=type=secret,id=github_token,env=NODE_AUTH_TOKEN \
    npm install --package-lock-only --ignore-scripts \
    && npm ci

COPY . .
RUN test -f "src/environments/environment.${APP_ENV}.ts" \
    && cp "src/environments/environment.${APP_ENV}.ts" src/environments/environment.ts \
    && NODE_OPTIONS=--max-old-space-size=4096 npm run build \
    && mv dist/*/browser /site

FROM nginx:1.28-alpine AS final
ARG VERSION=
LABEL org.opencontainers.image.title="gamerscommunity-platform-front" org.opencontainers.image.version="${VERSION}"
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /site /usr/share/nginx/html
# Read by the administration dashboard.
RUN printf '{"version":"%s"}\n' "${VERSION}" > /usr/share/nginx/html/version.json
EXPOSE 80
