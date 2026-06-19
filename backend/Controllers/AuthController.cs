using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using backend.Data;
using backend.DTOs;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private const string JwtSecret = "SuperTajnyKluczDoSzyfrowaniaTokenowFinTrack2026!!!";

    public AuthController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLower();

        if (await _context.Users.AnyAsync(u => u.Email == email))
        {
            return BadRequest(new { message = "Użytkownik o takim adresie e-mail już istnieje." });
        }

        var user = new User
        {
            Email = email,
            PasswordHash = dto.Password
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var defaultAccount = new Account
        {
            UserId = user.Id,
            Name = "Portfel Główny",
            CurrencyCode = "PLN",
            InitialBalance = 0,
            CurrentBalance = 0,
            Type = "Gotówka"
        };

        _context.Accounts.Add(defaultAccount);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Rejestracja pomyślna." });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLower();

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == dto.Password);

        if (user == null)
        {
            return Unauthorized(new { message = "Nieprawidłowy e-mail lub hasło." });
        }

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(JwtSecret);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email)
            }),
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature
            )
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        var tokenString = tokenHandler.WriteToken(token);

        return Ok(new { Token = tokenString, Email = user.Email });
    }
}