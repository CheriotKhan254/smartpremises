using Microsoft.EntityFrameworkCore;
using SmartPremises.API.Data;
using SmartPremises.API.Services;
using SmartPremises.API.BackgroundServices;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Register scanner services
builder.Services.AddSingleton<OuiLookupService>();
builder.Services.AddSingleton<HostnameLookupService>();
builder.Services.AddSingleton<NetworkScannerService>();
builder.Services.AddHostedService<ScannerHostedService>();
// Swagger (NOT OpenAPI)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

var app = builder.Build(); 

// Swagger UI
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.MapControllers();

app.Run();