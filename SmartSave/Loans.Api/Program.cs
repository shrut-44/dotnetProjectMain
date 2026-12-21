// FILE: Program.cs (Loans.Api, port 6085)
// WHAT: Starts the Loans service: customer applies, Admin approves or rejects.
// WHY: On approve, the loan money is credited through Transactions.Api.

using Loans.Api.Clients;
using Loans.Api.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Shared;
using SmartSave.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<LoansDb>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddHttpClient<TransactionsClient>(c =>          // -> Transactions.Api (6083)
    c.BaseAddress = new Uri(builder.Configuration["TransactionsApi:BaseUrl"]!));
builder.Services.AddHttpClient<NotificationsClient>(c =>         // -> Notifications.Api (6086)
{
    c.BaseAddress = new Uri(builder.Configuration["NotificationsApi:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(2);
});
builder.Services.AddHealthChecks();
var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<LoansDb>().Database.EnsureCreated();

app.MapOpenApi();
app.MapScalarApiReference();     // http://localhost:6085/scalar/v1

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
