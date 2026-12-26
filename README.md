# RyuSync

Windows 11과 SteamOS에서 Ryujinx·Yuzu User Save를 WebDAV로 동기화하는 로컬 애플리케이션입니다. C#/.NET 백엔드가 파일·버전·작업을 관리하고, React 설정 페이지를 같은 로컬 서버에서 제공합니다.

**개발 초기 버전입니다.** Linux에서 합성 세이브와 테스트 WebDAV 서버를 사용한 자동 검증, 설정 화면 렌더링, Linux 실행 및 Windows 크로스 빌드를 확인했습니다. 실제 Windows·SteamOS의 Ryujinx와 NAS를 사용한 왕복 플레이 검증은 아직 수행하지 않았습니다. 아래 절차는 직접 확인하기 위한 사용·테스트 안내입니다.

소스의 `0.2.0-alpha.1`부터 Yuzu 기본 Account Save, 여러 설치본·실행 프로필, 교차 동기화 시험 승인과 서버 복원 예약을 지원합니다. [Yuzu 설정·이전 버전 가져오기 안내](docs/yuzu.md)를 먼저 확인하세요. 기존 `v0.1.0-alpha.1` 릴리스에는 이 기능이 없습니다. 새 기본 상태 폴더와 원격 `ryusync-v2` 영역은 이전 버전과 분리됩니다.

## 목차

