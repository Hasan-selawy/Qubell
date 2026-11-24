# syntax=docker/dockerfile:1
FROM --platform=$BUILDPLATFORM node:26.13.0-alpine AS build
WORKDIR /web
COPY web/package.json web/pnpm-lock.yaml ./
RUN npm i -g pnpm@12.16.1 && pnpm install --frozen-lockfile --allow-build=@swc/core --allow-build=@parcel/watcher --allow-build=esbuild --allow-build=sharp --allow-build=unrs-resolver
COPY web ./
RUN pnpm build \
  && cp -R public .next/standalone/public \
  && cp -R .next/static .next/standalone/.next/static

FROM node:26.13.0-alpine AS final
WORKDIR /app
ENV NODE_ENV=production
ENV PORT=3000
ENV HOSTNAME=0.0.0.0
COPY --from=build /web/.next/standalone ./
USER node
EXPOSE 3000
CMD ["node", "server.js"]
