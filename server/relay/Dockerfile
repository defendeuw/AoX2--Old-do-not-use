# Build
FROM golang:1.22 AS build
WORKDIR /src
COPY . .
RUN --mount=type=cache,target=/go/pkg/mod \
    --mount=type=cache,target=/root/.cache/go-build \
    cd server/relay && go build -o /out/relay-gateway ./cmd/relay-gateway

# Run (distroless)
FROM gcr.io/distroless/base-debian12
COPY --from=build /out/relay-gateway /relay-gateway
EXPOSE 8080
USER nonroot:nonroot
ENTRYPOINT ["/relay-gateway"]
