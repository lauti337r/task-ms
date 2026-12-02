# syntax=docker/dockerfile:1

# ---- validate: fail the build on a syntax error in nginx.conf ----
FROM nginx:1-alpine AS validate
COPY nginx.conf /etc/nginx/conf.d/default.conf
RUN nginx -t

# ---- runtime ----
FROM nginx:1-alpine AS final
COPY --from=validate /etc/nginx/conf.d/default.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
