using ec.edu.monster.model;
using ec.edu.monster.view;

var builder = WebApplication.CreateBuilder(args);

string? connStr = builder.Configuration["Fifa:ConnectionString"];
if (!string.IsNullOrWhiteSpace(connStr))
    FifaBddModel.ConnectionString = connStr;

string? fechaRef = builder.Configuration["Fifa:FechaReferencia"];
if (!string.IsNullOrWhiteSpace(fechaRef))
    FifaBddModel.FechaReferenciaConfig = fechaRef;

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
    var bdd = new FifaBddModel();
    bool ok = bdd.ProbarConexion(out string detalle);
    var partidos = ok ? bdd.ListarPartidosDisponibles() : new List<PartidoFifaDto>();
    return Results.Content(EstadoServidorFifaView.RenderizarHtml(ok, detalle, partidos), "text/html; charset=utf-8");
});

app.Run();
