# Coding Standards

These conventions are **always active** across the entire repository.

---

## Language & Naming

- All code, comments, UI strings, log messages, and commit messages must be in **US English**.
- **PascalCase** for public types, methods, properties, and events.
- **_camelCase** (underscore prefix) for private fields.
- **camelCase** for local variables and parameters.
- **UPPER_SNAKE_CASE** is not used; prefer PascalCase constants.

## Async Patterns

- Use `async/await` throughout. Never use `.Result`, `.Wait()`, or `Task.Run(() => asyncMethod().Result)`.
- Every async method must accept a `CancellationToken` parameter (even if not yet used) to enable future cancellation support.
- Suffix async methods with `Async` (e.g., `CompressAsync`, `UploadFilesAsync`).

## Service Architecture

- **Interface-first**: Define `IServiceName` before writing the implementation class. All public methods that the orchestrator or UI consumes must exist on the interface.
- **Constructor injection**: Services receive dependencies through constructor parameters (see `BackupEngine` constructor pattern).
- **Single Responsibility**: Each service handles one concern (VM management, compression, upload, config, logging, tool detection).

## File & Path Handling

- Always use `Path.Combine()` for constructing file paths. Never concatenate strings with `\`.
- Use `Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)` for `%ProgramData%` — never hardcode `C:\ProgramData`.

## Logging

- Log every stage transition via `ILoggerService` (`LogInfo` for start, `LogSuccess` for completion, `LogWarning` for non-fatal issues, `LogError` for failures).
- Include the VM name and stage in log messages for traceability (e.g., `[Export] ...`, `[7z] ...`).

## Error Handling

- Catch exceptions at the per-VM level in `BackupEngine` to allow subsequent VMs to proceed even if one fails.
- Log the exception message; do not silently swallow errors (except in cleanup/dispose blocks).
- Use `cancellationToken.ThrowIfCancellationRequested()` at the start of each loop iteration.

## Commits

- Follow [Conventional Commits](https://www.conventionalcommits.org/) format: `type(scope): description`.
- Common types: `feat`, `fix`, `refactor`, `docs`, `chore`, `test`, `style`.
