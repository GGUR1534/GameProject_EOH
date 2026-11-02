# Unity 씬 편집 가이드

`Assets/Helheim/Scenes/Helheim.unity`를 열면 Play 전에도 모든 기본 오브젝트를 볼 수 있습니다. 상단 `Helheim > Create or open MVP scene` 메뉴로도 열 수 있습니다.

| Hierarchy | 수정할 내용 |
|---|---|
| Environment | 바닥, 벽, 기둥, 문, 물길, 발판과 장식 |
| Player | 시작 위치, 이동 속도, 공격 범위, 캐릭터 외형 |
| Enemies | 적 시작 위치, 체력, Hunter 여부, Patrol Area 연결 |
| Interactables | 조각·문양·제단·귀환문 장치의 위치 |
| UI - Helheim HUD | Canvas 아래 텍스트·패널·게이지 배치 |
| Main Camera | 시작 위치·회전, Orthographic Size, Follow Camera 설정 |
| Lighting | 방향광, 전역 Volume과 환경 프로필 |
| Systems / Game Manager | 플레이어·카메라·게임플레이 영역 참조와 종 범위 |
| Gameplay Areas | 망령이 이동할 수 있는 순찰 범위 |

## 기본 작업

1. Play가 꺼져 있는 상태에서 오브젝트를 선택합니다.
2. Scene 창에서 이동하거나 Inspector의 Transform을 수정합니다. F 키로 선택한 오브젝트를 화면 중앙에 볼 수 있습니다.
3. Ctrl+S로 씬을 저장합니다.
4. Play로 확인한 뒤 종료합니다. Play 중에 변경한 값은 일반적인 Unity 동작대로 보존되지 않습니다.

## Prefab

`Assets/Helheim/Prefabs/Enemies`에는 배회·추적 망령 2종, `Prefabs/Interactables`에는 조각·문양·강화·정화·특별 조각·귀환 장치 6종이 있습니다.

현재 배치된 인스턴스를 복제하면 적의 Patrol Area 같은 씬 참조도 함께 복제됩니다. Project 창에서 새 적 Prefab을 끌어왔다면 Inspector의 Patrol Area에 해당 지역의 영역을 연결하세요. Prefab 자체에는 다른 씬의 영역 참조를 저장하지 않습니다.

문양은 Relic의 Index가 0이면 I, 1이면 II입니다. 필수 조각·퍼즐을 삭제하거나 늘릴 때는 게임의 진행 조건도 함께 검토하세요.

## 물길과 귀환 판정

- `Environment/Wet ground/Wet detection`: 젖음 영역. Wet ground를 옮기거나 크기를 바꾸면 함께 따라갑니다.
- `Environment/Channel/River detection`: 위험한 수로 영역.
- `Environment/Channel/Frost casting area`: 서리로 발판을 만들 수 있는 영역.
- `Environment/Channel/Temporary ice bridge/Safe crossing`: 얼음 발판의 안전 영역.
- `Environment/Return light/Escape detection`: 활성화 후 통과하면 승리하는 영역.

위 영역은 BoxCollider의 X/Z 범위를 사용합니다. Collider의 Is Trigger를 유지하세요. Gizmos를 켜고 해당 오브젝트를 선택하면 크기를 조절할 수 있습니다. Channel을 통째로 이동하면 연결된 발판과 판정 영역도 함께 이동합니다.

얼음 발판과 귀환문의 빛은 씬에 저장되어 있지만 처음에는 비활성 상태이므로 Hierarchy에서 회색으로 보입니다. 편집 중 확인하려면 임시로 활성화해도 됩니다. 게임 시작 시에는 진행 상태에 맞게 비활성화됩니다.

## 저장 에셋

공유 머티리얼은 `Assets/Helheim/Art/Materials`, 폰트는 `Art/HelheimFont.asset`, 환경 효과는 `Art/Atmosphere.asset`에서 수정합니다. 공유 머티리얼 수정은 같은 머티리얼을 사용하는 모든 오브젝트에 적용됩니다.

전환 도구를 다시 실행해도 이미 전환된 씬은 덮어쓰지 않습니다. 배치 수정은 Scene 창에서 진행하세요. 원래 최소 씬의 백업은 프로젝트 바깥 `Artifacts/Helheim-before-scene-conversion.unity`에 있습니다.

## 불꽃 확장

Hierarchy의 `Fire expansion`에 덩굴, 두 화로, 불꽃 제단, 마지막 조각과 추가 영혼이 저장되어 있습니다. `FirePuzzle`의 Vines/Braziers/Flames/Status 참조를 유지하세요. 덩굴의 BoxCollider가 통로를 막고, 두 화로가 켜져야 마지막 조각 상호작용이 허용됩니다. 불꽃은 Play 전부터 배치되어 있으며 점화 시 활성화됩니다.

## 전투 표시

적 프리팹 2종과 플레이어에 `CombatFeedback`이 저장되어 있습니다. 하위 오브젝트 `Attack range - fixed boundary`, `Attack charge - expands to boundary`, `Health display` 또는 `Hurt and guard display`가 실제 표시입니다. LineRenderer는 편집 모드에서 숨겨져 있으나 Hierarchy에 존재합니다. Wraith의 AttackRadius(기본 1.85)와 WindupDuration(0.85초)이 공격 판정과 예고 원에 함께 적용됩니다. 프리팹의 표시를 수정하면 연결된 적에 반영됩니다.

장애물은 활성화된 일반 Collider로 지정합니다. Trigger는 감지 영역으로 취급해 이동·시야를 막지 않습니다. 망령 시작 위치는 벽 내부와 겹치지 않게 배치하세요. 이동 판정은 몸통 중심 높이에서 반경 0.35를 사용하므로 기존 평평한 지형과 세로 장벽에 맞춰져 있습니다.

## 시작 화면

UI - Helheim HUD 아래 Start screen이 저장되어 있습니다. 편집 중 맵을 가리지 않도록 기본 비활성 상태이며 Play 시작 시 표시됩니다. HelheimHUD의 startPanel/startText 참조를 유지하세요. 시작 안내 문구는 저장된 TextMeshPro 텍스트로 편집할 수 있습니다. 게임 로직은 HelheimGame.Started/BeginRun으로 실행 여부를 제어합니다.

## 사운드 설정

Systems의 게임 관리자에 SoundPreferences가 저장되어 있습니다. Source는 기존 AudioSource, Label은 Canvas의 Sound settings 텍스트입니다. AudioSource의 편집 시 음량이 사용자 설정 100%의 기준입니다. 사용자 음량·음소거는 PlayerPrefs로 저장하며 게임 진행 상태와 별개입니다.

## 0.2.0 원형 맵

현재 기본 씬은 SanctuaryRing.unity입니다. World - Sanctuary and three regions 아래 중앙 성역과 세 지역을 편집하세요. 새 씬의 적·장치는 지역별 그룹 안에 있습니다. 자세한 배치와 픽셀 렌더링 변경 방법은 Docs/RING_WORLD.md를 참고하세요. 이전 Helheim.unity의 지형은 유지되어 있습니다.
