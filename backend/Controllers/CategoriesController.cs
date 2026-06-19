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
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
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
    public async Task<IActionResult> GetCategories()
    {
        var userId = GetUserId();

        var categories = await _context.Categories
            .Where(c => c.UserId == null || c.UserId == userId)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.Name)
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost]
    public async Task<IActionResult> AddCategory(CreateCategoryDto dto)
    {
        var userId = GetUserId();

        var name = dto.Name.Trim();

        var exists = await _context.Categories.AnyAsync(c =>
            c.Name.ToLower() == name.ToLower()
            && c.Type == dto.Type
            && (c.UserId == null || c.UserId == userId));

        if (exists)
        {
            return BadRequest(new { message = "Taka kategoria już istnieje." });
        }

        var category = new Category
        {
            Name = name,
            Type = dto.Type,
            UserId = userId
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return Ok(category);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var userId = GetUserId();

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
        {
            return NotFound(new { message = "Nie znaleziono kategorii." });
        }

        if (category.UserId == null)
        {
            return BadRequest(new { message = "Nie można usunąć kategorii systemowej." });
        }

        if (category.UserId != userId)
        {
            return Forbid();
        }

        var isUsed = await _context.Transactions
            .AnyAsync(t => t.CategoryId == id);

        if (isUsed)
        {
            return BadRequest(new { message = "Nie można usunąć kategorii, ponieważ jest używana przez transakcje." });
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Kategoria została usunięta." });
    }
}