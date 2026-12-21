FROM golang:1.26-alpine AS build
WORKDIR /src
COPY go.mod main.go ./
RUN CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /out/target .

FROM alpine:3.22
COPY --from=build /out/target /usr/local/bin/target
ENTRYPOINT ["/usr/local/bin/target"]
