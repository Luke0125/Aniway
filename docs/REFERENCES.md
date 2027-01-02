# 레퍼런스

## 플레이어 동물 대기·이동 모션 (2026-11-07)

- 원본 아트는 팀이 제공한 `모션.zip`의 `Player` 스프라이트 시트 11장이다. `애니웨이 그림 제작 규격.pdf`의 48×48px 프레임, PPU 48, 발밑 기준점, Point 필터를 적용했다.
- OpenAI Codex로 Unity 애니메이션 클립과 컨트롤러를 생성하고 기존 파티 교대·이동에 연결했다. 재생 속도는 대기 8fps, 이동 12fps로 설정했다. 여우 이동 시트는 64×64px 8프레임이며 PPU 48로 연결했다.

## 자기보호·대지 돌진·감지 파동 (2026-11-04)

- 기준 자료: 요구사항명세서_v1.3.pdf SFR-004·006·008·016·046·049, QUR-002, 저장소 팀 개발 기준과 사용자의 후속 스킬 결정/선택. 원본 PDF는 수정하지 않았다.
- 생성형 AI: OpenAI Codex. 보호막별 만료/흡수와 HP 감소 알림, 준비/돌진/재입력/허용된 대시 취소·벽 정지·피해 감소, 예고 상태를 통한 조건부 감지 파동을 구현하고 기존 시험 프리팹에 연결했다. 공통 상태 요청에 보스 점수 선택값, 적의 예고 상태 조회 약속을 추가했다.
- 기존 Input System·PlayerMovement·HitScan·상태 효과 수신·단색 SquareSprite/LineRenderer·시험 화면 표시를 재사용했다. 외부 아트·패키지는 추가하지 않았다. 분리된 Unity의 검증 결과는 docs/player/VALIDATION.md에 기록했다.

## 거북이 색·오리너구리 기본 공격 조정 (2026-11-04)

- 생성형 AI: OpenAI Codex. 사용자 요청에 따라 저장소 Enemy_Turtle.prefab의 Body 기본 색을 플레이어 거북이 데이터/개인 시험 프리팹에 적용했다. 오리너구리 공격 간격을 0.6초, 전체 산탄 각도를 50도로 조정하고 현재 설명·결정·검증 기록을 갱신했다. 외부 자료는 추가하지 않았다.

## 남은 세 동물 기본 공격 (2026-11-04)

- 기준 자료: 사용자가 제공한 C:/Sejong University/2-2/SW설계기초(산학프로젝트입문)/Aniway/요구사항명세서_v1.3.pdf SFR-004·045·008·016·046, QUR-002, 저장소 팀 개발 기준. 미정 수치와 판정은 사용자가 선택한 시험값으로 관리한다.
- 생성형 AI: OpenAI Codex. 기존 근접 부채꼴·입력·유지 공격·3칸 파티를 재사용해 코뿔소를 연결하고, 거북이 물방울/오리너구리 산탄을 위한 별도 공통 기본 투사체·풀·발사 기록·SO·새 개인 시험 프리팹/씬을 추가했다.
- 기존 SquareSprite·LineRenderer 재질을 참조해 단색 사각형과 시험용 범위 선만 사용했다. 외부 아트/라이브러리/패키지는 추가하지 않았다. Unity 복사본의 입력·물리·실제 적 수신/계승 연결 검증은 docs/player/VALIDATION.md에 기록한다.
- 사용자 후속 스킬/습성 결정은 DECISIONS.md에 미구현으로 기록했다. 원본 기획 문서는 수정하지 않았다.

## 명세서 v1.3의 돌풍 모으기 차이 수정 (2026-11-04)

- 기준 자료: 사용자가 제공한 C:/Users/Doeun/Downloads/요구사항명세서_v1.3.pdf, SFR-006(10쪽), SFR-045(7~8쪽), 부록 A.1(47쪽).
- 생성형 AI: OpenAI Codex. 돌풍 반경을 3m로 맞추고 사용자가 선택한 보스 경직 시험값 10을 데이터로 전달하도록 수정했다. 보스 점수는 정식 미정 상태다. 일반/약한 넉백·보스 자기 속성 면역·잡몹 당김 규칙을 보존한다.
- 큰길달리기새 적중 누적·독니 사격 비관통이 v1.3과 일치함을 설명에 반영하고 개발 기준의 현행 명세 버전 표기를 갱신했다. 원본 PDF와 기존 기획 문서는 수정하지 않았다.

## 여우불 도약 착지 직접 피해 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자가 스킬 피해 연결을 요청해 기존 정상 착지 콜백에 HitScan.Circle과 IDamageable.TakeDamage를 연결했다. 기준 피해 10 × 250%를 데이터에 분리하고, 시작 시 피해 기록·착지 위치·대상별 1회 적용·취소 미적용을 구현했다. Unity 복사본에서 35항목을 확인했다. 공용 검색과 상태 효과 계약은 변경하지 않았다.

## 플레이어·시험 표적 HP 글씨 확대 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자가 작은 HP/상태 표시의 확대를 요청해 플레이어 HP·상태를 720픽셀 기준 36px 굵은 글씨, 시험 표적 HP를 28px 굵은 글씨와 배경 상자로 변경했다. 해상도 높이에 따라 글씨·표시 영역을 함께 확대한다. HP·피해·입력 규칙은 유지한다.

## 플레이어 HP·기본 공격 피해 연결 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자가 요청한 develop 수신과 플레이어 HP/피해 수신·임시 숫자 표시·기본 공격 피해 전달을 구현했다. 최대 HP 100은 사용자 선택 시험값, 기본 공격 피해 10은 사용자 지정 기준 피해 시험값이다. 실제 적과 투사체는 분리된 복사본에서 검증하고 실제 프로젝트에는 허용된 HitScan만 추가한다.
- 팀원 원본 재사용: cookdark/Aniway의 적 작업 브랜치 3a5647fd2ee420b325f89ed6942f62bbfbd19804, Assets/_Aniway/Scripts/Enemies/Combat/HitScan.cs와 .meta·Combat.meta. 사용자 허용에 따라 내용·GUID 변경 없이 재사용한다.
- 공통 폴더 이동 PR: https://github.com/cookdark/Aniway/pull/2 (2026-11-02 merged 확인).

## 여우불 도약과 시험용 자원 (2026-11-01)

- 생성형 AI: OpenAI Codex. 사용자가 벽 처리·시험용 포만감·입력 규칙을 선택한 뒤 공통 스킬 조건/자원/재사용 처리, 여우 도약·착지 표시, 목표 좌표와 정상/취소 구분을 구현했다. 플레이어 검증 복사본에서 실제 입력·물리 갱신·자원 부족·취소·개별 대기와 기존 기능 214항목을 확인했다. 피해·상태 효과·파티·작별은 아직 연결하지 않았다.
- Unity 6.3 Rigidbody2D.position: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/position
- Unity Input System 1.20.1 InputAction: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputAction.html

## 일반 대시와 공통 이동·수치 계산 (2026-11-01)

- 생성형 AI: OpenAI Codex. 사용자가 구조·시험값·방향/제한 규칙을 선택한 뒤 Space 입력, 공통 물리 이동 요청, 대시·재사용 대기·무적 상태, 기본 공격 차단, 임시 색상 표시와 배율 계산 지점을 구현했다. 분리된 Unity 복사본에서 실제 입력과 물리 갱신으로 검증했다. 버프·작별·여우불 도약·피해 연동은 아직 구현하지 않았다.
- Unity Input System 1.20.1 InputAction.WasPressedThisFrame: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputAction.html
- Unity 6.3 Rigidbody2D.linearVelocity: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity

## 공통 코드 수신 후 플레이어 연결 검토 (2026-11-01)

- 생성형 AI: OpenAI Codex. 사용자가 develop을 병합한 상태에서 공통 피해 약속·레이어·폴더 기준과 플레이어 코드를 비교했다. 플레이어 몸체·개인 시험 벽의 Layer 연결과 관련 설명을 갱신했다. 공통 파일과 공용 프로젝트 설정은 그대로 유지하고 피해 구현 보류도 유지한다. 분리한 Unity 복사본에서 공통 코드와 함께 컴파일하고 조작·충돌 연결 62항목을 자동 확인했다.

## 이동을 따라오는 공격 표시·동물별 공격 분리 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자와 구조를 선택한 뒤 공통 공격 컨트롤러·개별 공격 부모 클래스·여우 근접 동작을 분리하고 부채꼴을 몸체 자식 좌표로 표시하도록 수정했다. 기존 연속 입력·이동과 별도 공격 컴포넌트의 사용을 Unity 복사본에서 자동 확인했다. 검증용 대체 공격은 복사본에만 있으며 실제 다른 동물 기능이 아니다.
- Unity 6.3 LineRenderer.useWorldSpace: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/LineRenderer-useWorldSpace.html

