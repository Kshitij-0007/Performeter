# Performeter engineering instructions

## Architecture

- Build a native C# WPF desktop application on a supported .NET LTS release. Use MVVM and keep the application a modular monolith.
- Keep Core dependency-free and place domain models and rules there. Application depends on Core and owns use cases and the interfaces those use cases need at system boundaries. Infrastructure implements those interfaces and owns Windows, persistence, and external integrations. Desktop owns WPF views, view models, app lifecycle, and dependency injection.
- Organize implementation by feature within each project as features land. Keep use-case orchestration out of WPF and keep presentation concerns out of Core and Application.
- Keep Phase 1 limited to the foundation. Begin Phase 2 only after the architecture is reviewed and approved. The planned stack includes Serilog for diagnostics, SQLite for local persistence, xUnit for tests, and Inno Setup for packaging.

## Implementation

- Inspect existing code, dependencies, and callers before changing behavior. Briefly outline multi-file changes, then keep edits focused on the requested outcome.
- Choose the simplest fit for the existing architecture. Reuse existing code and add abstractions or dependencies when there is a concrete need. Keep generated files untouched.
- Use descriptive names, nullable reference types, explicit contracts, and targeted error handling. Validate input and map failures at the application boundary. Log structured context while keeping secrets and sensitive data out of logs.
- Keep expensive work off the WPF dispatcher. Honor cancellation, dispose resources deterministically, and account for retries, concurrency, and partial failures. Run as the current user and request elevation only for operations that need it.
- Keep secrets and machine-specific values out of source control. Use versioned migrations when SQLite schema changes and preserve data from earlier versions.
- Test meaningful success and failure paths, with concurrency and recovery coverage where they affect correctness. Run relevant builds and tests and distinguish compilation from Windows runtime verification.

## Git workflow

- Inspect the branch, working tree, and remote before editing. Keep user changes intact.
- Work in small, independently verifiable milestones. Review the diff and run builds and tests before committing.
- Use Conventional Commits with `feat`, `fix`, `refactor`, `docs`, `test`, `chore`, `build`, `perf`, or `ci`. Exclude generated binaries, temporary files, credentials, and user-specific IDE settings.
- Push completed commits to the configured GitHub branch when access allows. Never force-push or rewrite history without explicit approval. Use actual commit timestamps.
- Report the hash, message, build result, test result, and push result for each milestone. State any verification or push blocker.
