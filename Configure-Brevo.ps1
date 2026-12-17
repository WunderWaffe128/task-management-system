$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot 'TaskManager.Api\TaskManager.Api.csproj'

Write-Host 'Настройка отправки писем TaskManager через Brevo' -ForegroundColor Cyan
Write-Host '1. Создайте бесплатный аккаунт Brevo и подтвердите адрес отправителя.'
Write-Host '2. Создайте API key и вставьте его сюда. Он сохранится только в User Secrets Windows.'
Start-Process 'https://app.brevo.com/senders/list'
Start-Process 'https://app.brevo.com/settings/keys/api'

$apiKeySecure = Read-Host 'Brevo API key' -AsSecureString
$apiKeyPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($apiKeySecure)
try { $apiKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($apiKeyPointer) }
finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($apiKeyPointer) }
$fromEmail = Read-Host 'Подтверждённый адрес отправителя'

if ([string]::IsNullOrWhiteSpace($apiKey) -or [string]::IsNullOrWhiteSpace($fromEmail)) {
    throw 'API key и адрес отправителя обязательны.'
}

dotnet user-secrets set 'Email:Provider' 'Brevo' --project $projectPath
dotnet user-secrets set 'Email:ApiKey' $apiKey.Trim() --project $projectPath
dotnet user-secrets set 'Email:FromEmail' $fromEmail.Trim() --project $projectPath
dotnet user-secrets set 'Email:FromName' 'TaskManager' --project $projectPath
Write-Host 'Готово. Перезапустите TaskManager в Visual Studio и проверьте «Забыли пароль?».' -ForegroundColor Green
