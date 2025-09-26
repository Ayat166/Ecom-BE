using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MyEcom.Application.Interfaces;
using MyEcom.Infrastructure.Services;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace MyEcom.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IJwtService _jwtService;

        public AuthController(IAuthService authService, IJwtService jwtService)
        {
            _authService = authService;
            _jwtService = jwtService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto.Username, dto.Email, dto.Password);
            if (!result.Success) return BadRequest(result.Error);
            return Ok(result);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto.Username, dto.Password);
            if (!result.Success) return Unauthorized(result.Error);

            // Debug: Validate the generated token
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var token = tokenHandler.ReadJwtToken(result.AccessToken);
                Console.WriteLine($"Token issued at: {token.ValidFrom}");
                Console.WriteLine($"Token expires at: {token.ValidTo}");
                Console.WriteLine($"Token has valid format: {result.AccessToken?.Contains('.')}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Token validation error: {ex.Message}");
            }

            return Ok(result);
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh([FromBody] RefreshDto dto)
        {
            var result = await _authService.RefreshTokenAsync(dto.RefreshToken);
            if (!result.Success) return Unauthorized(result.Error);
            return Ok(result);
        }

        [HttpGet("validate")]
        [Authorize]
        public IActionResult Validate()
        {
            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            return Ok(new
            {
                Message = "Token is valid",
                Claims = claims,
                UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                Username = User.FindFirst(ClaimTypes.Name)?.Value
            });
        }

        [HttpGet("debug-token")]
        [AllowAnonymous]
        public IActionResult DebugToken([FromQuery] string token)
        {
            if (string.IsNullOrEmpty(token))
                return BadRequest("Token is required");

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();

                if (!tokenHandler.CanReadToken(token))
                    return Ok(new { CanRead = false, Message = "Cannot read token" });

                var jwtToken = tokenHandler.ReadJwtToken(token);

                return Ok(new
                {
                    CanRead = true,
                    HasCorrectFormat = token.Contains('.'),
                    SegmentCount = token.Split('.').Length,
                    Header = jwtToken.Header,
                    Payload = jwtToken.Payload,
                    Issuer = jwtToken.Issuer,
                    ValidFrom = jwtToken.ValidFrom,
                    ValidTo = jwtToken.ValidTo,
                    Claims = jwtToken.Claims.Select(c => new { c.Type, c.Value })
                });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    Error = ex.Message,
                    HasDots = token.Contains('.'),
                    TokenPreview = token.Length > 50 ? token.Substring(0, 50) + "..." : token
                });
            }
        }
    }

    // ----------------------
    // DTOs
    // ----------------------
    public record RegisterDto(string Username, string Email, string Password);
    public record LoginDto(string Username, string Password);
    public record RefreshDto(string RefreshToken);
}