# Backend guidance

For C# changes, follow [coding conventions](../docs/architecture/03-coding-conventions.md):
operation names, explicit authority, internal/public contract scope, endpoint composition,
XML obligations and appropriate test boundaries.

- Name asynchronous operations with `Async` and use `cancellationToken`. Separate permission
  operations and other behavioral modes instead of boolean switches.
- Use existing application interfaces for DTO operations. Keep tracked-state/ambient-transaction
  authoring contracts internal to the module and document their lifetime and flush behavior.
- Keep endpoint mappers to composition. Declare related read, write and conversation endpoints
  in logical groups under shared authorization/CSRF route groups.
- Keep native agent tools near their agent. Application operations own source authorization;
  separate observed-reference admission when Apply needs it too.
- Add meaningful XML on application interfaces and hidden internal contracts. Verify pure
  policy branches with unit cases and persistence/security/atomicity with integration tests.

The root instructions own staging, formatting, verification and mandatory MAF research.
