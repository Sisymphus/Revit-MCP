#Requires -Version 5.1
<#
.SYNOPSIS
    Prepares a release: sets the version number everywhere, commits and tags it.

.DESCRIPTION
    Versions follow Semantic Versioning (MAJOR.MINOR.PATCH, optional -beta.N / -rc.N suffix).
    The script:
      1. checks that the working tree is clean and CHANGELOG.md has a "## [<version>]" section
      2. writes the version to src/server/package.json, package-lock.json and the plugin AssemblyInfo
      3. commits "Release v<version>" and creates the tag v<version>
    Pushing is left to you, so you can review first:
        git push origin main v<version>
    The tag push starts the GitHub workflow that builds RevitMCP-Setup-<version>.exe and publishes the release.

.EXAMPLE
    .\scripts\release.ps1 -Version 2.4.0
#>
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+(-(alpha|beta|rc)\.\d+)?$')]
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (git status --porcelain) { throw 'The working tree has uncommitted changes. Commit or stash them first.' }
    if (git tag --list "v$Version") { throw "Tag v$Version already exists." }
    if (-not (Select-String -Path CHANGELOG.md -Pattern "^## \[$([regex]::Escape($Version))\]" -Quiet)) {
        throw "CHANGELOG.md has no '## [$Version]' section. Write the release notes first."
    }

    $core = $Version.Split('-')[0]   # package.json takes the full version, assemblies only numbers

    # npm updates package.json and package-lock.json the same way npm itself would
    Push-Location src/server
    npm version $core --no-git-tag-version --allow-same-version | Out-Null
    Pop-Location
    $pkgPath  = 'src/server/package.json'
    $lockPath = 'src/server/package-lock.json'

    $asmPath = 'src/RevitMCPPlugin/Properties/AssemblyInfo.cs'
    $asm = Get-Content $asmPath -Raw
    $asm = $asm -replace 'Assembly(File)?Version\("[\d\.]+"\)', "Assembly`$1Version(`"$core.0`")"
    Set-Content $asmPath $asm -NoNewline -Encoding utf8

    git add $pkgPath $lockPath $asmPath
    git commit -m "Release v$Version"
    git tag -a "v$Version" -m "Revit MCP $Version"
    Write-Host "Tagged v$Version. Review, then publish with: git push origin main v$Version" -ForegroundColor Green
}
finally {
    Pop-Location
}
