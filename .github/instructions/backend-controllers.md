API design principles
- Keep controllers thin: orchestrate services, map inputs to DTOs, and select appropriate HTTP responses.
- Use attribute routing and include API version in routes (e.g., `[Route("api/v1/[controller]")]`).
- Keep endpoints small and task-focused; prefer multiple small endpoints over large, multipurpose ones.

DTO mapping
- Use AutoMapper (or equivalent) with explicit profile classes for each domain-to-DTO mapping.
- Keep request DTOs minimal and immutable where practical; map to domain models or command objects in the service layer.
- Do not expose internal domain entities directly through controller endpoints.

Validation
- Validate at the model-binding layer using DataAnnotations and/or FluentValidation.
- Enforce validation in controllers before invoking business logic; return standardized validation ProblemDetails on failure.
- Prefer strong-typed validation error shapes that include field-level messages and error codes.

Authentication & Authorization
- Apply [Authorize] policies at controller or action level; implement claim-based policies for fine-grained access.
- Validate scopes/roles in controllers only when authorization depends on the HTTP context; prefer service-level checks for business rules.

HTTP response standards
- Success responses
  - 200 OK with resource representation for queries
  - 201 Created with Location header for resource creation
  - 204 No Content for successful operations with no body
- Client errors
  - 400 Bad Request for validation failures (return ProblemDetails with details)
  - 401 Unauthorized when authentication is missing/invalid
  - 403 Forbidden when authenticated but not authorized
  - 404 Not Found when resources are absent
  - 409 Conflict for concurrency or unique constraint violations
- Server errors
  - 500 Internal Server Error for unhandled exceptions; use a centralized exception handler to convert exceptions into ProblemDetails and hide internal state

Error handling & consistency
- Implement a global exception middleware that logs exceptions, attaches a correlation id, and returns ProblemDetails with minimal diagnostic information.
- Standardize response envelopes only if required by clients; prefer plain RESTful bodies with ProblemDetails for errors.

Controller responsibilities (concise)
- Validate and authorize incoming requests
- Map DTOs to service inputs
- Call application services and handle expected domain errors (map to appropriate HTTP codes)
- Map service results to response DTOs

Testing
- Unit-test controllers by mocking services and verifying correct status codes and mappings.
- Use integration tests to validate routing, model binding, validation, and the full request/response pipeline.
