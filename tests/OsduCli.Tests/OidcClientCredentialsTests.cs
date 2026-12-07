using System.CommandLine;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Equinor.OsduCli.Commands;
using Equinor.OsduCli.Runtime;
using Equinor.OsduCsharpClient.Facade;
using Xunit;

namespace OsduCli.Tests;

/// <summary>
/// Profiles that sign in as an application against an OpenID Connect provider other than
/// Entra ID, such as the Keycloak of a community (CIMPL) OSDU instance.
/// </summary>
[Collection(nameof(EnvironmentCollection))]
public class OidcClientCredentialsTests : ConfigTestDirectories
{
    private const string Secret = "kc~secret.value";
    private const string Issuer = "https://keycloak.example.org/realms/osdu";

    private static readonly ProfileSettings Nothing = ProfileSettings.Empty;

    private static ProfileSettings Keycloak => Nothing with
    {
        Server = "https://osdu.example.org", DataPartitionId = "osdu", Authority = Issuer,
        ClientId = "datafier", Scopes = "openid profile email", AuthenticationMode = "oidc_client_credentials",
    };

    private static ConfigCommand.AddOutcome Add(
        string name, ProfileSettings given, Func<string, string?>? askSecret = null, string? from = null) =>
        ConfigCommand.Add(new ConfigCommand.AddRequest(name, given, from, false), ask: null, askSecret);

    private JsonObject Written(string name) =>
        (JsonObject)JsonNode.Parse(File.ReadAllText(Path.Combine(Native, name + ".json")))!["Osdu"]!;

    private static ParseResult Parse(params string[] args)
    {
        var root = new RootCommand("osducs");
        GlobalOptions.AddTo(root);
        return root.Parse(args);
    }

    // ---- profiles -----------------------------------------------------------------------

    [Theory]
    [InlineData("oidc_client_credentials")]
    [InlineData(" OIDC_Client_Credentials ")]
    public void TheModeIsRead(string mode)
    {
        WritePythonProfile("cimpl", extra: $"authentication_mode = {mode}");

        CliConfig.LoadWithSignIn("cimpl", out var signIn);

        Assert.Equal(nameof(SignInMethod.OidcClientCredentials), signIn.Method.ToString());
    }

    [Fact]
    public void AddKeepsTheScopesAndAsksForTheSecret()
    {
        var outcome = Add("cimpl", Keycloak, askSecret: _ => Secret);

        Assert.Equal("oidc_client_credentials", Written("cimpl")["AuthenticationMode"]!.GetValue<string>());
        // Entra ID's one /.default rule is not applied to another provider.
        Assert.Equal("openid profile email", Written("cimpl")["Scopes"]!.GetValue<string>());
        Assert.Equal(Issuer, Written("cimpl")["Authority"]!.GetValue<string>());
        Assert.Equal(Secret, Written("cimpl")["ClientSecret"]!.GetValue<string>());
        Assert.Empty(outcome.DroppedScopes);
    }

    [Fact]
    public void AddRefusesUser()
    {
        var exception = Assert.Throws<OsduException>(() => Add("cimpl", Keycloak with { User = "someone@example.org" }));

        Assert.Contains("--user does not apply to oidc_client_credentials", exception.Message);
    }

    [Fact]
    public void ACopyKeepsTheSecretForTheSameIssuer()
    {
        Add("cimpl", Keycloak, askSecret: _ => Secret);

        Add("copy", Nothing with { Server = "https://other.example.org" }, askSecret: _ => "asked", from: "cimpl");

        Assert.Equal(Secret, Written("copy")["ClientSecret"]!.GetValue<string>());
    }

    [Fact]
    public void ACopyForAnotherIssuerAsksForTheSecret()
    {
        Add("cimpl", Keycloak, askSecret: _ => Secret);

        Add("copy", Nothing with { Authority = "https://other.example.org/realms/osdu" }, askSecret: _ => "asked", from: "cimpl");

        Assert.Equal("asked", Written("copy")["ClientSecret"]!.GetValue<string>());
    }

    [Fact]
    public void AProfileSignsInWithoutABrowserOrAnAccount()
    {
        Add("cimpl", Keycloak, askSecret: _ => Secret);

        using var context = CliContext.Create(Parse("-c", "cimpl"));

        Assert.Null(context.Msal);
        Assert.Null(context.Username);
    }

    [Fact]
    public void AMissingSecretNamesTheMode()
    {
        Add("cimpl", Keycloak, askSecret: _ => null);

        var exception = Assert.Throws<OsduException>(() => CliContext.Create(Parse("-c", "cimpl")));

        Assert.Contains("oidc_client_credentials", exception.Message);
        Assert.Contains("OSDU_CLIENT_SECRET", exception.Message);
    }

