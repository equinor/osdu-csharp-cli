using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Equinor.OsduCsharpClient.Facade;
using Equinor.OsduCsharpClient.Facade.Auth;

namespace Equinor.OsduCli.Runtime;

/// <summary>
/// Signs in as an application with a client secret against any OpenID Connect provider, such
/// as the Keycloak of a community (CIMPL) OSDU instance.
/// </summary>
/// <remarks>
/// <para><c>msal_non_interactive</c> does the same against Entra ID only: MSAL validates the
/// authority as a Microsoft one, and Entra ID wants a single <c>/.default</c> scope. Here the
/// authority is the provider's issuer, for Keycloak <c>https://host/realms/name</c>; the token
/// endpoint is read from the issuer's discovery document, and the profile's scopes are sent as
/// they are.</para>
///
/// <para>The secret goes only over HTTPS, and only to the token endpoint of a discovery
/// document that names the profile's own authority as its issuer. It is sent the way the
/// provider says it accepts: in the form (<c>client_secret_post</c>) when it lists that,
/// otherwise in an Authorization header (<c>client_secret_basic</c>, OpenID Connect's
/// default).</para>
///
/// <para>Like <c>msal_non_interactive</c>, nothing is written to disk: a token is fetched once
/// per command and kept until shortly before it expires. A token whose lifetime the provider
/// does not give is not kept.</para>
/// </remarks>
internal sealed class OidcClientCredentialsTokenProvider(
    HttpClient http, string authority, string clientId, string secret, string scopes, TimeProvider? clock = null)
    : ITokenProvider
{
    /// <summary>How long before it expires a token is replaced, so none expires in flight.</summary>
    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(1);

    private const string Post = "client_secret_post";
    private const string Basic = "client_secret_basic";

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private (string Token, DateTimeOffset Expires)? _cached;

    /// <summary>The issuer tokens are asked from.</summary>
    internal string Authority => authority;

    internal static OidcClientCredentialsTokenProvider Create(OsduConfig config, string secret) =>
        new(new HttpClient { Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds) },
            config.Authority, config.ClientId, secret, config.Scopes);

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_cached is { } cached && _clock.GetUtcNow() < cached.Expires - Margin)
                return cached.Token;

            var (endpoint, methods) = await TokenEndpointAsync(cancellationToken);
            var form = new Dictionary<string, string> { ["grant_type"] = "client_credentials" };
            if (!string.IsNullOrWhiteSpace(scopes))
                form["scope"] = string.Join(' ', scopes.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (methods.Contains(Post))
            {
                form["client_id"] = clientId;
                form["client_secret"] = secret;
            }
            else
            {
                // RFC 6749 2.3.1: each part form-encoded before the two are joined.
                var pair = $"{Uri.EscapeDataString(clientId)}:{Uri.EscapeDataString(secret)}";
                request.Headers.Authorization = new AuthenticationHeaderValue(
                    "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(pair)));
            }
            request.Content = new FormUrlEncodedContent(form);

            using var response = await Send(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var json = Parse(body);

            if (!response.IsSuccessStatusCode)
                throw new SignInException($"Sign-in to {authority} as {clientId} failed: {Redact(Reason(json, response))}.");
            if (json is null
                || !json.RootElement.TryGetProperty("access_token", out var token)
                || token.ValueKind != JsonValueKind.String || token.GetString() is not { Length: > 0 } value)
                throw new SignInException($"{authority} answered the sign-in without an access token.");

            _cached = Lifetime(json.RootElement) is { } lifetime ? (value, _clock.GetUtcNow() + lifetime) : null;
            return value;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The token's lifetime, when the provider gives one as a number of seconds.</summary>
    private static TimeSpan? Lifetime(JsonElement root) =>
        root.TryGetProperty("expires_in", out var expires)
        && expires.ValueKind == JsonValueKind.Number && expires.TryGetInt64(out var seconds) && seconds > 0
            ? TimeSpan.FromSeconds(seconds)
            : null;

    /// <summary>
    /// The token endpoint the issuer's discovery document names, and the ways it accepts a
    /// client secret.
    /// </summary>
    private async Task<(Uri Endpoint, IReadOnlySet<string> Methods)> TokenEndpointAsync(CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(authority, UriKind.Absolute, out var issuer) || issuer.Scheme != Uri.UriSchemeHttps)
            throw new SignInException($"The authority must be the provider's issuer, an https URL, not '{authority}'.");

        var discovery = new Uri(authority.TrimEnd('/') + "/.well-known/openid-configuration");
        using var request = new HttpRequestMessage(HttpMethod.Get, discovery);
        using var response = await Send(request, cancellationToken);
        using var json = Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (!response.IsSuccessStatusCode
            || json is null
            || !json.RootElement.TryGetProperty("token_endpoint", out var endpoint)
            || endpoint.ValueKind != JsonValueKind.String
            || !Uri.TryCreate(endpoint.GetString(), UriKind.Absolute, out var uri))
        {
            throw new SignInException(
                $"{discovery} did not name a token endpoint (HTTP {(int)response.StatusCode}). The authority of an "
                + "oidc_client_credentials profile is the provider's issuer, for Keycloak https://<host>/realms/<realm>.");
        }

        // OpenID Connect Discovery 4.3: the issuer named must be the one asked.
        var named = json.RootElement.TryGetProperty("issuer", out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
        if (named is null || !string.Equals(named.TrimEnd('/'), authority.TrimEnd('/'), StringComparison.Ordinal))
            throw new SignInException($"{discovery} names the issuer '{named}', not the profile's authority {authority}.");

        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new SignInException($"{authority} names a token endpoint that is not https, {uri}; the client secret is not sent there.");

        IReadOnlySet<string> methods =
            json.RootElement.TryGetProperty("token_endpoint_auth_methods_supported", out var supported)
            && supported.ValueKind == JsonValueKind.Array
                ? supported.EnumerateArray()
                    .Where(method => method.ValueKind == JsonValueKind.String)
                    .Select(method => method.GetString()!)
                    .ToHashSet(StringComparer.Ordinal)
                : new HashSet<string> { Basic };
        if (!methods.Contains(Post) && !methods.Contains(Basic))
            throw new SignInException($"{authority} accepts neither {Basic} nor {Post}, the ways a client secret can be sent.");

        return (uri, methods);
    }

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var host = request.RequestUri?.GetLeftPart(UriPartial.Authority);
        try
        {
            return await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new SignInException($"Could not reach {host}: {exception.Message}", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The HttpClient's own timeout, not the caller giving up.
            throw new SignInException($"{host} did not answer within {http.Timeout.TotalSeconds:0} seconds.", exception);
        }
    }

    /// <summary>The body as a JSON object, or null when it is not one.</summary>
    private static JsonDocument? Parse(string body)
    {
        try
        {
            var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object)
                return json;
            json.Dispose();
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Text from the provider, with the secret taken out should it be repeated there.</summary>
    private string Redact(string text) =>
        secret.Length == 0 ? text : text.Replace(secret, "***", StringComparison.Ordinal);

    /// <summary>The provider's own words for a refusal: OAuth's error and its description.</summary>
    private static string Reason(JsonDocument? json, HttpResponseMessage response)
    {
        string? Text(string name) =>
            json is not null
            && json.RootElement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        var error = Text("error");
        var description = Text("error_description");
        return error is null
            ? $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}"
            : description is null ? error : $"{error} ({description})";
    }
}
