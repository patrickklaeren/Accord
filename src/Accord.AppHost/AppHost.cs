var builder = DistributedApplication.CreateBuilder(args);

var postgresPassword = builder.AddParameter(
    name: "postgres-password",
    secret: true);

var sentryDsn = builder.AddParameter(
    name: "sentry-dsn",
    secret: false)
    .AsOptional();

var sentryEnvironment = builder.AddParameter(
    name: "sentry-environment",
    secret: false)
    .AsOptional();

var discordBotToken = builder.AddParameter(
    name: "discord-bot-token",
    secret: true)
    .WithDescription("Token for the Discord bot to run under, obtained from the [Discord Developer Portal](https://discord.com/developers/applications/)");

var discordClientId = builder.AddParameter(
    name: "discord-client-id",
    secret: false)
    .WithDescription("Discord Client ID used for Discord authentication for the frontend, obtained from the [Discord Developer Portal](https://discord.com/developers/applications/)");

var discordClientSecret = builder.AddParameter(
    name: "discord-client-secret",
    secret: true)
    .WithDescription("Discord Client Secret used for Discord authentication for the frontend, obtained from the [Discord Developer Portal](https://discord.com/developers/applications/)");

var discordGuildId = builder.AddParameter(
    name: "discord-guild-id",
    secret: false);

var discordCdnBaseUrl = builder.AddParameter(
    name: "discord-cdn-base-url",
    secret: false);

var modMailEnabled = builder.AddParameter("modmail-enabled");

var shlinkApiKey = builder.AddParameter(
    name: "shlink-api-key",
    secret: true)
    .AsOptional();

var appBaseUrl = builder.AddParameter(
    name: "app-base-url",
    secret: false);

var ollamaBaseUrl = builder.AddParameter(
    name: "ollama-base-url",
    secret: false)
    .AsOptional();

var ollamaModel = builder.AddParameter(
    name: "ollama-model",
    secret: false)
    .AsOptional();

builder
    .AddDockerComposeEnvironment("compose")
    .WithDashboard(false);

var postgres = builder
    .AddPostgres("postgres", password: postgresPassword)
    .WithImageTag("18.4")
    .WithDataVolume("accord-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin();

var accordDatabase = postgres.AddDatabase("accord");

var repl = builder
    .AddContainer("repl-app", "ghcr.io/discord-csharp/csharprepl", "latest")
    .WithEnvironment("ASPNETCORE_URLS", "http://+:31337")
    .WithHttpEndpoint(port: 31337, targetPort: 31337, name: "http");

var paste = builder
    .AddContainer("paste-app", "quxfoo/wastebin", "latest")
    .WithHttpEndpoint(port: 8088, targetPort: 8088, name: "http");

var app = builder
    .AddDotnetProject("app", "../Accord.Web/Accord.Web.csproj")
    .WithReference(accordDatabase)
    .WaitFor(accordDatabase)
    .WaitFor(paste)
    .WaitFor(repl)
    .WithEnvironment("Sentry__Dsn", sentryDsn)
    .WithEnvironment("Sentry__Environment", sentryEnvironment)
    .WithEnvironment("Discord__BotToken", discordBotToken)
    .WithEnvironment("Discord__ClientId", discordClientId)
    .WithEnvironment("Discord__ClientSecret", discordClientSecret)
    .WithEnvironment("Discord__GuildId", discordGuildId)
    .WithEnvironment("Discord__CdnBaseUrl", discordCdnBaseUrl)
    .WithEnvironment("Discord__ModMailEnabled", modMailEnabled)
    .WithEnvironment("AppBaseUrl", appBaseUrl)
    .WithEnvironment("ReplBaseUrl", repl.GetEndpoint("http"))
    .WithEnvironment("PasteBaseUrl", paste.GetEndpoint("http"))
    .WithEnvironment("Ollama__BaseUrl", ollamaBaseUrl)
    .WithEnvironment("Ollama__Model", ollamaModel)
    .PublishAsDockerComposeService((_, service) => service.Name = "app");

if (builder.ExecutionContext.IsPublishMode || !string.IsNullOrWhiteSpace(builder.Configuration["Parameters:shlink-api-key"]))
{
    var shlinkDatabase = postgres.AddDatabase("shlink");

    var shlink = builder
        .AddContainer("shlink-app", "ghcr.io/getshlink/shlink", "latest")
        .WithReference(shlinkDatabase)
        .WaitFor(shlinkDatabase)
        .WithEnvironment("DEFAULT_DOMAIN", "localhost:8089")
        .WithEnvironment("IS_HTTPS_ENABLED", "false")
        .WithEnvironment("DB_DRIVER", "postgres")
        .WithEnvironment("DB_NAME", shlinkDatabase.Resource.DatabaseName)
        .WithEnvironment("DB_PASSWORD", postgresPassword)
        .WithEnvironment("DB_USER", postgres.Resource.UserNameReference)
        .WithEnvironment("DB_PORT", postgres.Resource.Port)
        .WithEnvironment("DB_HOST", postgres.Resource.Host)
        .WithEnvironment("INITIAL_API_KEY", shlinkApiKey)
        .WithHttpEndpoint(port: 8089, targetPort: 8080, name: "http");

    app.WaitFor(shlink)
        .WithEnvironment("Shlink__BaseUrl", shlink.GetEndpoint("http"))
        .WithEnvironment("Shlink__ApiKey", shlinkApiKey);
}

builder.Build().Run();
