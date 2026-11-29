# Android test APK (family tablets)

Goal: an APK the owner installs by USB on his children's tablets (Samsung Galaxy Tab S10 FE, Xiaomi Redmi Pad 2,
both arm64, Android 14–15). Family testing only: no Play Store, no publishing, no money spent. The iOS TestFlight
flow (`ios-testflight.yml`, `testflight` environment) is unchanged.

## What exists

| Piece | Where | What it does |
| --- | --- | --- |
| Workflow | `.github/workflows/android-apk.yml` | Builds an arm64 IL2CPP APK with the pinned Unity image, signs, verifies, uploads it for 30 days |
| Build entry | `BuildCommand.BuildAndroid` | Package name, versionCode, SDK levels, APK (not AAB), signing from environment variables |
| Rules | `Core/Build/AndroidBuildRules.cs` | Package name from the iOS bundle id, versionCode from the run number, SDK floor (unit-tested) |
| Checks | `ProjectChecks`, `tools/ci/validate_project.py` | IL2CPP, arm64 only, min SDK 29, automatic target SDK, safe area; signing secrets only in `android-apk.yml` with `environment: android` |
| APK check | `ci/android/inspect-apk.sh` | `apksigner verify` (v2 scheme) and `aapt2 dump badging`: package, versionCode, min/target SDK, `arm64-v8a` only |
| Installer | `tools/android-install.ps1` | Owner's Windows PC: downloads or finds the APK, checks SHA-256, fetches pinned `adb`, installs with `adb install -r` |
| Capture | `TabletAspectCaptureTests` (frames 118, 118b) | Touch HUD at 16:10 and 5:3: stick, Jump, Use and Pause wholly on screen and apart |

## Build choices

