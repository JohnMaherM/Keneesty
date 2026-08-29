# Keneesty platform microservices architecture

## Service ownership

- **IdentityServer** authenticates platform users and issues OIDC/OAuth tokens. It does not own request assignments or tenant data access.
- **Platform Administration** owns platform users, user types, dynamic roles, permissions, assignments, and system configuration. User creation is protected by the non-delegable Super Admin policy.
- **Church Directory** owns dioceses, church reference records, duplicate detection, and merge history. A directory church is not a tenant.
- **Registration Requests** owns activation/new-church requests, workflow state, fair assignment, SLA state, reviewer return, confirmation, and closure.
- **Provisioning** owns tenant metadata, hosting/database catalogs, provisioning status, and opaque secret references. Secret values must live only in an external secret store or remain on-premises.
- **Notifications** owns templates and delivery state. Events must contain references and approved notification data, never credentials.
- **Audit & Reporting** owns append-only audit events and privacy-preserving aggregated reports. It must reject secret-shaped fields at ingestion.
- **API Gateway** provides the public routing boundary. Authorization is still enforced independently by every downstream service.

## Data isolation

Each service owns its platform database schema and cannot query another service database directly. Each activated church receives a separate operational database. Platform services store tenant metadata only and must not connect to Sunday School, child, family, servant, attendance, or pastoral tables.

Cross-service state changes use integration events and an outbox/inbox pattern. The contracts project contains identifiers and lifecycle events only; it deliberately excludes secrets and church operational data.

## Next implementation increments

1. Add per-service persistence and transactional outboxes.
2. Add a message broker and idempotent consumers.
3. Implement authorization decisions using dynamic platform permissions and request assignments.
4. Integrate a managed secret store through write-only commands and opaque references.
5. Add OpenTelemetry, centralized logs with redaction, rate limiting, and resilience policies.
6. Add contract, integration, architecture-boundary, and container health tests.
