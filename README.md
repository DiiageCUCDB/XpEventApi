# DI2-P2-P3-E2-OCID-API

Media files are stored in the API's `uploads` directory by default. In production Compose, this directory is persisted in the `mediafiles` volume mounted at `/app/uploads`. Set `Storage__LocalPath` to change the directory and `Storage__PublicBaseUrl` when clients must receive links using a fixed public API address.

To use the S3-compatible provider instead, set `Storage__Provider=S3` and configure `Storage__ServiceUrl`, `Storage__AccessKey`, `Storage__SecretKey`, and `Storage__Bucket`.