## 좌클릭 유지 연속 공격 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자의 요청으로 좌클릭 유지 상태를 읽도록 수정하고 기존 공격 간격을 재사용해 연속 공격을 구현했다. 두 런타임 스크립트와 관련 설명·결정·검증 기록을 갱신했다. Unity 복사본에서 버튼 유지·해제·재활성화와 기존 이동을 자동 확인했다.

## 플레이어 좌클릭 공격 범위 표시 (2026-10-31)

- 생성형 AI: OpenAI Codex. 기존 입력 읽기에 좌클릭을 추가하고 공격 간격·조준 방향 기록·부채꼴 선 표시를 작성했다. 관련 데이터·프리팹·개인 시험 씬과 문서를 수정했다. 피해·상태 효과·공통 코드 연동은 사용자 지시로 보류했다.
- Unity Input System 1.20.1 InputAction: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.InputAction.html
- Unity 6.3 LineRenderer: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/LineRenderer.html
- 외부 이미지·애니메이션은 추가하지 않았다. 기존 임시 도형과 선으로 표시한다.

## 플레이어 기본 조작 1단계 (2026-10-31)

- 생성형 AI: OpenAI Codex. 사용자와 함께 구조를 정리하고 입력·이동·조준 C# 스크립트, 전용 입력 에셋, 개인 시험 씬·프리팹과 설명 문서를 작성했다. Unity 6000.3.27f1에서 검증용 복사본을 이용해 컴파일·자동 조작 확인을 진행했다. 사용자의 직접 플레이와 이해 확인은 별도다.
- Unity Input System 1.20.1 Pointer: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.Pointer.html
- Unity 6.3 Rigidbody2D.linearVelocity: https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rigidbody2D-linearVelocity.html
- 프로젝트의 기존 Unity 2D SampleScene을 읽어 개인 시험 씬의 기본 카메라·조명을 구성했다. 원래 씬은 변경하지 않았다.
- 여우 임시 표시와 조준 표시는 단색 사각형을 조합한 시험 도형이다. 외부 그림·애니메이션은 사용하지 않았다.

## 적·플레이어 개인 연결 시험 씬 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자의 요청으로 머지된 적 시험 씬을 Unity 임시 복사본에서 복사하여 시험 대역을 공통 PlayerBase로 교체하고, 카메라·안내 연결과 초기 실행을 검증했다. 새 개인 씬과 관련 설명·검증 기록을 추가했다.
- 기준 자료: 요구사항 명세서 v1.2(SFR-004·006·016·038·049), 팀 저장소 docs/enemy/CONNECT.md, 팀원이 만든 Test_EnemyTypes 씬과 적 프리팹·NavGrid·RoomCamera·시험 표시. 해당 팀원 자료의 원본은 수정하지 않고 참조·재사용했다.
- 외부 아트·새 런타임 스크립트는 추가하지 않았다. 검증용 에디터 도구는 임시 복사본에만 두고 실제 프로젝트에 포함하지 않았다.


## 플레이어 HP·대시 시험 표시 형식 통일 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자의 요청으로 PlayerHealthDisplay에서 실제 HP·대시 재사용 시간을 읽어 표시하도록 바꾸고 관련 설명을 갱신했다.
- 재사용: 팀원이 작성한 Assets/_Aniway/Scripts/Enemies/Dev/TestPlayerDummy.cs의 OnGUI·DashText 표시 형식과 DebugGui.cs의 HP 막대·텍스트·그림자·화면 배율 도구. 원본 두 파일은 수정하지 않았다. 대역의 이동·입력·HP·대시 로직은 가져오지 않았다.
- Unity 6000.3.27f1 임시 복사본에서 컴파일 확인. 외부 아트나 새로운 패키지는 추가하지 않았다.


## 동물별 상태·교대 구현 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자의 승인에 따라 고정 3슬롯·동물별 상태·수동/자동 교대·교대 공격·보호 무적·시험용 표시를 구현하고 데이터·프리팹·개인 시험 씬·설명 문서를 갱신했다. 새로운 동물 외형은 같은 단색 사각형 몸체의 색으로만 구분했다.
- 기준: 요구사항 명세서 v1.2 SFR-001·004·005·008·011·016, 팀 기준 5.3, 사용자 선택 정책. 동물별 기본 공격·고유 스킬은 실제 구현이 있는 여우만 연결하고, 미구현 동물을 완성된 것으로 처리하지 않았다.
- 재사용: 팀원의 IDamageable·DamageInfo·Element·IStatusReceiver·StatusRequest·StatusEffect, HitScan.Circle, EnemyStatus, DebugGui, NavGrid, RoomCamera 및 적 프리팹·시험 방. 해당 공용/적 파일은 수정하지 않았다.
- 입력 경로는 설치된 Unity Input System Keyboard 소스의 InputControl 이름 1·2·3을 확인했다. 기존 공용 입력 에셋은 보존했다. 다른 외부 그림·패키지는 추가하지 않았다.
- Unity 6000.3.27f1 별도 복사본에서 정적 연결과 자동 입력·전투 검증을 수행했다. 자동 검증과 사용자 수동 확인을 구분해 docs/player/VALIDATION.md에 기록했다.


## 교대 공격 범위 표시 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자 요청으로 교대 공격 알림·판정 위치/반경 기록, 별도 원 표시 컴포넌트, 데이터 표시 시간과 프리팹 연결을 추가했다. 기존 교대 피해 8과 상태 효과는 보존하고 세 동물의 실제 피해를 확인했다.
- 재사용: 기존 FoxLeapPreview의 원 표시 방식과 착지 LineRenderer의 재질·선 설정, 공통 HitScan과 IDamageable, 팀원의 적 프리팹·EnemyHealth. 외부 그림·새 패키지는 추가하지 않았다.
- 임시 Unity 6000.3.27f1 복사본의 검증 도구로 범위와 피해를 시험했다. 해당 검증 도구는 실제 프로젝트에 포함하지 않는다.


## 큰길달리기새 시험 색상 변경 (2026-11-02)

- 생성형 AI: OpenAI Codex. 사용자 요청으로 Animal_Roadrunner_Test의 BodyColor를 하늘색(RGB 0.35·0.75·1)으로 변경하고 현재 구현 설명을 갱신했다. 몸체와 교대 공격 범위는 같은 동물 색을 사용한다. 코드·동작·밸런스 수치는 바꾸지 않았다.
## 적 플레이어 연결 준비 — 시험 방·카메라·연결 안내 (2026-11-02)

- 생성형 AI: Anthropic Claude Code. 사용자가 시험 방 크기(24×14m), 게임 카메라 크기·추적·방 밖 숨기기와 F10 방 전체 보기, 명세서 v1.2와 다른 두 곳(보스 HP 배율 제외, 돌진 예고 범위)을 고치는 것을 정한 뒤 카메라와 수정, 플레이어 프리팹을 경로로 찾는 연결 씬 메뉴를 구현했다(플레이어 담당의 연결 씬이 생겨 같은 날 지웠다). 명세서 v1.2와 코드·밸런스표 대조, 문서 갱신, PR 설명과 플레이어 담당용 연결 안내(`docs/enemy/CONNECT.md`) 초안 작성도 했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 새 시험 방, 게임 카메라와 F10, 돌진 예고 범위, 보스 HP 배율 제외, 약한 효과(⇧+F7)를 직접 확인했다. 플레이어와의 연결은 플레이어 담당이 했다.
- 이전 팀 프로토타입(AniWay_Proto_v2)에서 전투 방 안쪽 크기(24×14)를 읽어 썼고, 방 밖을 숨기는 원리(방 절반 − 화면 절반)는 같다. 프로토타입 코드는 가져오지 않았다.
- Unity 6.3 Camera.orthographicSize: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/camera/orthographicsize
- Unity 6.3 AssetDatabase.LoadAssetAtPath: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/assetdatabase/loadassetatpath
- NavMesh를 쓰지 않은 이유(D1)의 근거. 공식 문서는 세 쪽을 읽었고 2D 안내가 없었다. NavMeshPlus는 근거로만 읽었고 프로젝트에 넣지 않았다.
  - Unity AI Navigation 2.0: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html
  - NavMesh Surface: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html
  - Create a NavMesh: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/CreateNavMesh.html
  - NavMeshPlus(커뮤니티 확장): https://github.com/h8man/NavMeshPlus

