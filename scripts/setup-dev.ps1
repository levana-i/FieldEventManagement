<#
.SYNOPSIS
  One-step DEVELOPMENT setup: generates secrets, stores them in user-secrets (never in source control),
  and applies the database migration. Works in Windows PowerShell 5.1 and PowerShell 7.

  DEVELOPMENT ONLY: all four seeded users get the well-known demo password below.
  Never use this password or script for anything but a local development machine.

  Re-running replaces the generated secrets (the API and the Agent are updated together) and the SeedUsers
  entries. Users already in the database keep their old password hash; use -ResetData to start clean.

.PARAMETER ResetData
  Deletes ALL rows from StatusChanges, Reassignments, Events and Users, so the four demo users are
  recreated with the demo password the next time the API starts.
#>
param([switch]$ResetData)

$ErrorActionPreference = 'Stop'

$DemoPassword = 'Demo123!'   # DEVELOPMENT ONLY
$ConnectionString = 'Server=(localdb)\MSSQLLocalDB;Database=FieldEvents;Trusted_Connection=True;TrustServerCertificate=True'

$root = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $root 'backend\FieldEvents.Api'
$agentProject = Join-Path $root 'agent\FieldEvents.Agent'

function New-RandomSecret {
    $bytes = New-Object 'byte[]' 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return ([System.BitConverter]::ToString($bytes) -replace '-', '').ToLowerInvariant()
}

function Set-Secret([string]$project, [string]$key, [string]$value) {
    & dotnet user-secrets set $key $value --project $project | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Failed to set user-secret '$key' for $project" }
}

$jwtKey = New-RandomSecret
$agentApiKey = New-RandomSecret
$monitoringSecret = New-RandomSecret

Write-Host 'Starting LocalDB...'
& sqllocaldb start MSSQLLocalDB | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not start SQL Server LocalDB instance MSSQLLocalDB.' }

Write-Host 'Setting API user-secrets...'
Set-Secret $apiProject 'ConnectionStrings:FieldEvents' $ConnectionString
Set-Secret $apiProject 'Jwt:SigningKey' $jwtKey
Set-Secret $apiProject 'Agent:ApiKey' $agentApiKey

# Remove any existing SeedUsers entries so exactly the four users below remain.
$existingKeys = & dotnet user-secrets list --project $apiProject | ForEach-Object { ($_ -split ' = ', 2)[0] } |
    Where-Object { $_ -like 'SeedUsers:*' }
foreach ($key in $existingKeys) {
    & dotnet user-secrets remove $key --project $apiProject | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Failed to remove user-secret '$key'" }
}

$users = @(
    @{ Username = 'dispatcher1'; DisplayName = 'Dispatcher One'; Role = 'Dispatcher' },
    @{ Username = 'tech1';       DisplayName = 'Technician One'; Role = 'Technician' },
    @{ Username = 'tech2';       DisplayName = 'Technician Two'; Role = 'Technician' },
    @{ Username = 'dispatcher2'; DisplayName = 'Dispatcher Two'; Role = 'Dispatcher' }
)
for ($i = 0; $i -lt $users.Count; $i++) {
    Set-Secret $apiProject "SeedUsers:${i}:Username" $users[$i].Username
    Set-Secret $apiProject "SeedUsers:${i}:DisplayName" $users[$i].DisplayName
    Set-Secret $apiProject "SeedUsers:${i}:Role" $users[$i].Role
    Set-Secret $apiProject "SeedUsers:${i}:Password" $DemoPassword
}

Write-Host 'Setting Agent user-secrets...'
Set-Secret $agentProject 'Backend:ApiKey' $agentApiKey
Set-Secret $agentProject 'Sources:monitoring' $monitoringSecret

Write-Host 'Applying database migrations...'
Push-Location (Join-Path $root 'backend')
try {
    & dotnet tool restore | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }
    & dotnet ef database update -p FieldEvents.Infrastructure -s FieldEvents.Api
    if ($LASTEXITCODE -ne 0) { throw 'dotnet ef database update failed.' }
}
finally { Pop-Location }

if ($ResetData) {
    Write-Host 'Deleting all events, history and users (-ResetData)...'
    $sql = 'DELETE FROM StatusChanges; DELETE FROM Reassignments; DELETE FROM Events; DELETE FROM Users;'
    if (Get-Command sqlcmd -ErrorAction SilentlyContinue) {
        & sqlcmd -S '(localdb)\MSSQLLocalDB' -d FieldEvents -E -C -b -Q $sql | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'sqlcmd failed while resetting data.' }
    }
    else {
        # Windows PowerShell 5.1 ships System.Data.SqlClient; PowerShell 7 needs sqlcmd instead.
        $connection = New-Object System.Data.SqlClient.SqlConnection 'Server=(localdb)\MSSQLLocalDB;Database=FieldEvents;Trusted_Connection=True'
        try {
            $connection.Open()
            $command = $connection.CreateCommand()
            $command.CommandText = $sql
            [void]$command.ExecuteNonQuery()
        }
        finally { $connection.Dispose() }
    }
}

Write-Host ''
Write-Host 'Setup complete (development only).' -ForegroundColor Green
Write-Host ('Users:             ' + (($users | ForEach-Object { $_.Username }) -join ', '))
Write-Host "Demo password:     $DemoPassword   (DEVELOPMENT ONLY)"
Write-Host "HMAC secret for source 'monitoring' (use with Send-TestEvent.ps1 -Secret):"
Write-Host "  $monitoringSecret"
