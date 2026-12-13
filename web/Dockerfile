# syntax=docker/dockerfile:1

# Build from the repository root: the Vite aliases point at ../gamekit.
#   docker build -f web/Dockerfile --build-arg VITE_HUB_URL=/hub .
FROM node:22-alpine AS build
WORKDIR /repo

COPY web/package.json web/package-lock.json web/
RUN npm ci --prefix web

COPY gamekit/web/ gamekit/web/
COPY web/ web/

ARG VITE_HUB_URL=/hub
ENV VITE_HUB_URL=${VITE_HUB_URL}

RUN npm run build --prefix web

FROM nginx:alpine AS runtime

COPY web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /repo/web/dist /usr/share/nginx/html

EXPOSE 8080
