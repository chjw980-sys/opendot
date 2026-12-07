# OpenDot · 최신 개발 키트

![OpenDot](docs/v2/design/assets/brand/wordmark-light.svg)

**최신 제품 기준: [OpenDot 설계 패키지 v2](docs/v2/README.md)** · [마스터 프롬프트](docs/v2/prompts/MASTER.md) · [Phase별 프롬프트](docs/v2/PROMPTS.md) · [UI/UX](docs/v2/UI_UX.md) · [SVG 에셋](docs/v2/design/README.md) · [오프라인 시안](docs/v2/design/preview.html)

기존 시안과 문서는 아래에 보존합니다. 최신 요구사항과 충돌할 때는 docs/v2 기준을 적용합니다. 실제 환경 검증은 미수행이며 Phase 00부터 시작합니다.

---

# OpenDot

OpenDot은 사용자가 요청한 업무를 대화로 접수하고, 목표·진행 상태·근거·결과를 다시 확인할 수 있게 하는 사내 개인 업무 에이전트입니다. 이 패키지는 **독립 OpenDot 저장소에 넣을 개발 문서**입니다. 첫 개발 단계는 가상 데이터와 Mock Engine을 사용하는 UI/UX 프로토타입입니다.

## 디자인 미리보기

공유 채팅의 원본 코드 기반 재현본입니다. 아래 홈은 합성 업무와 Mock 연결을 표시합니다.

![OpenDot 홈 화면](docs/design/home.png)

![대기·생각·작업·완료 캐릭터 비교](docs/design/states.png)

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
