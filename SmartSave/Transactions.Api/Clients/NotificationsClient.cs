// FILE: Clients/NotificationsClient.cs
// WHAT: Sends an alert to the customer: POST api/notifications.
// WHY: Tells the customer about every deposit, withdrawal and transfer.
// Fire and forget: if Notifications.Api is down or slow, we only log a warning.

using System.Net.Http.Headers;
using SmartSave.Shared;

namespace Transactions.Api.Clients;

public class NotificationsClient(HttpClient http, IConfiguration config, ILogger<NotificationsClient> log)
{
    public async Task SendAsync(int userId, string message)
    {
        try
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "api/notifications")
            {
                Content = JsonContent.Create(new { userId, message })
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ServiceToken.Create(config, "Transactions.Api"));
            (await http.SendAsync(req)).EnsureSuccessStatusCode();
        }
        catch (Exception ex)     // down, slow or error: never break the real work because of an alert
        {
            log.LogWarning("Alert not sent: {Message}", ex.Message);
        }
    }
}