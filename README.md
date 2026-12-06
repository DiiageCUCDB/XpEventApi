# DI2-P2-P3-E2-OCID-API

## Architecture

The solution is organized as application layers and separate infrastructure adapters:

- `DevFest.Api` is the presentation layer and composition root; it handles HTTP and wires each adapter independently.
- `DevFest.Application` contains use cases and contracts for persistence and external services.
- `DevFest.Domain` contains business entities, rules, and domain events, with no project dependencies.
- `DevFest.Infrastructure` implements PostgreSQL repositories and authentication services.
- `DevFest.Redis` implements Redis-backed caching, refresh tokens, reminders, and rate limiting.
- `DevFest.Firebase` owns push messaging adapters.
- `DevFest.Storage` owns local and S3-compatible media storage.

The API is the composition root and references each layer; Application depends on Domain, while Infrastructure, Redis, Firebase, and Storage depend on Application contracts. This keeps provider-specific code outside the inner layers and keeps the storage implementation isolated from the other adapters.

Media files are stored in the API's `uploads` directory by default. In production Compose, this directory is persisted in the `mediafiles` volume mounted at `/app/uploads`. Set `Storage__LocalPath` to change the directory and `Storage__PublicBaseUrl` when clients must receive links using a fixed public API address.

To use the S3-compatible provider instead, set `Storage__Provider=S3` and configure `Storage__ServiceUrl`, `Storage__AccessKey`, `Storage__SecretKey`, and `Storage__Bucket`.