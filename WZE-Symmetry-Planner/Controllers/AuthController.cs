using Application.Interfaces;
using Domain.Entities;
using Google.Apis.Auth;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace WZE_Symmetry_Planner.Controllers {
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase {
        private readonly IUserService _userService;
        private readonly IConfiguration _config;
        private readonly ApplicationDbContext _db;

        public const string AccessTokenCookieName = "wze_access_token";
        private const string RefreshTokenCookieName = "wze_refresh_token";
        private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

        public AuthController(IUserService userService, IConfiguration config, ApplicationDbContext db) {
            _userService = userService;
            _config = config;
            _db = db;
        }

        public record GoogleLoginRequest(string IdToken);

        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request) {
            try {
                var googleClientId = _config["Google:ClientId"];
                if (string.IsNullOrWhiteSpace(googleClientId))
                    return StatusCode(StatusCodes.Status500InternalServerError);

                var payload = await GoogleJsonWebSignature.ValidateAsync(
                    request.IdToken,
                    new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { googleClientId } });
                if (payload.EmailVerified != true)
                    return Unauthorized(new { message = "Google account email must be verified." });

                var user = await _userService.GetOrCreateAsync(
                    payload.Subject,
                    payload.Email,
                    payload.Name,
                    payload.Picture
                );

                await CreateRefreshSessionAsync(user);
                SetAccessTokenCookie(user);
                return Ok(ToUserResponse(user));
            } catch (InvalidJwtException) {
                return Unauthorized(new { message = "Google sign-in failed." });
            }
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh() {
            var rawRefreshToken = Request.Cookies[RefreshTokenCookieName];
            if (string.IsNullOrWhiteSpace(rawRefreshToken))
                return Unauthorized();

            await using var transaction = await _db.Database.BeginTransactionAsync();
            var now = DateTime.UtcNow;
            var tokenHash = HashRefreshToken(rawRefreshToken);
            var session = await _db.RefreshSessions.SingleOrDefaultAsync(s =>
                s.TokenHash == tokenHash && s.RevokedAt == null && s.ExpiresAt > now);
            if (session is null)
                return Unauthorized();

            var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == session.UserId);
            if (user is null)
                return Unauthorized();

            var revoked = await _db.RefreshSessions
                .Where(s => s.Id == session.Id && s.RevokedAt == null && s.ExpiresAt > now)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.RevokedAt, now));
            if (revoked != 1)
                return Unauthorized();

            await CreateRefreshSessionAsync(user);
            await transaction.CommitAsync();
            SetAccessTokenCookie(user);
            return Ok(ToUserResponse(user));
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout() {
            var rawRefreshToken = Request.Cookies[RefreshTokenCookieName];
            if (!string.IsNullOrWhiteSpace(rawRefreshToken)) {
                var tokenHash = HashRefreshToken(rawRefreshToken);
                var now = DateTime.UtcNow;
                await _db.RefreshSessions
                    .Where(s => s.TokenHash == tokenHash && s.RevokedAt == null)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.RevokedAt, now));
            }

            ClearSessionCookies();
            return NoContent();
        }

        private async Task CreateRefreshSessionAsync(User user) {
            var refreshToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
            _db.RefreshSessions.Add(new RefreshSession {
                UserId = user.Id,
                TokenHash = HashRefreshToken(refreshToken),
                ExpiresAt = DateTime.UtcNow.Add(RefreshTokenLifetime)
            });
            await _db.SaveChangesAsync();

            Response.Cookies.Append(RefreshTokenCookieName, refreshToken, new CookieOptions {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api/auth",
                Expires = DateTimeOffset.UtcNow.Add(RefreshTokenLifetime)
            });
        }

        private void SetAccessTokenCookie(User user) {
            var token = GenerateJwt(user);
            Response.Cookies.Append(AccessTokenCookieName, token, new CookieOptions {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api",
                Expires = DateTimeOffset.UtcNow.Add(AccessTokenLifetime)
            });
        }

        private void ClearSessionCookies() {
            Response.Cookies.Delete(AccessTokenCookieName, new CookieOptions {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api"
            });
            Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api/auth"
            });
        }

        private string GenerateJwt(User user) {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[] {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("name", user.Name)
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.Add(AccessTokenLifetime),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string HashRefreshToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private static object ToUserResponse(User user) => new {
            id = user.Id,
            email = user.Email,
            name = user.Name,
            pictureUrl = user.PictureUrl,
            role = user.Role.ToString()
        };
    }
}
