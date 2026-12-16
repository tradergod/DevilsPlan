# Mind Arena — Unity (Android) 클라이언트 실행 및 빌드 가이드

> **수록 MVP 게임 (5종)**: `벽바둑 2 (Wall Go 2)` · `수식 신호등 (Equation Traffic Light)` · `포인트 오목 (Point Gomoku)` · `그라데이션 (Gradation)` · `저격 홀덤 (Sniper Hold'em)`

---

## 1. 권장 개발 환경
- **Unity Hub + Unity 6000.0 LTS** (또는 **Unity 2022.3 LTS**)
  - 설치 모듈 체크: **Android Build Support** (`OpenJDK`, `Android SDK & NDK Tools`)
- **멀티플레이어 서버**: Node.js 22+ (`h:\Workspace\DevilsPlan\server\`)
- **C# 코어 단위 테스트**: .NET 6 SDK (`h:\Workspace\DevilsPlan\tests\MindArena.Core.Tests\`)

---

## 2. Unity에서 바로 실행하기 (Zero-Setup)
1. **Unity Hub** → `Add project from disk` → `h:\Workspace\DevilsPlan\unity-client` 선택.
2. 프로젝트가 열리면 `Assets/Scenes/Bootstrap.unity` 씬을 열고 **Play(▶)** 버튼 클릭!
3. `[RuntimeInitializeOnLoadMethod]`로 `MindArenaApp`이 자동 부팅되어 **1080×1920 세로형 모바일 다크-골드 로비**와 **5개 게임 전체 화면**이 즉시 실행됩니다.
   - **AI 대전**: 즉시 1인으로 5개 게임 전부 플레이 가능
   - **로컬 2인 (패스앤플레이)**: 한 기기에서 번갈아 플레이
   - **온라인 멀티**: `server/`에서 `npm start` 실행 후 `ws://127.0.0.1:8080` 연결 (안드로이드 에뮬레이터에서는 `ws://10.0.2.2:8080`, 실기기는 PC 로컬 IP `ws://192.168.x.x:8080`)

---

## 3. Android APK 빌드 & 실기기 설치 (Android CLI / ADB)
1. Unity 상단 메뉴 `File → Build Profiles (또는 Build Settings) → Android → Switch Platform`.
2. `Player Settings`:
   - Orientation: `Portrait`
   - Scripting Backend: `IL2CPP`, Target Architectures: `ARM64`
   - Internet Access: `Require` (`ws://` 로컬 테스트 시 Cleartext Traffic 허용 또는 배포 시 `wss://` HTTPS 리버스 프록시 적용)
3. `Build` → `MindArena.apk` 생성.
4. 설치된 Android CLI / `adb`로 기기 설치:
   ```powershell
   adb devices
   adb install -r MindArena.apk
   ```

---

## 4. C# 코어 로직 & 멀티플레이어 서버 자동 검증 명령어
Unity를 열지 않고도 터미널에서 5개 게임의 모든 C# 규칙과 멀티플레이어 서버를 즉시 검증할 수 있습니다:
```powershell
# 1) Unity Assets/Scripts/Core Pure C# 엔진 120개 단위 테스트 실행
dotnet run --project h:\Workspace\DevilsPlan\tests\MindArena.Core.Tests\MindArena.Core.Tests.csproj

# 2) Node.js WebSocket Authoritative 멀티플레이어 서버 통합 테스트 실행
Set-Location h:\Workspace\DevilsPlan\server
npm test

# 3) 멀티플레이어 서버 상시 실행 (포트 8080)
npm start
```
