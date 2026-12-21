// FILE: Clients/AccountsClient.cs
// WHAT: A typed HttpClient. The ONLY place where Transactions.Api talks to Accounts.Api.
// WHY: Debit / credit need role "Service", so every call carries a SERVICE token
//       (Shared/ServiceToken.cs), not the customer's token.
// LINKS: registered in Program.cs -> AddHttpClient<AccountsClient>(...)

using System.Net.Http.Headers;
using SmartSave.Shared;

namespace Transactions.Api.Clients;

// Same fields as Accounts.Api -> Account (only the ones we need).
public record AccountDto(int UserId, string AccountNumber, string HolderName, decimal Balance);

public class AccountsClient(HttpClient http, IConfiguration config)
{
    // GET api/accounts/by-user/5
    public Task<AccountDto?> GetByUserAsync(int userId) => GetAsync($"api/accounts/by-user/{userId}");

    // GET api/accounts/by-number/SS12345678
    public Task<AccountDto?> GetByNumberAsync(string number) => GetAsync($"api/accounts/by-number/{number}");

    // POST api/accounts/{number}/debit or /credit { amount }
    // Returns (the account after the change, null) or (null, "error text").
    public async Task<(AccountDto? account, string? error)> MoveAsync(string number, string direction, decimal amount)
    {
        try
        {
            var res = await http.SendAsync(Request(HttpMethod.Post, $"api/accounts/{number}/{direction}", new { amount }));
            if (!res.IsSuccessStatusCode)
                return (null, await res.Content.ReadAsStringAsync());       // e.g. "Not enough balance."
            return (await res.Content.ReadFromJsonAsync<AccountDto>(), null);
        }
        catch (HttpRequestException)
        {
            return (null, "Accounts service is down. Try again later.");
        }
    }

    private async Task<AccountDto?> GetAsync(string url)
    {
        var res = await http.SendAsync(Request(HttpMethod.Get, url));
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<AccountDto>() : null;
    }

    // Every request gets a fresh 1-minute service token.
    private HttpRequestMessage Request(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        if (body is not null) req.Content = JsonContent.Create(body);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ServiceToken.Create(config, "Transactions.Api"));
        return req;
    }
}