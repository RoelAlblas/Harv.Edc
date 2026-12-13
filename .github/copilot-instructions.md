# Copilot Instructions

## Project Guidelines
- The project’s documentation and technical artifacts should be written in English.

## Code Style
- Use concise application handlers.
- Accept implicit conversion from Error to Result/Result<T> to avoid verbose Result.Fail/NotFound factory calls.
- Each application use case should return its own result DTO (e.g., CreatePermissionResult) from handlers instead of returning domain entities directly.

## Validation
- Validation should be local to the concrete request handler instead of using a ValidatedRequestHandler inheritance layer, since validation should always be possible.