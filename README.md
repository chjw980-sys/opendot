# OpenDot · 최신 개발 키트

![OpenDot](docs/v2/design/assets/brand/wordmark-light.svg)

## 현재 Windows 컴패니언

[휴대용 Windows ZIP 다운로드](https://github.com/chjw980-sys/opendot/releases/download/v1.3.0/OpenDot-Palette.zip)

ZIP 전체를 풀고 **OpenDot.exe**를 실행하세요. 바탕화면에 나타난 보라행성을 클릭하면 작은 대화창이 열립니다. 메시지를 보내고 같은 창에서 답변을 읽거나, 오른쪽 위 **↗**로 전체 대화창을 열 수 있습니다. 행성을 다시 클릭하면 작은 창이 닫힙니다.

![작은 대화창 실제 화면](docs/v3/design/companion/mini.png)

[행성](docs/v3/design/companion/planet.png) · [전체 대화창](docs/v3/design/companion/chat.png) · [모델 연결 설정](docs/v3/design/companion/settings.png)

처음에는 전체 창의 **설정**에서 OpenAI 호환 API 주소·키·모델명을 확인하고 연결을 테스트하세요. 실행 엔진은 OpenCode입니다.

업무 기록의 아홉 메뉴를 세 가지로 줄인 뒤, 현재 버전에서는 업무 관리 메뉴를 기본 화면에서 제거했습니다. 기존 저장 기록은 보존하며 백그라운드 색인과 외부 세션 모니터링은 시작하지 않습니다. 아래 V2·V3 문서는 설계와 이전 개발 경과입니다.

디자인은 작은 창에서 바로 질문하는 Raycast Quick AI와 투명 소재를 제한적으로 사용하는 Apple의 가이드를 참고했습니다. [Raycast Quick AI](https://manual.raycast.com/ai/quick-ai) · [Apple Materials](https://developer.apple.com/design/human-interface-guidelines/materials)

## OpenDot V3 · 개인 업무 에이전트 설계

**Phase 10을 마쳤다면** 사내 OpenDot 폴더에서 터미널 하나를 열고 [1/13 · 선행 감사](docs/v3/prompts/00-audit.md)의 코드 블록부터 붙여넣으세요. [13단계 순서와 확인 기준](docs/v3/ROADMAP.md)

이 저장소는 **설계 및 사내 개발용 프롬프트**를 제공합니다. V2 Phase 00~10은 기반 명세이고, V3 Phase 11~20은 확장 계획입니다. 사내 구현·연동·배포의 실제 상태는 선행 감사에서 확인합니다.

| 기능 | 사용자가 확인하는 결과 |
| --- | --- |
| Remember | 과거 업무와 판단의 출처를 기억에서 다시 엽니다. |
| Monitor | 세션별 현재 작업, 마지막 활동과 승인 대기를 봅니다. |
| Notify | 최종 답변 도착을 알림으로 확인하고 해당 세션으로 돌아갑니다. |
| Discover | 반복 업무와 다른 프로젝트의 해결 사례에서 추천 근거를 확인합니다. |
| Act | 계획과 변경 범위를 승인하고 실행 결과를 검토합니다. |
| Evolve | 성공한 업무 절차로 Agent와 Skill 초안을 만들고 검토 후 등록합니다. |

```mermaid
flowchart TD
  UI["Workspace · Companion · Tray"] <-->|공유 상태와 요청| O["Orchestrator"]
  O --> Obs["Observer · 세션 관측"]
  Obs --> M["Memory · 출처와 기억"]
  M --> DB[("사용자별 SQLite · 설정 · 감사 기록")]
  O --> D["Dream · 유휴 분석"]
  DB --> D
  D --> Disc["Discovery · 근거 기반 추천"]
  Disc --> F["Factory · Agent와 Skill 초안"]
  F --> O
  Disc --> O
  O --> S["Safety · 동의와 실행 범위 확인"]
  S -->|승인된 작업| E["Executor"]
  E --> A["Adapter"]
  Obs <-->|허용된 조회와 이벤트| A
  A <--> OC["OpenCode engine · Session · LLM · Tool · Agent · Skill"]
  E --> R["Reviewer · 결과 검증"]
  R --> O
  G["사내 Git · 승인된 릴리스"] --> U["Updater · 서명 검증과 복구"]
  U -->|버전과 상태| O
```

Workspace는 계획과 근거를 펼쳐 보고, Companion은 캐릭터와 말풍선으로 변화를 알리며, Tray는 최근 상태와 방해 금지·유휴 분석을 제어합니다. 세 화면은 같은 Core 상태를 구독합니다. 공개 GitHub에는 범용 문서와 합성 예시만 두고, 사내 구현과 서명된 배포물은 승인된 사내 Git에서 관리합니다.

**진행 방법**　감사 → 11 → 12 → 12A → 12B → 13 → 14 → 15 → 16 → 17 → 18 → 19 → 20 순서로 한 번에 한 파일씩 진행하세요. [시작 위치가 불분명할 때](docs/v3/prompts/MASTER.md) · [중단한 작업 이어가기](docs/v3/prompts/RESUME.md)

[아키텍처와 권한 경계](docs/v3/ARCHITECTURE.md) · [V2 디자인 키트](docs/v2/design/README.md) · [V2 기반 명세](docs/v2/README.md)

작은 모델에서는 복사한 블록 끝에 “이번에는 작업 2번만 수행해”처럼 범위를 지정할 수 있습니다. 각 단계에는 합성 입력과 기대 결과가 있고, 새 채팅은 마지막 미통과 항목에서 이어갑니다. [번호별 실행 방법](docs/v3/ROADMAP.md#작은-모델에서-한-작업씩-실행하기)

### 사내 LLM과 OpenCode 연결

기본 경로는 **OpenDot → OpenCode → 사내 LLM**입니다. 먼저 사내 OpenCode에서 승인된 모델을 선택해 합성 질문으로 응답을 확인합니다. 이 경로가 이미 동작하면 OpenDot에 모델 키를 다시 입력할 필요가 없습니다. 다음으로 OpenDot의 Core가 같은 사용자의 허용된 시험 세션을 조회하고 최종 응답을 감지할 수 있는지 따로 확인합니다. 이 두 번째 연결이 보라행성 완료 알림에 필요합니다.

사내 LLM API만 제공되는 환경에서는 직접 호출로 요약 기능을 시험할 수 있습니다. 외부 OpenCode 세션 관제는 별도의 세션 인터페이스가 필요합니다. [연동 가이드 · 설정 예시, 시험 순서, 오류별 조치](docs/v3/INTEGRATION.md)

### 보라행성 Companion

다른 앱 위에 떠 있는 보라행성으로 업무 상태를 확인하는 Phase 12 UI 설계입니다. 행성 본체는 보라색을 유지하고 고리·아이콘·문구가 함께 바뀝니다.

| 상태 | 바뀌는 시점 | 고리 |
| --- | --- | --- |
| Idle · 대기 중 | 연결된 상태에서 진행 중인 요청이 없을 때 | 연보라 · 정지 |
| Thinking · 응답 작성 중 | 답변 생성을 확인했을 때 | 하늘색 · 천천히 점멸 |
| Working · 작업 중 | 도구가 파일 수정이나 테스트를 실행하는 동안 | 호박색 · 회전 |
| Completed · 완료 | 최종 답변이 정상적으로 끝났을 때 | 초록색 · 체크 |

**A가 테스트 중이고, B의 답변이 도착하고, C가 승인을 기다린다면** 고리는 호박색을 유지합니다. B는 ‘새 답변 1개’ 말풍선으로, C는 ‘검토 필요 1’ 배지로 표시합니다. 말풍선이 접혀도 읽지 않은 답변과 미결 승인은 남습니다.

행성 클릭이나 지정 단축키로 미니 패널을 열어 답변 또는 승인 검토 화면으로 이동합니다. Esc는 이전 앱으로 돌아갑니다. 알림은 입력 포커스를 유지하고, 발표 중에는 숨길 수 있습니다. 실제 이벤트 연결 전에는 합성 데이터로 같은 흐름을 시험합니다. [보라행성 UI 구현 프롬프트 복사](docs/v3/prompts/12a-companion.md)

## V2 기반 개발과 기존 시안

[V2 마스터 프롬프트](docs/v2/prompts/MASTER.md) · [V2 Phase별 프롬프트](docs/v2/PROMPTS.md) · [UI/UX](docs/v2/UI_UX.md) · [SVG 에셋](docs/v2/design/README.md) · [오프라인 시안](docs/v2/design/preview.html)

신규 설치 환경의 기반 개발은 V2 Phase 00에서 시작합니다. 아래는 초기 프로토타입의 안내와 시연 자료입니다.

---

# OpenDot

OpenDot은 사용자가 요청한 업무를 대화로 접수하고, 목표·진행 상태·근거·결과를 다시 확인할 수 있게 하는 사내 개인 업무 에이전트입니다. 이 패키지는 **독립 OpenDot 저장소에 넣을 개발 문서**입니다. 첫 개발 단계는 가상 데이터와 Mock Engine을 사용하는 UI/UX 프로토타입입니다.

## 디자인 미리보기

### V3 · 미니 패널에서 프로젝트 작업대로

| 보라행성 미니 패널 | 오늘의 업무 노트 | 프로젝트 작업대 |
| --- | --- | --- |
| [![보라행성 옆에 열린 승인·답변·작업 목록](docs/v3/design/companion-panel.jpg)](docs/v3/design/companion-panel.jpg) | [![검토할 일부터 보여주는 날짜별 업무 목록](docs/v3/design/today-note.jpg)](docs/v3/design/today-note.jpg) | [![선택한 프로젝트의 답변과 결과 파일](docs/v3/design/project-workbench.jpg)](docs/v3/design/project-workbench.jpg) |

합성 업무로 그린 세 화면의 시안입니다. 보라행성을 눌러 **B의 새 답변**을 선택하면 프로젝트 작업대에서 그 답변과 결과 파일이 열립니다. **오늘의 업무 노트**에서는 확인할 승인 요청부터 볼 수 있습니다. 각 이미지를 클릭하면 크게 열립니다. [사내 복사용 UI 구현 프롬프트](docs/v3/prompts/12b-workspace-ui.md)

### V3 · 보라행성 상태 변화

![대기 중에는 연보라 고리, 응답 작성 중에는 하늘색 고리와 점 세 개, 도구 작업 중에는 호박색 고리와 회전 표시, 최종 답변 완료 시 초록색 고리와 체크가 나타나는 보라행성](docs/v3/design/companion-states.svg)

질문에 바로 답하면 **대기 → 응답 작성 → 완료**, 도구를 사용하면 **대기 → 응답 작성 → 작업 → 응답 작성 → 완료**로 보입니다. 위 그림은 보라색 본체를 유지한 네 상태의 정적 시안입니다.

### 초기 홈 시안

아래 홈은 합성 업무와 Mock 연결을 표시합니다.

![OpenDot 홈 화면](docs/design/home.png)

[초기 버전의 캐릭터 비교 이미지](docs/design/states.png)

[두 번째 요청의 초안과 적용된 기억](docs/design/review.png) · [로고 PNG](docs/design/logo.png) · [오프라인 시안과 에셋 안내](docs/design/README.md) · [단계별 복사용 프롬프트](docs/PROMPTS.md)

## 사내에서 시작하기

1. 사내 Git의 별도 `OpenDot` 저장소를 VS Code에서 열고, 이 폴더의 `README.md`, `AGENTS.md`, `PROJECT_SPEC.md`, `ROADMAP.md`, `CHANGELOG.md`, `docs/`를 저장소 루트에 복사합니다. 기존 파일이 있다면 차이를 확인한 후 필요한 내용만 반영합니다.
2. 사내 Codemate with OpenCode 채팅에 [STEP 00 개별 프롬프트](docs/prompts/step-00.md)의 코드 블록 하나를 붙여넣습니다. 경로나 변수명을 먼저 치환할 필요는 없습니다. 현재 작업 폴더와 승인된 실행 환경을 기준으로 확인합니다.
3. STEP 00 결과에서 UI 착수 가능 여부를 확인합니다. Mock 개발이 가능하면 V0.1과 V0.2를 진행합니다. 실제 사내 OpenCode를 호출할 권한과 방식은 V0.3 전까지 확인합니다.
4. 이후 각 단계에서는 해당 코드 블록 하나만 붙여넣습니다. 새 채팅에서는 `새 세션에서 이어가기` 블록을 사용합니다. 단계 상태와 미해결 항목의 기준은 [개발 상태](docs/DEVELOPMENT_STATE.md)입니다.

## 문서 지도

| 목적 | 문서 |
| --- | --- |
| 제품 범위와 완료 기준 | [프로젝트 명세](PROJECT_SPEC.md), [버전 로드맵](ROADMAP.md) |
| 에이전트 작업 기준 | [AGENTS](AGENTS.md), [단계별 프롬프트](docs/PROMPTS.md) |
| 화면 설계 | [디자인 시스템](docs/DESIGN_SYSTEM.md), [화면 명세](docs/UI_UX_SPEC.md), [사용자 흐름](docs/USER_FLOW.md) |
| 컴포넌트와 조작 | [컴포넌트](docs/COMPONENT_LIBRARY.md), [상호작용](docs/INTERACTION_SPEC.md), [접근성](docs/ACCESSIBILITY.md) |
| 기술 설계와 운영 | [아키텍처](docs/ARCHITECTURE.md), [보안](docs/SECURITY.md), [환경 확인](docs/ENVIRONMENT_CHECK.md) |
| 검증과 배포 | [테스트 계획](docs/TEST_PLAN.md), [배포 계획](docs/DEPLOYMENT.md), [개발 상태](docs/DEVELOPMENT_STATE.md), [변경 이력](CHANGELOG.md) |

UI 개발은 사내 환경에서도 가상 데이터로 시작할 수 있습니다. Python·라이브러리 공급, 사내 엔진 호출, Windows 백그라운드 실행과 배포는 설치본과 회사 정책으로 각각 확인합니다.
