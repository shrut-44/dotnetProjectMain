// FILE: Clients/TransactionsClient.cs
// WHAT: Asks Transactions.Api to move money: POST api/transactions/system.
// WHY: Loans.Api never touches a balance itself; it asks Transactions.Api to credit the loan.
//       The move also lands in the customer's history and sends an alert.
// Returns null if OK, or the error text ("Not enough balance.").

using System.Net.Http.Headers;
using SmartSave.Shared;

namespace Loans.Api.Clients;

public class TransactionsClient(HttpClient http, IConfiguration config)
{
    public async Task<string?> MoveAsync(int userId, string direction, decimal amount, string type, string note)
    {
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "api/transactions/system")
            {
                Content = JsonContent.Create(new { userId, direction, amount, type, note })
            };
            // A fresh 1-minute "Service" token for every call.
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ServiceToken.Create(config, "Loans.Api"));

            var res = await http.SendAsync(req);
            return res.IsSuccessStatusCode ? null : await res.Content.ReadAsStringAsync();
        }
        catch (HttpRequestException)
        {
            return "Transactions service is down. Try again later.";
        }
    }
}