## 적 시연 영상 준비 — 시험 방·시험 화면 표시 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 시험 방 구성(가운데 기둥·ㄱ자 벽), 시험 화면에 보일 것(머리 위 상태 글자와 멈춘 이유, BFS 거리 지도, 35% 눈금이 있는 임시 HP 바, 피해 숫자의 종류와 색, 모서리 안내 문구), 표시는 적의 피해 알림만 듣는 구조, 시험용 플레이어의 대시·대시 중 무적, 시험 키 F8·F9를 정한 뒤 적 HP의 피해 알림 이벤트, 멈춘 이유 기록, Game 창 시험 화면 표시, 시험용 플레이어 대시, 시험 씬 메뉴의 새 방을 구현하고 녹화 순서표를 작성했다. 이전 프로토타입 밸런스표를 팀 문서(`docs/enemy/BALANCE.md`)로 정리했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 새 시험 방, 상태 글자(F8)와 거리 지도(F9), HP 바와 피해 숫자, 시험용 플레이어 대시를 직접 확인했다.
- Unity 6.3 MonoBehaviour.OnGUI: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/monobehaviour/ongui
- Unity 6.3 Sprite.Create: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/sprite/create
- Unity 6.3 Texture2D.SetPixels32: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/texture2d/setpixels32
- 시험 화면 표시는 Unity 기본 글꼴과 흰 네모로만 그린다. 외부 그림·글꼴은 쓰지 않았다.

## 적 투사체 벽 판정 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 Unity에서 오리너구리 산탄이 벽을 통과하는 것을 확인하고 D13 B(매 걸음 원을 쓸어 보는 검사)를 고른 뒤, 투사체가 이번 걸음에 갈 거리만큼 탄 크기의 원을 미리 쓸어 보고 벽에 닿으면 그 자리에서 사라지게 구현했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 산탄이 벽·기둥 면에서 사라지는 것을 직접 확인했다.
- Unity 6.3 Physics2D.CircleCast: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/circlecast

## 적이 상태 효과를 받는 기능 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 공통 약속의 위치(팀 기준 5.4대로 Common), 넉백은 공격을 끊지 않고 몸에 붙은 예고·판정은 밀린 몸을 따라가는 규칙, 속박 중 돌진·도약 제한, 상태 표시 방식과 시험 키를 선택하고 수치는 명세서 SFR-008과 이전 프로토타입 밸런스표를 쓰도록 정한 뒤 공통 상태 효과 약속(StatusEffect·StatusRequest·IStatusReceiver), 적의 상태 효과 처리(면역·중첩·약한 효과·지속 피해·넉백·보스 경직 게이지), 약해짐 비틀거림(D17)과 돌진·도약 중 넉백 무시(D14), 적 데이터를 밸런스표 값으로 맞추는 에디터 메뉴, 시험 보스와 시험 키(F6·F7)를 구현했다. Unity 6000.3.27f1에 들어 있는 C# 컴파일러로 Unity 밖에서 컴파일을 확인했다. 사용자가 Unity에서 효과 6종(화상·젖음·속박·넉백·마비·중독)과 보스 경직 게이지, 약해짐, 적 데이터를 밸런스표 값으로 맞추는 메뉴를 직접 확인했다. 플레이어 쪽에서 상태 효과를 거는 연결은 아직이다.
- 이전 팀 프로토타입(AniWay_Proto_v2)의 테스트 플레이 뒤 값(밸런스표)을 적 3종 수치와 상태 효과 세부의 초기값으로 썼다. 프로토타입 코드는 가져오지 않았다.
- Unity 6.3 Physics2D.CircleCast: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/circlecast
- Unity 6.3 Rigidbody2D.position: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/position

## 쓰러짐·정화 처리, 공격 끊기, 물방울 포격 독립 탄 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 쓰러짐·정화 뒤 처리(몸 충돌을 끄고 알림을 보낸 뒤 0.3초 흐려지며 사라짐), 마비·쓰러짐 때 공격을 끝까지 끊는 규칙, 이미 던진 물방울은 쏜 적과 상관없이 끝까지 날아가는 규칙을 선택한 뒤 구현했다. Unity 에디터 로그를 읽어 오브젝트 풀의 예외와 마비 뒤에도 공격이 이어지던 문제를 찾아 고쳤다. 사용자가 Unity에서 쓰러짐·정화(시험 키 F5)·물방울 명중을 직접 확인했다.
- Unity 6.3 MonoBehaviour.StopAllCoroutines: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/monobehaviour/stopallcoroutines
- Unity 6.3 ObjectPool: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/pool/objectpool1
- Unity 6.3 FormerlySerializedAsAttribute: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/serialization/formerlyserializedasattribute
- Unity 6.3 AssetDatabase.MoveAsset: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/assetdatabase/moveasset

## 적 시험 씬 메뉴·적 3종·거북이 껍질 (2026-11-01)

- 생성형 AI: Anthropic Claude Code. 사용자가 진행 방식(묶음), 시험 환경을 에디터 메뉴로 만들고 다시 만들 때 같은 경로에 덮어써 GUID를 유지하는 방식, 거북이 껍질의 끝 파동 뒤 빈틈을 선택한 뒤 에디터 메뉴(적 시험 씬 만들기)와 적 3종 데이터·프리팹·시험 씬, 거북이 껍질 공격, 시험 키 F4를 구현했다. 사용자가 Unity에서 적 3종의 추적·예고·공격, 껍질 피해 감소, 약해짐·쓰러짐 표시를 직접 확인했다.
- Unity 6.3 PrefabUtility.SaveAsPrefabAsset: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/prefabutility/saveasprefabasset
- Unity 6.3 EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/scenemanagement/editorscenemanager/savecurrentmodifiedscenesifuserwantsto
- 예고·몸 그림은 Unity 2D 기본 도형(원·사각형)이다. 외부 그림·애니메이션은 쓰지 않았다.

## 적 따라오기 — BFS 거리 지도 (2026-10-31)

- 생성형 AI: Anthropic Claude Code. 사용자가 D1 B2(BFS 거리 지도)와 D2 B(Rigidbody2D 속도 — 벽을 밀거나 뚫지 않음)를 고른 뒤 NavGrid(길찾기 격자·거리 지도)와 EnemyBrain의 따라가기, 벽 너머 공격 막기를 구현했다. 사용자가 Unity에서 적이 벽을 돌아 따라오는 것과 거리 지도 숫자, Console 오류 없음을 확인했다.
- Unity 6.3 Physics2D.OverlapBox: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/overlapbox

## 적 초안 코드·문서 (2026-10-31)

- 생성형 AI: Anthropic Claude Code. 적의 공격 7종·예고 표시·상태 머신·HP/약해짐·투사체 풀·시험 도구 초안과 문서 3개(ENEMY_PATTERNS·HOW_IT_WORKS·DECISIONS)를 작성했다. 사용자가 적 3종 안(거북이 B 껍질·코뿔소 A 돌격·오리너구리 A 산탄)과 Q1(적 공격은 피해만)·Q2(엘리트는 시연 뒤로)를 골랐다.

## 공통 피해 약속·층·태그·충돌 표 (2026-10-31)

- 생성형 AI: Anthropic Claude Code. 팀 기준 5.1·5.2(피해 약속·층·태그·충돌 표)와 공통 피해 약속(IDamageable·DamageInfo·Element)을 작성했다. 사용자가 Unity에서 층 5개(Player 6·Enemy 7·PlayerAttack 8·EnemyProjectile 9·Wall 10)와 Player 태그, 충돌 표를 설정하고 확인했다. 11/1에 팀 폴더(_Aniway/Scripts/Common)로 옮겼다.


## 큰길달리기새 기본 찌르기·최종타 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 요청과 모양·시험값 선택을 바탕으로 전용 공격/데이터/표시, 기존 플레이어 프리팹 2번 슬롯 연결과 시험용 미연결 안내를 작성했다. 기본 입력과 반복 처리는 기존 코드를 재사용한다.
- 기준: 요구사항 명세서 v1.2 SFR-004·045·008·046, QUR-002와 팀 개발 기준 5.3. 명세서의 미정 수치를 정식 확정한 것으로 처리하지 않는다.
- 재사용: 팀원의 HitScan.Box·IDamageable·DamageInfo와 기존 플레이어 LineRenderer 재질·교대 알림·개인 시험 씬. 공통/적 코드와 공용 프로젝트 설정은 수정하지 않는다. 외부 아트나 패키지는 추가하지 않았다.
- 검증 도구는 별도 Unity 복사본에만 두고 실제 검증 결과는 docs/player/VALIDATION.md에 기록한다.


## 큰길달리기새 적중 누적·강화 준비 유지 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 명시 요청에 따라 빗나감 포함 타수를 기본 공격 적중 승인 누적으로 변경하고, 강화 공격의 적중 시 소모·교대 초기화 보존·표시/대기 유지와 인스펙터 안내를 수정했다.
- 명세서 v1.2 SFR-045 원문과 다른 사용자 지정 구현임을 결정 문서에 기록했다. PDF와 다른 담당자 코드는 수정하지 않았다.
- 검증 도구는 별도 Unity 복사본에서만 실행했다. 기존 공통 피해 약속과 실제 적·상태 효과·스킬을 재사용해 누적 제외 조건을 확인했다. 외부 아트·패키지는 추가하지 않았다.


