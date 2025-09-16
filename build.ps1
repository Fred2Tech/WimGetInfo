# PowerShell script to build the WimGetInfo project

Write-Host "=== Building WimGetInfo project ===" -ForegroundColor Green

try {
    $dotnetVersion = dotnet --version
    Write-Host "Detected .NET version: $dotnetVersion" -ForegroundColor Yellow
} catch {
    Write-Host "Error: .NET SDK is not installed or not in PATH" -ForegroundColor Red
    Write-Host "Please install .NET 6.0 SDK or higher from https://dotnet.microsoft.com/download" -ForegroundColor Red
    exit 1
}

Write-Host "`nRestoring NuGet packages..." -ForegroundColor Yellow
dotnet restore

if ($LASTEXITCODE -ne 0) {
    Write-Host "Error while restoring packages" -ForegroundColor Red
    exit 1
}

Write-Host "`nBuilding project..." -ForegroundColor Yellow
dotnet build --configuration Release

if ($LASTEXITCODE -ne 0) {
    Write-Host "Error while building project" -ForegroundColor Red
    exit 1
}

Write-Host "`nPublishing self-contained executable..." -ForegroundColor Yellow
dotnet publish --configuration Release --runtime win-x64 --self-contained true --output .\bin\publish

if ($LASTEXITCODE -ne 0) {
    Write-Host "Error while publishing" -ForegroundColor Red
    exit 1
}

Write-Host "`n=== BUILD COMPLETE ===" -ForegroundColor Green
Write-Host "Executable is located at: .\bin\publish\WimGetInfo.exe" -ForegroundColor Cyan
Write-Host "`nUsage:" -ForegroundColor White
Write-Host "  WimGetInfo.exe <wim_path> <image_index>" -ForegroundColor Gray
Write-Host "  Example: WimGetInfo.exe C:\Windows\install.wim 1" -ForegroundColor Gray
