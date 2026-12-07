using System.CommandLine;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Serialization.Json;
using Microsoft.Extensions.Logging;
using Equinor.OsduCsharpClient.Facade;
using Equinor.OsduCsharpClient.Facade.Auth;
using Equinor.OsduCsharpClient.Msal;

namespace Equinor.OsduCli.Runtime;

/// <summary>
/// Per-invocation state handed to every generated command action: authenticated service
/// clients and a configured <see cref="OutputWriter"/>.
/// </summary>
public sealed class CliContext : IDisposable
{
    public ServiceClients Client { get; }
    public OutputWriter Output { get; }

    /// <summary>The configuration this invocation resolved, for commands that report it.</summary>
    public OsduConfig Config { get; }

    /// <summary>
    /// The interactive MSAL provider, for commands that report on sign-in state. Null when the
    /// profile signs in some other way, and its cache of accounts is not what is used.
    /// </summary>
    public MsalInteractiveTokenProvider? Msal { get; }

    /// <summary>
    /// The Azure provider, for commands that report who it signs in as. Null unless the
    /// profile signs in through Azure.
    /// </summary>
    internal AzureTokenProvider? Azure { get; }

    /// <summary>
    /// The account this invocation will authenticate as, from <c>--user</c> or the profile's
    /// <c>user</c>, or null when neither said or the profile signs in as an application. For a
    /// profile signing in through Azure it is the account expected, which is checked rather
    /// than chosen.
    /// Resolved once here so that commands reporting on it cannot disagree with the provider
    /// actually doing the work.
    /// </summary>
    public string? Username { get; }

    private CliContext(
        OsduClient client, OutputWriter output, OsduConfig config,
        MsalInteractiveTokenProvider? msal, string? username, AzureTokenProvider? azure = null)
    {
        Client = new ServiceClients(client);
        Output = output;
        Config = config;
        Msal = msal;
        Username = username;
        Azure = azure;
    }

    /// <summary>
    /// Builds the context from the parsed command line. Kiota's serializer registry is
    /// process-global and is normally populated as a side effect of constructing a service
    /// client; we register up front so <see cref="OsduJson"/> works even for commands that
    /// deserialise a request body before touching a client.
    /// </summary>
    /// <param name="parseResult">The parsed command line.</param>
    /// <param name="hideBodiesBecause">
    /// Why request and response bodies are left out of <c>--debug</c>'s log, or null to log them.
    /// The client logs a body as it is, after reading the whole of it into memory: a secret goes
    /// to the log, and a file of curves into memory, however large.
    /// </param>
    public static CliContext Create(ParseResult parseResult, string? hideBodiesBecause = null)
    {
        ApiClientBuilder.RegisterDefaultSerializer<JsonSerializationWriterFactory>();
        ApiClientBuilder.RegisterDefaultDeserializer<JsonParseNodeFactory>();
        TextBodyParseNodeFactory.Register();

        var config = CliConfig.LoadWithSignIn(parseResult.GetValue(GlobalOptions.Config), out var signIn);

        // An explicit --user beats the profile's default, which beats no opinion at all.
        // Normalised through the same helper the profile value goes through, so a blank or
        // padded flag cannot mean something different from a blank or padded config entry.
        var requestedUser = CliConfig.NormaliseUsername(parseResult.GetValue(GlobalOptions.User));
        var username = requestedUser ?? signIn.User;

        var format = string.Equals(parseResult.GetValue(GlobalOptions.Output), "json",
            StringComparison.OrdinalIgnoreCase)
            ? OutputFormat.Json
            : OutputFormat.Table;

        // --debug turns on the client's own request/response logging. Exploratory testing
        // against a live service is mostly a question of "what did we actually send", and
        // without this the answer is a status code and nothing else.
        var loggerFactory = Logging(parseResult.GetValue(GlobalOptions.Debug), hideBodiesBecause);

        if (signIn.Method == SignInMethod.ClientCredentials)
        {
            return new CliContext(
                new OsduClient(config, ClientCredentials(config, signIn, requestedUser, loggerFactory), loggerFactory),
                new OutputWriter(format, Console.Out),
                config,
                msal: null,
                username: null);
        }

        if (signIn.Method == SignInMethod.OidcClientCredentials)
        {
            var secret = ApplicationSecret(config, signIn, requestedUser);
            return new CliContext(
                new OsduClient(config, OidcClientCredentialsTokenProvider.Create(config, secret), loggerFactory),
                new OutputWriter(format, Console.Out),
                config,
                msal: null,
                username: null);
        }

        if (signIn.Method == SignInMethod.Azure)
        {
            // The account is chosen in Azure, so --user and the profile's `user` cannot choose
            // it; they say which one is expected, and a command signed in as anyone else is
            // refused. OSDU_USER is not consulted: see SignInSettings.ProfileUser.
            var expected = requestedUser is not null
                ? new AzureTokenProvider.ExpectedAccount(requestedUser, FromFlag: true)
                : signIn.ProfileUser is { } profileUser
                    ? new AzureTokenProvider.ExpectedAccount(profileUser, FromFlag: false)
                    : null;
            var azure = AzureTokenProvider.Create(config, expected);
            return new CliContext(
                new OsduClient(config, azure, loggerFactory),
                new OutputWriter(format, Console.Out),
                config,
                msal: null,
                username: expected?.User,
                azure);
        }

        if (signIn.Method == SignInMethod.Unsupported)
            throw new OsduException(AuthenticationModes.UnsupportedMessage(signIn.Mode));

        // Client 2.0.0 made the core package authentication-agnostic: it no longer bundles
        // MSAL, and `OsduClient` no longer falls back to interactive sign-in. Choosing a
        // provider is now the consumer's job, and for a CLI driven by a person at a terminal
        // the answer is interactive — the same behaviour the old default gave, now stated
        // rather than inherited. The provider keeps its own OS-encrypted token cache under
        // ~/.osdu, so sign-in still survives between invocations.
        var msal = new MsalInteractiveTokenProvider(config, loggerFactory: loggerFactory)
        {
            Username = username,
        };

        return new CliContext(
            new OsduClient(config, new AccountScopedTokenProvider(msal, msal.GetCachedUsernamesAsync, username), loggerFactory),
            new OutputWriter(format, Console.Out),
            config,
            msal,
            username);
    }

