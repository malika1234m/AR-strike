# Delivery audit

| ID and severity | Component and cause | Reproduction | Remedy and verification | Status and residual risk |
|---|---|---|---|---|
| CI01 High | Unresolvable Trivy action ref blocked every test | Actions run 49725772035 | Pin verified v0.36.0 commit, require image and source scans, validate Compose, prepare artifacts. Run 49780508174 passed setup | Setup, hosted multi-stage image build and gateway integration passed at 97cb163. Check scan outcome on the final revision |
| OPS02 Medium | Docker VFS copies exhausted local disk | Attempt a second isolated PostgreSQL container on the 8 GiB host | Kept volumes intact, ran isolated native services and validated both Compose manifests | Full local image rebuild blocked. Require clean CI or a larger host |
| DX01 Low | Historical progress could be mistaken for current certification | Compare README status with last workflow | Point the README at the final audit and separate measured evidence | Updated. Old screenshots and performance notes describe earlier builds |

Both application images have non-root runtime stages. The edge and dashboard use unprivileged Nginx. Redis and game have explicit memory limits. Production needs immutable image digests, resource budgets for the other services, protected environment reviewers, verified backup automation, TLS and least-privilege IAM review. No paid deployment or repository settings changes were made.
