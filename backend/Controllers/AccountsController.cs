using System.Security.Claims;
using backend.Data;
using backend.DTOs;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private readonly AppDbContext _context;

    public AccountsController(AppDbContext context)
    {
        _context = context;
    }

    private int GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userIdClaim))
        {
            throw new UnauthorizedAccessException("Brak identyfikatora użytkownika w tokenie.");
        }

        return int.Parse(userIdClaim);
    }

    [HttpGet]
    public async Task<IActionResult> GetAccounts()
    {
        var userId = GetUserId();

        var accounts = await _context.Accounts
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.Name)
            .ToListAsync();

        return Ok(accounts);
    }

    [HttpPost]
    public async Task<IActionResult> AddAccount(CreateAccountDto dto)
    {
        var userId = GetUserId();

        var name = dto.Name.Trim();
        var currencyCode = dto.CurrencyCode.Trim().ToUpper();

        var exists = await _context.Accounts.AnyAsync(a =>
            a.UserId == userId &&
            a.Name.ToLower() == name.ToLower());

        if (exists)
        {
            return BadRequest(new { message = "Konto o takiej nazwie już istnieje." });
        }

        var account = new Account
        {
            UserId = userId,
            Name = name,
            CurrencyCode = currencyCode,
            InitialBalance = dto.InitialBalance,
            CurrentBalance = dto.InitialBalance,
            Type = dto.Type.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();

        return Ok(account);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAccount(int id)
    {
        var userId = GetUserId();

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (account == null)
        {
            return NotFound(new { message = "Konto nie istnieje lub nie należy do Ciebie." });
        }

        var relatedTransactions = await _context.Transactions
            .Where(t => t.AccountId == id && t.UserId == userId)
            .ToListAsync();

        _context.Transactions.RemoveRange(relatedTransactions);
        _context.Accounts.Remove(account);

        await _context.SaveChangesAsync();

        return Ok(new { message = "Konto zostało usunięte." });
    }
}