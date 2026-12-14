using ec.edu.monster.model;

var builder = WebApplication.CreateBuilder(args);

string? ep = builder.Configuration["TicketPremium:EndpointUrl"];
if (!string.IsNullOrWhiteSpace(ep))
{
    ConfiguracionServidor.OverrideEndpointUrl = ep;
}

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        options.ViewLocationFormats.Clear();
        options.ViewLocationFormats.Add("/ec.edu.monster.view/{1}/{0}.cshtml");
        options.ViewLocationFormats.Add("/ec.edu.monster.view/Shared/{0}.cshtml");
        options.ViewLocationFormats.Add("/ec.edu.monster.view/{0}.cshtml");
    });

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
