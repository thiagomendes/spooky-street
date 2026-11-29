# Spooky Street

Single-player, third-person neighborhood mystery for iPhone (TestFlight first) built with Unity 6.3 LTS,
URP, Input System and Cinemachine. Product and acceptance contract: [`Spooky-Street-Spec.md`](Spooky-Street-Spec.md).

- Current increment: **S000 walking skeleton** — [`docs/S000-walking-skeleton.md`](docs/S000-walking-skeleton.md)
- One-time CI/TestFlight setup: [`docs/ci-setup.md`](docs/ci-setup.md)
- Decisions: [`docs/decisions.md`](docs/decisions.md) · Asset provenance: [`docs/asset-provenance.md`](docs/asset-provenance.md)

## Open and play

Open the repository root with **Unity 6000.3.28f1**, open `Assets/SpookyStreet/Scenes/LanternLane.unity`,
press Play. Keyboard: WASD/arrows walk, Space jumps, right-mouse-drag orbits, R recenters, Esc pauses.
Gamepad: left stick, south button, right stick, start. Touch: left-side floating stick, Jump button,
drag elsewhere to orbit.

## Checks without Unity

```bash
./tools/check-local.sh
```

## Pipeline

PR → **CI** (static checks + engine-free tests; Unity EditMode/PlayMode when licence secrets exist) →
merge → Actions → **Build for TestFlight** (Linux Unity export → macOS sign/upload → processing status).

## Android tablets (family testing)

Test APK for the family tablets (Samsung Galaxy Tab S10 FE, Xiaomi Redmi Pad 2). Never published to a store.
Full guide, signing and known gaps: [`docs/android.md`](docs/android.md).

**Gerar uma versão:** no GitHub, aba **Actions** → **Android APK** (lista à esquerda) → botão **Run workflow** à direita
→ deixar `main` → **Run workflow**. Ou um merge no `main` com `[android]`
na mensagem. Leva de 30 a 45 minutos.

**Instalar pelo PC com Windows:**

1. Só na primeira vez, em cada tablet: ligar o modo desenvolvedor e a depuração USB (passo a passo em
   [`docs/android.md`](docs/android.md)).
2. Só na primeira vez, no PC: instalar o GitHub CLI e entrar no GitHub.

   ```powershell
   winget install --id GitHub.cli
   gh auth login
   ```

3. Atualizar o projeto, ligar o tablet no cabo USB e rodar o script:

   ```powershell
   git pull
   powershell -ExecutionPolicy Bypass -File .\tools\android-install.ps1
   ```

O script baixa a última versão que deu certo e confere o arquivo. Ele também baixa e confere o `adb` oficial do
Google, mostra os tablets conectados e instala por cima. Se a versão instalada não aceitar ser substituída, ele
pergunta antes de apagar, porque apagar perde o progresso salvo. Para usar um APK já baixado:
`-Apk C:\caminho\SpookyStreet.apk`.
