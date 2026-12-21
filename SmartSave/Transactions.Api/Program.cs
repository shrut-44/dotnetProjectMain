using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Scalar.AspNetCore;
using Transactions.Api.Data;
using Transactions.Api.Clients;
using Shared;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<TransactionsDb>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddHttpClient<AccountsClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["AccountsApi:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(2);
});
builder.Services.AddHttpClient<NotificationsClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["NotificationsApi:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(2);
});
builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddHealthChecks();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TransactionsDb>();
    db.Database.EnsureCreated();
}
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapScalarApiReference();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
