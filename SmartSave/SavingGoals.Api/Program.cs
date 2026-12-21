using Microsoft.EntityFrameworkCore;
using SavingGoals.Api.Data;
using Scalar.AspNetCore;
using SavingGoals.Api.Clients;
using Shared;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<SavingGoalsDb>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Db")));
builder.Services.AddHttpClient<TransactionsClient>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["TransactionsApi:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(2);
});

builder.Services.AddSmartSaveJwt(builder.Configuration);
builder.Services.AddHealthChecks();
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SavingGoalsDb>();
    dbContext.Database.EnsureCreated();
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
