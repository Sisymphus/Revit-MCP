<#
.SYNOPSIS
    Point Claude Desktop at the MCP server installed with the plugin. No questions asked.

.DESCRIPTION
    Writes the Revit entry into every Claude Desktop config that exists, including the one the
    Microsoft Store (MSIX) build reads under %LOCALAPPDATA%\Claude-Data, which install.ps1 misses.
    An existing "mcp-server-for-revit" or "revit-mcp" entry is updated in place; other servers and
    settings are kept. Each changed file is backed up first.
#>
param(
    [string]$AddinsRoot = "$env:APPDATA\Autodesk\Revit\Addins"
)
$ErrorActionPreference = 'Stop'

# Newest Revit version that has the bundled server
$server = Get-ChildItem $AddinsRoot -Directory -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '^\d{4}$' } | Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName 'revit_mcp_plugin\Commands\RevitMCPCommandSet\server' } |
    Where-Object { Test-Path (Join-Path $_ 'build\index.js') } | Select-Object -First 1
if (-not $server) { Write-Host "No installed MCP server found under $AddinsRoot"; exit 1 }

$node  = Join-Path $server 'runtime\node.exe'
$index = Join-Path $server 'build\index.js'
$entry = if (Test-Path $node) { [ordered]@{ command = $node; args = @($index) } }
         else { [ordered]@{ command = 'cmd'; args = @('/c', 'node', $index) } }

$dirs = @("$env:APPDATA\Claude")
$dirs += Get-ChildItem "$env:LOCALAPPDATA\Packages" -Directory -Filter 'Claude_*' -ErrorAction SilentlyContinue |
    ForEach-Object { Join-Path $_.FullName 'LocalCache\Roaming\Claude' }
$dirs += Get-ChildItem "$env:LOCALAPPDATA\Claude-Data" -Directory -ErrorAction SilentlyContinue |
    ForEach-Object { $_.FullName }

$utf8 = New-Object System.Text.UTF8Encoding($false)  # Claude Desktop does not accept a BOM
$written = 0
foreach ($dir in $dirs | Where-Object { Test-Path $_ }) {
    $path = Join-Path $dir 'claude_desktop_config.json'
    $cfg = $null
    if (Test-Path $path) {
        try { $cfg = [IO.File]::ReadAllText($path).TrimStart([char]0xFEFF) | ConvertFrom-Json }
        catch { Write-Host "Skipped (not valid JSON, left as is): $path"; continue }
        Copy-Item $path "$path.bak-$(Get-Date -Format yyyyMMdd-HHmmss)"
    }
    if (-not $cfg) { $cfg = [PSCustomObject]@{} }
    if (-not $cfg.mcpServers) { $cfg | Add-Member -NotePropertyName mcpServers -NotePropertyValue ([PSCustomObject]@{}) -Force }

    $names = @('mcp-server-for-revit', 'revit-mcp') | Where-Object { $cfg.mcpServers.PSObject.Properties[$_] }
    if (-not $names) { $names = @('revit-mcp') }
    foreach ($n in $names) {
        $cfg.mcpServers | Add-Member -NotePropertyName $n -NotePropertyValue ([PSCustomObject]$entry) -Force
    }
    [IO.File]::WriteAllText($path, ($cfg | ConvertTo-Json -Depth 20), $utf8)
    Write-Host "Configured $($names -join ', ') in $path"
    $written++
}
if ($written -eq 0) { Write-Host "Claude Desktop not found; nothing configured." }
