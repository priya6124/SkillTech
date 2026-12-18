
using SkillTech.Server.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register services
builder.Services.AddControllers();
builder.Services.AddSkillTechServices(builder.Configuration);

// Swagger services
builder.Services.AddSwaggerDocumentation();

var app = builder.Build();

// Global exception handling
app.UseGlobalExceptionHandling();

app.UseDefaultFiles();
app.MapStaticAssets();

// Swagger middleware
app.UseSwaggerDocumentation();

app.UseHttpsRedirection();

// Authentication and Authorization
app.UseSkillTechSecurity();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();

public partial class Program;