## 돌풍 모으기·독니 사격 구현 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자가 정한 스킬 초기값과 당김/탄/취소 규칙을 바탕으로 돌풍 요청·적 이동 연결, 코브라 준비·비관통 풀링 투사체·중독, 전용 SO·프리팹 연결·시험 표시를 구현했다. 거북이 스킬은 사용자 후속 요청으로 보류했다.
- 재사용: 팀원의 HitScan.Circle·IDamageable·DamageInfo·IStatusReceiver·StatusRequest, EnemyStatus/StatusRules의 중독·보스 경직·면역, 기존 LineRenderer 재질·몸체 사각형 Sprite·DebugGui와 개인 시험 씬. 당김을 위해 Common에 IPullReceiver, Enemies에 EnemyPullMotion과 EnemyBrain의 최소 연결을 추가했다. 다른 적 공격/상태 로직은 변경하지 않았다.
- 검증은 Unity 6000.3.27f1 별도 복사본의 자동 입력·물리·실제 적 수신과 기존 동작 회귀로 수행했다. 외부 아트·패키지는 추가하지 않았다. 기준 명세 v1.2와 사용자 지정 비관통/초기값 차이는 DECISIONS.md에 기록했다.


## 코브라 기본 사격 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 요청과 시험값/비관통 선택에 따라 전용 기본 공격·SO와 3번 슬롯 연결을 작성했다. 기존 입력·반복 컨트롤러와 코브라 투사체 풀을 재사용하고, 중독 수 0인 기본탄은 중독 수신기를 호출하지 않도록 분리했다.
- 기준: 요구사항 명세서 v1.2 SFR-004·045·008, QUR-002와 팀 개발 기준. 독 속성 피해와 중독 상태 효과를 구분한다. 기존 독니 사격 초기값과 동작을 유지한다.
- 검증은 Unity 6000.3.27f1 별도 복사본에서 입력/물리/실제 적 수신과 스킬 회귀로 진행했다. 외부 아트·패키지는 추가하지 않았다.


## 세 동물 고유 습성·코브라 피해 8 (2026-11-03)

- 생성형 AI: OpenAI Codex. 사용자 요청과 여우불 시험값/교대 처리 선택을 바탕으로 기본 공격 적중 기록, 세 습성 컴포넌트, 추적 여우불 풀/탄, 대시 경로 검사와 데이터/프리팹/시험 표시를 구현했다. 기존 코브라 기본 공격 미커밋 작업을 보존하고 피해만 8로 조정했다.
- 기준: 요구사항 v1.2 SFR-007·008·046, 기존 SFR-045의 사용자 변경된 적중 누적 규칙과 팀 개발 기준. 구형 GameDesign의 여우불 수치는 시험값 제안의 참고로만 사용했고 사용자가 선택했다.
- 재사용: 기존 플레이어 투사체 풀 방식과 사각형 Sprite/재질, 몸체 Collider와 PlayerMovement, 팀원의 IDamageable·IStatusReceiver·EnemyStatus/StatusRules·DebugGui. 적/공통 코드는 변경하지 않았다. 외부 아트/패키지는 추가하지 않았다.
- 검증 도구는 별도 Unity 복사본에서만 사용했고 실제 결과/기본 계층 분리 조건은 docs/player/VALIDATION.md에 기록했다.


## 외부 글꼴 — Pretendard (2026-11-06)

- 11/6 외부 글꼴: Pretendard v1.3.9, 길형진(orioncactus), SIL Open Font License 1.1, https://github.com/orioncactus/pretendard
- 게임 화면 글꼴로 사용한다. 라이선스 파일은 글꼴 폴더의 LICENSE.txt.
## 귀향 보상·공용 축복 (2026-11-05)

- 생성형 AI OpenAI Codex로 SFR-009·012·013의 첫 구현 단계인 귀향 파티 제거·습성 계승·공용 축복을 연결했다. 기존 플레이어 입력·피해·파티·습성 코드를 재사용하고 개인 시험 씬으로 검증했다.


## 귀향 습성 시험장 보강 (2026-11-05)

- OpenAI Codex로 시험 UI 클릭과 게임 공격 입력을 분리하고, 두 파티 전환과 실제 잡몹 기반 습성 검증 환경을 추가했다. 기존 적 HP·상태 표시와 피해 알림을 재사용했다.

## 포식·Q 스킬 순환 (2026-11-05)

- 생성형 AI OpenAI Codex로 최신 요구사항 v1.3 SFR-009·010·011의 포식 파티 제거·포만감 보상·공용 계승 스킬 선택과 추가 속성 처리를 구현했다. 기존 여섯 스킬, 투사체 풀, 피해·상태 효과 공통 계약과 개인 시험장을 재사용했다. 기준 미정인 자기보호 추가 속성은 보류했다.
- 실제 Unity 프로젝트와 분리된 같은 버전의 사본에서 입력·물리·상태 수신과 기존 습성을 검증했다. 외부 아트나 패키지는 추가하지 않았다.

## 자기보호 폭발·포식 속성·입력 변경 (2026-11-06)

- OpenAI Codex로 사용자 지정 자기보호 지연 폭발, 포식 바람의 플레이어 방향 당김, 포식 전기의 예고 조건, Q/E 선택과 R 정화를 구현했다. 기존 미커밋 포식 작업, 적의 IPullReceiver/EnemyPullMotion 및 상태 효과 수신기와 시험 원 표시를 재사용했다.
- 격리 Unity 사본에서 실제 키 입력·물리·적 상태와 보호막 소진/교대/일시정지를 검증했다. 외부 아트·패키지를 추가하지 않았다.

## 동물 선택·결과 화면·전투 UI와 버프 (2026-11-11)

- 팀 제공 Aniway_Image와 추가 첨부한 엔딩 2 배경을 사용했다. 선택 카드 시트에서 오염 초상과 테두리를 분리했다. 잡몹 HP 눈금과 동물 카드 수치는 게임 데이터로 그린다.
- OpenAI Codex로 기존 씬과 프리팹을 연결하고, 보스 보상 후보 1스테이지 11종과 2스테이지 15종의 효과를 적용했다. 시험값과 발동 조건은 docs/buffs/HOW_IT_WORKS.md에 기록했다.

## 동물 이펙트 후속·경비 드론 (2026-11-14)

- 제공된 공격 이펙트와 연구원 드론의 PNG를 사용했다. 큰길달리기새·거북이·오리너구리, 코뿔소의 속박과 드론에 22개 시트를 추가했다.
- OpenAI Codex로 PR #38의 AnimalFxData·FrameFx에 기존 전투 알림을 연결했다(SFR-006·007·023·034·045). 공격 범위 선과 피해·판정·쿨타임은 유지했다. 거북이 보호막은 몸 중앙에 생성·피격·파열 이미지를 표시한다.
- Unity 6000.3.27f1 사본에서 이펙트 36개 연결과 플레이 모드 47개 항목을 확인했다. 두 파티로 출발해 범위 선과 효과의 동시 표시, 투사체와 상태 효과 정리, 보스 패턴의 드론 소환·파괴를 검증했다.
- 코브라 독니 사격의 준비·비행·적중은 제공된 AniWayCobraVFX의 8·5·6프레임 시안으로 교체했다. 준비 연출을 기존 0.2초에 맞췄고, 비행은 한 번 재생하고 끝 프레임을 탄이 사라질 때까지 유지한다.
- 같은 AniWayCobraVFX의 기본 공격 독침, 1~5중첩 그림과 중독 지속 효과도 연결했다. 중첩 표시는 적의 실제 중독 수치를 읽고, 발밑 효과와 함께 중독 만료·처치·정화 시 사라진다.

## 기본 공격 중 이동 감속 (2026-11-15)

- OpenAI Codex로 여섯 동물의 공통 기본 공격 입력에 걷기 감속을 연결했다(SFR-004·045). 버튼을 누르고 있으면 공격 대기 중에도 평소 속도의 65%로 걷고, 버튼을 떼면 원래 속도가 돌아온다. 배율은 이동 데이터 에셋에서 조절한다.
- OpenAI Codex로 기본 포만감 감소율(조작 초당 0.7·대기 초당 0.3)과 음식 1개의 파티 합계 회복량(36)을 갱신했다. 기존 균등 분배 및 버프 계산을 재사용했다(SFR-014·015).

## 늪 보스 악어 패턴 조정 (2026-11-15)

