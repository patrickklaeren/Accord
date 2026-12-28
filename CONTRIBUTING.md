# How do I contribute

Accord is actively developed with both Rider and Visual Studio. It is recommended you use either IDE for a positive experience. However, Accord is built entirely on .NET and therefore works anywhere `dotnet build` can be executed.

You can grab an unassigned issue and comment on it to indicate your interest on championing it. Alternatively, if you have a suggestion for a new feature and want to champion this, create a new issue and it can be discussed in the repository.

Please do not submit pull requests without prior conversation with maintainers in the repository. Your contribution may not be accepted, as ultimately it has to be maintained through, potentially, the lifetime of this codebase.

## Development ethos

Keep things short, simple and maintainable. No pointless abstractions or complicated chains. Move fast, break and innovate. This is a Discord bot first and foremost and it strives for simplicity.

## Quickstart

**What you'll need**

- [Latest .NET SDK](https://dotnet.microsoft.com/en-us/download)
- [Aspire CLI](https://aspire.dev/get-started/install-cli/)
- Docker
- [Discord Bot](https://discord.com/developers/applications)

**How to get Accord running in development**

- Set up a bot account on the [Discord developer portal](https://discord.com/developers/applications)
    - Ensure you have the following priviledged gateway intents enabled:
        - Server Members Intent
        - Message Content Intent
- Clone/fork the repository from `main` branch
- Get the Id of the Discord Guild you will be testing the bot in, for the purposes of Slash command updating
- Get your bot token from the [Discord developer portal](https://discord.com/developers/applications)
- Run via Aspire `Accord.AppHost`, set up the parameters as you see fit

**Invite your bot**

(Change your client Id to that of your application's)

```https://discord.com/oauth2/authorize?client_id=CLIENT_ID&scope=bot%20applications.commands&permissions=1573252310```

This ensures the bot has the minimum required permissions and can manage Slash commands on the guild.

Start via `Accord.AppHost`. This will apply migrations automatically via Entity Framework.

### AppHost parameters

The `Parameters` section in `src/Accord.AppHost/appsettings.json` supplies application defaults. Override them with user secrets or environment variables such as `Parameters__ollama_model`. Keep secrets out of the JSON file. The web app keeps its logging and allowed hosts in `src/Accord.Web/appsettings.json`.

Aspire injects the PostgreSQL connection string as `ConnectionStrings__accord` through the `accord` database reference. When running Accord.Web directly, supply that connection string and the other application settings from the [self-hosting guide](README.md#how-to-self-host) through environment variables or user secrets.

The following integrations are optional.

- Set `Parameters:ollama-base-url` to your Ollama server URL. Accord uses `qwen3:0.6b` unless you set `Parameters:ollama-model`. When running the web project directly, use `Ollama:BaseUrl` and `Ollama:Model`.
- Set `Parameters:shlink-api-key` before starting the AppHost to run Shlink locally and enable `/shorten`. Published Compose deployments can supply the key at deployment time.
- Set `Parameters:sentry-dsn` to enable Sentry. You can also set `Parameters:sentry-environment` to override the environment name.

## Architecture

Accord is a self-hosted, single-guild Discord bot built with .NET. It uses Remora for Discord, EF Core for persistence and ASP.NET Core MVC for the web frontend.

Bot responders and command groups translate Discord events and commands into application requests. Accord's in-process dispatcher routes these requests to handlers so business logic can stay independent of the Discord API.

### Project Roles

#### `Accord.Web`

`Accord.Web` is the executable application for normal hosting.

It owns ASP.NET Core startup and composition:

- Uses AutoRegisterInject to register the dispatcher and handlers from `Accord.Bot` and `Accord.Services`.
- Starts Discord bot hosted services when `Discord:BotToken` is configured.
- Runs database migrations at startup.
- Runs background processors that dispatch queued requests.

Web-specific Discord code is limited to web authentication and UI support. It should not become the place where bot workflows live.

### Website styling and interactions

`src/Accord.Web/wwwroot/css/site.css` is Accord's shared semantic stylesheet. Native headings, buttons, inputs, tables, articles, details, and dialogs are styled by default, following [Pico CSS](https://picocss.com/)'s semantic approach. Its visual style uses neutral surfaces, thin borders, compact controls, and restrained Accord green accents, with [Vercel's Geist](https://vercel.com/geist/introduction) as a reference. Start with semantic HTML rather than introducing page-specific styles or utility classes. Use the `--accord-*` custom properties for theme values. Dark mode follows the operating system preference.

Geist and Geist Mono variable fonts (v1.8.1) are self hosted in `wwwroot/fonts/geist/` with their SIL Open Font License. Font loading does not depend on a third-party service. Keep page titles and descriptions factual; avoid decorative slogans, tinted card grids, and unnecessary visual effects.

Layout classes include `container`, `grid`, `actions`, `toolbar`, `inline-form`, and `table-scroll`. Button variants are `secondary` and `danger`; ordinary buttons need no class. Tables that can exceed the viewport should sit in a `table-scroll` region with a label and `tabindex="0"`.

[Alpine.js](https://alpinejs.dev/) enhances tag and command search, native tag dialogs, and settings forms. Reusable components are in `wwwroot/js/site.js`. Prefer `x-on:` and `x-bind:` syntax in Razor views to avoid conflicts with Razor's `@` syntax. Keep user content in encoded Razor output or `x-text`, and keep Discord snowflakes as strings in JavaScript.

#### `Accord.Bot`

`Accord.Bot` owns the Discord integration.

It contains:

- Remora gateway setup, command registration, and responder registration.
- Discord command groups.
- Gateway event responders.
- Hosted services that interact with Discord.
- Discord formatting, cache, command context, and permission helper code.
- Request and notification handlers that perform Discord actions, such as kicking a guild member or deleting a Discord message.

`Accord.Bot` is an adapter layer. It translates Discord events, interactions, and API calls into internal requests and responses.

The bot may depend on `Accord.Services` because it needs request contracts and DTOs. Other projects must not depend on Remora types unless they are part of the Discord adapter itself.

#### `Accord.Services`

`Accord.Services` owns application workflows and business logic.

It contains:

- The dispatcher and messaging interfaces in `Accord.Services.Messaging`.
- Requests, notifications and application handlers grouped by feature.
- Request/response DTOs used across adapters.
- Helpers that are not tied to Remora, such as snowflake, avatar, and date helpers.

This layer can use `Accord.Domain` for persistence. It must not use Remora or Discord.NET gateway/rest abstractions directly. Discord-specific behavior should be expressed as request contracts, then handled by `Accord.Bot` when a Discord API call is required.

#### `Accord.Domain`

`Accord.Domain` owns persistence.

It contains:

- EF Core `AccordContext`.
- Domain model entities.
- EF Core migrations and model snapshot.

This project has no dependency on bot, web, or service adapters. It should stay focused on database shape and persistent model rules.

#### `Accord.AppHost`

`Accord.AppHost` owns local orchestration through .NET Aspire.

It defines:

- PostgreSQL container/resource.
- Web project hosting.
- Environment variables and parameters for Discord, Sentry, PostgreSQL, and the optional REPL service.
- Docker Compose publishing names and resource wiring.

It is not part of runtime business logic. It exists to make local development and deployment composition repeatable.

### Dependency Direction

Current dependency flow:

```mermaid
flowchart LR
    AppHost[Accord.AppHost] --> Web[Accord.Web]
    Web --> Bot[Accord.Bot]
    Web --> Services[Accord.Services]
    Web --> Domain[Accord.Domain]
    Bot --> Services
    Services --> Domain
```

```text
Accord.AppHost -> Accord.Web
Accord.Web -> Accord.Bot
Accord.Web -> Accord.Services
Accord.Web -> Accord.Domain
Accord.Bot -> Accord.Services
Accord.Services -> Accord.Domain
Accord.Domain -> external EF Core packages only
```

Rules:

- `Accord.Domain` does not reference application, bot, or web projects.
- `Accord.Services` references `Accord.Domain`, not `Accord.Bot`.
- `Accord.Bot` references `Accord.Services` for request contracts and application DTOs.
- Discord adapter types from `Accord.Bot` do not leak into `Accord.Services` or `Accord.Domain`.
- UI and hosting code in `Accord.Web` composes the system but should not own core bot workflows.

### Boundaries

Project boundaries are intentional and should not be crossed casually.

`Accord.Bot` boundary:

- Converts Remora gateway events and slash/prefix commands into application requests.
- Sends user feedback and Discord API calls.
- Handles Discord-specific concerns: embeds, modals, interaction responses, snowflake conversion, gateway intents, command attributes, Discord permissions, and Remora result types.
- Must not contain persistence-heavy business workflows when those workflows can live in `Accord.Services`.

`Accord.Services` boundary:

- Owns use cases and business decisions.
- Uses EF Core through `Accord.Domain`.
- Exposes workflows as request records.
- May define request contracts for Discord-side effects, but should not implement those effects with Remora.

`Accord.Domain` boundary:

- Owns persisted entities and EF Core context configuration.
- Must remain independent of the dispatcher, Remora, ASP.NET and hosting.

`Accord.Web` boundary:

- Owns host startup, DI composition, authentication, and web UI.
- Calls application workflows through `IDispatcher`.

### Cross-boundary communication

Inject `IDispatcher` from `Accord.Services.Messaging` to call workflows across project boundaries. Choose the contract based on what the caller needs.

| Contract | Handler | Call |
| --- | --- | --- |
| `IRequest<TResponse>` | `IRequestHandler<TRequest, TResponse>` | `var result = await dispatcher.Send(request, ct);` |
| `IRequest` | `IRequestHandler<TRequest>` | `await dispatcher.Send(request, ct);` |
| `INotification` | `INotificationHandler<TNotification>` | `await dispatcher.Publish(notification, ct);` |

Each request needs exactly one handler, even when it returns no value. Use a notification when zero or more subscribers can react to an event. `Publish` awaits subscribers sequentially in registration order. If a handler throws, the exception reaches the caller and later handlers do not run.

Mark each handler class with `[RegisterTransient]`. After AutoRegisterInject registers the handlers, `AddMessageRoutes` scans `Accord.Services` and `Accord.Bot` for concrete messages. Startup fails if a request has no handler or more than one. When adding a notification, check that its intended subscribers are registered because an empty subscriber list is valid.

Dispatch uses the concrete message type, even when a queue holds an `IRequest` or a handler publishes a variable typed as `INotification`. Nested calls share the current dependency injection scope. Forward the cancellation token to each call.

For example, when a member joins voice, the bot queues a request. Once the service saves a new session, it publishes a notification that the bot can use to post a voice log.

```mermaid
sequenceDiagram
    participant Discord
    participant Bot as Accord.Bot
    participant Queue as CoreEventQueue
    participant Worker as CoreEventQueueProcessor
    participant Dispatcher as IDispatcher
    participant Handler as StartVoiceSessionHandler
    participant DB as AccordContext

    Discord->>Bot: Voice state update
    Bot->>Queue: Queue StartVoiceSessionRequest
    Worker->>Queue: Dequeue
    Queue-->>Worker: IRequest
    Worker->>Dispatcher: Send EnsureUserExistsRequest
    Worker->>Dispatcher: Send StartVoiceSessionRequest
    Dispatcher->>Handler: Handle
    opt New session
        Handler->>DB: Save voice session
        Handler->>Dispatcher: Publish JoinedVoiceRequest
        Dispatcher->>Bot: Invoke JoinedVoiceHandler
        opt Voice logging enabled
            Bot->>Discord: Post voice log
        end
    end
```

### Event queues

Use `dispatcher.Send` directly when a command needs an immediate response. For background work, enqueue the request on the appropriate channel. Each hosted processor creates a scope per item and resolves `IDispatcher` within it.

The core, starboard and democratic downvoting processors send `EnsureUserExistsRequest` first for items implementing `IEnsureUserExistsRequest`. The spam processor dispatches each request directly. The AI analysis processor consumes a typed queue and uses the result of `Send`.

### Dependency Injection

Use AutoRegisterInject for application service registration.

Preferred attributes:

- `[RegisterScoped]` for the dispatcher and services that depend on the EF Core context or request scope.
- `[RegisterSingleton]` for shared infrastructure such as event queues.
- `[RegisterTransient]` for request and notification handlers. A class can handle several message types by implementing each corresponding handler interface.

Avoid manual DI registration unless framework integration requires it, such as Remora setup, hosted services, EF Core, authentication, HTTP clients, or UI services.

### C# Style And Conventions

General conventions:

- Nullable reference types are enabled.
- Package versions are centrally managed in `Directory.Packages.props`.
- Use modern C# where appropriate, including primary constructors.
- Prefer `var` when type is apparent or local type detail does not improve readability.
- Use built-in C# type keywords such as `string`, `int`, and `bool` instead of BCL aliases in normal code.
- Constants use all-uppercase naming with underscores when needed.
- Keep accessibility modifiers explicit for non-interface members.
- Use pattern matching and null propagation where they simplify code.

#### Messaging conventions

- Use `sealed record` types for requests, responses and notifications.
- Request names should describe the use case, usually ending in `Request`.
- Handlers should stay near their request type when practical.
- Use `IEnsureUserExistsRequest` for queued work that needs user preloading in the processors described [above](#event-queues).
- Use `ServiceResponse` or `ServiceResponse<T>` for workflows that can fail with user-facing validation messages.

#### Layering conventions

- New Discord commands belong in `Accord.Bot.CommandGroups`.
- New Discord gateway event handlers belong in `Accord.Bot.Responders`.
- New application workflows belong in `Accord.Services` under a feature folder.
- New persisted entities belong in `Accord.Domain.Model` and `AccordContext`.
- Database model changes require migrations, but migrations should be created intentionally by the developer rather than generated as part of unrelated work.

### Swapping Discord Libraries

Remora is an implementation detail of `Accord.Bot`.

To keep that true:

- Keep Remora types out of `Accord.Services` and `Accord.Domain`.
- Use plain DTOs, primitive Discord IDs, requests and notifications across boundaries.
- Put Discord API calls behind Bot-side handlers.
- Keep command/responder logic thin and delegate application decisions to Services.
- Avoid making Services depend on Discord command context, interaction context, embeds, modals, or Remora result types.

With those constraints, replacing Remora would mostly mean rewriting `Accord.Bot`: gateway setup, command registration, responders, command groups, helper adapters, and Discord API handlers. Core workflows, persistence, and most web hosting code should remain intact.

## Refreshing the diagnostics catalog

`/lookup` is backed by `src/Accord.Services/Diagnostics/diagnostics.json`, generated by the
`Accord.DiagnosticsHarvester` design-time tool. The tool is not part of the runtime build or the
Docker image. Regenerate the dataset when you bump the `Microsoft.CodeAnalysis.*` package versions
in `Directory.Packages.props`, or to add a new analyzer source:

```bash
dotnet run --project src/Accord.DiagnosticsHarvester
git add src/Accord.Services/Diagnostics/diagnostics.json
git commit -m "chore: refresh diagnostics catalog"
```

To add another analyzer family (e.g. StyleCop `SA####`, Roslynator `RCS####`): add the analyzer
package to `Directory.Packages.props`, add a matching `PackageReference` (with
`GeneratePathProperty="true" PrivateAssets="all" ExcludeAssets="analyzers"`) and a `<None ...>` copy
entry to `Accord.DiagnosticsHarvester.csproj`, then re-run the harvester.
