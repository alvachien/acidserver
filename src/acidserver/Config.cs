using Duende.IdentityServer.Models;
using static Duende.IdentityServer.IdentityServerConstants;

namespace IdentityServerAspNetIdentity;

public static class Config
{
    public static IEnumerable<IdentityResource> IdentityResources =>
        new IdentityResource[]
        {
            new IdentityResources.OpenId(),
            new IdentityResources.Profile(),
            new IdentityResources.Email(),
        };

    public static IEnumerable<ApiResource> ApiResources =>
        new ApiResource[]
        {
            new ApiResource("api.hih", "HIH API")
            {
                UserClaims = { "name" },
                Scopes = { "api.hih" }
            },
            new ApiResource("api.acgallery", "Gallery API")
            {
                UserClaims = { "name" },
                Scopes = { "api.acgallery" }
            },
            new ApiResource("api.knowledgebuilder", "Knowledge Builder API")
            {
                UserClaims = { "name" },
                Scopes = { "api.knowledgebuilder" }
            }
        };

    public static IEnumerable<ApiScope> ApiScopes =>
        new ApiScope[]
        {
            new ApiScope("api.hih", "HIH API"),
            new ApiScope("api.acgallery", "Gallery API"),
            new ApiScope("api.knowledgebuilder", "Knowledge Builder API")
        };

    private static List<string> ResolveCorsOrigins(ClientConfig client)
    {
        if (client.AllowedCorsOrigins.Length > 0)
        {
            return client.AllowedCorsOrigins.ToList();
        }

        // Cookie/Origin values never include a path, so derive scheme://host[:port].
        return client.RedirectUris
            .Concat(client.PostLogoutRedirectUris)
            .Select(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : null)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IEnumerable<Client> GetClients(IReadOnlyList<ClientConfig> configClients)
    {
        var clientMap = configClients.ToDictionary(c => c.ClientId);

        var achihui = clientMap["achihui.js"];
        var framemoment = clientMap["framemoment.js"];
        var kb = clientMap["knowledgebuilder.js"];

        return new Client[]
        {
            new Client
            {
                ClientName = "AC HIH App",
                ClientId = achihui.ClientId,
                AllowedGrantTypes = GrantTypes.Code,
                RequireClientSecret = false,
                RequirePkce = true,
                AccessTokenLifetime = 3600, // 3600 seconds
                IdentityTokenLifetime = 3600,
                AllowAccessTokensViaBrowser = true,
                AllowOfflineAccess = true, // For refresh token
                RequireConsent = false,
                RefreshTokenUsage = TokenUsage.OneTimeOnly,
                RedirectUris = achihui.RedirectUris.ToList(),
                PostLogoutRedirectUris = achihui.PostLogoutRedirectUris.ToList(),
                AllowedCorsOrigins = ResolveCorsOrigins(achihui),
                AllowedScopes = {
                    StandardScopes.OpenId,
                    StandardScopes.Profile,
                    StandardScopes.Email,
                    StandardScopes.OfflineAccess,
                    "api.hih"
                },
                AlwaysIncludeUserClaimsInIdToken = true
            },

            new Client
            {
                ClientName = "Frame Moment",
                ClientId = framemoment.ClientId,
                AllowedGrantTypes = GrantTypes.Code,
                RequireClientSecret = false,
                RequirePkce = true,
                AllowAccessTokensViaBrowser = true,
                AllowOfflineAccess = true, // For refresh token
                AlwaysIncludeUserClaimsInIdToken = true,
                RefreshTokenUsage = TokenUsage.OneTimeOnly,
                RequireConsent = false,
                RedirectUris = framemoment.RedirectUris.ToList(),
                PostLogoutRedirectUris = framemoment.PostLogoutRedirectUris.ToList(),
                AllowedCorsOrigins = ResolveCorsOrigins(framemoment),
                AllowedScopes = {
                    StandardScopes.OpenId,
                    StandardScopes.Profile,
                    StandardScopes.OfflineAccess,
                    StandardScopes.Email,
                    "api.acgallery"
                },
                AccessTokenLifetime = 3600,
                IdentityTokenLifetime = 3600
            },

            new Client
            {
                ClientName = "Knowledge Builder",
                ClientId = kb.ClientId,
                AllowedGrantTypes = GrantTypes.Code,
                RequireClientSecret = false,
                RequirePkce = true,
                AllowAccessTokensViaBrowser = true,
                AllowOfflineAccess = true, // For refresh token
                AlwaysIncludeUserClaimsInIdToken = true,
                RefreshTokenUsage = TokenUsage.OneTimeOnly,
                RequireConsent = false,
                RedirectUris = kb.RedirectUris.ToList(),
                PostLogoutRedirectUris = kb.PostLogoutRedirectUris.ToList(),
                AllowedCorsOrigins = ResolveCorsOrigins(kb),
                AllowedScopes = {
                    StandardScopes.OpenId,
                    StandardScopes.Profile,
                    StandardScopes.Email,
                    StandardScopes.OfflineAccess,
                    "api.knowledgebuilder"
                },
                AccessTokenLifetime = 3600,
                IdentityTokenLifetime = 3600
            }
        };
    }
}
