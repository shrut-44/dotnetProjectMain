// FILE: Program.cs (Gateway, port 6080)
// WHAT: 1) Checks the JWT token. 2) Forwards /api/... to the right microservice.
// WHY: ONE front door for Angular. A call without a valid token is stopped HERE.
//      WHICH role may do WHAT is still checked by each service ([Authorize(Roles = ...)]).
// LINKS: routes -> appsettings.json "ReverseProxy".

using Shared;
using SmartSave.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()                                              // YARP
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));          // routes from appsettings.json
builder.Services.AddSmartSaveJwt(builder.Configuration);                        // same JWT rules as the services

var app = builder.Build();

app.UseAuthentication();     // read the token -> who is calling?
app.UseAuthorization();      // routes with policy "default" -> no valid token = 401

app.MapReverseProxy();       // forward the call
app.Run();
