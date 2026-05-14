# Microservices decomposition plan — ASP.NET Core monolith -> Microservices

> Role: Senior .NET Solution Architect. Practical, production-ready plan for gradually decomposing the existing monolith into microservices. Controllers in scope: `AuthController`, `GiftController`, `DonorController`, `CategoryController`, `UserController`, `PurchaseController`.

## 1) Bounded contexts

- Identity & Access
  - Concern: authentication, authorization, tokens, refresh tokens, client credentials, user credentials lifecycle.
  - Current: `AuthController`.

- Catalog
  - Concern: gifts, categories, public product metadata, availability for browsing.
  - Current: `GiftController`, `CategoryController`.

- Donor Management
  - Concern: donor profiles, donor-specific data and permissions.
  - Current: `DonorController`.

- User Profile & Account
  - Concern: end-user profiles, preferences, account settings (separate from authentication lifecycle).
  - Current: `UserController` (profile, settings).

- Ordering & Billing (Purchases)
  - Concern: purchase lifecycle, orders, order items, payment integration, tickets issuance.
  - Current: `PurchaseController`, `Order`/`OrderItem` models.

- Cross-cutting / Shared
  - Concern: common DTOs, shared libs, logging, correlation id, tracing, error standardization. Keep minimal — prefer package distribution or internal NuGet rather than runtime coupling.

## 2) Proposed microservices (responsibilities)

- auth-service (Identity Service)
  - Responsibilities: user authentication (JWT issuance), refresh tokens, client credentials, JWKS endpoint for token verification, user password lifecycle, token revocation list, administrative user lifecycle APIs.
  - Exposes: token endpoint, JWKS, token-introspection (optional), user admin APIs for other services to validate identity in edge-cases.

- catalog-service
  - Responsibilities: manage Gifts and Categories, search endpoints, read-optimized projections for UI, public read APIs.
  - Exposes: REST endpoints for browsing (GET), admin endpoints for CRUD (protected).
  - Data: owns product metadata and category data.

- donor-service
  - Responsibilities: donor profile lifecycle, donor-specific quotas/limits, donor reporting, donor-to-order relationships.
  - Exposes: management endpoints for donors, events for donor updates.

- user-service
  - Responsibilities: user profile, preferences, non-auth account data, user settings, notification preferences.
  - Exposes: profile read/write, events for profile changes.

- order-service (purchase-service)
  - Responsibilities: order placement, payment orchestration calls, order state machine, order history, ticket creation and issuance (or emit event for ticket-service).
  - Exposes: endpoint to create orders, query orders, manage refunds, webhook integrations for payment providers.

- optional auxiliary services
  - notification-service: email/sms/receipt delivery (subscribe to domain events)
  - reporting-service / analytics-service: read models and periodic reports (consume events)

## 3) Database strategy — one DB per service (practical guidelines)

- Principle: each microservice is the owner of its own persistence. No direct cross-service DB reads.

- Suggested databases per service
  - auth-service: relational (SQL Server) or managed identity store (if using IdentityServer or AWS Cognito) — needs ACID for credential operations.
  - catalog-service: relational (SQL Server) for complex queries OR Cosmos/DynamoDB for very high read throughput; prefer SQL Server initially to minimize migration friction.
  - donor-service: relational (SQL Server)
  - user-service: relational (SQL Server)
  - order-service: relational for transactionality; consider event store or DynamoDB for higher scale patterns.

- Schema & migration
  - Keep schema private to service; version migrations within each service repo.
  - Use EF Core Migrations per service; CI should run migrations in controlled manner (pre-production runs, canary rollout of schema changes).

- Data duplication & read models
  - Accept duplication for denormalized read models. Use event-based replication (publish events on change, subscribers update local read DB).

- Transactions across services
  - Avoid distributed ACID; implement eventual consistency using sagas/coordinators or choreography (events + compensating actions).

## 4) Communication patterns

- Synchronous (REST)
  - Use REST for request/response that require immediate confirmation (e.g., order creation endpoint invoked by client -> order-service).
  - All services expose small, well-documented REST endpoints with OpenAPI.
  - Use API Gateway to present unified surface to clients and handle routing, auth enforcement, rate-limiting, and CORS.

