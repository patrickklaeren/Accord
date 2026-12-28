## Development Guidelines

* Use the latest C# language features where appropriate.
* Prefer modern C# patterns, including primary constructors.
* Use `sealed record` types for requests, responses and notifications.

## Dependency Injection

Use `AutoRegisterInject` for dependency registration.

Apply the appropriate attribute to classes that should be registered with the DI container:

* `[RegisterScoped]`
* `[RegisterSingleton]`
* `[RegisterTransient]`

Do not manually register services unless there is a specific reason.

## Application Workflows

Inject `IDispatcher` from `Accord.Services.Messaging` for workflows that cross project boundaries.

* Use `Send` for an `IRequest` or `IRequest<TResponse>` with exactly one handler.
* Use `Publish` for an `INotification` with zero or more handlers. The dispatcher awaits them sequentially.
* Mark handler classes with `[RegisterTransient]`. Keep the dispatcher scoped and resolve it inside each background work item's scope.
* Await dispatch calls and forward the caller's cancellation token.

## Build Verification

Verify builds only with:

```bash
dotnet build
```

Do not use alternative build or test commands unless explicitly requested.

## Layering Rules

Discord-specific types from `Accord.Bot` must not leak into any other layer.

Keep Discord concerns isolated within `Accord.Bot`.

Other layers should depend on application/domain abstractions, not Discord.NET or bot-specific types.

## Database Changes

When database model changes are required, do not create migrations.

Instead, inform the user that they must create the migration themselves.
