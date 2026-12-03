<#
VideoGameLibrary - one-command local setup (Docker Compose), PowerShell edition.

Usage:
  ./run.ps1          build images, create .env on first run, start everything
  ./run.ps1 logs     follow logs
  ./run.ps1 down     stop containers (keeps the database volume)
  ./run.ps1 reset    stop containers AND delete the database volume

Non-interactive first run:
  $env:TWITCH_CLIENT_ID='xxx'; $env:TWITCH_CLIENT_SECRET='yyy'; ./run.ps1
#>
param(
    [ValidateSet('up', 'logs', 'down', 'reset')]
    [string]$Command = 'up'
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$ApiImage = 'videogamelibrary-api'
$WebImage = 'videogamelibrary-web'
$WebUrl   = 'http://localhost:8080'

function Info($msg) { Write-Host "==> $msg" -ForegroundColor Cyan }
function Fail($msg) { Write-Host "ERROR: $msg" -ForegroundColor Red; exit 1 }

# Native commands don't throw on failure, so check the exit code explicitly.
function Run {
    param([string]$Exe, [string[]]$Arguments)
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { Fail "'$Exe $($Arguments -join ' ')' failed (exit code $LASTEXITCODE)." }
}

function Test-Command($name) { [bool](Get-Command $name -ErrorAction SilentlyContinue) }

function New-RandomString([int]$Length) {
    $chars = [char[]](48..57 + 65..90 + 97..122)
    -join (1..$Length | ForEach-Object {
        $chars[[System.Security.Cryptography.RandomNumberGenerator]::GetInt32($chars.Length)]
    })
}

function Test-Preflight {
    if (-not (Test-Command 'docker')) { Fail 'Docker is not installed. Get Docker Desktop: https://www.docker.com/products/docker-desktop' }
    docker compose version *> $null
    if ($LASTEXITCODE -ne 0) { Fail "'docker compose' (v2) is not available. Update Docker Desktop." }
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { Fail 'Docker is installed but not running. Start Docker Desktop and retry.' }
}

function Test-BuildTools {
    if (-not (Test-Command 'dotnet')) { Fail 'The .NET SDK is not installed (needed to build the container images). Get it: https://dotnet.microsoft.com/download' }
    $version = (dotnet --version).Trim()
    if ([int]($version.Split('.')[0]) -lt 11) { Fail "This project targets net11.0 but your SDK is $version. Install the .NET 11 SDK." }
}

function New-EnvFile {
    $id     = $env:TWITCH_CLIENT_ID
    $secret = $env:TWITCH_CLIENT_SECRET

    Write-Host ''
    Write-Host 'First run: IGDB needs free Twitch API credentials.'
    Write-Host 'Create an app at https://dev.twitch.tv/console/apps (OAuth redirect URL: http://localhost), then copy the Client ID and a Client Secret.'
    Write-Host ''

    if (-not $id) { $id = Read-Host 'Twitch Client ID' }
    if (-not $secret) {
        $secure = Read-Host 'Twitch Client Secret' -AsSecureString
        $bstr   = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
        try { $secret = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
        finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
    }
    if (-not $id -or -not $secret) { Fail 'Both the Twitch Client ID and Client Secret are required.' }

    # SQL Server needs a complex password: the suffix guarantees upper + lower + digit.
    $lines = @(
        "APISERVICE_IMAGE=${ApiImage}:latest"
        'APISERVICE_PORT=8080'
        "WEBFRONTEND_IMAGE=${WebImage}:latest"
        'WEBFRONTEND_PORT=8080'
        "SQL_PASSWORD=$(New-RandomString 20)aA1"
        "CACHE_PASSWORD=$(New-RandomString 24)"
        "TWITCH_CLIENT_ID=$id"
        "TWITCH_CLIENT_SECRET=$secret"
    )
    # ASCII + LF: avoids a UTF-8 BOM corrupting the first key in Windows PowerShell 5.1.
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot '.env'), ($lines -join "`n") + "`n", [Text.Encoding]::ASCII)
    Info 'Created .env with generated database/cache passwords (it is git-ignored; keep it private).'
}

function Build-Images {
    Test-BuildTools
    Info 'Building ApiService image...'
    Run dotnet @('publish', 'VideoGameLibrary.ApiService', '-t:PublishContainer', '-c', 'Release',
        "-p:ContainerRepository=$ApiImage", '-p:ContainerImageTags=latest', '-nologo', '-v:minimal')
    Info 'Building Web image...'
    Run dotnet @('publish', 'VideoGameLibrary.Web', '-t:PublishContainer', '-c', 'Release',
        "-p:ContainerRepository=$WebImage", '-p:ContainerImageTags=latest', '-nologo', '-v:minimal')
}

function Wait-ForWeb {
    Info 'Waiting for the web app (first start runs migrations and IGDB seeding; this can take a few minutes)...'
    for ($i = 0; $i -lt 100; $i++) {
        try {
            $r = Invoke-WebRequest -Uri $WebUrl -UseBasicParsing -TimeoutSec 5 -MaximumRedirection 0 -ErrorAction Stop
            if ($r.StatusCode -lt 500) { return }
        }
        catch {
            # A redirect (3xx) or app error page still means the server is answering.
            $resp = $_.Exception.Response
            if ($resp -and [int]$resp.StatusCode -ge 300 -and [int]$resp.StatusCode -lt 500) { return }
        }
        Start-Sleep -Seconds 3
    }
    Write-Host 'Still starting. Follow progress with: ./run.ps1 logs'
}

function Compose([string[]]$ComposeArgs) { Run docker (@('compose', '--env-file', '.env') + $ComposeArgs) }

function Assert-EnvFile {
    if (-not (Test-Path .env)) { Fail 'No .env found - nothing has been started yet. Run ./run.ps1 first.' }
}

switch ($Command) {
    'up' {
        Test-Preflight
        if (-not (Test-Path .env)) { New-EnvFile }
        Build-Images
        Info 'Starting containers...'
        Compose @('up', '-d')
        Wait-ForWeb
        Write-Host ''
        Info "VideoGameLibrary is running:  $WebUrl"
        Write-Host '    logs:   ./run.ps1 logs'
        Write-Host '    stop:   ./run.ps1 down'
    }
    'logs'  { Test-Preflight; Assert-EnvFile; Compose @('logs', '-f', '--tail=100') }
    'down'  { Test-Preflight; Assert-EnvFile; Compose @('down') }
    'reset' {
        Test-Preflight; Assert-EnvFile
        $ans = Read-Host 'This deletes the database volume (accounts, favorites, caches). Continue? [y/N]'
        if ($ans -notmatch '^[Yy]$') { Write-Host 'Cancelled.'; exit 0 }
        Compose @('down', '-v')
    }
}
