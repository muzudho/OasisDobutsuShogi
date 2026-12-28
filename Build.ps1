param([string]$Destination = (Join-Path $PSScriptRoot 'artifacts/package'))
$ErrorActionPreference = 'Stop'
$engine = Join-Path $PSScriptRoot '../KifuwarabeDobutsuShogiBeech/KifuwarabeDobutsuShogiBeech.csproj'
$gui = Join-Path $PSScriptRoot 'OasisDobutsuShogi.csproj'
$Destination = [IO.Path]::GetFullPath($Destination)
dotnet publish $engine -c Release -o (Join-Path $Destination 'engines/Beech') -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'Beech build failed' }
dotnet publish $gui -c Release -o $Destination -p:NuGetAudit=false
if ($LASTEXITCODE) { throw 'OasisDobutsuShogi build failed' }

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE'), (Join-Path $PSScriptRoot 'README.md'), (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.md') -Destination $Destination
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses') -Destination $Destination -Recurse -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'assets/README.md') -Destination (Join-Path $Destination 'assets/README.md')
