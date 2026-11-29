<#
.SYNOPSIS
    Instala o APK de teste do Spooky Street nos tablets da familia, pelo cabo USB (docs/android.md).

.DESCRIPTION
    1. Encontra o APK: o caminho em -Apk; ou o SpookyStreet.apk ao lado deste script (o zip baixado da pagina do
       Actions, descompactado); ou baixa o ultimo APK que deu certo com o GitHub CLI (gh), se estiver instalado.
    2. Confere o SHA-256 do APK com o arquivo SpookyStreet.apk.sha256 que vem junto.
    3. Baixa o Android platform-tools fixado abaixo (adb) e confere o SHA-256 dele.
    4. Lista os tablets conectados e instala com "adb install -r" (mantem o progresso salvo).
    5. Se a assinatura for diferente da versao instalada, pergunta antes de desinstalar, porque isso apaga o save.

    Funciona no Windows PowerShell 5.1 (ja vem no Windows) e no PowerShell 7.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\android-install.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\android-install.ps1 -Apk C:\Users\eu\Downloads\SpookyStreet.apk
#>
[CmdletBinding()]
param(
    # APK ja baixado. Sem ele, o script procura ao lado de si mesmo e depois tenta o gh.
    [string]$Apk,
    # adb.exe que voce ja tenha; sem ele, o script baixa o platform-tools fixado abaixo.
    [string]$Adb,
    # Zip do platform-tools ja baixado (o hash e conferido do mesmo jeito).
    [string]$PlatformToolsZip,
    # Repositorio e workflow de onde o gh baixa o APK.
    [string]$Repo = 'thiagomendes/spooky-street',
    [string]$Workflow = 'android-apk.yml',
    [string]$ArtifactName = 'spooky-street-android-apk',
    # Pasta onde o script guarda downloads (platform-tools e APKs).
    [string]$WorkDir
)

# Android platform-tools para Windows, fixado por versao e SHA-256. O workflow "Android APK" mede este arquivo em
# toda execucao e avisa se o hash mudar (secao "Windows platform-tools" no resumo da execucao).
$PlatformToolsVersion = '36.0.0'
$PlatformToolsUrl = 'https://dl.google.com/android/repository/platform-tools_r36.0.0-win.zip'
$PlatformToolsSha256 = '12c2841f354e92a0eb2fd7bf6f0f9bf8538abce7bd6b060ac8349d6f6a61107c'

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

function Write-Step([string]$Text) { Write-Host ''; Write-Host "==> $Text" -ForegroundColor Cyan }
function Write-Ok([string]$Text) { Write-Host "    $Text" -ForegroundColor Green }
function Write-Note([string]$Text) { Write-Host "    $Text" }
function Write-Warn([string]$Text) { Write-Host "    ATENÇÃO: $Text" -ForegroundColor Yellow }
function Stop-WithError([string]$Text) {
    Write-Host ''
    Write-Host "ERRO: $Text" -ForegroundColor Red
    exit 1
}

# Roda um programa externo e devolve codigo de saida e texto, sem que a saida de erro vire excecao no PowerShell 5.1.
function Invoke-Native([string]$Exe, [string[]]$Arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $lines = & $Exe @Arguments 2>&1 | ForEach-Object { "$_" }
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    return [pscustomobject]@{ Code = $code; Output = (@($lines) -join "`n") }
}

function Confirm-Yes([string]$Question) {
    $answer = Read-Host "$Question (s/N)"
    return ($answer -match '^\s*(s|sim|y|yes)\s*$')
}

function Get-Sha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Get-WorkDir {
    if ($WorkDir) { $dir = $WorkDir }
    elseif ($env:LOCALAPPDATA) { $dir = Join-Path $env:LOCALAPPDATA 'SpookyStreet\android' }
    else { $dir = Join-Path ([IO.Path]::GetTempPath()) 'SpookyStreet-android' }
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    return (Resolve-Path -LiteralPath $dir).Path
}

function Show-ManualDownload {
    Write-Host ''
    Write-Host 'Para baixar o APK pela página do GitHub:' -ForegroundColor Yellow
    Write-Host "  1. Abra https://github.com/$Repo/actions/workflows/$Workflow"
    Write-Host '  2. Clique na execução mais recente com o símbolo verde.'
    Write-Host "  3. Em 'Artifacts', clique em '$ArtifactName' (precisa estar logado no GitHub)."
    Write-Host '  4. Descompacte o zip e rode este script de dentro da pasta descompactada'
    Write-Host '     (ele vem junto no zip), ou use: -Apk C:\caminho\SpookyStreet.apk'
}

