FROM node:24-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build
# Use the distribution security repository for both the gateway and dashboard.
FROM alpine:3.24.2@sha256:294b683cb724975bec92580e1e685676bd4b50bda910ddb8c51d4cabeaec77e6 AS web
RUN apk upgrade --no-cache && apk add --no-cache 'nginx>=1.30.7-r0'
COPY nginx.conf /etc/nginx/nginx.conf
COPY static.conf /etc/nginx/conf.d/default.conf
USER 101:101
EXPOSE 8080
STOPSIGNAL SIGQUIT
CMD ["nginx", "-g", "daemon off;"]

FROM web AS admin
COPY --from=build /app/dist /usr/share/nginx/html
