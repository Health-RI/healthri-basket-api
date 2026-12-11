namespace healthri_basket_api.Config;

public class OpenIdConfiguration
{
    public required string Authority { get; init; } 
    public required string Issuer { get; init; } 
    public required string Audience { get; init; }
    // Defaults to true. Set OPENID_REQUIRE_HTTPS_METADATA=false only for local development against an HTTP identity provider.
    public bool RequireHttpsMetadata { get; init; } = true;

    public static OpenIdConfiguration LoadFromEnv()
    {

        var authority = Environment.GetEnvironmentVariable("OPENID_AUTHORITY");
        var issuer = Environment.GetEnvironmentVariable("OPENID_ISSUER");
        var audience = Environment.GetEnvironmentVariable("OPENID_AUDIENCE");
        var requireHttpsRaw = Environment.GetEnvironmentVariable("OPENID_REQUIRE_HTTPS_METADATA");

        if (string.IsNullOrEmpty(authority) ||
            string.IsNullOrEmpty(issuer) ||
            string.IsNullOrEmpty(audience))
        {
            throw new InvalidOperationException("One or more required OpenID environment variables are missing.");
        }

        // Unset means secure (true). A set but unparsable value fails fast instead of silently weakening the check.
        var requireHttps = true;
        if (!string.IsNullOrWhiteSpace(requireHttpsRaw) && !bool.TryParse(requireHttpsRaw, out requireHttps))
        {
            throw new InvalidOperationException("OPENID_REQUIRE_HTTPS_METADATA must be 'true' or 'false'.");
        }

        return new OpenIdConfiguration
        {
            Authority = authority,
            Issuer = issuer,
            Audience = audience,
            RequireHttpsMetadata = requireHttps,
        };
    }
}