function Find-Apk {
    if ($Apk) {
        if (-not (Test-Path -LiteralPath $Apk -PathType Leaf)) { Stop-WithError "Não encontrei o APK em '$Apk'." }
        return (Resolve-Path -LiteralPath $Apk).Path
    }

    $beside = Join-Path $PSScriptRoot 'SpookyStreet.apk'
    if (Test-Path -LiteralPath $beside -PathType Leaf) {
        Write-Note "Usando o APK ao lado do script: $beside"
        return $beside
    }

    $gh = Get-Command gh -ErrorAction SilentlyContinue
    if (-not $gh) {
        Write-Warn 'O GitHub CLI (gh) não está instalado, então não dá para baixar o APK automaticamente.'
        Write-Note 'Instale com: winget install --id GitHub.cli   (depois rode: gh auth login)'
        Show-ManualDownload
        exit 1
    }

    $auth = Invoke-Native $gh.Source @('auth', 'status')
    if ($auth.Code -ne 0) {
        Write-Warn 'O gh não está logado no GitHub. Rode "gh auth login" uma vez e tente de novo.'
        Show-ManualDownload
        exit 1
    }

    Write-Note "Procurando a última execução que deu certo em $Repo ($Workflow)..."
    $list = Invoke-Native $gh.Source @('run', 'list', '--repo', $Repo, '--workflow', $Workflow, '--status', 'success',
        '--limit', '1', '--json', 'databaseId,number,headSha,createdAt')
    if ($list.Code -ne 0) { Write-Note $list.Output; Stop-WithError 'O gh não conseguiu listar as execuções.' }
    # O pipeline desfaz a lista JSON (o PowerShell 5.1 entrega a lista inteira como um objeto so).
    $runs = @($list.Output | ConvertFrom-Json | ForEach-Object { $_ })
    if ($runs.Count -eq 0) {
        Write-Warn 'Ainda não há nenhuma execução do "Android APK" que tenha dado certo.'
        Show-ManualDownload
        exit 1
    }

    $run = $runs[0]
    $sha = [string]$run.headSha
    Write-Note ("Build {0} de {1} (commit {2})" -f $run.number, $run.createdAt, $sha.Substring(0, [Math]::Min(12, $sha.Length)))
    $target = Join-Path (Get-WorkDir) ("apk-run{0}" -f $run.databaseId)
    $file = Join-Path $target 'SpookyStreet.apk'
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        $download = Invoke-Native $gh.Source @('run', 'download', [string]$run.databaseId, '--repo', $Repo, '--name',
            $ArtifactName, '--dir', $target)
        if ($download.Code -ne 0) {
            Write-Note $download.Output
            Write-Warn 'Os APKs ficam guardados por 30 dias; uma execução mais antiga pode não ter mais o arquivo.'
            Stop-WithError 'O gh não conseguiu baixar o APK.'
        }
    }
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { Stop-WithError "O download não trouxe SpookyStreet.apk ($target)." }
    return $file
}

function Test-ApkHash([string]$Path) {
    $shaFile = "$Path.sha256"
    if (-not (Test-Path -LiteralPath $shaFile -PathType Leaf)) {
        $shaFile = Join-Path (Split-Path -Parent $Path) 'SpookyStreet.apk.sha256'
    }
    $actual = Get-Sha256 $Path
    if (-not (Test-Path -LiteralPath $shaFile -PathType Leaf)) {
        Write-Warn "Não encontrei o arquivo SpookyStreet.apk.sha256 ao lado do APK, então não dá para conferir o SHA-256."
        Write-Note "SHA-256 deste APK: $actual (compare com o resumo da execução no GitHub)."
        if (-not (Confirm-Yes 'Instalar mesmo assim?')) { Stop-WithError 'Instalação cancelada.' }
        return
    }
    $expected = ((Get-Content -LiteralPath $shaFile -TotalCount 1) -split '\s+')[0].ToLowerInvariant()
    if ($expected -notmatch '^[0-9a-f]{64}$') { Stop-WithError "O arquivo $shaFile não tem um SHA-256 válido." }
    if ($actual -ne $expected) {
        Stop-WithError "O SHA-256 do APK não confere (esperado $expected, obtido $actual). Baixe o APK de novo."
    }
    Write-Ok "SHA-256 do APK confere: $actual"
}

