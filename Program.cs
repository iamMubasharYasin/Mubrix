
using System.Text.Json.Serialization;
using Mubrix.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC and JSON configuration

builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        );
    });

// Dependency injection

builder.Services.AddScoped<CompilerService>();

var app = builder.Build();

// HTTP request pipeline

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// API routing

app.MapControllers();

// MVC routing

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
