using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MyEcom.Application.Interfaces;
using MyEcom.Domain.Entities;

namespace MyEcom.Infrastructure.Services
{
    public class JwtService : IJwtService
    {
        private readonly IConfiguration _config;

        public JwtService(IConfiguration config)
        {
            _config = config;
        }

        public string GenerateAccessToken(User user)
        {
            try
            {
                var jwtKey = _config["Jwt:Secret"]
                             ?? throw new InvalidOperationException("JWT Secret is missing from configuration");
                var jwtIssuer = _config["Jwt:Issuer"]
                                ?? throw new InvalidOperationException("JWT Issuer is missing from configuration");
                var jwtAudience = _config["Jwt:Audience"]
                                  ?? throw new InvalidOperationException("JWT Audience is missing from configuration");

                Console.WriteLine($"JWT Service - Generating token for user: {user.UserName}");

                // Validate key length
                if (jwtKey.Length < 16)
                {
                    throw new ArgumentException("JWT Secret must be at least 16 characters long");
                }

                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var claims = new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                    new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName),
                    new Claim(JwtRegisteredClaimNames.Email, user.Email),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.UserName)
                };

                var now = DateTime.UtcNow;
                var token = new JwtSecurityToken(
                    issuer: jwtIssuer,
                    audience: jwtAudience,
                    claims: claims,
                    notBefore: now,
                    expires: now.AddMinutes(30),
                    signingCredentials: creds
                );

                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.WriteToken(token);

                // Debug information
                Console.WriteLine($"Token generated successfully:");
                Console.WriteLine($"- Length: {jwtToken.Length} characters");
                Console.WriteLine($"- Has correct format: {jwtToken.Contains('.')}");
                Console.WriteLine($"- Issued at: {now}");
                Console.WriteLine($"- Expires at: {now.AddMinutes(30)}");

                return jwtToken;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GenerateAccessToken: {ex.Message}");
                throw;
            }
        }

        public RefreshToken GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            return new RefreshToken
            {
                Token = Convert.ToBase64String(randomBytes),
                Expires = DateTime.UtcNow.AddDays(7),
                Created = DateTime.UtcNow
            };
        }
    }
}