function Get-AdbPath {
    if ($Adb) {
        if (-not (Test-Path -LiteralPath $Adb -PathType Leaf)) { Stop-WithError "Não encontrei o adb em '$Adb'." }
        Write-Note "Usando o adb informado: $Adb"
        return (Resolve-Path -LiteralPath $Adb).Path
    }

    if ($PlatformToolsSha256 -notmatch '^[0-9a-f]{64}$') {
        Stop-WithError ('O hash do platform-tools ainda não foi fixado neste script. Use -Adb C:\caminho\adb.exe ' +
            'ou peça a atualização do script.')
    }

    $dir = Join-Path (Get-WorkDir) "platform-tools-$PlatformToolsVersion"
    $adbExe = Join-Path $dir 'platform-tools\adb.exe'
    $zip = Join-Path (Get-WorkDir) "platform-tools_r$PlatformToolsVersion-win.zip"
    if ($PlatformToolsZip) {
        if (-not (Test-Path -LiteralPath $PlatformToolsZip -PathType Leaf)) { Stop-WithError "Não encontrei '$PlatformToolsZip'." }
        $zip = (Resolve-Path -LiteralPath $PlatformToolsZip).Path
    } elseif (-not (Test-Path -LiteralPath $zip -PathType Leaf)) {
        Write-Note "Baixando o Android platform-tools $PlatformToolsVersion (Google)..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $partial = "$zip.part"
        $previous = $ProgressPreference
        $ProgressPreference = 'SilentlyContinue' # a barra de progresso deixa o download muito lento no 5.1
        try { Invoke-WebRequest -Uri $PlatformToolsUrl -OutFile $partial -UseBasicParsing }
        catch { Stop-WithError "Não consegui baixar $PlatformToolsUrl ($($_.Exception.Message))." }
        finally { $ProgressPreference = $previous }
        Move-Item -Force -LiteralPath $partial -Destination $zip
    }

    $actual = Get-Sha256 $zip
    if ($actual -ne $PlatformToolsSha256) {
        if ($PlatformToolsZip) {
            Stop-WithError "O SHA-256 de '$zip' não confere (esperado $PlatformToolsSha256, obtido $actual). Não use este arquivo."
        }
        # So apaga o que o proprio script baixou.
        Remove-Item -Force -LiteralPath $zip -ErrorAction SilentlyContinue
        Stop-WithError "O SHA-256 do platform-tools baixado não confere (esperado $PlatformToolsSha256, obtido $actual). O download foi apagado; tente de novo."
    }
    Write-Ok "SHA-256 do platform-tools confere: $actual"

    if (-not (Test-Path -LiteralPath $adbExe -PathType Leaf)) {
        if (Test-Path -LiteralPath $dir) { Remove-Item -Recurse -Force -LiteralPath $dir }
        Expand-Archive -LiteralPath $zip -DestinationPath $dir -Force
    }
    if (-not (Test-Path -LiteralPath $adbExe -PathType Leaf)) { Stop-WithError "O zip do platform-tools não tem adb.exe ($dir)." }
    return $adbExe
}

function Get-Devices([string]$AdbExe) {
    Invoke-Native $AdbExe @('start-server') | Out-Null
    $result = Invoke-Native $AdbExe @('devices', '-l')
    if ($result.Code -ne 0) { Write-Note $result.Output; Stop-WithError 'O adb não conseguiu listar os aparelhos.' }
    $ready = @()
    foreach ($line in ($result.Output -split "`n")) {
        $line = $line.Trim()
        if ($line -eq '' -or $line -like 'List of devices*' -or $line -like '*daemon*') { continue }
        $parts = $line -split '\s+'
        if ($parts.Count -lt 2) { continue }
        $serial = $parts[0]
        $state = $parts[1]
        $model = ''
        foreach ($p in $parts) { if ($p -like 'model:*') { $model = $p.Substring(6) } }
        switch ($state) {
            'device' { $ready += [pscustomobject]@{ Serial = $serial; Model = $model } }
            'unauthorized' { Write-Warn "O tablet $serial ainda não autorizou este computador: desbloqueie a tela e toque em 'Permitir' na pergunta de depuração USB." }
            'offline' { Write-Warn "O tablet $serial está 'offline': desconecte e conecte o cabo de novo." }
            default { Write-Warn "O tablet $serial está no estado '$state'." }
        }
    }
    return ,$ready
}

function Get-PackageName([string]$ApkPath, [string]$InstallOutput) {
    if ($InstallOutput -match 'Package ([A-Za-z0-9_.]+) signatures') { return $Matches[1] }
    if ($InstallOutput -match 'Package ([A-Za-z0-9_.]+) new version code') { return $Matches[1] }
    $facts = Join-Path (Split-Path -Parent $ApkPath) 'apk-facts.txt'
    if (Test-Path -LiteralPath $facts -PathType Leaf) {
        foreach ($line in Get-Content -LiteralPath $facts) {
            if ($line -match '^package=([A-Za-z0-9_.]+)$') { return $Matches[1] }
        }
    }
    return $null
}

