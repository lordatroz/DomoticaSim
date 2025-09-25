# Etapa de build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish DomoticaSim.csproj -c Release -o /app/publish

# Etapa de runtime (Nginx para archivos estáticos)
FROM nginx:alpine AS runtime
# Copia la app publicada (wwwroot) a nginx
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html

# Rewrites para SPA (Blazor) -> sirve index.html en rutas profundas
# nginx.conf mínimo:
RUN printf 'server {\n\
  listen 8080;\n\
  server_name _;\n\
  root /usr/share/nginx/html;\n\
  location / {\n\
    try_files $uri /index.html;\n\
  }\n\
}\n' > /etc/nginx/conf.d/default.conf

EXPOSE 8080
CMD ["nginx", "-g", "daemon off;"]
