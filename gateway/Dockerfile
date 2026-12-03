# syntax=docker/dockerfile:1

# ---- validate: render the template with a sample host and fail the build on a syntax error ----
FROM nginx:1-alpine AS validate
COPY default.conf.template /etc/nginx/templates/default.conf.template
RUN PUBLIC_HOST=localhost envsubst '${PUBLIC_HOST}' \
      < /etc/nginx/templates/default.conf.template > /etc/nginx/conf.d/default.conf \
 && nginx -t

# ---- runtime: the image's entrypoint renders the template with the real PUBLIC_HOST ----
FROM nginx:1-alpine AS final
ENV NGINX_ENVSUBST_FILTER=^PUBLIC_HOST$
COPY --from=validate /etc/nginx/templates/default.conf.template /etc/nginx/templates/default.conf.template
EXPOSE 80
