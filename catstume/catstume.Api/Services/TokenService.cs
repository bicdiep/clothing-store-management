using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using catstume.Api.Data;
using Microsoft.IdentityModel.Tokens;

namespace catstume.Api.Services
{
    public interface ITokenService
    {
        (string Token, int ExpiresInSeconds) GenerateToken(UserRecord user);
    }

    public class TokenService : ITokenService
    {
        public const string DefaultSecretKey = "CatstumeSuperSecretKeyForJwtSigning2026!MustBeAtLeast32Chars";
        public const string DefaultIssuer = "CatstumeApi";
        public const string DefaultAudience = "CatstumeClient";
        public const int DefaultExpireMinutes = 480;

        public (string Token, int ExpiresInSeconds) GenerateToken(UserRecord user)
        {
            string secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY") ?? DefaultSecretKey;
            string issuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? DefaultIssuer;
            string audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? DefaultAudience;
            string expireMinutesStr = Environment.GetEnvironmentVariable("JWT_EXPIRE_MINUTES") ?? DefaultExpireMinutes.ToString();
            int expireMinutes = int.TryParse(expireMinutesStr, out int m) ? m : DefaultExpireMinutes;

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim("full_name", user.FullName)
            };

            var now = DateTime.UtcNow;
            var expires = now.AddMinutes(expireMinutes);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expires,
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = credentials
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            string jwtString = tokenHandler.WriteToken(token);

            int expiresInSeconds = (int)(expires - now).TotalSeconds;
            return (jwtString, expiresInSeconds);
        }
    }
}
