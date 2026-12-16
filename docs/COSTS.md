# Illustrative infrastructure budget

Planning arithmetic for a small US-region test environment in USD, excluding taxes and support. These assumptions are not live AWS quotes. Verify the target region, instance family, traffic, retention, NAT, endpoints, public addressing and backups in the AWS Pricing Calculator before approval.

| Item | Assumption | Monthly estimate |
|---|---|---:|
| One EC2 test host | 730 hours at about $0.042/hour | $31 |
| Encrypted gp3 storage | 32 GB at about $0.08/GB | $3 |
| Private container registry | 5 GB at about $0.10/GB | $0.50 |
| Basic backups and logs | Small development dataset | $3–15 |
| Base subtotal | Reuse existing private networking | $38–50 |

Budget separately for networking. A dedicated NAT gateway could add roughly $33/month plus data processing. A small managed PostgreSQL and Redis environment might add $40–150/month or more depending on capacity and redundancy. Managed services require new connection, TLS and credential configuration. They are outside the supplied EC2 module. No billable resources were provisioned.