    // ---- the token provider -------------------------------------------------------------

    private sealed class Provider : HttpMessageHandler
    {
        public List<(HttpMethod Method, string Url, string? Body)> Requests { get; } = [];
        public HttpStatusCode TokenStatus { get; init; } = HttpStatusCode.OK;
        public string TokenBody { get; init; } = """{"access_token":"tok-1","expires_in":3600,"token_type":"Bearer"}""";
        public HttpStatusCode DiscoveryStatus { get; init; } = HttpStatusCode.OK;
        public string DiscoveryBody { get; init; } =
            $$"""{"issuer":"{{Issuer}}","token_endpoint":"{{Issuer}}/protocol/openid-connect/token","token_endpoint_auth_methods_supported":["client_secret_basic","client_secret_post"]}""";
        public Func<Task>? BeforeAnswer { get; init; }
        public List<HttpRequestMessage> Sent { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!.ToString(), body));
            Sent.Add(request);
            if (BeforeAnswer is not null)
                await BeforeAnswer();
            if (request.RequestUri!.AbsolutePath.EndsWith("/.well-known/openid-configuration", StringComparison.Ordinal))
                return Json(DiscoveryStatus, DiscoveryBody);
            return Json(TokenStatus, TokenBody);
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
            new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }

    private static OidcClientCredentialsTokenProvider Create(
        Provider provider, TimeProvider? clock = null, string authority = Issuer + "/", TimeSpan? timeout = null) =>
        new(new HttpClient(provider) { Timeout = timeout ?? TimeSpan.FromSeconds(100) },
            authority, "datafier", Secret, "openid  profile", clock);

    private static string Discovery(string issuer, string endpoint, string? methods = null) =>
        $$"""{"issuer":"{{issuer}}","token_endpoint":"{{endpoint}}"{{(methods is null ? "" : $",\"token_endpoint_auth_methods_supported\":{methods}")}}}""";

    [Fact]
    public async Task ATokenIsAskedForFromTheEndpointTheIssuerNames()
    {
        var provider = new Provider();

        var token = await Create(provider).GetTokenAsync();

        Assert.Equal("tok-1", token);
        Assert.Equal($"{Issuer}/.well-known/openid-configuration", provider.Requests[0].Url);
        var (method, url, body) = provider.Requests[1];
        Assert.Equal(HttpMethod.Post, method);
        Assert.Equal($"{Issuer}/protocol/openid-connect/token", url);
        Assert.Contains("grant_type=client_credentials", body);
        Assert.Contains("client_id=datafier", body);
        Assert.Contains("scope=openid+profile", body);
    }

    [Fact]
    public async Task ATokenIsKeptUntilShortlyBeforeItExpires()
    {
        var provider = new Provider();
        var clock = new Clock(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var tokens = Create(provider, clock);

        await tokens.GetTokenAsync();
        clock.Advance(TimeSpan.FromMinutes(58));
        await tokens.GetTokenAsync();
        Assert.Equal(2, provider.Requests.Count);

        clock.Advance(TimeSpan.FromMinutes(1.5));
        await tokens.GetTokenAsync();
        Assert.Equal(4, provider.Requests.Count);
    }

    [Fact]
    public async Task ARefusalGivesTheProvidersReasonAndNotTheSecret()
    {
        var provider = new Provider
        {
            TokenStatus = HttpStatusCode.Unauthorized,
            TokenBody = """{"error":"unauthorized_client","error_description":"Invalid client or Invalid client credentials"}""",
        };

        var exception = await Assert.ThrowsAsync<SignInException>(() => Create(provider).GetTokenAsync());

        Assert.Contains("unauthorized_client (Invalid client or Invalid client credentials)", exception.Message);
        Assert.Contains("datafier", exception.Message);
        Assert.DoesNotContain(Secret, exception.Message);
    }

    [Fact]
    public async Task AnAuthorityWithoutDiscoverySaysWhatAnIssuerLooksLike()
    {
        var provider = new Provider { DiscoveryStatus = HttpStatusCode.NotFound };

        var exception = await Assert.ThrowsAsync<SignInException>(() => Create(provider).GetTokenAsync());

        Assert.Contains("/realms/<realm>", exception.Message);
    }

    [Fact]
    public async Task AnEchoedSecretIsTakenOutOfTheReason()
    {
        var provider = new Provider
        {
            TokenStatus = HttpStatusCode.BadRequest,
            TokenBody = $$"""{"error":"invalid_client","error_description":"Invalid secret {{Secret}}"}""",
        };

        var exception = await Assert.ThrowsAsync<SignInException>(() => Create(provider).GetTokenAsync());

        Assert.Contains("Invalid secret ***", exception.Message);
        Assert.DoesNotContain(Secret, exception.Message);
    }

    [Fact]
    public async Task AnHttpAuthorityIsRefusedBeforeAnythingIsSent()
    {
        var provider = new Provider();

        await Assert.ThrowsAsync<SignInException>(() => Create(provider, authority: "http://keycloak.example.org/realms/osdu").GetTokenAsync());

        Assert.Empty(provider.Requests);
    }

    [Fact]
    public async Task AnHttpTokenEndpointIsNotSentTheSecret()
    {
        var provider = new Provider { DiscoveryBody = Discovery(Issuer, "http://keycloak.example.org/token") };

        var exception = await Assert.ThrowsAsync<SignInException>(() => Create(provider).GetTokenAsync());

        Assert.Contains("not https", exception.Message);
        Assert.Single(provider.Requests);
    }

    [Fact]
    public async Task AnotherIssuersDiscoveryIsNotSentTheSecret()
    {
        var provider = new Provider { DiscoveryBody = Discovery("https://keycloak.example.org/realms/other", $"{Issuer}/token") };

        var exception = await Assert.ThrowsAsync<SignInException>(() => Create(provider).GetTokenAsync());

        Assert.Contains("realms/other", exception.Message);
        Assert.Single(provider.Requests);
    }

    [Fact]
    public async Task WithoutAdvertisedMethodsTheSecretGoesInABasicHeader()
    {
        var provider = new Provider { DiscoveryBody = Discovery(Issuer, $"{Issuer}/token") };

        await Create(provider).GetTokenAsync();

        var request = provider.Sent[1];
        Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
        var pair = Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization.Parameter!));
        Assert.Equal($"datafier:{Uri.EscapeDataString(Secret)}", pair);
        Assert.DoesNotContain("client_secret", provider.Requests[1].Body);
    }

    [Fact]
    public async Task AProviderListingPostGetsTheSecretInTheForm()
    {
        var provider = new Provider();

        await Create(provider).GetTokenAsync();

        Assert.Null(provider.Sent[1].Headers.Authorization);
        Assert.Contains("client_secret=", provider.Requests[1].Body);
    }

    [Theory]
    [InlineData("""{"access_token":"tok-1","token_type":"Bearer"}""")]
    [InlineData("""{"access_token":"tok-1","expires_in":"3600"}""")]
    [InlineData("""{"access_token":"tok-1","expires_in":null}""")]
    public async Task ATokenWithoutALifetimeIsNotKept(string body)
    {
        var provider = new Provider { TokenBody = body };
        var tokens = Create(provider);

        await tokens.GetTokenAsync();
        await tokens.GetTokenAsync();

        Assert.Equal(4, provider.Requests.Count);
    }

    [Fact]
    public async Task ATimeoutIsASignInFailure()
    {
        var provider = new Provider { BeforeAnswer = () => Task.Delay(TimeSpan.FromSeconds(5)) };

        var exception = await Assert.ThrowsAsync<SignInException>(
            () => Create(provider, timeout: TimeSpan.FromMilliseconds(50)).GetTokenAsync());

        Assert.Contains("did not answer", exception.Message);
    }

    [Fact]
    public async Task TheCallerGivingUpIsNotASignInFailure()
    {
        using var cancel = new CancellationTokenSource();
        var provider = new Provider { BeforeAnswer = () => { cancel.Cancel(); return Task.Delay(TimeSpan.FromSeconds(5), cancel.Token); } };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(provider).GetTokenAsync(cancel.Token));
    }

    [Fact]
    public async Task ADiscoveryThatIsNotAnObjectSaysWhatAnIssuerLooksLike()
    {
        var provider = new Provider { DiscoveryBody = "[]" };

        var exception = await Assert.ThrowsAsync<SignInException>(() => Create(provider).GetTokenAsync());

        Assert.Contains("/realms/<realm>", exception.Message);
    }

    [Fact]
    public async Task ConcurrentCallersShareOneToken()
    {
        var provider = new Provider { BeforeAnswer = () => Task.Delay(20) };
        var tokens = Create(provider);

        var all = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => tokens.GetTokenAsync()));

        Assert.All(all, token => Assert.Equal("tok-1", token));
        Assert.Equal(2, provider.Requests.Count);
    }
}
