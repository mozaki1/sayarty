<#
.SYNOPSIS
    Deploys the Sayarty (سيارتي) Closed .NET Backend to Azure Container Apps
    so Abu Zainab can test the mobile app 24/7 from Iraq over HTTPS.

.EXAMPLE
    .\deploy-azure.ps1 -ResourceGroup "rg-sayarty-prod" -Location "uaenorth" -GeminiApiKey "YOUR_KEY"
#>
param(
    [string]$ResourceGroup = "rg-sayarty-mvp",
    [string]$Location = "uaenorth",           # UAE North gives the lowest latency to Baghdad/Iraq!
    [string]$EnvName = "env-sayarty-mvp",
    [string]$AppName = "sayarty-api",
    [string]$GeminiApiKey = "",
    [string]$AzureSpeechKey = "",
    [string]$AzureSpeechRegion = "uaenorth",
    [string]$IraqiVoiceName = "ar-IQ-BasselNeural"
)

$ErrorActionPreference = "Stop"

Write-Host "1. Ensuring Azure resource group '$ResourceGroup' exists in '$Location' (low latency to Iraq)..." -ForegroundColor Cyan
az group create --name $ResourceGroup --location $Location | Out-Null

Write-Host "2. Building & deploying Sayarty.Api to Azure Container Apps..." -ForegroundColor Cyan
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

az containerapp up `
    --name $AppName `
    --resource-group $ResourceGroup `
    --location $Location `
    --environment $EnvName `
    --source $scriptDir `
    --ingress external `
    --target-port 8080

$secrets = @()
$envPairs = @("ASPNETCORE_ENVIRONMENT=Production", "VoiceAi__IraqiVoiceName=$IraqiVoiceName", "AZURE_SPEECH_REGION=$AzureSpeechRegion")

if (-not [string]::IsNullOrWhiteSpace($GeminiApiKey)) {
    $secrets += "gemini-api-key=$GeminiApiKey"
    $envPairs += "GEMINI_API_KEY=secretref:gemini-api-key"
}
if (-not [string]::IsNullOrWhiteSpace($AzureSpeechKey)) {
    $secrets += "azure-speech-key=$AzureSpeechKey"
    $envPairs += "AZURE_SPEECH_KEY=secretref:azure-speech-key"
}

if ($secrets.Count -gt 0) {
    az containerapp secret set --name $AppName --resource-group $ResourceGroup --secrets $secrets | Out-Null
}
az containerapp update --name $AppName --resource-group $ResourceGroup --set-env-vars $envPairs | Out-Null

$fqdn = az containerapp show --name $AppName --resource-group $ResourceGroup --query "properties.configuration.ingress.fqdn" -o tsv
Write-Host ""
Write-Host "SUCCESS! Sayarty Closed API is live for Abu Zainab at:" -ForegroundColor Green
Write-Host "  https://$fqdn/health" -ForegroundColor Yellow
Write-Host ""
Write-Host "Next: set EXPO_PUBLIC_API_URL=https://$fqdn in sayarty/mobile/.env before building the APK/TestFlight." -ForegroundColor Cyan
