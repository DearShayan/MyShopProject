$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "ShopProject.Web.csproj"
$out = Join-Path $PSScriptRoot "publish"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
dotnet publish $project -c Release -o $out /p:UseAppHost=false
Write-Host "Published to $out"
