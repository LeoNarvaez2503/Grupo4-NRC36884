using ec.edu.monster.model;
using ec.edu.monster.view;

var builder = WebApplication.CreateBuilder(args);

string? connStr = builder.Configuration["TicketPremium:ConnectionString"];
if (!string.IsNullOrWhiteSpace(connStr))
    TicketPremiumBddModel.ConnectionString = connStr;

string? fifaUrl = builder.Configuration["ServiciosExternos:FifaRestUrl"];
if (!string.IsNullOrWhiteSpace(fifaUrl))
    FifaRestClient.BaseUrl = fifaUrl;

string? bancoUrl = builder.Configuration["ServiciosExternos:BancoRestUrl"];
if (!string.IsNullOrWhiteSpace(bancoUrl))
    BancoRestClient.BaseUrl = bancoUrl;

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
    var bdd = new TicketPremiumBddModel();
    bool dbOk = bdd.ProbarConexion(out string dbMsg);
    bool fifaOk = new FifaRestClient().ProbarConexion(out string fifaMsg);
    bool bancoOk = new BancoRestClient().ProbarConexion(out string bancoMsg);
    return Results.Content(EstadoServidorTicketPremiumView.RenderizarHtml(dbOk, dbMsg, fifaOk, fifaMsg, bancoOk, bancoMsg), "text/html; charset=utf-8");
});

app.Run();
