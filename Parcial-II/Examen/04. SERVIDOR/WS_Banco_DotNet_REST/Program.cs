using ec.edu.monster.model;
using ec.edu.monster.view;

var builder = WebApplication.CreateBuilder(args);

string? connStr = builder.Configuration["Banco:ConnectionString"];
if (!string.IsNullOrWhiteSpace(connStr))
    BancoBddModel.ConnectionString = connStr;

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(opt => opt.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.MapGet("/", () =>
{
    var bdd = new BancoBddModel();
    bool ok = bdd.ProbarConexion(out string detalle);
    return Results.Content(EstadoServidorBancoView.RenderizarHtml(ok, detalle), "text/html; charset=utf-8");
});

app.Run();
