using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TaskFlow.Api.Common;

namespace TaskFlow.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw AppException.Unauthorized("Phiên đăng nhập không hợp lệ.");
}