- Asynchronous (events/messages)
  - Use an event broker (e.g., Kafka, RabbitMQ, or AWS SNS+SQS). Choose hosted option aligned with infra (Kafka for high throughput; SNS/SQS for AWS-centric infra).
  - Define a compact, versioned event schema (topic per aggregate or domain). Use semantic, stable event names: e.g., `User.ProfileUpdated.v1`, `Order.Created.v1`, `Catalog.GiftPublished.v1`, `Donor.Registered.v1`.
  - Event contract rules
    - Keep event payloads minimal, include identifiers, version, timestamp, correlation id, source service, and necessary denormalized fields (avoid full domain object dumps).
    - Maintain backward-compatible changes; add new fields, avoid removing.
  - Idempotency
    - Consumers must be idempotent. Include event-id and deduplication strategy in consumer storage (store processed event ids with TTL).
  - Error handling
    - Use dead-letter queues and replayable event storage. Provide tooling to reprocess events with recorded offsets.

- When to use which
  - Use events for cross-service notifications (profile changed -> update other read models; order state changed -> notify billing/notification).
  - Use REST when you need synchronous composability and low latency; avoid chaining many synchronous calls from API Gateway to multiple services during a single user request.

## 5) Authentication & Authorization (JWT in distributed setup)

- Token issuance
  - Centralize issuance in `auth-service`. Issue access JWTs signed with an RSA keypair (asymmetric) and expose JWKS at `/auth/.well-known/jwks.json`.
  - Include minimal claims: sub, scope(s), role(s), tenant (if multi-tenant), user id, and token version.
  - Use short-lived access tokens (e.g., 15 minutes) and refresh tokens handled by auth-service.

- Service-to-service auth
  - Use client credentials for S2S JWTs or mTLS in Kubernetes. For S2S use a trusted token issued via client credentials flow; validate tokens via JWKS or local cache.

- Token verification in services
  - Services validate signatures and critical claims locally (via JWKS cached with TTL). Do not call auth-service synchronously for each request.
  - For revocation/forced logout: include token version claim and check per-user token-version in service (or use a short access TTL so revocation windows are small). For critical revocations, use a revocation cache (Redis) checked by services.

- Authorization
  - Prefer policy-based authorization inside services for resource-level checks. Pass claims to services via validated JWT.

## 6) Infrastructure

- API Gateway
  - Use API Gateway / ingress (e.g., AWS API Gateway / ALB, Kong, or Nginx ingress + OIDC plugin) to implement edge concerns: authentication enforcement, rate-limiting, request/response transformations, canary routing.
  - Gateway handles JWT validation for public routes and forwards principal information to services using headers (but services must still validate tokens).

- Containerization & orchestration
  - Containerize each service with a small, secure base image (e.g., mcr.microsoft.com/dotnet/aspnet:7.0). Multi-stage Dockerfiles, non-root user, minimal surface area.
  - Local: Docker Compose for simple dev with dependencies (SQL Server container, message broker).
  - Prod: Kubernetes (AKS/EKS/GKE) with Helm charts for each service. Use resource requests/limits, liveness/readiness probes, and immutable deployments.

- CI/CD
  - Service-per-repo or mono-repo with per-service pipelines. Each pipeline should: run unit tests, build container image, run integration tests (spin up ephemeral infra or use test fixtures), push image to registry, and run Helm chart upgrade to stage.
  - Migrations applied as a controlled step during deployment with canary mode (apply migration to read replica or run migration job with backout plan).

- Observability
  - Centralized logging (structured JSON) to ELK/Opensearch or managed solution. Include correlation id on each request.
  - Distributed tracing (OpenTelemetry) to trace requests across services (instrument incoming request at gateway with trace id).
  - Metrics: expose Prometheus metrics; configure dashboards/alerts for latency, error rate, and queue lag.

- Security & secrets
  - Use a secrets manager (Vault, AWS Secrets Manager, Azure Key Vault). Never store secrets in repo.
  - Use network policies and RBAC to limit service-to-service access.

## 7) Migration plan — Strangler Fig (step-by-step)

This is a concrete, incremental migration sequence. Each step should be small, testable, and reversible.

1. Preparations (parallel)
  - Establish infra foundation: container registry, Kubernetes cluster (or target platform), message broker, tracing/metrics stack, secrets store, and API Gateway.
  - Create CI/CD pipelines scaffold for new services.
  - Introduce correlation id middleware and structured logging in monolith.

2. Introduce API Gateway & Versioned Routes
  - Deploy API Gateway in front of the monolith. Configure path-based routing with feature-flagged routes for new services.
  - Keep monolith as the primary implementation for all endpoints initially.

