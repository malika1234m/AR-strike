# Development alpha

Compared with 0048845, this branch adds a mobile visual system, training, opt-in room sharing, accessibility and power controls, four team and two solo modes, automatic health recovery, camera lockout on elimination, mutual friendships, profile summaries, operational telemetry and paginated audit views. It strengthens consent withdrawal, result handoff, session rotation and reconnect handling and expands negative, integration and load tests.

Deploy the ArenaSocial and CameraModes migrations and new API first. Older clients keep TDM as the default. Rebuild Go with 1.26.12, regenerate bindings from the shared v1 schema when contracts change and update clients before enabling the new rule sets. Keep existing volumes and keys. See [deployment](DEPLOYMENT_GUIDE.md).