- OpenAI Codex로 악어 패턴의 회피 타이밍을 조정했다(SFR-023). 진흙은 악어를 중심으로 한 번에 3~5개를 무작위 방향과 거리(공간이 트인 곳 기준 2~5m)에 흩뿌린다. 오염 기둥 정화 중에는 패턴에서 제외한다. 착지 예고와 직접 피해는 없으며, 착지한 진흙은 반경 2.1m의 장판으로 각각 30초간 유지된다. 같은 곳에 장판이 겹칠 수 있고, 장판을 밟으면 이동 속도가 75%로 줄어든다.
- 물어뜯기는 예고 0.65초·반경 2.8m·전체 각도 100도, 데스롤은 전체 각도 90도이며, 단독 사용 시 예고는 0.6초다. 데스롤 적중 시 이동 불가와 출혈이 함께 걸리며, 2초 동안 0.5초마다 피해 5를 받고 교대하면 둘 다 해제된다. 물어뜯기는 70% 확률로 예고의 마지막 0.12초 동안 최대 1.9m 전진한다. 벽이나 전진 중 경로에 남은 플레이어 앞에서는 멈춘다. 부채꼴은 악어를 따라 움직이고 방향은 예고 시작 시 고정한다. 매복 예고 원은 잠수한 악어의 위치를 따라간다. 타격 0.42초 전에 플레이어 위치를 기준으로 이동 목적지를 고정하고 원에 밝은 테두리를 켠다. 악어는 그 지점까지 0.37초간 예고 원과 잔물결을 달고 이동한다. 이동 속도는 거리에 비례하며, 타격은 기존 예고가 끝나는 시점에 발생한다. 예고 중 악어는 HP를 5씩 세 번 회복하고 진흙 장판은 밝게 깜빡인다. 매복 타격과 동시에 진흙이 터져 피해 10을 주며, 장판이 겹쳐도 피해는 한 번만 들어간다. 매복이 중단되면 남은 회복을 멈추고 장판은 원래 색으로 돌아간다.

## 악어 꼬리치기와 근접 연계 (2026-11-15)

- OpenAI Codex로 악어의 기존 스프라이트와 부채꼴 예고를 재사용해 꼬리치기와 후속 연계를 구현했다(SFR-023). 꼬리치기는 연계 시작을 알리며 예고에 닿으면 피해 10을 준다. 시험값은 반경 1.15m·전체 44도·예고 0.2초다. 예고 시작 직전 바라보던 방향의 뒤를 고정한다.
- 물어뜯기를 골랐을 때 플레이어가 데스롤 사거리 안에 있으면 45% 확률로 꼬리치기부터 시작한다. 물어뜯기가 타격하는 즉시 데스롤 범위 예고를 띄우고, 물어뜯기의 기존 공격 동작 시간인 0.2초가 지나면 데스롤을 쓴다. 데스롤은 예고를 띄울 때 한 번 조준하고 같은 범위에 타격한다. 이어진 연계 후 회복은 0.9초(격앙 시 기존 배율 적용)다. 경직이나 약해짐 전환 시 진행 중인 연계도 취소한다.

## 오리너구리 빈틈 감지 번개 (2026-11-29)

- OpenAI 이미지 생성으로 투명 배경의 8프레임 전기 스프라이트를 만들었다. 금빛 지그재그가 적 몸 양옆에서 두 번 튄 뒤 작은 불꽃으로 사라지도록 구성했다. OpenAI Codex로 64×64px 프레임을 Unity에 연결했다.

## 1스테이지 실험실 배경 (2026-12-29)

- 실험실 네 방의 바닥·벽·문, 콘솔·정화 기둥·책상 그림을 새로 그렸다. Anthropic Claude Code가 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 장면을 코드로 그려 48 PPU 픽셀 그림으로 뽑았다. 외부 그림 파일은 쓰지 않았다.
- 그림 교체는 이름과 크기가 같아 충돌 상자와 방 구조를 바꾸지 않는다. 배양액·화면·경고등처럼 움직이는 부분은 8장짜리 그림띠(`*-ambient.png`)로 뽑아 씬에 그림 물체로 더했고, `AmbientFrames` 스크립트가 차례로 보여 준다.
- 북쪽 벽에 붙는 배양 탱크 그림 2장(culture-tank-fox·culture-tank-turtle)을 같은 방법으로 그리고, Stage01_Lab 씬에 CultureTank_A·B로 놓았다. Console_A를 복사해 이름·자리·그림만 바꿨다. 통로 폭, 생성 지점과의 거리, 적 6종의 길찾기는 Unity 없이 계산으로 확인했다.
- 네 방의 새 그림과 움직이는 부분은 Unity 실기 확인을 아직 하지 않았다.

## 오염 구역 그림 (2026-12-29)

- 늪과 사막의 오염 구역 그림을 새로 그렸다. Anthropic Claude Code가 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 코드로 그려 멈춘 그림 1장과 움직이는 그림 8장씩 뽑았다. 외부 그림 파일은 쓰지 않았다.
- 위험 칸 크기(2×2m)와 생기는 규칙은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 3스테이지 사막 배경 (2026-12-29)

- 사막 네 방의 바닥·벽·문, 바위·유적·화석·덤불, 보스 방의 기둥 그림을 새로 그렸다. Anthropic Claude Code가 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 장면을 코드로 그려 48 PPU 픽셀 그림으로 뽑았다. 외부 그림 파일은 쓰지 않았다.
- 충돌 상자, 물건의 자리와 크기, 타일맵 데이터는 바꾸지 않았다. 타일맵은 그림만 끄고, 이전 사막 그림 파일은 그대로 남겨 두었다.
- 그림 겹침, 이음매, 씬 참조, 카메라 범위, 물건 그림과 충돌 모양의 일치는 Unity 없이 스크립트로 확인했다. Unity 실기 확인은 아직 하지 않았다.

## 2스테이지 늪 배경 (2026-12-29)

- 늪 네 방의 바닥·물·숲·문, 뿌리·웅덩이·통나무·돌무더기·그루터기·바위, 보스 방의 기둥 그림을 새로 그렸다. Anthropic Claude Code가 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 장면을 코드로 그려 48 PPU 픽셀 그림으로 뽑았다. 외부 그림 파일은 쓰지 않았다.
- 충돌 상자, 물건의 자리와 크기, 타일맵 데이터는 바꾸지 않았다. 타일맵은 그림만 끄고, 이전 늪 그림 파일은 그대로 남겨 두었다.
- 그림 겹침, 이음매, 씬 참조, 카메라 범위, 물건 그림과 충돌 모양의 일치는 Unity 없이 스크립트로 확인했다. Unity 실기 확인은 아직 하지 않았다.
- 앞서 넣은 실험실과 사막 배경은 Unity 플레이로 확인했다.

## 정화 기둥 단계 그림 (2026-12-29)

- 실험실 보스 방의 오염·정화 기둥을 새로 그리고, 세 보스 방의 기둥이 정화 진행도에 따라 아래에서 위로 깨끗해지는 단계 그림과 빛을 만들었다. Anthropic Claude Code가 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 기둥을 그리고, 단계 그림과 빛은 직접 쓴 Python 코드로 뽑았다. 외부 그림 파일은 쓰지 않았다.
- 정화 시간, 거리, 감소 속도는 그대로다. `BossPillar` 코드를 이전 버전과 함께 무작위 입력으로 돌려 진행도와 완료 시점이 같은 것을 확인했다. Unity 실기 확인은 아직 하지 않았다.

## 공격 예고 소리 (2026-12-29)

- `Audio/Sfx/telegraph.wav`를 다시 만들었다. Anthropic Claude Code가 이전 소리와 같은 '위로 올라가는 짧은 음'을 Python 코드(NumPy)로 합성했다. 한 옥타브 위 음을 겹치고 음량을 −26.9에서 −18.0 LUFS로 올렸다. 외부 소리 파일은 쓰지 않았다.
- 소리가 나는 때와 길이(0.25초)는 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 여섯 동물의 그림과 동작 (2026-12-29)

- 플레이어·오염된 적·엘리트 동물 6종(여우·거북이·코뿔소·오리너구리·코브라·로드러너)의 동작 그림을 새로 그렸다. Anthropic Claude Code가 팀이 만든 서 있는 그림(`<동물>_Idle.png`)에서 머리와 몸, 등딱지, 꼬리 같은 조각을 가져오고, 다리·목·날개·결정은 직접 쓴 Python 코드(NumPy·Pillow)로 그려 동작마다 움직였다. 코브라의 납작한 머리는 팀의 대시 그림(`Cobra_Dash.png`)에서 가져왔다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 선택 화면의 오염된 동물 그림 6장(`corrupted_<동물>.png`)과 도감의 적·엘리트 큰 그림(`Enemies.png`·`Elites.png`의 왼쪽 칸)도 이 적 그림으로 다시 만들었다. 큰 그림의 숲 바닥은 팀이 넣은 기존 그림의 것이다.
- 공격 예고 시간과 판정, 속도, 발 위치는 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 타격감과 이펙트 그림 (2026-12-29)

