# Local environments

Run Docker Compose v2 from the repository root. The default profile generates persistent development keys on first start and publishes only the gateway on loopback. Use a separate project name and edge port for concurrent stacks.

    docker compose config -q
    docker compose up --build
    curl -f http://127.0.0.1:8088/health/ready
    curl -f http://127.0.0.1:8088/game/health/ready
    make integration

Stop with docker compose down to retain volumes. Use [native development](DEVELOPMENT.md) for Go 1.26.12, .NET 10 and Node 24 with loopback-only test database ports. Never enable TRUST_EDGE for a native API reachable directly by clients. Leave AUTH_PER_MINUTE at its default outside isolated load tests. The browser playtest is a simulation. It cannot validate Unity.