- **Editor:** `unityci/editor:ubuntu-6000.3.28f1-android-3`, pinned by digest, the same patch as
  `ProjectVersion.txt`. The image carries the Android SDK, NDK, OpenJDK and IL2CPP for Android, so the runner needs
  no Android SDK (the job frees the runner's own one for disk space). Licensing reuses `ci/unity/run-unity.sh` and
  `container.sh` exactly as `ci.yml` does. Gradle downloads its plugins from Google's Maven during the build.
- **Runner and cost:** `ubuntu-24.04`, 100-minute job timeout, 70-minute Unity step timeout; Library is cached under
  its own `Library-android-*` key. Each run is one Linux job; nothing runs on macOS.
- **Triggers:** `workflow_dispatch` (Actions > Android APK > Run workflow) and a push to `main` whose head commit
  message contains `[android]`. Other pushes to main start the workflow and skip its only job immediately.
- **Package name:** the iOS bundle id (`vars.IOS_BUNDLE_ID`), hyphens turned into underscores
  (`AndroidBuildRules.PackageName`); `com.spookystreet.placeholder` while the variable is unset.
- **versionCode:** the workflow's run number, so each new APK installs over the last one.
- **SDK levels:** minimum 29 (Android 10). Target is "automatic", that is, the highest platform in the pinned image;
  `inspect-apk.sh` fails the run if it ever drops below 35 (Android 15).
- **Screen:** landscape only, native aspect ratio, drawn full screen with the UI inside `Screen.safeArea`
  (`SafeAreaFitter`), so 16:10 and 5:3 tablets behave like the iPhone and iPad layouts.
- **Touch:** the HUD is uGUI over the Input System UI module (`TouchControls`, `FloatingStick`); nothing in it is
  iOS-specific. A Bluetooth gamepad or keyboard works through the same Input System actions.
- **Quality tier:** the project has one URP quality level, `Mobile`, and it is already Android's default
  (`QualitySettings.asset`). The crowd budget maps it to its Low tier, as on the iPhone. No new tier was added.
- **Platform services:** there are none yet (no Game Center, plugins or native code under `Assets`), so nothing
  iOS-only reaches the Android build. iOS audio-session settings in `ProjectSettings` are ignored on Android.

## Signing

Owner decision (2026-11-29): test now with the temporary key; set up the fixed key later, when saved progress on
the tablets starts to matter. Until then each new APK needs an uninstall first, which wipes the save.

The signing secrets live only in the GitHub environment **`android`**. Only the `android-apk.yml` job reads them;
`ci.yml` and pull-request jobs never do (checked by `validate_project.py`). The keystore is decoded into a
git-ignored folder in the workspace, handed to Unity through environment variables (never on a command line),
deleted after the build, and its password is scrubbed from the Gradle files and logs before the cache and logs are
saved.

Without `ANDROID_KEYSTORE_B64` the run signs with a **temporary keystore** made for that run and says so in a
warning and in the run summary. Each such APK has a different signature, so installing it over an earlier build
fails, and the only way in is to uninstall first, which **wipes the save on that tablet**. The install script asks
before it does that.

### Como criar a chave fixa (passo a passo para o dono)

Faça uma vez. Depois disso, todo APK novo instala por cima do anterior sem apagar o progresso das crianças.

1. Instale o Java no PC, se ainda não tiver: abra o PowerShell e rode
   `winget install EclipseAdoptium.Temurin.17.JDK` (é grátis). Feche e abra o PowerShell de novo.
2. Crie a chave numa pasta só sua (fora do repositório), por exemplo `Documentos\spooky-street-chave`:
   ```powershell
   keytool -genkeypair -keystore spooky-street.keystore -storetype PKCS12 -alias spookystreet `
     -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Spooky Street, C=BR"
   ```
   Ele pede uma senha: use uma senha forte e anote no seu gerenciador de senhas.
3. Copie o arquivo da chave em base64 para a área de transferência:
   ```powershell
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("$PWD\spooky-street.keystore")) | Set-Clipboard
   ```
4. No GitHub, abra o repositório > **Settings** > **Environments**. Se já existir **android**, clique nele;
   senão, clique em **New environment**, digite `android` e confirme.
5. Em **Environment secrets**, clique em **Add environment secret** três vezes:
   - `ANDROID_KEYSTORE_B64`: cole o texto copiado no passo 3;
   - `ANDROID_KEYSTORE_PASS`: a senha do passo 2;
   - `ANDROID_KEY_ALIAS`: `spookystreet`.
6. (Recomendado) Ainda no environment **android**, em **Deployment branches and tags**, escolha
   **Selected branches and tags** e adicione `main`, para só a main poder assinar com a chave.
7. Guarde o arquivo `spooky-street.keystore` e a senha num lugar seguro (backup). Nunca coloque o arquivo no
   repositório. Se a chave se perder, a próxima instalação vai exigir desinstalar o jogo, o que apaga o progresso.
8. A primeira instalação com a chave fixa, por cima de um APK de chave temporária, pede uma desinstalação
   (uma vez só). Depois disso, as atualizações mantêm o progresso.

## Como gerar um APK

- **Pelo site:** GitHub > **Actions** > **Android APK** > **Run workflow** > escolha `main` > **Run workflow**.
  Leva perto de 45 a 60 minutos. Quando ficar verde, o APK aparece em **Artifacts** com o nome
  `spooky-street-android-apk`.
- **Por uma sessão do Claude:** a sessão faz o merge na main com `[android]` na mensagem do commit de merge, e o
  GitHub gera o APK sozinho.
- O resumo da execução mostra o tamanho, o SHA-256 do APK, o pacote, o versionCode e se a chave foi a fixa ou a
  temporária.

## Ligar o modo desenvolvedor e a depuração USB

### Samsung Galaxy Tab S10 FE

1. **Configurações** > **Sobre o tablet** > **Informações de software**.
2. Toque 7 vezes em **Número de compilação** e digite o PIN do tablet. Aparece "O modo de desenvolvedor foi ativado".
3. Volte para **Configurações**: no fim da lista surge **Opções do desenvolvedor**. Abra e ligue **Depuração USB**.
4. Se existir **Configurações** > **Segurança e privacidade** > **Bloqueador automático**, desligue-o enquanto
   instala (ele bloqueia comandos pelo USB). Pode religar depois de instalar.
5. Conecte o cabo no PC. No tablet aparece **Permitir depuração USB?**: marque **Sempre permitir neste computador**
   e toque em **Permitir**.

### Xiaomi Redmi Pad 2

1. **Configurações** > **Sobre o tablet**.
2. Toque 7 vezes em **Versão do SO** (HyperOS) e digite o PIN. Aparece "Você agora é um desenvolvedor".
3. **Configurações** > **Configurações adicionais** > **Opções do desenvolvedor**: ligue **Depuração USB** e
   **Instalar via USB** (a Xiaomi pode pedir para entrar na Conta Mi para liberar essa opção).
4. Conecte o cabo no PC e aceite **Permitir depuração USB?** marcando **Sempre permitir**.
5. Durante a instalação, a Xiaomi mostra um aviso "Instalar via USB?" no tablet: toque em **Instalar** em poucos
   segundos, senão a instalação é recusada.

Use um cabo de dados (alguns cabos só carregam). Se o tablet não aparecer, troque o modo USB para
**Transferência de arquivos** na notificação do USB. No Samsung, se mesmo assim não aparecer, instale o
"Samsung Android USB Driver for Windows" (grátis, site da Samsung para desenvolvedores).

## Como instalar

1. Baixe o zip `spooky-street-android-apk` da execução verde (precisa estar logado no GitHub) e descompacte.
   Ele traz `SpookyStreet.apk`, `SpookyStreet.apk.sha256`, `apk-facts.txt` e `android-install.ps1`.
2. Conecte o tablet pelo USB, desbloqueado.
3. Dentro da pasta descompactada, clique com o botão direito numa área vazia > **Abrir no Terminal**, e rode:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\android-install.ps1
   ```
