# Dependency decisions

The only new direct runtime dependency is [Net.Codecrete.QrCodeGenerator 3.2.1](https://github.com/manuelbl/QrCodeGenerator) under MIT. Reviewed NuGet package metadata, license, release source at 6d9546e and documentation. Its .NET 6 and Standard assets support the .NET 10 API. No transitive package is required. NuGet reported no known advisories for the proof project or API. Restore through Strike.csproj. A local warm loop encoded 100 private URIs in 11 ms. The integration test checks shape, validation and access. Optical scanning on phones remains pending. No online QR service sees the code. Removal entails removing the invitation route and QR view together. Manual codes and OS sharing remain available.

| Area | Retain | Deferred and reason |
|---|---|---|
| Unity | AR Foundation, ARCore and ARKit 6.0.6, URP 17.0.3, Input System, Addressables, Unity Test Framework and Newtonsoft per manifest | TMP and Localization need a layout and string migration. DOTween and Cinemachine add little to a procedural prism. Adaptive Performance, Memory Profiler and Profile Analyzer need an editor or devices. |
| Imaging and feedback | Local C# detector, native Android and iOS sharing, Unity audio and haptics | OpenCV and ZXing would expand native builds and camera scope. FMOD and Sentry require additional licensing or telemetry review. |
| Go | coder/websocket, grpc-go, go-redis, jwt, slog, ServeMux and explicit validators | chi, validator, pgx and sqlc duplicate routing, rules or SQL ownership. OTel and Prometheus clients are optional while counters suffice. vet and race run in CI. golangci-lint and Testcontainers deferred. |
| API | Identity password hasher, EF Core, Npgsql, framework validation, JSON logging, rate limits, OpenAPI, OTel and xUnit | No FluentValidation or Serilog needed for current contracts. Disposable databases cover integration without Testcontainers. |
| Admin | React, Tailwind, Lucide, local fonts, built-in Node tests, SVG and browser fetch | shadcn, Radix, TanStack Query and Table, React Hook Form, Zod, Recharts, Motion and Vitest deferred for this small console. Playwright used externally for local checks. |
| Operations | Trivy, Prometheus, Grafana, k6 and Terraform | Trivy secret scanning covers source checkout. Gitleaks history scanning, Dependabot or Renovate, Loki, Collector and Terraform security policy enforcement remain follow-ups. |

Go 1.26.12 replaces the affected 1.26.4 SDK. The module sums pin x/net 0.65.0, x/sys 0.51.0 and x/text 0.45.0. No direct dependency was removed. The older dependency set has not had an independent license-by-license or device performance certification. Candidate names indicate evaluation only.
