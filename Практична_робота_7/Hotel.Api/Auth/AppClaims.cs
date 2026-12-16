using Microsoft.IdentityModel.JsonWebTokens;

namespace Hotel.Api.Auth;

public static class AppClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Email = JwtRegisteredClaimNames.Email;
    public const string Role = "role";
}
