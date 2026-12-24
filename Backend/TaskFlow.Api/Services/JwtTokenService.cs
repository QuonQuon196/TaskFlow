using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Api.Common;
using TaskFlow.Api.Entities;
using TaskFlow.Api.Services.Interfaces;

namespace TaskFlow.Api.Services;

public class JwtTokenService(IConfiguration config, AppClock clock) : IJwtTokenService
{
    public (string Token, DateTime ExpiresAt) Create(User user)
    {
        var expiresAt = clock.UtcNow.AddMinutes(config.GetValue("Jwt:ExpiresMinutes", 120));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: clock.UtcNow,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
