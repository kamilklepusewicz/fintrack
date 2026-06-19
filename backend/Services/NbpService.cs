using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Data;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class NbpService
{
    private readonly HttpClient _httpClient;
    private readonly AppDbContext _context;

    private readonly string[] _allowedCurrencies = { "EUR", "USD", "CHF", "GBP" };

    public NbpService(HttpClient httpClient, AppDbContext context)
    {
        _httpClient = httpClient;
        _context = context;
    }

    public async Task<List<ExchangeRate>> GetCurrentRatesAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("exchangerates/tables/A/?format=json");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new InvalidOperationException("Nie znaleziono aktualnej tabeli kursów NBP.");
            }

            response.EnsureSuccessStatusCode();

            var nbpTables = await response.Content.ReadFromJsonAsync<NbpTableA[]>();

            if (nbpTables == null || nbpTables.Length == 0)
            {
                throw new InvalidOperationException("Odpowiedź z API NBP jest pusta.");
            }

            var table = nbpTables[0];

            if (!DateTime.TryParse(table.EffectiveDate, out var effectiveDate))
            {
                throw new InvalidOperationException("Nieprawidłowa data tabeli kursów NBP.");
            }

            var newRates = new List<ExchangeRate>();

            foreach (var rateData in table.Rates)
            {
                if (!_allowedCurrencies.Contains(rateData.Code))
                {
                    continue;
                }

                var exists = await _context.ExchangeRates.AnyAsync(r =>
                    r.CurrencyCode == rateData.Code &&
                    r.Date == effectiveDate.Date);

                if (!exists)
                {
                    var rate = new ExchangeRate
                    {
                        CurrencyCode = rateData.Code,
                        Rate = rateData.Mid,
                        Date = effectiveDate.Date,
                        Source = "NBP"
                    };

                    newRates.Add(rate);
                }
            }

            if (newRates.Any())
            {
                _context.ExchangeRates.AddRange(newRates);
                await _context.SaveChangesAsync();
            }

            return await _context.ExchangeRates
                .Where(r => _allowedCurrencies.Contains(r.CurrencyCode) && r.Date == effectiveDate.Date)
                .OrderBy(r => r.CurrencyCode)
                .ToListAsync();
        }
        catch (TaskCanceledException ex)
        {
            var cachedRates = await GetLatestCachedRatesAsync();

            if (cachedRates.Any())
            {
                return cachedRates;
            }

            throw new HttpRequestException("Przekroczono czas oczekiwania na odpowiedź z API NBP.", ex);
        }
        catch (HttpRequestException ex)
        {
            var cachedRates = await GetLatestCachedRatesAsync();

            if (cachedRates.Any())
            {
                return cachedRates;
            }

            throw new HttpRequestException("Nie udało się połączyć z API NBP.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Nie udało się odczytać odpowiedzi JSON z API NBP.", ex);
        }
    }

    public async Task<decimal> GetRateForDateAsync(string currencyCode, DateTime date)
    {
        currencyCode = currencyCode.ToUpperInvariant();

        if (currencyCode == "PLN")
        {
            return 1.0m;
        }

        if (!_allowedCurrencies.Contains(currencyCode))
        {
            throw new InvalidOperationException($"Waluta {currencyCode} nie jest obsługiwana.");
        }

        var dateOnly = date.Date;

        if (dateOnly > DateTime.UtcNow.Date)
        {
            throw new InvalidOperationException("Nie można pobrać kursu dla daty z przyszłości.");
        }

        var cachedRate = await _context.ExchangeRates
            .Where(r => r.CurrencyCode == currencyCode && r.Date <= dateOnly)
            .OrderByDescending(r => r.Date)
            .FirstOrDefaultAsync();

        if (cachedRate != null)
        {
            return cachedRate.Rate;
        }

        try
        {
            var startDate = dateOnly.AddDays(-7);
            var url = $"exchangerates/rates/A/{currencyCode}/{startDate:yyyy-MM-dd}/{dateOnly:yyyy-MM-dd}/?format=json";

            var response = await _httpClient.GetAsync(url);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new InvalidOperationException($"Nie znaleziono kursu dla waluty {currencyCode} w podanym okresie.");
            }

            response.EnsureSuccessStatusCode();

            var nbpResponse = await response.Content.ReadFromJsonAsync<NbpCurrencyResponse>();

            if (nbpResponse == null || nbpResponse.Rates.Count == 0)
            {
                throw new InvalidOperationException("Odpowiedź z API NBP nie zawiera kursów.");
            }

            var latestNbpRate = nbpResponse.Rates
                .Where(r => !string.IsNullOrWhiteSpace(r.EffectiveDate))
                .OrderByDescending(r => DateTime.Parse(r.EffectiveDate))
                .FirstOrDefault();

            if (latestNbpRate == null)
            {
                throw new InvalidOperationException("Nie udało się odczytać daty kursu z API NBP.");
            }

            var effectiveDate = DateTime.Parse(latestNbpRate.EffectiveDate).Date;

            var newRate = new ExchangeRate
            {
                CurrencyCode = currencyCode,
                Rate = latestNbpRate.Mid,
                Date = effectiveDate,
                Source = "NBP"
            };

            _context.ExchangeRates.Add(newRate);
            await _context.SaveChangesAsync();

            return newRate.Rate;
        }
        catch (TaskCanceledException ex)
        {
            throw new HttpRequestException("Przekroczono czas oczekiwania na odpowiedź z API NBP.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException("Błąd połączenia z API NBP.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Nie udało się odczytać odpowiedzi JSON z API NBP.", ex);
        }
    }

    private async Task<List<ExchangeRate>> GetLatestCachedRatesAsync()
    {
        var latestDate = await _context.ExchangeRates
            .Where(r => _allowedCurrencies.Contains(r.CurrencyCode))
            .OrderByDescending(r => r.Date)
            .Select(r => (DateTime?)r.Date)
            .FirstOrDefaultAsync();

        if (latestDate == null)
        {
            return new List<ExchangeRate>();
        }

        return await _context.ExchangeRates
            .Where(r => _allowedCurrencies.Contains(r.CurrencyCode) && r.Date == latestDate.Value)
            .OrderBy(r => r.CurrencyCode)
            .ToListAsync();
    }
}

public class NbpTableA
{
    public string EffectiveDate { get; set; } = string.Empty;
    public List<NbpRate> Rates { get; set; } = new();
}

public class NbpRate
{
    public string Code { get; set; } = string.Empty;
    public decimal Mid { get; set; }
    public string EffectiveDate { get; set; } = string.Empty;
}

public class NbpCurrencyResponse
{
    public List<NbpRate> Rates { get; set; } = new();
}