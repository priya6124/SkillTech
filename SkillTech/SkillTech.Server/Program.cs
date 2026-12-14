using SkillTech.Server.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSkillTechServices(builder.Configuration);

var app = builder.Build();

// Global exception handling integration hook (Pradeep)
app.UseGlobalExceptionHandling();

app.UseDefaultFiles();
app.MapStaticAssets();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Authentication & Authorization pipeline hook (Arun)
app.UseSkillTechSecurity();

app.MapControllers();

app.MapFallbackToFile("/index.html");

app.Run();

public partial class Program;
