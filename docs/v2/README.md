# OpenDot · 개발 기준 2026-12-08

이 디렉터리는 최신 제품 결정의 단일 기준이다. 기존 docs/의 시안과 테스트 기록은 보존한다. 충돌하는 경우 이 디렉터리의 제품 요구사항과 보안 요구사항을 적용하고, 기존 구현과 시안의 유용한 부분을 재사용한다. 버전명 v2는 설계 패키지 버전이지 출시된 앱 버전이 아니다.

## 바로 시작
1. 승인된 개발 환경에서 저장소를 연다.
2. 루트 AGENTS.md와 [마스터 프롬프트](prompts/MASTER.md)를 읽는다.
3. [Phase 00](prompts/00-environment.md)만 실행한다. 실제 환경 결과가 없으면 기술 스택을 확정하지 않는다.
4. [단계별 프롬프트](PROMPTS.md)를 순서대로 진행한다.
5. 각 단계 종료 후 실제 증거와 차단 항목을 docs/DEVELOPMENT_STATE.md에 추가한다.

| 문서 | 내용 |
|---|---|
| [PRD](PRD.md) | 제품 및 범위, 수용 기준 |
| [UI/UX](UI_UX.md) | 화면, 사용자 흐름, 캐릭터 |
| [Design system](DESIGN_SYSTEM.md) | 토큰, 아이콘, 컴포넌트, 접근성 |
| [Architecture](ARCHITECTURE.md) | 모듈, 데이터, OpenCode 어댑터 |
| [Memory & Discovery](INTELLIGENCE.md) | 장기 기억, 맥락, 추천, Dream |
| [Security](SECURITY.md) | 실행 권한 및 개인정보 경계 |
| [Deployment](DEPLOYMENT.md) | 설치형, Portable, 업데이트 |
| [QA](TEST_PLAN.md) | 시나리오 및 출시 판단 |
| [Roadmap](ROADMAP.md) | Phase 완료 조건 |
| [Prompt library](PROMPTS.md) | 복사 가능한 개발 프롬프트 |
| [Design assets](design/README.md) | SVG, 디자인 토큰, 오프라인 시안 |

공개 저장소에는 범용 문서·합성 예제·직접 작성한 벡터만 포함한다. 실제 업무 대화, 인증정보, 내부 경로/호스트/정책, 실제 프로젝트 파일은 포함하지 않는다. 승인된 내부 환경에서만 실제 데이터를 다룬다.