    /// <summary>
    /// Signs in as the application, with the client secret, as the Python CLI's
    /// <c>msal_non_interactive</c> does.
    /// </summary>
    /// <remarks>
    /// <para>No browser and no account: the token is the application's own. Nothing is cached
    /// on disk either, as in the Python CLI; a token is fetched once per command.</para>
    ///
    /// <para><c>--user</c> is refused rather than ignored, since whoever passed it expects to
    /// act as that account and would not. A <c>user</c> in the profile or the environment is
    /// only a default, so it is passed over: refusing it would break a pipeline for an
    /// <c>OSDU_USER</c> exported for some other profile.</para>
    /// </remarks>
    internal static MsalClientCredentialsTokenProvider ClientCredentials(
        OsduConfig config, SignInSettings signIn, string? requestedUser, ILoggerFactory? loggerFactory) =>
        new(config, ApplicationSecret(config, signIn, requestedUser), loggerFactory);

    /// <summary>
    /// The client secret of a profile that signs in as an application, refusing <c>--user</c>
    /// and a profile without a secret.
    /// </summary>
    internal static string ApplicationSecret(OsduConfig config, SignInSettings signIn, string? requestedUser)
    {
        var mode = AuthenticationModes.Name(signIn.Method);
        if (requestedUser is not null)
        {
            throw new OsduException(
                $"--user does not apply: this profile signs in as the application {config.ClientId} "
                + $"with a client secret ({mode}), not as an account.");
        }

        if (signIn.Secret is null)
        {
            throw new OsduException(
                $"This profile signs in with a client secret ({mode}), "
                + "but none is set. Set OSDU_CLIENT_SECRET, or ClientSecret in the profile "
                + "(client_secret in a Python CLI profile).");
        }

        return signIn.Secret.Value;
    }

    /// <summary>
    /// The client's logging for <c>--debug</c>, or none without it: every request and response,
    /// and their bodies unless there is a reason not to, which it then says.
    /// </summary>
    internal static ILoggerFactory? Logging(bool debug, string? hideBodiesBecause, TextWriter? note = null)
    {
        if (!debug)
            return null;
        var hideBodies = hideBodiesBecause is not null;
        if (hideBodies)
            (note ?? Console.Error).WriteLine($"--debug leaves out request and response bodies here: {hideBodiesBecause}.");
        return LoggerFactory.Create(builder =>
        {
            builder.AddFilter("Equinor.OsduCsharpClient", LogLevel.Debug)
                .AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
            if (hideBodies)
                builder.AddFilter(BodyLog, LogLevel.None);
        });
    }

    /// <summary>The client's logger for request and response bodies, which it does not redact.</summary>
    internal const string BodyLog = "Equinor.OsduCsharpClient.Body";

    /// <summary>Reads and returns the contents of a JSON file passed via a command option.</summary>
    /// <exception cref="JsonException">
    /// When the file is not JSON, which <see cref="CliRunner"/> reports with where it went wrong.
    /// Checked here because the client's JSON reader cannot tell a file from a response: it takes
    /// a body that does not parse for a service's answer, and says the service sent text.
    /// </exception>
    public static async Task<string> ReadBodyFileAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            throw new OsduException($"File not found: {path}");
        var json = await File.ReadAllTextAsync(path, cancellationToken);
        using (JsonDocument.Parse(json))
            return json;
    }

    /// <summary>
    /// Wraps a bare JSON object in an array. Several OSDU create endpoints take a list of
    /// records, but users overwhelmingly hand the CLI a single record file — the Python CLI
    /// does the same wrap in <c>wellbore add</c>.
    /// </summary>
    public static string WrapAsArray(string json)
    {
        var trimmed = json.TrimStart();
        return trimmed.StartsWith('[') ? json : $"[{json}]";
    }

    public void Dispose() => Client.Dispose();

    /// <summary>
    /// Returns the named child object of <paramref name="parent"/>, creating it on first use.
    /// </summary>
    /// <remarks>
    /// Lets a body assembled from flags carry nested objects — Search's <c>sort</c> holds
    /// parallel <c>field</c> and <c>order</c> arrays. Created on demand so a request that
    /// sets none of a group's flags does not send an empty <c>"sort":{}</c>, which some OSDU
    /// services treat as a value rather than an omission.
    /// </remarks>
    public static JsonObject Child(JsonObject parent, string name) =>
        (JsonObject)(parent[name] ??= new JsonObject());
}
