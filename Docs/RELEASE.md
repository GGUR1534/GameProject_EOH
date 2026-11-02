# Windows MVP 배포

현재 배포 버전은 프로젝트의 `bundleVersion` 기준 **0.2.0**입니다. 플레이 테스트용 후보이며, 다른 PC에서의 완주 검증은 아직 수행하지 않았습니다.

## 배포 파일

- `Releases/EchoOfHelheim-Windows.zip`: 플레이어에게 전달할 전체 패키지.
- `Releases/EchoOfHelheim-Windows.zip.sha256`: ZIP 자체의 SHA-256 검증값.
- ZIP 내부 `README.md`: 한국어 실행·조작·진행 안내.
- ZIP 내부 `release-manifest.json`: 제품·버전·생성 시각·각 파일의 크기와 SHA-256.
- ZIP 내부 `Lato-OFL.txt`: 사용한 폰트 라이선스.

디버그 폴더와 에디터용 편집 안내는 배포 ZIP에서 제외합니다. EXE만 따로 배포하지 마세요.

## 빌드 후 패키징

Unity에서 Windows 빌드를 완료한 후 프로젝트 루트에서 실행합니다.

```powershell
./Tools/Package-Windows.ps1
./Tools/Verify-WindowsPackage.ps1 -LaunchSmokeTest
```

첫 스크립트는 현재 빌드 폴더에서 필수 파일을 선택해 ZIP과 검증값을 갱신합니다. **게임을 빌드하지는 않습니다.** 프로젝트 버전을 바꿨다면 먼저 다시 빌드하세요.

두 번째 스크립트는 ZIP을 `Artifacts/PackageChecks`의 새 폴더에 풀어 모든 파일을 검사합니다. `-LaunchSmokeTest`를 붙이면 해당 복사본을 12초 동안 실행해 프로세스 유지 및 엔진·그래픽·입력 초기화 로그를 확인한 뒤, 검사에서 시작한 프로세스만 종료합니다. 다른 실행 중인 게임이나 Unity는 종료하지 않습니다. 실행 화면의 시각적 검증이나 완주 검사를 대신하지 않습니다.

결과는 `Artifacts/release-verification.json`에 기록합니다. 검증용 압축 해제 폴더와 로그는 비교·문제 분석용으로 남기며 Git에는 포함하지 않습니다.

## 확인한 결과

- ZIP 검증값 및 내부 **166개 파일** 크기·SHA-256 일치.
- 새 폴더의 독립 Windows 플레이어 12초 실행 유지.
- Unity 6000.0.33f1, Direct3D 11, 입력 시스템 초기화 확인.
- 시작 로그에 게임 예외 없음.

## 다른 PC에서 남은 확인

- ZIP을 모두 풀고 에디터 없이 실행.
- Enter 시작, WASD/마우스, 소리, 일시정지 확인.
- 세 구역 완주와 사망·재시작 확인.
- 소리 설정을 바꾼 후 종료·재실행해 유지 확인.
- 완주 시간, 막힌 위치, Player.log 기록.

## 0.2.0 원형 맵 업데이트

현재 배포 후보는 0.2.0 SanctuaryRing 씬입니다. 이전 0.1.0 패키지는 Releases/EchoOfHelheim-Linear-MVP-0.1.0.zip으로 보관했습니다. 앞의 0.1.0 검증 수치는 이전 버전 기록이며, 최신 파일 수와 검증 결과는 Artifacts/release-verification.json을 확인하세요.
