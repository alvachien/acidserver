namespace IdentityServerAspNetIdentity;

public class ClientConfig
{
    public string ClientName { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string[] RedirectUris { get; set; } = [];
    public string[] PostLogoutRedirectUris { get; set; } = [];

    /// <summary>
    /// Browser CORS origins for this client (scheme://host[:port] only, no path).
    /// When empty, origins are derived from RedirectUris / PostLogoutRedirectUris.
    /// </summary>
    public string[] AllowedCorsOrigins { get; set; } = [];
}

public class AcidServerConfig
{
    public ClientConfig[] Clients { get; set; } = [];
    public string[] AllowedCorsOrigins { get; set; } = [];

    /// <summary>
    /// This server's own externally visible base URL (dev: https://localhost:7228;
    /// prod: https://www.alvachien.com/idserver). Used by the JWT validation of the
    /// small authenticated APIs this host serves (e.g. /api/users/search), where
    /// deriving the issuer from request state behind the reverse proxy is fragile.
    /// </summary>
    public string SelfAuthority { get; set; } = "https://localhost:7228";
}
