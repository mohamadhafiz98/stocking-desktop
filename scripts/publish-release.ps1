param(
    [string]$Project = "Stocking.Desktop/Stocking.Desktop.csproj"
)

$ErrorActionPreference = "Stop"

Write-Host "Publishing Stocking desktop app (Release, win-x64, single-file)..."
dotnet publish $Project -c Release -p:PublishProfile=StockingDesktop-win-x64

if ($LASTEXITCODE -ne 0) {
    throw "Publish failed."
}

Write-Host "Publish completed. Output: Stocking.Desktop/artifacts/publish/win-x64"
