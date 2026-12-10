[CmdletBinding()]
param(
    [ValidateSet('Build', 'Release')]
    [string]$Target = 'Build',
    [string]$Configuration = 'Release',
    [string]$OutDir = 'out'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root
if (-not [IO.Path]::IsPathRooted($OutDir)) { $OutDir = Join-Path $root $OutDir }

# msbuild is required (not dotnet) because of the Outlook COM reference.
if (-not (Get-Command msbuild -ErrorAction SilentlyContinue)) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $found = if (Test-Path $vswhere) {
        & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    }
    if (-not $found) { throw 'msbuild not found. Install VS 2022 Build Tools (.NET desktop build tools).' }
    $env:PATH = "$(Split-Path $found);$env:PATH"
}

function Invoke-MSBuild {
    msbuild NowAndNext.csproj -restore -nologo -verbosity:minimal @args
    if ($LASTEXITCODE -ne 0) { throw "msbuild failed with exit code $LASTEXITCODE" }
}

if ($Target -eq 'Build') {
    Invoke-MSBuild "-p:Configuration=$Configuration"
    return
}

# Release: portable, standalone x64 and standalone x86 zips.
if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item $OutDir -ItemType Directory | Out-Null

$flavours = @(
    @{ Name = 'portable';       Props = @('-p:SelfContained=false') },
    @{ Name = 'standalone-x64'; Props = @('-p:SelfContained=true', '-p:RuntimeIdentifier=win-x64', '-p:PublishSingleFile=true') },
    @{ Name = 'standalone-x86'; Props = @('-p:SelfContained=true', '-p:RuntimeIdentifier=win-x86', '-p:PublishSingleFile=true') }
)

foreach ($f in $flavours) {
    $publishDir = Join-Path $OutDir $f.Name
    Invoke-MSBuild '-t:Publish' "-p:Configuration=$Configuration" "-p:PublishDir=$publishDir\" @($f.Props)
    Compress-Archive -Path (Join-Path $publishDir '*') -DestinationPath (Join-Path $OutDir "NowAndNext-$($f.Name).zip")
}
