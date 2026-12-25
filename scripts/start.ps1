# Starts OrderFlow on this computer, each part in its own window, and opens the website.
#
#   .\scripts\start.ps1         Website and services
#   .\scripts\start.ps1 -Lab    Also the lab page, which shows what is inside Kafka
#
# To stop: press Ctrl + C in each window, then run: docker compose stop

param([switch]$Lab)

function Stop-IfFailed($Message) {
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Stopped: $Message" -ForegroundColor Red
        exit 1
    }
}

Set-Location (Split-Path $PSScriptRoot -Parent)
$website = "src/Frontend/orderflow-web"

docker compose up -d
Stop-IfFailed "could not start the containers. Is Docker Desktop running?"

dotnet build -v q
Stop-IfFailed "the build failed. If a service is still running, close its window first."

if (-not (Test-Path "$website/node_modules")) {
    npm ci --prefix $website --no-audit --no-fund
    Stop-IfFailed "could not install the website's packages."
}

$windows = [ordered]@{
    "Order Service"     = "dotnet run --no-build --project src/Services/OrderService"
    "Inventory Service" = "dotnet run --no-build --project src/Services/InventoryService"
    "Website"           = "npm start --prefix $website"
}
$pages = @("http://localhost:4200")
if ($Lab) {
    $windows["OrderFlow Lab"] = "dotnet run --no-build --project tools/OrderFlow.Lab"
    $pages += "http://localhost:5100"
}
foreach ($name in $windows.Keys) {
    $command = "`$Host.UI.RawUI.WindowTitle = '$name'; $($windows[$name])"
    Start-Process powershell -WorkingDirectory (Get-Location) -ArgumentList "-NoExit", "-Command", "`"$command`""
}

# Open each page once it answers. The website needs a moment to build
foreach ($page in $pages) {
    $ready = $false
    foreach ($attempt in 1..60) {
        try {
            Invoke-WebRequest $page -UseBasicParsing -TimeoutSec 2 | Out-Null
            $ready = $true
            break
        }
        catch { Start-Sleep -Seconds 1 }
    }
    if ($ready) {
        Start-Process $page
        Write-Host "Ready: $page" -ForegroundColor Green
    }
    else {
        Write-Host "$page did not answer yet. Check its window, then open it yourself." -ForegroundColor Yellow
    }
}
