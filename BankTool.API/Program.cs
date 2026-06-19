using BankTool.API.Middleware;
using BankTool.Application.Swift;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddScoped<ISwiftParser, SwiftParser>();
builder.Services.AddScoped<ISwiftService, SwiftService>();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();