- 맞은 자리의 불꽃 10종(`Art/Fx/Hit`), 정화와 처치의 마지막 장면 24장(`Enemy_*_Purified.png`·`_Ash.png`와 엘리트), 전투 표시 그림(`CombatDisplay.png`)을 새로 만들었다. Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 그렸다. 마지막 장면은 이 저장소의 동물 그림에서 뽑았다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 늘려 쓰던 이펙트 11종도 같은 방법으로 게임 픽셀 크기로 새로 그렸다. 9종은 새 파일이고(`PlatypusPulse`, `TurtleSwap`, `CobraSwap`, `WindSwap`, `PlatypusSwap`, `EnemyVenomSpray`, `EnemyWaterBurst`, `EnemyDischarge`, `EnemyGust`), `WindGather.png`와 `BarrageBullet.png`는 팀이 제공받은 예전 그림을 바꾼 것이다.
- 예전 막대 그림(`enemy_hp_frame.png`·`enemy_hp_fill.png`)은 더 쓰지 않아 지웠다.
- 피해, 예고 시간, 판정은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 새 효과음 (2026-12-30)

- 효과음을 전부 새로 만들었다(`Audio/Sfx/*.ogg`, 공격 예고는 2026-12-29 소리 그대로). Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·SciPy)로 아래 녹음을 자르고 겹치고, 낮은 울림·전기·종소리 같은 층은 합성해 더했다. 음성·음악을 만드는 AI는 쓰지 않았다.
- 재료는 모두 저작권을 포기한(CC0 1.0) 묶음이다. 출처 표시 의무는 없지만 적어 둔다.

| 묶음 | 만든 사람 | 주소 |
|---|---|---|
| 80 CC0 RPG SFX | rubberduck | https://opengameart.org/content/80-cc0-rpg-sfx |
| 30 CC0 SFX loops (2027-01-01에 더함) | rubberduck | https://opengameart.org/content/30-cc0-sfx-loops |
| 100 CC0 SFX | rubberduck | https://opengameart.org/content/100-cc0-sfx |
| 100 CC0 SFX #2 | rubberduck | https://opengameart.org/content/100-cc0-sfx-2 |
| 75 CC0 breaking / falling / hit SFX | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx |
| 40 CC0 water / splash / slime SFX | rubberduck | https://opengameart.org/content/40-cc0-water-splash-slime-sfx |
| 80 CC0 creature SFX | rubberduck | https://opengameart.org/content/80-cc0-creature-sfx |
| 80 CC0 creture SFX #2 | rubberduck | https://opengameart.org/content/80-cc0-creture-sfx-2 |
| 60 CC0 Sci-Fi SFX | rubberduck | https://opengameart.org/content/60-cc0-sci-fi-sfx |
| 100 CC0 metal and wood SFX | rubberduck | https://opengameart.org/content/100-cc0-metal-and-wood-sfx |
| 50 CC0 retro / synth SFX | rubberduck | https://opengameart.org/content/50-cc0-retro-synth-sfx |
| 25 CC0 mud SFX | rubberduck | https://opengameart.org/content/25-cc0-mud-sfx |
| 25 CC0 bang / firework SFX | rubberduck | https://opengameart.org/content/25-cc0-bang-firework-sfx |
| Swishes Sound Pack | artisticdude | https://opengameart.org/content/swishes-sound-pack |
| RPG Sound Pack | artisticdude | https://opengameart.org/content/rpg-sound-pack |
| 50 RPG sound effects | Kenney | https://opengameart.org/content/50-rpg-sound-effects |

- 부르는 곳이 없는 옛 파일(`bite`·`enemy_spawn`·`splash`·`step`·`stomp`·`throw`·`pierce`)은 팀 프로젝트 때의 것 그대로다.
- Unity 실기 확인은 아직 하지 않았다.

## 보스 3종의 동작 그림 (2026-12-30)

- 연구원, 악어, 전갈의 공격 동작과 약해짐·비틀거림·기절·정화·처치 그림을 새로 그렸다(`Animation/Enemies/Researcher`·`Crocodile`·`Scorpion`). Anthropic Claude Code가 팀이 넣은 보스 그림(서 있기)에서 머리·팔·집게·꼬리 같은 조각을 가져오고, 직접 쓴 Python 코드(NumPy·Pillow)로 움직이고 모자란 부분을 그렸다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 악어와 전갈의 서 있기·걷기도 같은 조각으로 다시 그렸다. 연구원의 서 있기·걷기는 원래 그림 그대로다.
- 공격의 피해, 예고 시간, 판정은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 경비 드론 그림 (2026-12-30)

- 드론의 몸(방향 5개의 떠다님·발사 준비·발사·맞음·마비), 나타남, 부서짐, 탄, 탄이 닿는 순간을 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 새로 그렸다(`Art/Fx/Drone`). 예전 드론의 생김새(빨간 눈, 프로펠러 두 개)만 참고했고, 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- Unity 실기 확인은 아직 하지 않았다.

## 상태 이상 그림 (2026-12-30)

- 화상·젖음·기절·둔화 2종·공격력 감소·포만감 바닥·회복·축복·밀려남·정화의 그림 15장을 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 새로 그렸다(`Art/StatusVFX/SpriteSheets`). 11장은 팀이 제공받은 예전 그림을 바꾼 것이고, `Big`이 붙은 4장은 보스에게 쓰는 새 파일이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 상태 효과의 지속 시간, 피해, 배율은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 보스 공격 이펙트 그림 (2026-12-30)

- 전갈 이펙트 10종(`Art/Fx/Scorpion`)과 연구원의 가스통 폭발을 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 새로 그렸다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 악어 이펙트 10종(`Art/Fx/Crocodile`)은 저장소에 있던 예전 그림을 같은 코드로 48px = 1m 크기, 정한 색 단계, 또렷한 테두리로 옮긴 것이다. 모양의 출처는 예전 그림과 같다. 진흙이 나오는 8장은 그 뒤에 Claude Code로 색만 바꿨다(붉은 기와 노란 기를 줄임).
- 연구원의 가스 장판 3종은 속을 예전 그림에서 옮기고 둘레의 구름만 새로 그렸다. 주사기, 탄막 장치, 날아가는 가스통 그림은 그대로다.
- 공격의 피해, 예고 시간, 판정은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 도감 그림 (2026-12-30)

- 도감의 그림 12장(`UI/Resources/FieldGuide`)을 Anthropic Claude Code가 이 저장소의 맵·동물·적·이펙트 그림을 직접 쓴 Python 코드(NumPy·Pillow)로 한 장면에 놓아 다시 만들었다. '규칙' 탭의 책 그림만 새로 그렸다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- Unity 실기 확인은 아직 하지 않았다.

## 바닥의 음식 그림 (2026-12-30)

- 고기와 푸른 열매 그림 2장(`Art/Fx/Food`)을 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 새로 그렸다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 음식의 효과와 줍는 규칙은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 버프 이펙트와 도감 기둥 그림 (2026-12-30)

- 버프 이펙트 4종(`Art/Fx/Buffs`의 ShieldPulse·FollowThrough·VenomBurst·OverflowShield)은 저장소에 있던 예전 그림을 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 게임 픽셀 크기와 또렷한 테두리로 옮긴 것이다. 모양의 출처는 예전 그림과 같다.
- 도감의 정화 기둥 그림(`UI/Resources/FieldGuide/PillarIcon.png`)은 이 저장소의 정화 기둥 그림을 같은 방법으로 작게 만든 것이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 이펙트의 범위와 시간은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 적이 나타나는 장면 그림 (2026-12-30)

- 바닥 표시 3종과 튀는 오염 2종(`Art/Fx/Spawn`)은 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 새로 그렸다.
- 솟아나오는 몸 그림 12장(`Animation/Enemies`의 `Enemy_*_Rise`·`Elite_*_Rise`)은 이 저장소의 적 그림(서 있는 모습)에 같은 코드로 오염을 덮은 것이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 나올 자리와 예고 시간은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 문이 열리는 그림 (2026-12-30)

- 문이 열리는 사이 그림 6장(`Art/Map/Stage01Lab/Doors`·`Art/Map/Desert/Doors`의 `door-opening.png`, `Art/Map/Swamp/Gates`의 `*-gate-opening.png`)은 이 저장소의 닫힌 문과 열린 문 그림을 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 이어 만든 것이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 문이 열리는 조건과 막는 벽은 그대로다. Unity 실기 확인은 아직 하지 않았다.

## 공격 범위 그림과 정화하는 빛 (2026-12-30)

- 범위까지 퍼지는 그림 5장(`Art/Fx/Fox/LandingRing.png`, `Art/Fx/Rhino`의 `HornSweep.png`·`SlamRing.png`·`SlamRingWall.png`, `Art/Fx/Turtle/SplashRing.png`)은 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 그린 것이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- `Resources/PurificationLink.shader`는 기존 파일의 그리는 식만 새로 썼다. 외부 셰이더 코드는 가져오지 않았다.
- Unity 실기 확인은 아직 하지 않았다.

