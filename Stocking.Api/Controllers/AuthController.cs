using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Stocking.Api.Data;
using Stocking.Api.Security;
using Stocking.Shared.Auth;

namespace Stocking.Api.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    private const string LegacyAdminHash = "TEMP_HASH_ADMIN";
    private const string LegacyManagerHash = "TEMP_HASH_MANAGER";

    private readonly AppDbContext _db;
    private readonly IConfiguration _configuration;

    public AuthController(AppDbContext db, IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UsernameOrEmail) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized("Invalid username/password.");
        }

        var login = request.UsernameOrEmail.Trim();
        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == login || u.UserName == login, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return Unauthorized("Invalid username/password.");
        }

        var providedHash = PasswordHashing.ComputeSha256(request.Password);
        var passwordOk = string.Equals(user.PasswordHash, providedHash, StringComparison.OrdinalIgnoreCase);

        // One-time fallback for earlier TEMP_HASH seed values.
        if (!passwordOk)
        {
            if (user.PasswordHash == LegacyAdminHash &&
                string.Equals(user.Email, "admin@example.com", StringComparison.OrdinalIgnoreCase) &&
                request.Password == "admin123")
            {
                user.PasswordHash = providedHash;
                passwordOk = true;
            }
            else if (user.PasswordHash == LegacyManagerHash &&
                string.Equals(user.Email, "manager@example.com", StringComparison.OrdinalIgnoreCase) &&
                request.Password == "manager123")
            {
                user.PasswordHash = providedHash;
                passwordOk = true;
            }
        }

        if (!passwordOk)
        {
            return Unauthorized("Invalid username/password.");
        }

        await _db.SaveChangesAsync(cancellationToken);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var token = GenerateJwt(user.Id, user.UserName, roles);

        return Ok(new LoginResponse(
            AccessToken: token,
            ExpiresInSeconds: 3600,
            Roles: roles,
            UserName: user.UserName));
    }

    private string GenerateJwt(int userId, string userName, string[] roles)
    {
        var issuer = _configuration["Jwt:Issuer"] ?? "Stocking.Api";
        var audience = _configuration["Jwt:Audience"] ?? "Stocking.Desktop";
        var key = _configuration["Jwt:Key"] ?? "dev-only-change-this-key-at-least-32-chars";
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, userName),
            new(ClaimTypes.Name, userName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
