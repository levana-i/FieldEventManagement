#Requires -Version 7
<#
.SYNOPSIS
  Signs and submits a sample event to the Agent (POST /api/events).
.EXAMPLE
  ./Send-TestEvent.ps1 -Secret $secret
.EXAMPLE
  # Duplicate test: send the same ExternalId twice
  ./Send-TestEvent.ps1 -Secret $secret -ExternalId DUP-1
  ./Send-TestEvent.ps1 -Secret $secret -ExternalId DUP-1
#>
param(
    [Parameter(Mandatory)] [string] $Secret,
    [string] $SourceId = 'monitoring',
    [string] $ExternalId = [guid]::NewGuid().ToString(),
    [string] $Url = 'https://localhost:7180/api/events'
)

$body = @{
    externalId  = $ExternalId
    title       = 'Pump pressure low'
    description = 'Pressure below threshold for 5 minutes'
    location    = 'Plant 2, Pump room'
    occurredAt  = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Compress

$bodyBytes = [Text.Encoding]::UTF8.GetBytes($body)
$timestamp = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds().ToString()

# Signature = HMAC-SHA256(secret, "{timestamp}.{rawBody}"), hex
$hmac = [Security.Cryptography.HMACSHA256]::new([Text.Encoding]::UTF8.GetBytes($Secret))
$signature = [Convert]::ToHexString($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes("$timestamp.$body"))).ToLowerInvariant()

$response = Invoke-WebRequest -Uri $Url -Method Post -Body $bodyBytes -ContentType 'application/json' `
    -Headers @{ 'X-Source-Id' = $SourceId; 'X-Timestamp' = $timestamp; 'X-Signature' = $signature } `
    -SkipCertificateCheck -SkipHttpErrorCheck

Write-Host "ExternalId: $ExternalId"
Write-Host "Status:     $($response.StatusCode) $($response.StatusDescription)"
