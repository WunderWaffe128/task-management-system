$ErrorActionPreference = 'Stop'

$userSecretsId = '6b54d94c-a480-4fee-9743-797d7cc61eca'
$secretsDirectory = Join-Path $env:APPDATA "Microsoft\UserSecrets\$userSecretsId"
$secretsFile = Join-Path $secretsDirectory 'secrets.json'
$appPasswordsUrl = 'https://myaccount.google.com/apppasswords'

Write-Host ''
Write-Host 'TaskManager Gmail setup' -ForegroundColor Cyan
Write-Host '1. The Google App Passwords page will open in your browser.'
Write-Host '2. Create an app password named TaskManager.'
Write-Host '3. Copy the generated 16-character password and return to this window.'
Write-Host ''

Start-Process $appPasswordsUrl

$securePassword = Read-Host 'Paste the Google app password here (input is hidden)' -AsSecureString
if ($securePassword.Length -eq 0) {
    throw 'The app password cannot be empty.'
}

$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
try {
    $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    $normalizedPassword = $plainPassword.Replace(' ', '')
    if ($normalizedPassword.Length -lt 16) {
        throw 'The Google app password must contain 16 characters.'
    }

    New-Item -ItemType Directory -Path $secretsDirectory -Force | Out-Null
    if (Test-Path -LiteralPath $secretsFile) {
        $secrets = Get-Content -LiteralPath $secretsFile -Raw | ConvertFrom-Json
    }
    else {
        $secrets = [pscustomobject]@{}
    }

    $secrets | Add-Member -NotePropertyName 'Email:Password' -NotePropertyValue $normalizedPassword -Force
    $json = $secrets | ConvertTo-Json -Depth 20
    $utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
    [IO.File]::WriteAllText($secretsFile, $json, $utf8WithoutBom)
}
finally {
    if ($pointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
    $plainPassword = $null
    $normalizedPassword = $null
}

Write-Host ''
Write-Host 'Gmail is configured for TaskManager.' -ForegroundColor Green
Write-Host 'Stop debugging in Visual Studio and press F5 again to reload the secret.'
