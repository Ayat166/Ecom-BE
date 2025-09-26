using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MyEcom.Application.Interfaces;
using MyEcom.Application.Models;
using MyEcom.Domain.Entities;
using MyEcom.Persistence;
using BCryptNet = BCrypt.Net.BCrypt;

namespace MyEcom.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly MyEcomDbContext _context;
        private readonly IJwtService _jwtService;

        public AuthService(MyEcomDbContext context, IJwtService jwtService)
        {
            _context = context;
            _jwtService = jwtService;
        }

        public async Task<AuthResult> RegisterAsync(string username, string email, string password)
        {
            if (await _context.Users.AnyAsync(u => u.UserName == username || u.Email == email))
                return new AuthResult { Success = false, Error = "Username or Email already exists" };

            var user = new User
            {
                UserName = username,
                Email = email,
                PasswordHash = BCryptNet.HashPassword(password)
            };

            var refreshToken = _jwtService.GenerateRefreshToken();
            user.RefreshTokens.Add(refreshToken);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var token = _jwtService.GenerateAccessToken(user);

            return new AuthResult
            {
                AccessToken = token,
                RefreshToken = refreshToken.Token,
                Success = true
            };
        }

        public async Task<AuthResult> LoginAsync(string username, string password)
        {
            var user = await _context.Users
                .Include(u => u.RefreshTokens)
                .FirstOrDefaultAsync(u => u.UserName == username);

            if (user == null || !BCryptNet.Verify(password, user.PasswordHash))
                return new AuthResult { Success = false, Error = "Invalid username or password" };

            user.LastLoginTime = DateTime.UtcNow;

            var refreshToken = _jwtService.GenerateRefreshToken();
            user.RefreshTokens.Add(refreshToken);

            await _context.SaveChangesAsync();

            var token = _jwtService.GenerateAccessToken(user);

            return new AuthResult
            {
                AccessToken = token,
                RefreshToken = refreshToken.Token,
                Success = true
            };
        }

        public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
        {
            var user = await _context.Users
                .Include(u => u.RefreshTokens)
                .FirstOrDefaultAsync(u => u.RefreshTokens.Any(rt => rt.Token == refreshToken));

            if (user == null) return new AuthResult { Success = false, Error = "Invalid refresh token" };

            var tokenEntity = user.RefreshTokens.First(x => x.Token == refreshToken);
            if (!tokenEntity.IsActive)
                return new AuthResult { Success = false, Error = "Expired or revoked refresh token" };

            var newRefresh = _jwtService.GenerateRefreshToken();
            tokenEntity.Revoked = DateTime.UtcNow;
            user.RefreshTokens.Add(newRefresh);

            await _context.SaveChangesAsync();

            var newJwt = _jwtService.GenerateAccessToken(user);

            return new AuthResult
            {
                AccessToken = newJwt,
                RefreshToken = newRefresh.Token,
                Success = true
            };
        }
    }
}