function Install-OnDevice([string]$AdbExe, $Device, [string]$ApkPath) {
    $label = if ($Device.Model) { "$($Device.Model) ($($Device.Serial))" } else { $Device.Serial }
    Write-Step "Instalando em $label (pode levar um ou dois minutos)..."
    $result = Invoke-Native $AdbExe @('-s', $Device.Serial, 'install', '-r', $ApkPath)
    if ($result.Code -eq 0 -and $result.Output -match 'Success') {
        Write-Ok 'Instalado. O progresso salvo foi mantido.'
        return $true
    }

    $signature = $result.Output -match 'INSTALL_FAILED_UPDATE_INCOMPATIBLE|signatures do not match'
    $downgrade = $result.Output -match 'INSTALL_FAILED_VERSION_DOWNGRADE'
    if (-not ($signature -or $downgrade)) {
        Write-Note $result.Output
        if ($result.Output -match 'INSTALL_FAILED_INSUFFICIENT_STORAGE') { Write-Warn 'O tablet está sem espaço livre.' }
        if ($result.Output -match 'INSTALL_FAILED_USER_RESTRICTED') {
            Write-Warn 'O tablet bloqueou a instalação pelo USB. No Xiaomi, ative "Instalar via USB" nas Opções do desenvolvedor.'
        }
        Write-Warn "A instalação falhou em $label."
        return $false
    }

    if ($signature) {
        Write-Warn 'A versão já instalada foi assinada com outra chave, então o Android não deixa instalar por cima.'
    } else {
        Write-Warn 'A versão já instalada é mais nova que este APK, então o Android não deixa instalar por cima.'
    }
    $package = Get-PackageName $ApkPath $result.Output
    if (-not $package) {
        Write-Note $result.Output
        Write-Warn 'Não consegui descobrir o nome do pacote para desinstalar.'
        return $false
    }
    Write-Warn "Para instalar, é preciso desinstalar o jogo ($package) primeiro."
    Write-Warn 'DESINSTALAR APAGA O PROGRESSO SALVO NESTE TABLET (casos, adesivos e configurações).'
    if (-not (Confirm-Yes "Desinstalar e instalar de novo em ${label}?")) {
        Write-Note 'Nada foi mudado neste tablet.'
        return $false
    }
    $uninstall = Invoke-Native $AdbExe @('-s', $Device.Serial, 'uninstall', $package)
    if ($uninstall.Code -ne 0 -or $uninstall.Output -notmatch 'Success') {
        Write-Note $uninstall.Output
        Write-Warn 'A desinstalação falhou.'
        return $false
    }
    $retry = Invoke-Native $AdbExe @('-s', $Device.Serial, 'install', $ApkPath)
    if ($retry.Code -eq 0 -and $retry.Output -match 'Success') {
        Write-Ok 'Instalado (instalação nova, sem o progresso antigo).'
        return $true
    }
    Write-Note $retry.Output
    Write-Warn "A instalação falhou em $label."
    return $false
}

Write-Host 'Spooky Street - instalar o APK de teste nos tablets' -ForegroundColor Magenta

Write-Step 'Procurando o APK'
$apkPath = Find-Apk
Write-Ok "APK: $apkPath ($([Math]::Round((Get-Item -LiteralPath $apkPath).Length / 1MB)) MB)"

Write-Step 'Conferindo o SHA-256 do APK'
Test-ApkHash $apkPath

Write-Step 'Preparando o adb (Android platform-tools)'
$adbExe = Get-AdbPath

Write-Step 'Procurando tablets conectados pelo USB'
$devices = Get-Devices $adbExe
if ($devices.Count -eq 0) {
    Write-Warn 'Nenhum tablet pronto. Confira: cabo de dados (não só de carga), tela desbloqueada, depuração USB ligada'
    Write-Warn 'e a pergunta "Permitir depuração USB?" aceita no tablet (docs/android.md).'
    exit 1
}
for ($i = 0; $i -lt $devices.Count; $i++) {
    Write-Note ("[{0}] {1} {2}" -f ($i + 1), $devices[$i].Serial, $devices[$i].Model)
}

$chosen = $devices
if ($devices.Count -gt 1) {
    $answer = Read-Host 'Instalar em qual? Digite o número, ou Enter para todos'
    if ($answer -match '^\s*(\d+)\s*$') {
        $index = [int]$Matches[1] - 1
        if ($index -lt 0 -or $index -ge $devices.Count) { Stop-WithError "Não existe o tablet $answer na lista." }
        $chosen = @($devices[$index])
    }
}

$failed = 0
foreach ($device in $chosen) {
    if (-not (Install-OnDevice $adbExe $device $apkPath)) { $failed++ }
}

Write-Host ''
if ($failed -eq 0) {
    Write-Host 'Pronto! Procure o Spooky Street na tela de apps do tablet.' -ForegroundColor Green
    exit 0
}
Write-Host "Terminou com $failed tablet(s) sem instalar. Veja as mensagens acima." -ForegroundColor Yellow
exit 1
