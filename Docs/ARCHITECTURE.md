# MVP implementation map

`EchoOfHelheim/Assets/Helheim/Scripts` contains the game code.

| File | Responsibility |
|---|---|
| RunState.cs | Pure C# health, echo thresholds, cooldown, inventory, unlock and win rules |
| HelheimGame.cs | Runtime orchestration, bell effect/noise dispatch, objectives, sound, restart |
| Wanderer.cs | Input System keyboard/mouse movement, CharacterController, melee cone, fall recovery |
| FollowCamera.cs | Serialized camera target; follows using the authored starting offset and rotation |
| Wraith.cs | Patrol, investigate last sound, sight chase, telegraphed attack, frost/freeze/shatter |
| Relic.cs | Proximity interaction for souls, runes, altar, purification, shard and portal |
| HelheimHUD.cs | Updates references to the saved uGUI/TMP hierarchy; creates no UI at runtime |
| PlayModeChecks.cs | Editor-only integration regression runner; excluded from players |

`Editor/HelheimProject.cs` opens the scene, imports TMP essentials when needed, configures the project and exposes a Windows build menu.
`Editor/SceneAuthoring.cs` converts a legacy bootstrap once, saves scene references, and connects enemy/device prefabs. Re-running it preserves an already-authored scene.
`Editor/WorldBuilder.cs` and `Editor/HUDBuilder.cs` are authoring-only tools. They create persistent material/font/volume assets and scene objects; they are not included in the player build.

## Deliberate MVP choices

- Scene-authored world: edit and save the level directly in Unity. Awake initializes run state only; it never reconstructs the level. Only short-lived bell waves and synthesized audio are created during play.
- Player, camera, HUD fields, gate, bridge, portal and detection areas are serialized references. Saved inactive bridge/portal objects are toggled when needed.
- Shared materials, the TMP font with atlas/material subassets, and the URP VolumeProfile with override subassets are persistent assets. They survive scene reloads and player builds.
- Enemies and interactables are connected prefab instances. Rune index and patrol bounds are scene overrides. Enemy areas and water/escape detection use editable BoxColliders instead of fixed world coordinates.
- Enemy navigation uses simple steering within open rectangular banks. Avoid adding maze-like blockers without upgrading navigation.
- Water keeps a collision floor underneath; unsafe occupancy is handled as an immediate return to the last bank. This prevents unrecoverable falling states.
- Soul placement guarantees the upgrade cost without farming. Keys are progression flags/counts, not spent currency.
- No passive echo decay. One-use purification makes room ordering and bell use meaningful; echo never blocks mandatory abilities.
- Restart reloads the scene and constructs a fresh RunState. No static inventory survives a run.
- English in-game text and included Lato (OFL) font; Korean instructions in README. No downloaded models or paid assets.

## Tuning entry points

- Wanderer: Speed, AttackRange, attack interval, invulnerability window.
- Wraith: patrol/chase speeds, sight radii, windup, attack interval, frost durations.
- HelheimGame: BellRadius, hearing ranges and investigation duration, bridge lifetime.
- RunState: cooldown, echo increase/thresholds, upgrade cost and purification.

The prototype is designed to validate the bell risk/reward mechanic. Playtime and difficulty are not calibrated by a human playtest yet.

## Fire expansion

RunState는 BellElement(Resonance/Frost/Fire), 2차 강화와 특별 조각 3개 진행을 관리합니다. HelheimGame은 선택된 원소를 Wraith와 저장된 FirePuzzle에 전달합니다. FirePuzzle은 씬에 있는 덩굴과 화염의 활성 상태만 변경합니다. Wraith의 TakeDamage는 표식을 기폭하지 않아 폭발 피해의 재귀 호출을 방지합니다. FireExpansionAuthoring은 기존 씬을 재생성하지 않고 확장 그룹을 한 번 추가하는 에디터 도구입니다.

## Combat feedback

CombatFeedback은 적 프리팹과 플레이어에 저장된 두 LineRenderer와 TextMeshPro를 갱신합니다. Wraith.Winding/WindupProgress/AttackRadius를 읽어 공격 원을 표시하므로 피해 범위와 예고 범위가 일치합니다. Wanderer.Invulnerable/HurtRemaining으로 피격 및 무적 표식을 표시하며 게임플레이 타이머를 별도로 만들지 않습니다. 프레임마다 오브젝트나 머티리얼을 생성하지 않습니다. CombatFeedbackAuthoring은 이미 표시가 있으면 건너뛰는 에디터 전용 도구입니다.

## 장애물 판정

WorldObstacles는 씬의 활성화된 일반 Collider를 조회합니다. Trigger 및 플레이어/적 소유 Collider는 차단물에서 제외합니다. 망령은 이동 전 반경 0.35의 SphereCast로 이동 거리를 제한하고, 시야·공격·불꽃 폭발 피해는 Raycast로 벽 차단을 확인합니다. 종소리와 종의 원소 파동은 기존 범위 규칙을 유지합니다. 현재 구현은 충돌 방지이며, 복잡한 장애물을 돌아가는 경로 탐색은 제공하지 않습니다. 망령 시작 위치를 벽 내부에 배치하지 마세요.

## 사운드 환경설정

SoundPreferences는 PlayerPrefs 키 Helheim.Audio.Volume/Helheim.Audio.Muted를 사용합니다. Awake에서 기존 AudioSource 음량을 기준으로 보관하고 저장된 사용자 배율을 적용합니다. 음량은 0~1로 제한하고 Source.mute는 별도 저장합니다. 설정 변경 시에만 PlayerPrefs.Save를 호출합니다. 전역 AudioListener 값은 변경하지 않습니다.