- [Yuzu·교차 동기화 사용법](docs/yuzu.md)
- [준비물과 배포 방식](#준비물과-배포-방식)
- [Windows 11에서 빌드하고 테스트하기](#windows-11에서-빌드하고-테스트하기)
- [SteamOS에서 사용하기](#steamos에서-사용하기)
- [웹 설정과 게임 등록](#웹-설정과-게임-등록)
- [웹 게임 이름·썸네일](#웹-게임-이름썸네일)
- [Steam에 비 Steam 게임으로 등록하기](#steam에-비-steam-게임으로-등록하기)
- [Windows ↔ SteamOS 왕복 테스트](#windows--steamos-왕복-테스트)
- [충돌·실패·서버에만 있는 세이브 처리](#충돌실패서버에만-있는-세이브-처리)
- [저장 위치·업데이트·문제 해결](#저장-위치업데이트문제-해결)
- [자동 테스트 및 현재 제한](#자동-테스트-및-현재-제한)

## 준비물과 배포 방식

| 목적 | 필요한 것 |
|---|---|
| Windows에서 소스 빌드·자동 테스트 | Git, **.NET 10 SDK**, Node.js **22.12 이상인 22.x 또는 24.x**, npm |
| 빌드된 Windows 프로그램 실행 | Windows 11 x64, 배포 폴더 전체 |
| 빌드된 Linux 프로그램 실행 | SteamOS x64, 배포 폴더 전체, Desktop Mode의 브라우저 |
| 실제 파일 동기화 테스트 | 읽기·쓰기 가능한 WebDAV 서버, 계정, HTTPS 주소 |
| 실제 게임 로드 확인 | 각 기기의 Ryujinx와 게임, 가능하면 같은 게임 업데이트 버전 |

설치 프로그램은 [Git for Windows](https://git-scm.com/downloads/win), [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Node.js](https://nodejs.org/en/download) 공식 사이트에서 받으세요. .NET은 Runtime이 아닌 **SDK**를 선택해야 빌드와 테스트가 가능합니다.

[GitHub Releases](https://github.com/tugsis/ryujinx-save-sync/releases)에서 실행 파일을 다운로드할 수 있습니다. 초기 버전은 **Pre-release(시험판)**로 표시됩니다.

- Windows 11 x64: `ryusync-버전-win-x64.zip` 전체를 압축 해제하고 PowerShell에서 `.\ryusync.exe serve`를 실행합니다.
- SteamOS / Linux x64: `ryusync-버전-linux-x64.tar.gz` 전체를 빈 폴더에 압축 해제하고 `./ryusync serve`를 실행합니다. 필요하면 먼저 `chmod +x ryusync`를 실행하세요.
- 콘솔에 표시된 설정 링크를 같은 기기의 브라우저로 엽니다. 백엔드 실행 중 설정 페이지를 다시 열려면 별도 터미널에서 `open` 명령을 사용합니다.
- `SHA256SUMS.txt`로 다운로드 파일의 SHA256을 확인할 수 있습니다. Windows는 `Get-FileHash 파일명 -Algorithm SHA256`, Linux는 같은 폴더에서 `sha256sum -c SHA256SUMS.txt --ignore-missing`을 사용합니다.

GitHub의 **Source code** ZIP은 실행 파일이 아닙니다. 소스에서 직접 빌드하려면 아래 절차를 따르세요. SteamOS용 실행 파일은 NAS에 설치하지 않습니다. NAS에는 WebDAV 서버만 필요합니다.

`--self-contained true`로 만든 배포 폴더에는 .NET 런타임이 포함됩니다. **대상 기기에 .NET SDK나 Node.js를 설치하지 않고도 실행할 수 있습니다.** 다만 Linux의 기본 시스템 라이브러리까지 포함하는 것은 아닙니다. [Microsoft 배포 문서](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish)

### Linux 개발 PC에 .NET SDK 설치하기

Linux에서 소스를 빌드할 때도 **.NET 10 SDK**가 필요합니다. `dotnet: command not found`가 나오면 SDK 설치와 PATH를 확인하세요. 셸이 제안하는 `dotnet-host` 패키지만으로는 이 프로젝트를 빌드할 수 없습니다.

패키지 관리자 대신 [Microsoft 공식 설치 스크립트](https://learn.microsoft.com/en-us/dotnet/core/install/linux-scripted-manual)를 사용해 사용자 홈에 설치하는 예시입니다.

```bash
curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet" --no-path
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --list-sdks
dotnet --version
```

`10.0.xxx` SDK가 표시되는지 확인하세요. 설치 위치는 영구적인 `~/.dotnet`이며 `/tmp`에는 설치 스크립트만 둡니다. 새 Bash 터미널에서도 사용하려면 위의 `DOTNET_ROOT`와 `PATH` 설정을 `~/.bashrc`에 추가하세요. 로그인 셸에는 `~/.profile`에도 같은 설정을 둘 수 있습니다. 이미 추가했다면 반복해서 넣을 필요는 없습니다.

현재 열려 있는 터미널에는 설정 변경이 자동 반영되지 않으므로 `source ~/.bashrc`를 실행하거나 새 터미널을 여세요. 프론트엔드 빌드에는 Node.js와 npm도 필요합니다.

## Windows 11에서 빌드하고 테스트하기

### 1. 소스 준비

PowerShell을 열고 프로젝트를 둘 위치에서 실행합니다. 아래의 `C:\src`는 예시입니다.

```powershell
git clone https://github.com/tugsis/ryujinx-save-sync.git
Set-Location .\ryujinx-save-sync

dotnet --version
node --version
npm --version
```

설치 직후 명령을 찾지 못하면 PowerShell을 새로 열어 보세요. 기존에 복제한 저장소는 작업 내용을 확인한 뒤 `git pull --ff-only`로 갱신하면 됩니다.

### 2. 화면·백엔드 빌드 및 자동 테스트

**저장소 루트**에서 아래 순서대로 실행합니다. 단계가 실패하면 오류를 해결한 뒤 다음 단계로 진행하세요.

```powershell
npm --prefix frontend ci
npm --prefix frontend run build
dotnet build .\backend\RyuSync.Api
dotnet test .\backend\RyuSync.Tests --logger "console;verbosity=normal"
```

- 마지막 명령이 `Failed: 0` 또는 모든 테스트 통과로 끝나는지 확인합니다.
- 자동 테스트는 임시 데이터와 로컬 테스트 HTTP 서버를 사용합니다. 실제 WebDAV 계정이나 Ryujinx 설치는 필요하지 않습니다.
- Linux에서 실행한 테스트 통과 결과와 본인의 Windows에서 실행한 결과는 구분해서 확인하세요.

### 3. Windows 실행 폴더 만들기

```powershell
dotnet publish .\backend\RyuSync.Api -c Release -r win-x64 --self-contained true -o .\artifacts\win-x64
```

실행 파일은 `artifacts\win-x64\ryusync.exe`입니다. `.exe` 하나만 옮기지 말고 **`win-x64` 폴더 전체**를 보관·복사하세요. DLL, SQLite 라이브러리, `wwwroot` 화면 파일이 함께 필요합니다.

### 4. 테스트용 Ryujinx 데이터 복제

Ryujinx를 완전히 종료하고 원본 데이터를 별도 백업하세요. 원본 진행 상황을 보호하려면 처음에는 데이터 루트 전체를 복사한 테스트 설치본을 사용합니다.

일반 설치의 `%APPDATA%\Ryujinx`를 복사하는 PowerShell 예시:

```powershell
$ryuSource = Join-Path $env:APPDATA "Ryujinx"
$ryuTestRoot = Join-Path $env:USERPROFILE ("RyuSync-Test-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
New-Item -ItemType Directory -Path $ryuTestRoot | Out-Null
Copy-Item -LiteralPath $ryuSource -Destination (Join-Path $ryuTestRoot "Ryujinx") -Recurse
Write-Output (Join-Path $ryuTestRoot "Ryujinx")
```

포터블·커스텀 설치라면 `$ryuSource`를 **실제 데이터 루트**로 바꾸세요. 복사한 폴더의 `bis`, `games`, `system`을 확인합니다. RyuSync 웹 설정에도 출력된 테스트 데이터 루트를 입력해야 합니다.

**중요:** RyuSync의 데이터 폴더를 바꾸는 것만으로 Ryujinx의 데이터 폴더가 바뀌지는 않습니다. 테스트용 게임 플레이도 복사한 데이터 루트를 사용하도록 Ryujinx를 설정하세요. `-r`을 지원하는 빌드는 웹 설정의 실행 인수를 아래처럼 **두 줄로** 입력할 수 있습니다.

```text
-r
C:\Users\사용자\RyuSync-Test-날짜\Ryujinx
```

실제 출력된 경로로 바꾸세요. 인수는 한 줄씩 그대로 전달하므로 웹 입력란에서는 경로에 공백이 있어도 추가 따옴표를 넣지 않습니다. 해당 Ryujinx 빌드의 커스텀 데이터 루트 옵션을 확인한 후 테스트하세요.

### 5. 테스트 전용 상태로 실행

저장소 루트의 PowerShell에서 실행합니다.

```powershell
.\artifacts\win-x64\ryusync.exe serve --data-dir .\data\windows-test
```

콘솔에 표시된 `http://127.0.0.1:17843/#token=...` **전체 링크**를 브라우저에서 여세요. 이 PowerShell 창은 백엔드가 실행되는 동안 열어 둡니다. 브라우저를 닫아도 백엔드는 실행되며, 종료할 때는 콘솔에서 `Ctrl+C`를 누릅니다.

링크의 토큰은 일회성이며 유효 시간이 있습니다. 링크를 이미 사용했거나 다시 설정 화면을 열고 싶다면 **저장소 루트의 다른 PowerShell 창**에서 다음을 실행하세요.

```powershell
.\artifacts\win-x64\ryusync.exe open --data-dir .\data\windows-test
```

`open`은 같은 상태 폴더의 백엔드를 찾아 새 설정 링크를 엽니다. `serve`를 중복 실행하지 마세요. 테스트 중에는 `serve`, `open`, `launch` 모두 같은 `--data-dir`을 사용해야 합니다.

### 6. 실제 동작 확인 순서

1. [웹 설정](#웹-설정과-게임-등록)에서 테스트 데이터 루트와 별도의 WebDAV 공간(예: `ryusync-test`)을 등록합니다.
2. 게임 이름·Title ID·세이브 경로가 올바르게 탐색되는지 확인합니다.
3. 게임 하나만 등록해 **지금 동기화**를 실행하고 작업 기록에서 완료를 확인합니다.
4. 테스트용 Ryujinx 실행 파일·작업 디렉터리·인수를 설정합니다.
5. 대시보드의 **동기화 후 Ryujinx 실행**을 눌러 실행 전 동기화와 게임 실행을 확인합니다.
6. 플레이하고 저장한 뒤 **Ryujinx 프로그램 자체를 종료**합니다. 작업 기록에 `steam-post` 출처의 종료 후 동기화가 완료되는지 확인합니다.

명령으로 같은 실행 흐름을 확인할 수도 있습니다.

```powershell
.\artifacts\win-x64\ryusync.exe launch --data-dir .\data\windows-test
```

서버 주소·비밀번호·게임 등록이 준비되지 않았거나 충돌이 있으면 실행 전 단계에서 보류되는 것이 현재 동작입니다. 테스트 세이브로 정상 동작을 확인한 뒤 실제 데이터를 연결하세요.

## SteamOS에서 사용하기

EmuDeck을 사용한다면 [서비스와 Steam ROM Manager 연결](#emudeck)을 먼저 확인하세요.

### 1. Windows에서 Linux 배포 폴더 만들기

SteamOS 시스템에 SDK를 설치하는 대신, 위에서 준비한 **Windows 저장소 루트**에서 Linux용 배포 폴더를 만들 수 있습니다. 프론트엔드를 변경했다면 먼저 다시 빌드합니다.

```powershell
npm --prefix frontend run build
dotnet publish .\backend\RyuSync.Api -c Release -r linux-x64 --self-contained true -o .\artifacts\linux-x64
```

`artifacts\linux-x64` 전체를 USB·네트워크 전송 등으로 Steam Deck에 복사하세요. Windows용 `win-x64` 폴더와 구분해야 합니다. 필요하면 전송용 ZIP을 만듭니다.

```powershell
Compress-Archive -Path .\artifacts\linux-x64\* -DestinationPath .\artifacts\ryusync-linux-x64.zip -Force
```

### 2. Desktop Mode에서 배치·실행

SteamOS의 Desktop Mode로 전환하고 압축을 풀어 다음처럼 배치합니다. 사용자 이름이 `deck`인 일반적인 환경의 예시이며 실제 홈 경로에 맞춰 조정하세요.

```text
/home/deck/Applications/RyuSync/
  ryusync
  ryusync.dll
  libhostfxr.so
  ...다른 런타임·라이브러리 파일...
  wwwroot/
```

Konsole에서 실행합니다.

```bash
cd "$HOME/Applications/RyuSync"
chmod +x ./ryusync
./ryusync serve
```

콘솔의 전체 설정 링크를 Desktop Mode의 브라우저에서 엽니다. 다른 Konsole 창에서 화면을 다시 열려면:

```bash
cd "$HOME/Applications/RyuSync"
./ryusync open
```

이 절차에는 시스템 파티션 변경이나 SteamOS 읽기 전용 해제가 필요하지 않습니다. 배포 파일은 사용자 홈 아래에 둡니다. `Permission denied`면 실행 권한과 저장 장치의 실행 제한을 확인하세요. 내장 홈 디렉터리에서 먼저 테스트하는 편이 간단합니다.

### 3. SteamOS의 Ryujinx 연결

- 웹 설정의 데이터 루트 후보는 `~/.config/Ryujinx`지만, 입력란에는 `/home/deck/.config/Ryujinx`처럼 **절대 경로**를 넣으세요. `~`나 환경변수 문자열을 웹 UI가 확장하지 않습니다.
- EmuDeck·포터블·SD 카드 설치는 실제 경로가 다를 수 있습니다. Ryujinx에서 데이터 폴더를 확인하고 `bis`, `games`, `system`이 있는 루트를 선택하세요.
- Windows에서 사용한 것과 같은 WebDAV 주소·계정·공간 이름을 연결합니다. 게임과 사용자에 대응하는 **프로필 연결 이름**도 같게 지정합니다.
- 실행 파일에는 실제 Linux Ryujinx 네이티브 실행 파일을 지정하고, 작업 디렉터리와 필요 인수를 설정합니다.
- `flatpak run ...` 또는 셸 실행 문자열을 실행 파일 입력란에 통째로 넣지 마세요. 현재 구현은 분리 실행 래퍼·Flatpak·일부 AppImage의 실제 종료 추적을 검증하지 않았습니다.

처음에는 Desktop Mode에서 **지금 동기화 → 동기화 후 실행 → 종료 후 동기화**까지 확인한 다음 Gaming Mode를 테스트하세요.

## 웹 설정과 게임 등록

두 OS에서 같은 화면을 사용합니다. 현재 실제 저장소 연결은 **WebDAV**이며 Google Drive는 미구현입니다.

| 화면의 항목 | 설정 방법 |
|---|---|
| 기기 이름 | `Windows PC`, `Steam Deck`처럼 구분되는 이름 |
| WebDAV 서버 주소 | 서버의 실제 WebDAV HTTPS 엔드포인트. 일반 파일 관리 웹페이지 주소와 구분 |
| 사용자 이름·비밀번호 | 폴더 생성·목록·업로드·다운로드·테스트 파일 삭제 권한이 있는 계정 |
| 동기화 공간 이름 | 두 기기에 동일하게 입력. 예: 테스트는 `ryusync-test`, 실제 사용은 별도 공간 |
| HTTP 허용 | HTTPS가 없는 의도적인 테스트 서버에서만 선택. 계정 정보가 암호화되지 않음 |
| Ryujinx 데이터 폴더 | `bis/user/save` 자체가 아니라 `bis`, `games`, `system`의 상위 데이터 루트 |
| 실행 파일 | 실제 Ryujinx 실행 파일 하나의 절대 경로 |
| 작업 디렉터리 | 보통 Ryujinx 실행 파일이 있는 폴더. 비우면 실행 파일 폴더 사용 |
| 실행 인수 | 인수 하나당 한 줄. 데이터 루트 옵션·경로도 각각 다른 줄에 입력 |

설정 순서:

1. 저장소·데이터 루트를 입력하고 **설정 저장**을 누릅니다.
2. **WebDAV 비밀번호** 영역에 비밀번호를 입력합니다. 재시작 후에도 쓰려면 **이 기기에 안전하게 저장**을 선택하고 **연결 확인 후 적용**을 누릅니다. 전용 파일로 생성·전송·검증·삭제를 수행합니다.
3. Ryujinx를 완전히 종료한 상태에서 **게임 탐색**을 실행합니다.
4. `내 게임`에서 게임·프로필·저장 위치를 확인합니다.
5. 같은 사람의 두 기기에는 같은 프로필 연결 이름(예: `main`)을 사용해 게임을 등록합니다. 여러 사람이 있으면 `main`, `player2`처럼 구분하세요. 이 이름은 사용자가 확인하는 기기 간 대응 관계입니다.
6. **전체 동기화** 또는 게임별 **지금 동기화**를 실행하고 작업 기록을 확인합니다.

새 v2 설정의 서버에는 `ryusync-v2/<공간 이름>/saves/<게임·프로필 키>/` 아래에 버전별 아카이브와 Manifest가 생깁니다. UI에 등록한 User Save 내용만 전송하며 ROM·키·펌웨어·전체 데이터 루트를 업로드하지 않습니다.

### 비밀번호 저장·잠금·삭제

SteamOS에서 OS 보관함 없이 저장하려면 **설정 → WebDAV 비밀번호 → 기기에 저장하는 방식 → 파일에 평문 저장 (개인 기기용)**을 선택하고, **이 기기의 파일에 평문 저장**을 체크한 뒤 **연결 확인 후 적용**을 누르세요. 비밀번호는 상태 폴더의 `credentials-plaintext/*.json`에 암호화 없이 저장됩니다. 기본 Linux 위치는 `~/.local/state/ryusync-v2/credentials-plaintext/`이며 `XDG_STATE_HOME` 또는 `--data-dir` 사용 시 그 상태 폴더를 따릅니다. Windows는 기본 `%LOCALAPPDATA%/RyuSync-v2/credentials-plaintext/`입니다. 파일을 읽을 수 있는 사람은 암호를 볼 수 있으며, 상태 폴더 백업에도 포함될 수 있습니다. Linux 파일 권한은 `600`, 하위 폴더는 `700`으로 제한합니다.

파일 저장은 OS 보관함이 필요 없으며 같은 사용자·상태 폴더로 재시작하거나 사용자 서비스로 실행하면 자동으로 불러옵니다. 서버 주소·계정이 바뀌면 자동으로 다른 연결에 사용하지 않습니다. 저장 방식 전환은 새 저장이 성공한 뒤 이전 저장값을 정리하며, OS 보관함에 접근할 수 없어 삭제하지 못한 값은 ‘정리 대기’로 남습니다. ‘현재 세션 잠금’, ‘저장된 비밀번호 사용’, ‘저장된 비밀번호 삭제’는 파일 저장에도 적용됩니다. **이번 실행에서만 사용**은 이전 저장값을 삭제하지 않습니다. 파일 저장은 사용자가 명시적으로 선택한 경우에만 수행합니다. Linux에서 Chrome을 이용한 파일 저장·재시작·인증·삭제 검증은 프론트엔드/API 빌드 후 `python3 tests/file_credentials_ui.py`로 실행합니다. 임시 데이터와 테스트 WebDAV만 사용합니다.

저장은 선택 사항이며 기본값은 **이번 실행에서만 사용**입니다. **기기에 저장하는 방식**에서 OS 보관함 또는 **파일에 평문 저장 (개인 기기용)**을 선택할 수 있습니다. **이 기기에 안전하게 저장**을 선택하면 Windows는 현재 사용자의 Credential Manager, Linux·SteamOS는 사용자 Secret Service에 저장합니다. `state.db`에는 보관 항목 참조와 상태만 기록하고 비밀번호는 기록하지 않습니다. 같은 상태 폴더·OS 사용자로 다시 실행하면 저장값을 읽어 Steam 실행 전·후 동기화에 사용합니다. 초기 자동 읽기는 OS 잠금 해제 창을 띄우지 않습니다.

| 버튼·상태 | 의미 |
|---|---|
| 연결 확인 후 적용 | 입력한 비밀번호로 연결을 확인하고 세션 또는 OS 보관함에 적용. 실패하면 기존 정상 저장값 유지 |
| 저장된 비밀번호 사용 | 저장값을 다시 읽으며 필요한 경우 OS 보관함 해제 창 표시 |
| 현재 세션 잠금 | 현재 앱의 인증 사용 중지. 저장값은 유지하며 다음 앱 실행에서는 다시 읽기 가능 |
| 저장된 비밀번호 삭제 | 현재 연결의 저장값을 삭제하고 현재 앱 인증도 중지. 세이브와 이력은 유지 |
| 이전 연결·정리 대기 보관 항목 | 주소·계정 변경 전 항목이나 중단된 저장·삭제 항목을 정리 |
| 보관함 다시 확인 | OS 보관함 사용 가능 여부를 다시 확인. 세션 잠금을 자동 해제하지 않음 |

Linux는 시스템의 `libsecret-1.so.0` 및 GLib/GIO와 사용자 세션의 Secret Service 구현이 필요합니다. .NET self-contained 배포가 OS 보관함까지 설치하는 것은 아닙니다. **보관함 이용 불가**면 세션 입력을 사용하고, **보관함 잠김**이면 Desktop Mode에서 OS 보관함을 해제한 뒤 **저장된 비밀번호 사용**을 누르세요. SteamOS의 시스템 읽기 전용 해제는 요구하지 않습니다. Desktop/Gaming Mode 간 보관함 사용과 재부팅 자동 해제 여부는 기기 환경에 따라 확인해야 합니다.

서버 URL·계정 변경 시 기존 비밀번호를 새 주소에 자동 전송하지 않습니다. 새 연결에 대해 다시 입력하거나 해당 연결에 저장된 값을 명시적으로 사용하세요. 비밀번호는 다른 PC로 동기화하지 않으므로 각 기기에 한 번씩 저장합니다. 게임 실행·동기화 중에는 인증 변경을 보류합니다. 저장값을 읽은 상태와 서버 연결 확인 상태를 별도로 표시하며, 401 응답 후에는 재입력 또는 저장값 재사용 전까지 자동 재시도를 중지합니다.

자동화 환경에서는 `RYUSYNC_WEBDAV_PASSWORD`도 사용할 수 있습니다. 시작 시 환경변수가 OS 저장값보다 우선하고, 웹에서 직접 적용한 값은 현재 실행에서 우선합니다. 앱에서 저장값을 삭제해도 외부 환경변수는 제거되지 않습니다. OS 저장값만 사용하려면 실행 환경에서 변수를 제거한 뒤 재시작하세요. 일반 설정 저장은 비밀번호 입력을 암묵적으로 적용하지 않습니다.

앱 제거 전에 저장값과 이전 연결 항목을 삭제할 수 있습니다. 앱을 먼저 제거했다면 Windows 자격 증명 관리자 또는 Linux 보관함 관리 도구에서 `RyuSync/WebDAV/` 대상 또는 `RyuSync WebDAV` 항목을 확인해 삭제하세요. 다른 앱·상태 폴더의 항목은 함께 지우지 마세요. 구현 설계는 [비밀번호 저장 계획](docs/PLAN-credential-storage.md)에 정리되어 있습니다.

## Steam에 비 Steam 게임으로 등록하기

Steam의 **게임 → 라이브러리에 비 Steam 게임 추가**에서 RyuSync 실행 파일을 선택하고, 속성에서 아래처럼 설정합니다. [Valve 안내](https://help.steampowered.com/en/faqs/view/4B8B-9697-2338-40EC)

### Windows 11 예시

RyuSync 배포 폴더를 `C:\Tools\RyuSync`로 복사했다고 가정합니다. 설정 화면에서 실제 Ryujinx 실행 경로는 별도로 지정합니다.

| Steam 속성 | 값 |
|---|---|
| 이름 | `Ryujinx (RyuSync)` 등 자유롭게 지정 |
| 대상 | `"C:\Tools\RyuSync\ryusync.exe"` |
| 시작 위치 | `"C:\Tools\RyuSync"` |
| 실행 옵션 | `launch` |

앞서 만든 **테스트 상태 폴더**를 계속 사용할 때는 실행 옵션에 해당 폴더의 절대 경로도 넣습니다.

```text
launch --data-dir "C:\src\ryujinx-save-sync\data\windows-test"
```

이 예시 경로는 실제 저장소 위치로 바꾸세요. `--data-dir`을 생략하면 `%LOCALAPPDATA%\RyuSync`의 일반 설정을 사용하므로 테스트 설정과 섞이지 않습니다.

### SteamOS 예시

Desktop Mode의 Steam에서 비 Steam 게임으로 추가한 뒤 확인합니다. [Valve Desktop Mode 안내](https://help.steampowered.com/en/faqs/view/671A-4453-E8D2-323C)

| Steam 속성 | 값 |
|---|---|
| 이름 | `Ryujinx (RyuSync)` 등 자유롭게 지정 |
| 대상 | `"/home/deck/Applications/RyuSync/ryusync"` |
| 시작 위치 | `"/home/deck/Applications/RyuSync"` |
| 실행 옵션 | `launch` |
| 호환성 | Linux 네이티브 빌드이므로 Proton 강제 사용을 해제하고 실행 |

`/home/deck`은 실제 사용자 홈 경로에 맞춰 바꾸세요. 설정 후 Gaming Mode 라이브러리의 비 Steam 항목에서 실행합니다. Deck 창을 쓰려면 게임 실행 옵션에 `--deck`을 추가하세요. 자세한 창 실행·브라우저 요구사항은 아래 ‘Steam Deck 화면을 비Steam 게임으로 열기’를 참고하세요. 세션 전용 비밀번호는 백엔드 종료 시 사라집니다. OS 보관함에 저장했다면 모드 전환 후 읽을 수 있는지 확인하고, 잠겨 있다면 Desktop Mode에서 해제하세요.

### 실행 중·종료 후의 동작

```text
Steam에서 플레이
 → 서버와 로컬 버전 비교·동기화
 → 정상 완료되면 Ryujinx 실행
 → Ryujinx 프로세스 종료 대기
 → 세이브 안정화 및 종료 후 동기화
```

- Ryujinx 하나를 등록한 경우, 등록된 게임·프로필 전체를 시작 전에 비교하고 종료 후 변경된 항목을 전송합니다.
- **게임에서 메뉴로 돌아온 것만으로는 종료가 아닙니다.** Ryujinx 프로그램 자체를 종료해야 합니다.
- 플레이 중 웹에서 누른 동기화는 `종료 후 대기`로 표시하고 종료 후 전체 작업에 포함합니다.
- 정상 종료 뒤에도 작업 기록에서 `steam-post`가 완료되었는지 확인한 후 다음 기기에서 플레이하세요.
- Steam의 강제 중지, 백엔드 종료, 즉시 절전·전원 종료는 마지막 전송을 끊을 수 있습니다. 다음 실행에 상태를 확인하고 웹에서 다시 동기화하세요.
- 기존에 등록한 Ryujinx 바로가기를 직접 실행하면 시작 전 동기화 흐름을 거치지 않습니다. 동기화하려는 플레이에는 RyuSync 바로가기를 사용하세요.

## Windows ↔ SteamOS 왕복 테스트

가능하면 두 기기에서 같은 게임·업데이트 버전과 복제한 테스트 데이터를 사용합니다. 테스트용 원격 공간은 실제 사용 공간과 구분하세요.

| 순서 | 실행 | 확인할 결과 |
|---|---|---|
| 1 | Windows에서 게임 하나를 등록하고 동기화 | 원본 세이브 업로드 완료 |
| 2 | SteamOS에서 같은 게임·프로필 연결 이름을 등록하고 동기화 | 최초 내용이 다르면 버전 선택, Windows 원본을 선택해 적용 |
| 3 | SteamOS에서 게임 실행 | Windows에서 저장한 진행 상황이 실제 게임에서 로드됨 |
| 4 | SteamOS에서 진행·저장하고 Ryujinx 종료 | `steam-post` 업로드 완료 |
| 5 | Windows에서 Steam의 RyuSync 바로가기 실행 | `steam-pre` 완료 후 게임 시작, SteamOS에서 저장한 진행 상황 로드 |
| 6 | Windows에서 다시 진행·저장·종료 | 업로드 완료 후 SteamOS에서도 같은 진행 상황 확인 |

다운로드 적용이 있었다면 **백업** 화면에 이전 로컬 폴더가 기록되는지 확인하세요. 단순 전송 완료뿐 아니라 **게임에서 정상 로드되는지**까지 확인해야 해당 조합의 세이브 호환성을 검증할 수 있습니다.

## 충돌·실패·서버에만 있는 세이브 처리

### 두 기기에서 각각 플레이한 경우

공통 버전에서 두 기기가 각각 바뀌면 최신 시각만으로 덮어쓰지 않습니다. 웹 **작업 기록 → 버전 선택**에서 원하는 기기 버전을 선택합니다. 선택하지 않은 로컬 내용도 별도 원격 revision과 적용 전 백업으로 보존합니다. 두 세이브의 게임 내부 진행도를 자동 해석하거나 합치지는 않습니다.

처음 연결한 양쪽 내용이 다를 때도 같은 절차를 사용합니다. 새로 생성한 초기 세이브와 기존 서버 진행 상황이 다르면 서버 원본을 확인해 선택하세요.

### 서버에만 있고 로컬 세이브 폴더가 없는 경우

1. 대상 기기의 원하는 Ryujinx 프로필로 게임을 실행해 저장 위치를 생성하고 종료합니다.
2. RyuSync에서 다시 탐색해 같은 게임·프로필 연결 이름으로 등록합니다.
3. 수동 동기화를 요청합니다. 양쪽 내용이 다르면 **서버의 기존 버전**을 선택합니다.
4. 게임에서 정상 로드되는지 확인한 후 Steam 자동 실행 흐름을 사용합니다.

현재는 저장소 인덱스를 자동 생성하는 초기화 실행 모드가 없습니다. 원격 목록에 보인다고 로컬에 숫자 폴더를 임의로 만들거나 다른 기기의 내부 인덱스를 복사하지 마세요.

### 연결 실패·인증 만료·전송 중단

- 실행 전 실패: Ryujinx 실행을 보류하고 설정 화면에서 확인하도록 합니다. 현재 오프라인 실행 우회 버튼은 없습니다.
- 업로드 실패: 현재 파일과 미전송 스냅샷을 보존합니다. 연결·비밀번호를 복구한 뒤 **전체 동기화**를 눌러 재시도합니다.
- 재시작 후: OS 보관함에서 인증을 불러오거나 비밀번호를 다시 입력합니다. 다음 동기화 요청에서 같은 저장소 범위의 미전송 스냅샷을 먼저 다시 게시합니다.
- 파일 교체 중 종료: 저널과 복사본을 보존하고 동기화를 차단할 수 있습니다. [복구 절차](docs/recovery.md)를 확인하세요.

## 저장 위치·업데이트·문제 해결

### 앱 데이터와 백업

| OS | 기본 상태 폴더 |
|---|---|
| Windows | `%LOCALAPPDATA%\RyuSync-v2` |
| SteamOS | `$XDG_STATE_HOME/ryusync-v2`, 미설정 시 `~/.local/state/ryusync-v2` |
| 테스트·커스텀 | `--data-dir` 또는 `RYUSYNC_DATA_DIR`로 지정한 폴더 |

상태 폴더에는 `state.db`, `backups`, `staging`, 로컬 접속 정보 등이 들어갑니다. 세이브 디렉터리 안에 상태 폴더를 두지 마세요. 같은 상태 폴더는 한 백엔드만 실행할 수 있고, 서로 다른 에이전트가 같은 Ryujinx 데이터를 동시에 관리하게 설정하면 안 됩니다.

백업과 미전송 스냅샷은 자동 삭제하지 않습니다. 용량을 확인하고, 앱 종료 후에도 `staging`을 임의로 지우지 마세요. `instance.json`은 로컬 API 인증 정보를 포함하므로 외부에 공유하지 않습니다.

### 업데이트

1. Ryujinx와 RyuSync 백엔드를 종료합니다.
2. 소스를 갱신하고 프론트엔드 빌드·OS별 `dotnet publish`를 다시 실행합니다.
3. 별도의 새 배포 폴더로 전체 파일을 복사해 실행합니다. 기존 실행 중인 DLL만 교체하지 않습니다.
4. 기존 상태 폴더와 백업은 보존하고 동일한 `--data-dir` 설정을 유지합니다. 실행 파일 경로를 옮겼다면 Steam 대상도 수정합니다.

### 관리자가 새 릴리스 배포하기

`Directory.Build.props`의 `Version`을 갱신하고, `docs/releases/v버전.md`에 릴리스 설명을 작성해 커밋·푸시합니다. 해당 커밋에 버전 태그를 붙여 푸시하면 `.github/workflows/release.yml`이 Windows·Linux에서 테스트 후 실행 파일, 압축파일, 체크섬을 생성하고 GitHub Release를 게시합니다.

```bash
git tag v0.1.0-alpha.1
git push origin v0.1.0-alpha.1
```

위 태그는 첫 배포 예시입니다. 다음 배포에는 새 버전을 사용하세요. `-alpha.1`처럼 하이픈이 있는 태그는 시험판으로 게시합니다. 배포가 실패하면 GitHub Actions의 Release 실행에서 오류를 확인하고 수정합니다. 인증서·개인키·로컬 상태 폴더는 배포물에 포함하지 않습니다.

### 자주 발생하는 문제

| 증상 | 확인할 내용 |
|---|---|
| Linux에서 `dotnet: command not found` | .NET 10 SDK를 설치하고 `~/.dotnet`을 PATH에 추가. 현재 터미널은 `source ~/.bashrc`로 갱신 |
| `A compatible .NET SDK was not found` | `dotnet --list-sdks`에서 10.0 SDK 확인. 빌드에는 Runtime·Host 대신 SDK가 필요 |
| PowerShell이 `npm.ps1` 실행을 차단함 | `npm` 대신 `npm.cmd`로 같은 명령 실행. 예: `npm.cmd --prefix frontend ci` |
| GitHub에서 실행 파일을 찾을 수 없음 | Releases의 시험판을 포함해 확인. Source code 대신 OS에 맞는 첨부 압축파일 다운로드 |
| 설정 링크에서 연결 필요·401 표시 | 같은 상태 폴더로 `open` 실행. 오래된 일회성 링크를 재사용하지 않음 |
| 빈 화면·화면 파일 없음 | `npm --prefix frontend run build` 후 다시 publish. 배포 폴더 전체를 복사했는지 확인 |
| 이미 실행 중·파일 잠금·포트 충돌 | 동일 상태 폴더의 백엔드 중복 실행 확인. 기존 프로세스를 확인한 뒤 정상 종료 |
| 다른 포트가 필요함 | `serve --port 17844` 사용. 이후 `open`·`launch`에도 같은 상태 폴더를 지정하면 실행 중 주소를 읽음. 자동 시작 시 사용할 포트도 `--port 17844`로 지정 |
| 세이브 인덱스 없음 | 데이터 루트 선택 확인. 게임을 한 번 실행했는지 확인 |
| 탐색 때 실행 중 오류 | Ryujinx를 완전히 종료하고 재탐색 |
| WebDAV 인증·권한·404·리디렉션 오류 | 최종 WebDAV 엔드포인트, 계정 권한, 폴더 경로 확인. 연결 테스트는 테스트 파일 삭제 권한도 필요 |
| HTTPS 인증서 또는 TLS 연결 오류 | 기기의 날짜·시간과 서버 인증서의 만료일·도메인·중간 인증서 확인. 만료된 인증서는 NAS 또는 리버스 프록시에서 갱신하고 WebDAV 주소에 실제 적용됐는지 확인한 뒤 연결 테스트 재시도 |
| WebDAV 도메인을 찾지 못함·접속 실패 | DNS 설정, 서버 주소·포트, 방화벽과 서버 실행 상태 확인 |
| SteamOS 실행 권한·라이브러리 오류 | Linux 배포 폴더 전체와 실행 권한 확인. 필요한 시스템 라이브러리 누락 여부 확인 |
| 온라인 디자인 초안에서는 실제 동기화가 안 됨 | `settings-preview` 및 기존 온라인 초안은 시뮬레이션. 실제 기능은 로컬 백엔드가 제공하는 화면에서 사용 |
| 다운로드 후 게임이 인식하지 못함 | 동일 게임·프로필·업데이트 버전, 실제 Ryujinx 데이터 루트와 실행 인수 확인. 백업을 보존하고 호환성 조사 |

설정 페이지는 해당 기기의 `127.0.0.1`에서만 제공합니다. NAS의 WebDAV 주소와 다르며, 다른 PC·휴대폰에서 이 주소로 원격 관리할 수는 없습니다.

## 자동 테스트 및 현재 제한

두 OS의 기본 자동 테스트·빌드:

```sh
npm --prefix frontend ci
npm --prefix frontend run build
dotnet build backend/RyuSync.Api
dotnet test backend/RyuSync.Tests
```

Linux 개발 환경의 실제 HTTP·WebDAV·실행 전후 통합 테스트:

```sh
python3 tests/integration.py
python3 tests/yuzu_integration.py
python3 tests/credentials_integration.py
```

이 Python 테스트는 셸 기반 합성 실행 파일을 사용하므로 **Windows 네이티브 실행 대상으로 작성되지 않았습니다.** Windows에서는 .NET 테스트와 위의 실제 앱 확인 절차를 사용하세요. SteamOS에서 Python 테스트를 수행하려면 소스·Python·.NET SDK가 있는 개발 환경이 별도로 필요하며, 배포 폴더만 사용하면 실행할 수 없습니다.

인증 통합 테스트에는 `libsecret`, `gnome-keyring-daemon`, `dbus-run-session`, `gdbus`가 필요합니다. 테스트가 임시 D-Bus와 데이터 디렉터리를 생성하므로 개인 보관함에 접근하지 않습니다. Windows의 네이티브 .NET 보관함 테스트도 고유한 `RyuSync/Test/` 항목만 만들고 삭제합니다. 실제 SteamOS Gaming Mode·Windows 로그인/재부팅 검증은 자동 테스트와 별도로 수행해야 합니다.

GitHub Actions에는 Windows·Linux 빌드와 .NET 테스트, Linux Python 통합 테스트를 구성했습니다. 실행 결과는 저장소 [Actions](https://github.com/tugsis/ryujinx-save-sync/actions)에서 확인하세요. 특정 실행이 성공했다고 이 문서에서 가정하지 않습니다.

현재 남아 있는 항목:

- Google Drive, 주기적 자동 동기화, Gaming Mode 전용 컨트롤러 화면.
- 실제 Windows·SteamOS의 Ryujinx·Yuzu·게임별 교차 호환성 검증 및 AppImage·Flatpak 등 분리 프로세스 실행 방식 지원.
- 자동 세이브 초기화와 오프라인 실행 선택.
- 백업 복원 버튼과 저널 복구 UI. 현재는 [수동 복구 안내](docs/recovery.md)를 제공합니다.

Ryujinx 자동 탐색은 LibHac 0.19.0의 64바이트 키·값 인덱스 형식을 사용하며 알 수 없는 형식은 중지합니다. 백업·원격 이력 자동 정리도 아직 없습니다.

## 프로젝트 구조

```text
backend/RyuSync.Core/      탐색·스냅샷·버전·WebDAV·작업·SQLite
backend/RyuSync.Api/       로컬 API·정적 화면 제공·런처 CLI
backend/RyuSync.Tests/     안전성·충돌·전송 테스트
frontend/                 실제 백엔드에 연결한 React/TypeScript UI
settings-preview/         초기 디자인 초안 (시뮬레이션)
tests/integration.py      합성 데이터 기반 HTTP 통합 테스트
PLAN.md                   최종 목표 기획
```

[구현 현황](docs/implementation-status.md) · [개발·배포 상세](docs/development.md) · [복구 절차](docs/recovery.md) · [라이선스](LICENSE)

## 웹 게임 이름·썸네일

**내 게임 → 이름·썸네일 설정 → 웹에서 이름·썸네일 가져오기**로 Title ID에 해당하는 정보를 받을 수 있습니다. Ryujinx와 Yuzu 모두 지원하며 한국어·영어·일본어를 선택할 수 있습니다. 제공처에 해당 게임·언어가 없으면 이름을 직접 지정하세요.

여러 게임은 **내 게임 → 게임 정보 한 번에 가져오기 → 전체 이름·썸네일 가져오기**를 사용하세요. 현재 탐색한 게임과 모든 등록된 동기화 대상을 Title ID로 중복 제거하여 차례로 조회합니다. 언어를 선택할 수 있으며 진행률·성공/실패 수와 실패 이유를 표시합니다. 한 게임이 실패해도 다음 게임을 계속 처리하고, 직접 지정한 이름은 유지합니다. **현재 조회 후 중지**를 누르거나 내 게임 화면을 벗어나면 현재 요청까지만 처리하며, 완료된 정보는 저장됩니다. 다른 설치본의 미등록 게임은 해당 설치본을 먼저 탐색하세요. 다시 실행하면 전체 대상의 정보를 갱신합니다.

일괄 조회 브라우저 검증은 프론트엔드와 API 빌드 후 Linux에서 `python3 tests/bulk_metadata_ui.py`로 실행할 수 있습니다. Google Chrome이 필요하며 임시 데이터와 모의 응답을 사용하므로 외부 게임 정보 서버를 조회하지 않습니다.

버튼을 눌렀을 때만 [Nlib API](https://github.com/ghost-land/Nlib-API)를 조회합니다. 받은 이름·이미지는 기기에 저장되어 오프라인에서도 표시되고, 직접 지정한 이름은 유지됩니다. 자세한 동작과 데이터 전송 범위는 [게임 메타데이터 사용법](docs/yuzu.md#웹에서-이름썸네일-받기-ryujinxyuzu-공통)을 참고하세요.

## Steam Deck 화면을 비Steam 게임으로 열기

기존 Windows/PC 화면은 그대로 사용하며 상단 **Deck 화면**으로 큰 화면 구성으로 전환할 수 있습니다. Deck 화면의 **기존 화면**에서 상세 게임 관리·서버 목록·이력·백업으로 돌아갑니다. 서버 주소·포트·설정 데이터는 같습니다.

설정·동기화 전용 Steam 바로가기는 다음처럼 등록하세요. 경로는 실제 배포 폴더로 바꾸고 SteamOS에서는 Proton 강제 사용을 해제하세요.

| Steam 속성 | 값 |
|---|---|
| 대상 | `"/home/deck/Applications/RyuSync/ryusync"` |
| 시작 위치 | `"/home/deck/Applications/RyuSync"` |
| 실행 옵션 | `deck` |

처음에는 Desktop Mode에서 Discover로 **Chromium** 또는 **Google Chrome**을 설치하고 `./ryusync deck` 실행을 확인하세요. 기존 네이티브 Chromium/Chrome 또는 Flatpak 설치본을 자동 탐색합니다. Windows에서는 Chrome/Edge를 사용할 수 있습니다. 브라우저가 없으면 오류 안내 후 종료하며 자동 설치하지 않습니다. 특수 설치는 `deck --browser "/실제/Chromium/실행파일"`로 지정할 수 있습니다.

`deck`은 매번 새 인증 링크를 받아 주소 표시줄 없는 브라우저 앱 창을 열고 **창을 닫을 때까지 실행 상태를 유지**합니다. 토큰 포함 URL을 Steam에 저장하지 마세요. 기존 기본 브라우저 프로필과 분리된 임시 프로필을 사용하며 일반 종료 시 정리를 시도합니다. 강제 종료하면 임시 프로필이 남을 수 있습니다. 화면은 터치·트랙패드와 키보드로 조작합니다. 컨트롤러는 Steam Input에서 방향키/Enter/Esc로 매핑하세요. 텍스트 입력에는 Steam 화면 키보드를 사용합니다.

게임 실행용 바로가기는 `launch --deck` 또는 `launch --deck --launch-profile 프로필ID`를 사용하세요. 게임 시작 전·후 동기화는 기존 방식이며, 인증·충돌 문제 발생 시 새 토큰으로 Deck 창을 엽니다. 문제 해결 후 창을 닫고 Steam 바로가기를 다시 실행합니다. 창을 닫는 것만으로 게임을 자동 실행하지 않습니다.

백엔드가 사용자 서비스로 실행 중이면 같은 사용자·상태 폴더의 백엔드에 연결합니다. `--data-dir`을 사용했다면 Steam 실행 옵션에도 같은 절대 경로를 넣으세요. 일반 창 닫기는 백엔드를 종료하지 않지만 Steam 강제 중지는 자동 시작된 자식 백엔드까지 중지할 수 있으므로 상시 실행은 사용자 서비스를 사용하세요. 백엔드 재시작으로 인증이 만료되면 창을 닫고 바로가기를 다시 실행합니다.

실제 SteamOS Gaming Mode의 창 포커스·모드 전환·절전 복귀·Steam 강제 중지, Flatpak 브라우저 및 Windows 앱 창은 별도 실기기 확인이 필요합니다. 구현과 검증 범위는 [Deck UI 기획](docs/ui-steamos/PLAN.md)을 참고하세요.

개발 검증: 프론트엔드/API 빌드 후 `python3 tests/deck_launcher_integration.py`, Google Chrome이 있는 Linux에서 `python3 tests/deck_ui.py`를 실행합니다. Chrome과 Xvfb가 있는 Linux에서는 `python3 tests/deck_window_smoke.py`로 실제 앱 창의 열기·닫기·런처 대기를 검증할 수 있습니다.


<a id="emudeck"></a>
## EmuDeck과 Steam ROM Manager 연결

Linux x64에서 Ryujinx를 사용할 때 적용합니다. 게임과 기존 서버를 종료하고 고정된 설치 폴더에 압축을 풀어 Desktop Mode에서 진행하세요. 사용자 서비스는 로그인 시 시작하며 sudo가 필요 없습니다.

```bash
cd /home/deck/Applications/RyuSync
chmod +x ryusync
./ryusync service install
./ryusync service status
./ryusync deck
```

1. Deck 화면은 Chromium이나 Chrome이 필요합니다. 일반 브라우저는 `./ryusync open`을 사용하세요. 서버·비밀번호를 설정하고 기본 Ryujinx 데이터 루트에서 게임을 탐색·등록한 뒤 수동 동기화를 먼저 확인하세요. 서비스 재시작 후 자동 인증하려면 해당 사용자 환경에서 이용 가능한 비밀번호 저장 방식을 선택하세요.
2. 기존 Steam ROM Manager Ryujinx 파서의 실행 파일과 인자를 기록해 둡니다. 실행 파일을 `/home/deck/Applications/RyuSync/ryusync`로 바꾸고 원래 인자 맨 앞에 아래 한 줄과 공백을 추가합니다. 원래 인자에 있는 전체 화면 옵션, ROM 경로 변수와 따옴표를 유지하세요. SD 카드 설치는 원본 스크립트의 실제 절대 경로를 사용하세요.

   ```text
   emudeck --deck --script "/home/deck/Emulation/tools/launchers/ryujinx.sh" --
   ```

3. 미리보기에서 게임 한 개를 확인하고 바로가기를 다시 생성합니다. Proton 강제 사용은 해제하세요. Ryujinx 자체만 실행할 때는 ROM 인자를 생략할 수 있습니다. 아래는 터미널에서 테스트하는 예입니다.

```bash
./ryusync emudeck --deck --script "/home/deck/Emulation/tools/launchers/ryujinx.sh" -- --fullscreen "/home/deck/Emulation/roms/switch/My Game.xci"
```

기본 경로가 `~/Emulation/tools/launchers/ryujinx.sh`이면 `--script`와 경로를 생략할 수 있습니다. `--` 뒤는 모두 원본 스크립트에 전달합니다. 기본적으로 기본 Ryujinx의 활성 게임 전체를 동기화하며 ROM 이름으로 게임을 추측하지 않습니다. 특정 동기화 그룹은 구분자 앞에 `--launch-profile ID`를 지정합니다. 이 모드에서 프로필의 실행 인자와 실행 파일은 사용하지 않습니다. 서비스 설치 시 `--data-dir`을 지정했다면 바로가기에도 구분자 앞에 같은 경로를 추가하세요.

서버가 실행 중이어야 하며 시작 전 동기화가 실패하면 게임을 열지 않습니다. 충돌 해결 후 다시 실행하세요. 정상 종료 시 스크립트와 하위 프로세스가 끝난 뒤 동기화합니다. Flatpak이나 외부 서비스로 실행을 넘기는 방식은 종료 추적을 보장하지 않습니다. 스크립트 오류, Steam 강제 중지, 서비스 재시작이 발생하면 게임 종료를 확인하고 수동 동기화하세요.

서비스 파일은 사용자 설정 폴더의 `systemd/user/ryusync.service`에 생성됩니다. 상태 확인은 `./ryusync service status`, 로그는 `journalctl --user -u ryusync.service -n 50`을 사용하세요. 게임과 동기화가 끝난 뒤 `./ryusync service remove`로 중지 및 자동 시작을 해제할 수 있습니다. 설정·세이브는 보존됩니다. 설치 경로를 바꿀 때는 기존 서비스 제거 후 다시 설치하세요. 직접 만든 같은 이름의 서비스는 덮어쓰지 않습니다. 원래 실행 방식으로 돌아가려면 파서의 실행 파일과 인자를 복원하고 바로가기를 다시 생성하세요.