## 보스 상태 그림 (2026-12-30)

- 퍼지는 고리와 번쩍임, 기절 별, 땅속으로 숨는 웅덩이(`Art/Fx/Boss`의 `BurstRing.png`·`BurstFlash.png`·`StunStar.png`·`BurrowSurface.png`)는 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 그린 것이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 모래 파도가 지나갈 길의 화살표와 줄(`Art/Fx/Scorpion/SandWavePath.png`)도 같은 방법으로 그렸다.
- Unity 실기 확인은 아직 하지 않았다.

## 작별 장면 그림 (2026-12-30)

- 동물 여섯 종의 작별 동작(`Animation/Characters/<동물>/<동물>_Farewell.png`)과 장면의 빛·고리·기운·자국·문의 빛(`Art/Fx/Farewell`의 6장)은 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 그린 것이다. 동물은 이미 있던 동작 그림과 같은 부품과 색을 쓴다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 스킬·습성·축복·음식 아이콘은 작별 창과 HUD에 있던 그림을 그대로 쓴다.
- Unity 실기 확인은 아직 하지 않았다.

## 결말 장면 그림 (2026-12-30)

- 배경 세 장(`Art/Ending/EndingNewHome.png`·`EndingTogether.png`·`EndingReclaimed.png`)은 팀이 만든 엔딩 배경 그림(이미지 생성 AI)을 원래 픽셀 크기(599×337)로 되돌린 뒤, 불 꺼진 창과 물결, 작은 동물을 떼어 낸 자리를 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 고쳐 그린 것이다.
- 물결 8장, 불 꺼진 집, 켜지는 발자국 문양, 꽃 여섯 가지와 어린나무와 수정, 나비, 빛(`Art/Ending`의 나머지 15장)도 같은 코드로 그렸다. 작은 동물(토끼·다람쥐·새)은 원래 배경에 있던 것을 떼어 숨쉬기와 눈 깜박임을 더했다.
- 새 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- Unity 실기 확인은 아직 하지 않았다.

## 새 배경 음악 (2026-12-30)

- 배경 음악 여섯 곡의 열 파일(`Audio/Music`의 `bgm_*.ogg` 가운데 숲과 설산의 곡을 뺀 전부)은 Anthropic Claude Code가 가락과 화음, 북 장단을 짓고 직접 쓴 Python 코드(NumPy·SciPy)로 모든 소리를 합성한 것이다. 녹음된 소리, 악기 소리 묶음, 음악을 만드는 AI는 쓰지 않았다. 느낌은 개발자가 들어 보고 골랐다.
- 스팀에 출시할 때는 음악을 AI로 만들었다고 적어야 한다(그림과 효과음도 같다).
- Unity 실기 확인은 아직 하지 않았다.

## 영어 번역과 글자를 지운 그림 (2026-12-30)

- 생성형 AI: Anthropic Claude Code. 번역표 `UI/Resources/Words.csv`의 영어를 모두 AI가 썼다. 사람이 읽어 고친 것은 아직 없다. 스팀에 출시할 때 AI로 만든 글로 함께 적는다.
- `UI/Sprites/Start/Settings/*_blank.png`, `UI/Sprites/Game/Hud/hud_journey_panel_blank.png`, `UI/Sprites/Game/Farewell/farewell_divider_blank.png`는 팀이 만든 원래 그림에서 글자만 스크립트로 지운 것이다. 그림의 나머지는 그대로다.

## 게임 아이콘 (2026-12-30)

- 게임 아이콘 여덟 장(`Art/Icon/AniwayIcon_*.png`)과 스팀에 올릴 아이콘 세 파일(`docs/steam`)은 Anthropic Claude Code가 직접 쓴 Python 코드(NumPy·Pillow)로 그렸다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다. 후보 여섯 가지 중에서 개발자가 골랐다. 스팀에 출시할 때 AI로 만든 그림으로 함께 적는다.
- Unity 6.3 데스크톱 아이콘 설정과 크기: https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/windows/playersettings
- 스팀 아이콘 규격: https://partner.steamgames.com/doc/store/assets/community
- 맥 아이콘의 여백과 모서리(1024 안에 824, 둘레 100, 모서리 반지름 185.4): https://developer.apple.com/forums/thread/670578
- 빌드에서는 아직 확인하지 않았다.

## 방 배치와 길찾기 조사 (2026-12-31)

- 생성형 AI: Anthropic Claude Code. 전투 방의 새 배치 18가지의 자리를 정하고, 코드와 그림과 검사를 만들었다. 배치의 그림 126장과 빛나는 버섯 숲의 웅덩이 그림 4장은 앞의 맵 그림을 그린 Python 코드(NumPy·Pillow)로 뽑았다. 새 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 길찾기를 고치기 전후와 새 배치는 게임 코드와 씬의 자리로 돌린 모의시험으로 확인했다. 모의시험의 물리 계산에는 Aether.Physics2D 2.2.0(MS-PL)을 썼다. 게임에는 들어가지 않는다.
- 다른 게임이 방을 만드는 방식
  - 아이작: https://www.boristhebrave.com/2020/09/12/dungeon-generation-in-binding-of-isaac/
  - 엔터 더 건전: https://www.boristhebrave.com/2019/07/28/dungeon-generation-in-enter-the-gungeon
  - 데드셀(만든 사람의 글): https://deepnight.net/tutorial/the-level-design-of-dead-cells-a-hybrid-approach/
- 견주어 본 길찾기와 도구
  - 거리 지도(flow field): https://www.redblobgames.com/pathfinding/tower-defense/
  - Unity AI Navigation 2.0의 NavMesh Surface: https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html
  - A* Pathfinding Project: https://arongranberg.com/astar/documentation/stable/graphtypes.html , https://arongranberg.com/astar/freevspro
  - Rigidbody2D.Slide: https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/slide
  - Edgar for Unity: https://ondrejnepozitek.github.io/Edgar-Unity/docs/introduction
- 쓴 Unity 기능: Collider2D.ClosestPoint https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/collider2d/closestpoint , Collider2D.Distance https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/collider2d/distance
- Unity 실기 확인은 아직 하지 않았다.

## 2스테이지 숲 배경 (2027-01-01)

- 생성형 AI: Anthropic Claude Code. 숲 네 방의 바닥·둘레의 숲·문, 통나무·그루터기·가시덤불·선돌·꽃바위, 보스 방의 기둥, 오염 구역, 움직이는 잎과 빛을 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 코드로 그려 48 PPU 픽셀 그림으로 뽑았다. 전투 방의 배치 여섯 가지, 작별 창의 다음 지역 그림, 도감 그림은 그 그림을 Python 코드(NumPy·Pillow)로 이어 붙인 것이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 스테이지마다 두 맵 가운데 하나가 나오는 방식은 Slay the Spire 2가 막마다 다른 모습의 막을 섞는 것을 참고했다: https://megacrit.com/news/2025-9-11-neowsletter-issue-14/
- Unity 실기 확인은 아직 하지 않았다.

## 오염된 극락조의 그림과 이펙트 (2027-01-01)