3. Extract read-only Catalog endpoints (low risk)
  - Implement `catalog-service` read model by building a small service consuming the monolith's catalog events (or by doing a one-time data copy + sync). For instant start, do DB read (short-term anti-corruption layer) only in read-only mode.
  - Route read requests for catalog endpoints to the new `catalog-service` (via gateway) while writes still go to monolith admin endpoints.
  - Validate behavior under load and roll back if needed.

4. Extract Catalog write operations
  - Implement write APIs in `catalog-service` and wire admin UI to call them.
  - Implement dual-write pattern inside monolith where the monolith writes to its DB and publishes an event consumed by `catalog-service`, then switch to having the gateway route admin writes to `catalog-service` directly when stable.
  - Remove monolith catalog code or mark deprecated.

5. Repeat for Donor and User profiles
  - For `donor-service` and `user-service`, prefer event-driven extraction: publish `Donor.Created`, `User.Updated` events from monolith; create read models in new services.
  - After shadowing and reconciliation, switch read traffic then write traffic.

6. Extract Ordering (purchase-service) carefully
  - This is higher risk due to payments. Implement order-service and start by handling new orders only (route creation endpoint to new service while monolith continues to service historical orders).
  - Use saga pattern for payment orchestration. Implement compensating actions for failures.
  - Migrate payments with dry-run testing and controlled canary releases (e.g., 1% of traffic).

7. Auth migration
  - Stand up `auth-service` alongside monolith. Implement federated authentication if needed.
  - Initially: keep monolith as authority for login but configure it to call `auth-service` for token issuance (or have `auth-service` read user credentials from DB until full migration).
  - After verification, switch token issuance fully to `auth-service` and update clients to use new endpoints. Ensure JWKS is available and services validate tokens.

8. Cutover & cleanup
  - After each service extraction, decommission corresponding monolith modules incrementally.
  - Remove shared DB access and ensure no direct DB queries across services remain.

9. Finalization
  - Iterate on scaling, finalize service SLAs, and refactor shared libraries into internal NuGet packages only when needed.

## 8) Data migration & integrity tactics (practical rules)

- Dual-write vs Change Data Capture (CDC)
  - Dual-write is simple but error-prone: use it for short transitional windows with reconciliation tooling.
  - CDC (Debezium/SQL Server CDC) is preferred for robust migration: stream DB changes as events to build service-owned stores.

- Reconciliation & consistency
  - Implement reconciliation jobs that read authoritative source (monolith DB) and repair inconsistencies in new services during the migration phase.

- Backout & roll-forward
  - For each migration step, define a backout plan: how to re-route traffic back to monolith and how to rollback schema changes.

## 9) Operational considerations & SLAs

- Define SLOs per service (p95 latency, error budget) and map to alerting thresholds.
- Capacity planning: use horizontal autoscaling for stateless services and manage stateful DBs with appropriate replicas and read replicas.
- DR & backups: ensure backups per service DB, test restore regularly.

## 10) Implementation checklist (first 90 days)

1. Provision infra (registry, cluster, broker, secrets, tracing, logs).
2. Add API Gateway and introduce correlation-id and tracing in monolith.
3. Create `catalog-service` and extract read endpoints (smoke tests + e2e tests).
4. Set up event broker and define initial events (Order.Created, User.Updated, Catalog.GiftUpserted, Donor.Registered).
5. Create `auth-service` with JWKS and short-lived tokens; integrate gateway JWT validation.
6. Implement CI/CD for the first two services (catalog, auth) and deploy to staging.
7. Run controlled canary traffic and validate observability dashboards and SLA metrics.

---

### Appendix — concrete tech suggestions (practical)

- Message bus: Kafka (Confluent) if high throughput and replays required; otherwise SNS/SQS or RabbitMQ.
- Service mesh (optional): Istio or Linkerd for mTLS and observability if many S2S policies are needed.
- Auth tools: IdentityServer4/ Duende IdentityServer (license constraints apply), or hosted solutions (Auth0/Azure AD B2C) depending on requirements.
- Local dev: Docker Compose + SQL Server container + Kafka (or LocalStack for AWS emulation).

---

This plan is intentionally pragmatic: extract low-risk read surfaces first, adopt event-driven replication for eventual consistency, centralize auth (JWT + JWKS), and rely on API Gateway and Kubernetes for production orchestration. Tell me which bounded contexts you want to extract first and I will produce an extraction playbook (detailed step-by-step commands, data migration scripts, CI changes, and Helm snippets) for that service.