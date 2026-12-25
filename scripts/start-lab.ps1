# Starts everything needed for the practice page, each service in its own window.
#
#   .\scripts\start-lab.ps1
#
# To stop: press Ctrl + C in each window, then run: docker compose stop

Set-Location (Split-Path $PSScriptRoot -Parent)

docker compose up -d
if ($LASTEXITCODE -ne 0) {
    Write-Host "Stopped: could not start the containers. Is Docker Desktop running?" -ForegroundColor Red
    exit 1
}

dotnet build -v q
if ($LASTEXITCODE -ne 0) {
    Write-Host "Stopped: the build failed. If a service is still running, close its window first." -ForegroundColor Red
    exit 1
}

$services = [ordered]@{
    "Order Service"     = "src/Services/OrderService"
    "Inventory Service" = "src/Services/InventoryService"
    "OrderFlow Lab"     = "tools/OrderFlow.Lab"
}
foreach ($name in $services.Keys) {
    $command = "`$Host.UI.RawUI.WindowTitle = '$name'; dotnet run --no-build --project $($services[$name])"
    Start-Process powershell -WorkingDirectory (Get-Location) -ArgumentList "-NoExit", "-Command", "`"$command`""
}

# Open the page once it answers
foreach ($attempt in 1..30) {
    try {
        Invoke-WebRequest http://localhost:5100 -UseBasicParsing -TimeoutSec 2 | Out-Null
        Start-Process http://localhost:5100
        Write-Host "`nReady: http://localhost:5100" -ForegroundColor Green
        exit 0
    }
    catch { Start-Sleep -Seconds 1 }
}
Write-Host "The page did not answer yet. Check the 'OrderFlow Lab' window, then open http://localhost:5100" -ForegroundColor Yellow