- 생성형 AI: Anthropic Claude Code. 극락조의 몸 42장(575프레임)과 이펙트 11장을 직접 쓴 Python 코드(NumPy·Pillow)로 그렸다. 입체로 짠 뼈대를 48 PPU 픽셀 그림으로 뽑는 방식이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 구애의 춤에서 변하는 모습은 실제 어깨걸이극락조의 구애를 본떴다. 개발자가 보여 준 그림은 어떤 순서로 변하는지 보는 데만 썼고, 그림 파일은 저장소에 넣지 않았다.
- 망토를 타원으로 펼치고 웃는 얼굴처럼 보이는 춤: https://www.macaulaylibrary.org/2018/04/18/smooth-dance-moves-confirm-new-bird-of-paradise-species/
- 습성 '무대 쓸기'는 춤추기 전에 땅의 잎을 치워 무대를 만드는 극락조(Wahnes's parotia)에서 가져왔다: https://www.nationalgeographic.com/animals/article/animals-birds-courtship-mating
- Unity 실기 확인은 아직 하지 않았다.

## 극락조의 소리와 숲의 음악 (2027-01-01)

- 생성형 AI: Anthropic Claude Code. 효과음 15개(`Audio/Sfx/bird_*.ogg`)는 위 '새 효과음'의 CC0 묶음 아홉 개에서 고른 녹음 33개를 직접 쓴 Python 코드(NumPy·SciPy)로 자르고 겹쳐 만들었다. 쓴 묶음은 100 CC0 SFX, 100 CC0 SFX #2, Swishes Sound Pack, 50 RPG sound effects, RPG Sound Pack, 75 CC0 breaking / falling / hit SFX, 80 CC0 RPG SFX, 80 CC0 creture SFX #2, 40 CC0 water / splash / slime SFX다. 극락조의 울음과 모자란 층은 합성했다.
- 숲의 곡 두 파일(`bgm_forest.ogg`·`bgm_forest_fight.ogg`)은 다른 곡과 같은 방법으로 모든 소리를 합성했다. 녹음된 소리, 악기 소리 묶음, 음악을 만드는 AI는 쓰지 않았다.
- 새 소리와 곡은 아직 아무도 들어 보고 고르지 않았다. Unity 실기 확인도 아직 하지 않았다.

## 3스테이지 설산 배경 (2027-01-01)

- 생성형 AI: Anthropic Claude Code. 설산 네 방의 바닥·둘레의 눈 덮인 숲과 얼음벽·문, 바위·얼음 결정·얼음 기둥·통나무·나무, 보스 방의 기둥, 오염 구역, 날리는 깃발과 얼음의 반짝임을 pixelcore 0.4.0(MIT, https://github.com/xikhar/pixelcore)으로 코드로 그려 48 PPU 픽셀 그림으로 뽑았다. 전투 방의 배치 여섯 가지, 작별 창의 다음 지역 그림, 도감 그림은 그 그림을 Python 코드(NumPy·Pillow)로 이어 붙인 것이다. 날리는 눈송이는 게임 코드(`SnowFall`)가 그린다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- Unity 실기 확인은 아직 하지 않았다.

## 오염된 북극곰의 그림과 이펙트 (2027-01-01)

- 생성형 AI: Anthropic Claude Code. 북극곰의 몸 42장(521프레임)과 이펙트 17장을 직접 쓴 Python 코드(NumPy·Pillow)로 그렸다. 극락조처럼 입체로 짠 뼈대를 48 PPU 픽셀 그림으로 뽑는 방식이다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 습성 '예민한 코'는 팀의 예전 설계에서 가져왔다.
- Unity 실기 확인은 아직 하지 않았다.

## 북극곰의 소리와 설산의 음악 (2027-01-01)

- 생성형 AI: Anthropic Claude Code. 효과음 21개(`Audio/Sfx/bear_*.ogg`)는 위 '새 효과음'의 CC0 묶음 열세 개에서 고른 녹음 51개를 직접 쓴 Python 코드(NumPy·SciPy)로 자르고 겹쳐 만들었다. 쓴 묶음은 75 CC0 breaking / falling / hit SFX, 100 CC0 SFX, 100 CC0 SFX #2, 100 CC0 metal and wood SFX, 50 RPG sound effects, RPG Sound Pack, 80 CC0 RPG SFX, 80 CC0 creature SFX, 80 CC0 creture SFX #2, Swishes Sound Pack, 25 CC0 mud SFX, 25 CC0 bang / firework SFX, 30 CC0 SFX loops다. 북극곰의 울음에는 합성한 층을 더했다.
- 설산의 곡 두 파일(`bgm_snow.ogg`·`bgm_snow_fight.ogg`)은 다른 곡과 같은 방법으로 모든 소리를 합성했다. 녹음된 소리, 악기 소리 묶음, 음악을 만드는 AI는 쓰지 않았다.
- 새 소리와 곡은 아직 아무도 들어 보고 고르지 않았다. Unity 실기 확인도 아직 하지 않았다.

## 극락조의 깜짝 구애 그림 (2027-01-02)

- 생성형 AI: Anthropic Claude Code. 극락조의 새 동작 시트 4장(68프레임)과 이펙트 1장(`SwoopBurst`)을 2027-01-01의 극락조와 같은 뼈대와 Python 코드(NumPy·Pillow)로 그렸다. 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- Unity 실기 확인은 아직 하지 않았다.

## 도감의 보스와 환경 그림 (2027-01-02)

- 생성형 AI: Anthropic Claude Code. 도감의 보스 공격 장면 26칸(`BossAttacks*`), 보스전의 차례(`BossFlow`), 보스 얼굴(`BossFaces`), 열리지 않은 보스의 검은 모습(`BossesLocked`), 환경 그림(`Terrain`·`TerrainThumbs`·`Contamination`)을 이 저장소의 게임 그림과 게임 코드로 만든 장면에서 잘라 붙였다(Python, NumPy·Pillow). 외부 그림 파일이나 그림 생성 모델은 쓰지 않았다.
- 예전 보스 그림(`Bosses.png`)은 더 쓰지 않아 지웠다.
- Unity 실기 확인은 아직 하지 않았다.

## 보스의 예고 소리와 다시 만든 효과음 (2027-01-02)

- 생성형 AI: Anthropic Claude Code. 효과음 37개를 더하고 45개를 다시 만들었다(`Audio/Sfx`). 직접 쓴 Python 코드(NumPy·SciPy)로 아래 녹음과 위 '새 효과음'의 CC0 묶음을 자르고 겹치고, 모자란 층은 합성했다. 음성·음악을 만드는 AI는 쓰지 않았다.
    - 더한 것: 보스의 공격마다 다른 예고 소리 19가지(`researcher_*` 4, `croc_gulp`·`croc_growl`·`croc_gape`, `scorp_snap`·`scorp_rattle`·`scorp_sift`·`scorp_raise`, `bird_rustle`·`bird_wire`·`bird_flutter`·`bird_veil`, `bear_snort`·`bear_growl`·`bear_rise`·`bear_inhale`)와 깜짝 구애로 내려앉는 소리(`bird_swoop`).
    - 실제 녹음으로 다시 만든 것: 북극곰의 포효·울음·숨·돌진·냄새 맡기, 극락조의 울음, 악어의 물기·데스롤.
    - 작은 스피커에서도 들리게 중간 높이의 겹을 더한 것: 낮은 HP, 웨이브 시작, 보스 등장과 쓰러짐, 적 등장 등 16가지. 구애의 춤의 예고는 짧아진 예고에 맞춰 다시 쳤다.
- 방법(실제 녹음과 합성을 세 겹으로 쌓기, 규칙마다 다른 소리, 들어 보기 전에 재기)은 개발자의 다른 게임에서 쓴 것을 가져왔다.
- 녹음은 FSD50K에 든 것 가운데, 올린 사람이 저작권을 포기한(CC0 1.0) 것만 골랐다. 번호는 Freesound의 소리 번호다. 출처 표시 의무는 없지만 적어 둔다.

| 번호 | 제목 | 올린 사람 |
|---|---|---|
| 53759 | rujido 3.wav | pepingrillin |
| 66524 | Birds Kea.mp3 | Bidone |
| 99843 | Shk3.wav | menegass |
| 153277 | Beating wings of a pigeon | gerardcatala |
| 157890 | Angry Growl | Matvej |
| 164475 | Birds_flapping 3.wav | Adam_N |
| 202066 | härg2.3.wav | harleto |
| 223978 | Lion lament | roman_cgr |
| 233162 | Pig - Snort 5 - 96kHz.wav | JarredGibb |
| 233186 | Pig - Multiple Breaths 1 - 96kHz.wav | JarredGibb |
| 240476 | wings.wav | Godowan |
| 253945 | Foulreptiliangirth.aif | SARGENT_SOUND |
| 262699 | Walking on Snow | mamos2 |
| 270383 | lion_growls.wav | stratcat322 |
| 329744 | Ice break | humanoide7000 |
| 330963 | Bird Flap B 04.wav | Adam_N |
| 330964 | Bird Flap B 03.wav | Adam_N |
| 330965 | Bird Flap B 02.wav | Adam_N |
| 336623 | shell crunch - wide 03.wav | Anthousai |
| 341090 | Dog snarl.mp3 | strongbot |
| 344972 | Pig in slop squealing | mrmunk |
| 378288 | destruction of nutshell.wav | 13GPanska_Langerova_Lucie |
| 379212 | walking in the deep snow | 13F_Panska_Petruzelova_Anna |
| 388692 | Egg Shaker 09.wav | totalcult |
| 390298 | 053316 birds of paradise.mp3 | pflanigan |
| 395265 | Sword Movement Single 2 | deleted_user_6479820 |
| 397236 | Horse Snort.wav | black_trillium |
| 398077 | Steam.wav | SukritSen |
| 398880 | cloves 02.wav | Anthousai |
| 399234 | Bar chimes 01.wav | ubik83 |
| 405632 | footsteps - ice 03.wav | Anthousai |
| 410343 | Roar.wav | waxsocks |

- FSD50K는 Freesound의 소리를 모아 분류한 자료이고, 자료 전체의 라이선스는 CC BY 4.0이다. Eduardo Fonseca, Xavier Favory, Jordi Pons, Frederic Font, Xavier Serra. "FSD50K: an Open Dataset of Human-Labeled Sound Events", arXiv 2020. https://zenodo.org/record/4060432
- 만든 소리는 크기와 길이, 높이만 재 보았고 아직 아무도 들어 보지 않았다. Unity 실기 확인도 아직 하지 않았다.