4. O script confere o SHA-256 do APK, baixa o `adb` oficial do Google (versão fixa, hash conferido), lista os
   tablets e instala em todos ou no número que você escolher. Atualizações mantêm o progresso salvo.
5. Se a assinatura for diferente da versão instalada, o script avisa e **pergunta antes de desinstalar**, porque
   isso apaga o progresso daquele tablet. Responder "n" deixa o tablet como estava.

Com o GitHub CLI instalado e logado (`winget install --id GitHub.cli`, depois `gh auth login`), o script também
funciona sozinho, fora da pasta do zip: ele baixa o último APK que deu certo. Opções: `-Apk C:\caminho\SpookyStreet.apk`
para um APK já baixado, `-Adb C:\caminho\adb.exe` para usar um adb que você já tenha.

## Evidence

- Android run 1 (`feature/android-build`, temporary push trigger, run 46197649397): Unity activated, imported,
  built with IL2CPP and Gradle in about 16 minutes (step exit 0). `apksigner verify`: verified, APK Signature
  Scheme v2, one signer (the temporary key). `aapt2 dump badging`: package `com.tmdevlab.spookystreet` (from
  `IOS_BUNDLE_ID`), versionCode 1, `targetSdkVersion:'36'` (the image holds platforms 34, 35, 36 and 37.0;
  build-tools 36.0.0, OpenJDK 17.0.18, Gradle 9.3.1), `native-code: 'arm64-v8a'`, permission `INTERNET` (the
  language-pack download). The run then failed in its own contract check: aapt2 36 prints `minSdkVersion`, not
  `sdkVersion`, so the parser read an empty value; fixed in `inspect-apk.sh`. The redaction step found and scrubbed
  the keystore password in 6 files of Unity's Gradle project, which confirms that step is needed.
- Android run 2 (run 46204381193, commit 9811f5a, temporary keystore): green end to end. Unity build succeeded
  with 0 errors and 0 warnings in 731 s (Library cache from run 1); `apksigner verify` passed (v2 scheme);
  `com.tmdevlab.spookystreet`, versionCode 2, `minSdkVersion:'29'`, `targetSdkVersion:'36'`, `arm64-v8a` only.
  APK 98,497,563 bytes (93 MiB), SHA-256 `7bdba3185f6d6d1ff3d4cb539a38b760319344f9a142d1536e8decc11852dc4f`,
  uploaded as `spooky-street-android-apk` for 30 days. Windows platform-tools r36.0.0 measured
  `12c2841f354e92a0eb2fd7bf6f0f9bf8538abce7bd6b060ac8349d6f6a61107c` (7,138,784 bytes), now pinned in
  `tools/android-install.ps1`. The temporary branch trigger that ran 1 and 2 was then removed; the workflow now
  runs only from Run workflow or a tagged push to main.
- CI run 237 (`ci.yml`, same commit 5e3b820): static checks and Unity compile + EditMode/PlayMode/Visual tests
  green, including `ProjectChecksPass` with the new Android rules and `TabletAspectCaptureTests`. Frames 118 (16:10,
  1280 × 800) and 118b (5:3, 1280 × 768), both 0.00 % magenta, were looked at and kept in `docs/evidence/android/`:
  the floating stick and its "drag here to walk" tag bottom-left, Roll and Jump bottom-right, radio, notebook and
  Pause top-right, all on screen and apart.

## Known gaps

- **No device test.** Nothing here has run on a phone or tablet; only the build, the APK checks and the editor
  captures ran. Touch, sound, performance and saves on the two tablets are unverified until the owner installs it.
- **Performance on the Redmi Pad 2** (an entry-level GPU) is unknown. Both tablets use the iPhone's `Mobile`
  quality level; a lighter Android level would be a later change if the game stutters.
- **Android back button or gesture** has no explicit handling; what it does in play and on cards is untested.
- **Audio focus:** Android has no equivalent of the iOS Ambient session; whether the game pauses other apps' music
  is untested.
- **App icon:** the generated icon is the legacy one; launchers that want an adaptive icon draw it inside their
  own shape.
- **Artifacts in a public repository** can be downloaded by any signed-in GitHub user for 30 days.
- **Install script** was exercised on Linux with PowerShell 7.4 and fake `adb`/`gh` (all branches: both tablets,
  signature mismatch accepted and declined, wrong APK hash, wrong platform-tools hash, APK beside the script, gh
  download, gh not logged in). It has not run on Windows PowerShell 5.1 or against real tablets.
- **Windows USB drivers** for the Samsung tablet may need a manual install (see above).
