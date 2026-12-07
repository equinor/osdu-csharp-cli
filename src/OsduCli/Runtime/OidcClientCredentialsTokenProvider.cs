using System.Net.Http.Headers;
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
/// <para>Like <c>msal_non_interactive</c>, nothing is written to disk: a token is fetched once
/// per command and kept until shortly before it expires.</para>
/// </remarks>
internal sealed class OidcClientCredentialsTokenProvider(
    HttpClient http, string authority, string clientId, string secret, string scopes, TimeProvider? clock = null)
    : ITokenProvider
{
    /// <summary>How long before it expires a token is replaced, so none expires in flight.</summary>
    private static readonly TimeSpan Margin = TimeSpan.FromMinutes(1);

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _token;
    private DateTimeOffset _expires;

    /// <summary>The issuer tokens are asked from.</summary>
    internal string Authority => authority;

    internal static OidcClientCredentialsTokenProvider Create(OsduConfig config, string secret) =>
        new(new HttpClient { Timeout = TimeSpan.FromSeconds(config.TimeoutSeconds) },
            config.Authority, config.ClientId, secret, config.Scopes);

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        if (Current() is { } current)
            return current;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (Current() is { } refreshed)
                return refreshed;

            var endpoint = await TokenEndpointAsync(cancellationToken);
            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = clientId,
                ["client_secret"] = secret,
            };
            if (!string.IsNullOrWhiteSpace(scopes))
                form["scope"] = string.Join(' ', scopes.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new FormUrlEncodedContent(form) };
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await Send(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var json = Parse(body);

            if (!response.IsSuccessStatusCode)
                throw new SignInException($"Sign-in to {authority} as {clientId} failed: {Reason(json, response)}.");
            if (json?.RootElement.TryGetProperty("access_token", out var token) != true
                || token.ValueKind != JsonValueKind.String || token.GetString() is not { Length: > 0 } value)
                throw new SignInException($"{authority} answered the sign-in without an access token.");

            var lifetime = json.RootElement.TryGetProperty("expires_in", out var expires) && expires.TryGetInt32(out var seconds)
                ? TimeSpan.FromSeconds(seconds)
                : TimeSpan.FromMinutes(5);
            _token = value;
            _expires = _clock.GetUtcNow() + lifetime;
            return value;
        }
        finally
        {
            _gate.Release();
        }
    }

    private string? Current() =>
        _token is not null && _clock.GetUtcNow() < _expires - Margin ? _token : null;

    /// <summary>The token endpoint the issuer's discovery document names.</summary>
    private async Task<Uri> TokenEndpointAsync(CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(authority, UriKind.Absolute, out var issuer) || issuer.Scheme is not ("https" or "http"))
            throw new SignInException($"The authority must be the provider's issuer URL, not '{authority}'.");

        var discovery = new Uri(authority.TrimEnd('/') + "/.well-known/openid-configuration");
        using var response = await Send(new HttpRequestMessage(HttpMethod.Get, discovery), cancellationToken);
        var json = Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (!response.IsSuccessStatusCode
            || json?.RootElement.TryGetProperty("token_endpoint", out var endpoint) != true
            || !Uri.TryCreate(endpoint.GetString(), UriKind.Absolute, out var uri))
        {
            throw new SignInException(
                $"{discovery} did not name a token endpoint (HTTP {(int)response.StatusCode}). The authority of an "
                + "oidc_client_credentials profile is the provider's issuer, for Keycloak https://<host>/realms/<realm>.");
        }
        return uri;
    }

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new SignInException($"Could not reach {request.RequestUri?.GetLeftPart(UriPartial.Authority)}: {exception.Message}", exception);
        }
    }

    private static JsonDocument? Parse(string body)
    {
        try
        {
            return JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The provider's own words for a refusal: OAuth's error and its description.</summary>
    private static string Reason(JsonDocument? json, HttpResponseMessage response)
    {
        string? Text(string name) =>
            json?.RootElement.ValueKind == JsonValueKind.Object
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
