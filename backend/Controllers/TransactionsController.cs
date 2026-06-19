using System.Security.Claims;
using backend.Data;
using backend.DTOs;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly NbpService _nbpService;

    public TransactionsController(AppDbContext context, NbpService nbpService)
    {
        _context = context;
        _nbpService = nbpService;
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
    public async Task<IActionResult> GetTransactions()
    {
        var userId = GetUserId();

        var transactions = await _context.Transactions
            .Include(t => t.Category)
            .Include(t => t.Account)
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.Date)
            .ToListAsync();

        return Ok(transactions);
    }

    [HttpPost]
    public async Task<IActionResult> AddTransaction(CreateTransactionDto dto)
    {
        var userId = GetUserId();

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == dto.AccountId && a.UserId == userId);

        if (account == null)
        {
            return NotFound(new { message = "Wskazane konto nie istnieje lub nie należy do Ciebie." });
        }

        var category = await _context.Categories
            .FirstOrDefaultAsync(c =>
                c.Id == dto.CategoryId &&
                (c.UserId == null || c.UserId == userId));

        if (category == null)
        {
            return BadRequest(new { message = "Wskazana kategoria nie istnieje." });
        }

        if (category.Type != dto.Type)
        {
            return BadRequest(new { message = "Kategoria nie pasuje do typu transakcji." });
        }

        var currencyCode = dto.CurrencyCode.Trim().ToUpper();

        decimal exchangeRate = await _nbpService.GetRateForDateAsync(currencyCode, dto.Date);
        decimal amountInPln = dto.Amount * exchangeRate;

        decimal balanceChange = await ConvertAmountToAccountCurrency(
            dto.Amount,
            currencyCode,
            account.CurrencyCode,
            dto.Date,
            amountInPln
        );

        if (dto.Type == "Przychód")
        {
            account.CurrentBalance += balanceChange;
        }
        else if (dto.Type == "Wydatek")
        {
            account.CurrentBalance -= balanceChange;
        }
        else
        {
            return BadRequest(new { message = "Nieprawidłowy typ transakcji." });
        }

        var transaction = new backend.Models.Transaction
        {
            UserId = userId,
            AccountId = dto.AccountId,
            CategoryId = dto.CategoryId,
            Type = dto.Type,
            Amount = dto.Amount,
            CurrencyCode = currencyCode,
            ExchangeRate = exchangeRate,
            AmountInPln = amountInPln,
            Date = dto.Date,
            Description = dto.Description?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        return Ok(transaction);
    }

    private async Task<decimal> ConvertAmountToAccountCurrency(
        decimal amount,
        string transactionCurrency,
        string accountCurrency,
        DateTime date,
        decimal amountInPln)
    {
        transactionCurrency = transactionCurrency.ToUpper();
        accountCurrency = accountCurrency.ToUpper();

        if (transactionCurrency == accountCurrency)
        {
            return amount;
        }

        if (accountCurrency == "PLN")
        {
            return amountInPln;
        }

        var accountCurrencyRate = await _nbpService.GetRateForDateAsync(accountCurrency, date);

        return amountInPln / accountCurrencyRate;
    }
}