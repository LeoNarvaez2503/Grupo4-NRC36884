$ErrorActionPreference = "Stop"
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { "pwsh" } else { "powershell" }

Write-Host "==============================================================" -ForegroundColor Cyan
Write-Host " TicketPremium FIFA 2026 — RESTful .NET (Grupo 04 - Narvaez)" -ForegroundColor Cyan
Write-Host "==============================================================" -ForegroundColor Cyan

$jobs = @(
    @{ Name = "WS_Fifa_DotNet_REST (5210)";          Dir = Join-Path $base "04. SERVIDOR\WS_Fifa_DotNet_REST" },
    @{ Name = "WS_Banco_DotNet_REST (5220)";         Dir = Join-Path $base "04. SERVIDOR\WS_Banco_DotNet_REST" },
    @{ Name = "WS_TicketPremium_DotNet_REST (5230)"; Dir = Join-Path $base "04. SERVIDOR\WS_TicketPremium_DotNet_REST" },
    @{ Name = "WSTicketPremiumWebClient (5231)";     Dir = Join-Path $base "04. CLIWEB\WSTicketPremiumWebClient" }
)

foreach ($j in $jobs) {
    Write-Host "Iniciando $($j.Name)..." -ForegroundColor Yellow
    Start-Process $shell -WorkingDirectory $j.Dir -ArgumentList "-NoExit", "-Command", "dotnet run"
    Start-Sleep -Seconds 2
}

Write-Host ""
Write-Host "Endpoints RESTful activos:" -ForegroundColor Green
Write-Host "  FIFA REST API:          http://localhost:5210/api/fifa/partidos   (Swagger: http://localhost:5210/swagger)"
Write-Host "  Banco REST API:         http://localhost:5220/api/banco           (Swagger: http://localhost:5220/swagger)"
Write-Host "  TicketPremium REST API: http://localhost:5230/api/partidos        (Swagger: http://localhost:5230/swagger)"
Write-Host "  Cliente Web MVC:        http://localhost:5231/"
