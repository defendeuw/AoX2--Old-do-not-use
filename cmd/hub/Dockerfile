# Build
FROM golang:1.22 AS build
WORKDIR /src
COPY . .
RUN --mount=type=cache,target=/go/pkg/mod \
    --mount=type=cache,target=/root/.cache/go-build \
    go build -o /out/hub ./cmd/hub

# Run (distroless)
FROM gcr.io/distroless/base-debian12
COPY --from=build /out/hub /hub
EXPOSE 8086
USER nonroot:nonroot
ENTRYPOINT ["/hub"]
