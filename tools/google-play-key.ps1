# Створює таємний ключ для Google Play на цьому комп'ютері й допомагає покласти його в секрети
# GitHub. Ключ нікуди не надсилається: він лежить у «Документах», а в GitHub його вставляєте ви.
# Запуск у PowerShell:
#   irm https://raw.githubusercontent.com/apelsin16/business-empire/master/tools/google-play-key.ps1 | iex
# Повторний запуск нового ключа не робить, а показує той самий.
& {
    $ErrorActionPreference = 'Stop'
    $alias      = 'upload'
    $secretPage = 'https://github.com/apelsin16/business-empire/settings/secrets/actions/new'
    $folder     = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'BiznesPoUkrainsky-key'
    $keyFile    = Join-Path $folder 'upload.keystore'
    $passFile   = Join-Path $folder 'password.txt'

    function Find-Keytool {
        # Java ставиться разом з Android-модулем Unity
        $roots = @("$env:ProgramFiles\Unity\Hub\Editor")
        $custom = "$env:APPDATA\UnityHub\secondaryInstallPath.json"
        if (Test-Path $custom) {
            $path = Get-Content $custom -Raw | ConvertFrom-Json
            if ($path) { $roots += $path }
        }
        foreach ($root in $roots) {
            $found = Get-ChildItem "$root\*\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -ErrorAction SilentlyContinue |
                Select-Object -First 1
            if ($found) { return $found.FullName }
        }
        $command = Get-Command keytool -ErrorAction SilentlyContinue
        if ($command) { return $command.Source }
        return $null
    }

    function New-Password {
        $chars  = 'abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'
        $bytes  = New-Object byte[] 32
        $random = [Security.Cryptography.RandomNumberGenerator]::Create()
        $random.GetBytes($bytes)
        -join ($bytes | ForEach-Object { $chars[$_ % $chars.Length] })
    }

    if ((Test-Path $keyFile) -and (Test-Path $passFile)) {
        Write-Host "Ключ уже є: $folder" -ForegroundColor Green
    }
    elseif (Test-Path $keyFile) {
        Write-Host "У $folder є ключ, але немає password.txt. Без пароля він не працює, тож нічого не змінюю." -ForegroundColor Red
        return
    }
    else {
        $keytool = Find-Keytool
        if (-not $keytool) {
            Write-Host 'Не знайшов keytool. Додайте в Unity Hub модуль Android Build Support разом з OpenJDK і запустіть ще раз.' -ForegroundColor Red
            return
        }
        New-Item -ItemType Directory -Force $folder | Out-Null
        [IO.File]::WriteAllText($passFile, (New-Password)) # без переносу рядка й позначки кодування
        & $keytool -genkeypair -keystore $keyFile -storetype PKCS12 '-storepass:file' $passFile `
            -alias $alias -keyalg RSA -keysize 4096 -validity 10000 -dname 'CN=Biznes po-ukrainsky'
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path $keyFile)) {
            Remove-Item $passFile
            Write-Host 'Ключ не створився.' -ForegroundColor Red
            return
        }
        Write-Host "Ключ створено: $folder" -ForegroundColor Green
    }

    Write-Host ''
    Write-Host 'Зараз відкриється сторінка GitHub. Потрібно додати два секрети.'
    $secrets = @(
        @('ANDROID_UPLOAD_KEY',      [Convert]::ToBase64String([IO.File]::ReadAllBytes($keyFile))),
        @('ANDROID_UPLOAD_PASSWORD', [IO.File]::ReadAllText($passFile))
    )
    foreach ($secret in $secrets) {
        Start-Process $secretPage
        Set-Clipboard $secret[0]
        Write-Host ''
        Write-Host $secret[0] -ForegroundColor Yellow
        Write-Host '  1. Назву вже скопійовано: вставте її в поле Name (Ctrl+V).'
        Read-Host '  2. Поверніться сюди й натисніть Enter' | Out-Null
        Set-Clipboard $secret[1]
        Write-Host '  3. Тепер скопійовано значення: вставте його в поле Secret і натисніть Add secret.'
        Read-Host '  4. Коли секрет додано, натисніть Enter' | Out-Null
    }
    Set-Clipboard ' ' # щоб пароль не лишився в буфері

    Write-Host ''
    Write-Host 'Готово.' -ForegroundColor Green
    Write-Host "Збережіть копію папки $folder на флешку чи в менеджер паролів. Нікому її не надсилайте."
}
