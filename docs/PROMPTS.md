# OpenDot 단계별 복붙 프롬프트

사내 `OpenDot` 저장소에 문서 패키지를 복사한 뒤, VS Code의 Codemate with OpenCode 채팅에 **해당 단계의 코드 블록 하나만** 붙여넣습니다. 추가 공통 프롬프트나 경로 치환은 필요 없습니다. 새 폴더에서 시작할 때는 STEP 00, 개발이 진행된 폴더에서는 [새 세션에서 이어가기](#새-세션에서-이어가기)를 사용합니다.

## STEP 00 — 초기 설계와 환경 확인

```text
사내 개인 업무 에이전트 OpenDot의 STEP 00을 수행해줘. 현재 폴더가 독립 OpenDot 저장소인지 확인하고, 브랜치와 미커밋 변경을 읽어 기존 작업을 보존해. 다른 프로젝트가 열려 있다면 파일을 바꾸지 말고 이 사실을 알려줘.

AGENTS.md, PROJECT_SPEC.md, ROADMAP.md와 docs의 디자인·아키텍처·보안 문서를 읽어. 이번에는 문서 정리와 환경 확인만 해. docs/ENVIRONMENT_CHECK.md의 읽기 전용 항목에 따라 Git·Python·OpenCode 설치 여부와 도움말을 확인해. 명령이 없거나 정책이 확인되지 않으면 미확인으로 기록해. 실제 엔진 호출, 패키지 설치, 인증 정보 조회, 원격 저장소 변경은 이번 범위에 포함하지 마.

공유 계획의 순서는 V0.1 Mock UI 프로토타입, V0.2 전체 UI/UX, V0.3 실제 OpenCode 연동이야. 디자인과 화면 설계, Mock 실행에 필요한 조건이 문서끼리 일치하는지 확인해. 재사용할 환경과 아직 결정해야 할 내용을 docs/ENVIRONMENT_CHECK.md, docs/DEVELOPMENT_STATE.md에 갱신해. V0.1 작업 가능 여부와 실제 연동 검증에 필요한 사내 정보만 간단히 보고하고 STEP 00을 마쳐줘.
```

## V0.1 — UI/UX 프로토타입

```text
OpenDot V0.1을 구현해줘. AGENTS.md, ROADMAP.md, docs/DEVELOPMENT_STATE.md와 docs의 화면·디자인 문서를 기준으로 현재 변경과 STEP 00의 V0.1 착수 가능 여부를 먼저 확인해. 이 단계는 독립 OpenDot에서 가상 자료로 진행해.

Mock Engine과 공통 이벤트 계약을 만들고 Onboarding → Home → Chat의 흐름을 실제로 조작할 수 있게 구현해. 상단 탐색, 중앙의 자체 AgentDot 캐릭터, 자연어 입력을 구현하고, 다크 기본·라이트 전환·모션 감소를 제공해. Idle/Listening/Thinking·Planning/Working/Approval/Completed/Error는 Mock 이벤트에 연결하고 Mock 표시를 화면에 고정해. 입력·취소·재시도, 빈 입력, 한국어 IME를 확인해. 완료나 진행률을 임의로 표시하지 마. 외부 CDN과 실제 엔진 호출은 사용하지 마.

가상 요청으로 첫 실행, 응답, 승인 대기, 오류 복구를 재현해. 최소 1920×1080에서 화면을 확인하고 실행 방법, 변경 파일, 테스트·미해결 항목을 docs/DEVELOPMENT_STATE.md와 CHANGELOG.md에 반영해. 이번 단계까지만 구현해줘.
```

## V0.2 — UI 화면과 상호작용 완성

```text
OpenDot V0.2를 구현해줘. AGENTS.md, ROADMAP.md, docs/DEVELOPMENT_STATE.md와 docs/DESIGN_SYSTEM.md, UI_UX_SPEC.md, USER_FLOW.md, COMPONENT_LIBRARY.md, INTERACTION_SPEC.md, ACCESSIBILITY.md를 기준으로 V0.1을 이어가.

Mock을 유지하면서 Goals, Task Detail, Live Activity, Memory, Skills, 알림, 승인, Settings를 연결해. 핵심 흐름은 목표 입력 → 계획 → 승인 또는 거절 → 실행 표시 → 검증 결과 → 다시 열기야. 상태는 공통 이벤트로 연결하고, Work/Verify/Waiting/Failed를 구분해. 모든 주요 조작에 Loading/Empty/Success/Error/Disabled 상태를 적용해. 업데이트·트레이·관리자 화면은 이 단계에서 필요할 때 Preview로만 표시해.

1920×1080, 2560×1440, 1366×768에서 달라지는 배치와 스크롤, Dark/Light, 키보드, 포커스 복원, IME, 확대, 모션 감소를 확인해. 실제 실행 이벤트와 화면을 비교하고 캡처에서 문제가 있으면 수정해. 개발 상태와 변경 이력을 갱신하고 통과·실패·미실행을 구분해 보고해줘.
```

## V0.3 — 사내 OpenCode 실제 연동

```text
OpenDot V0.3을 구현해줘. AGENTS.md, docs/ARCHITECTURE.md, SECURITY.md, ENVIRONMENT_CHECK.md, DEVELOPMENT_STATE.md를 먼저 읽어. UI와 Mock의 기존 동작을 유지해.

승인된 사내 설치본의 버전·도움말과 이용 권한을 확인해. CLI 또는 Server 중 실제로 확인된 방법 하나를 기존 엔진 계약에 연결해. 사내 모델 호출이 허용된 승인 폴더에서만 가상 입력으로 연결, 정규화 응답, 세션 재개, 타임아웃과 취소를 검증해. 프로세스나 API 오류를 명확히 표시하고 민감한 출력은 로그에서 제외해. 기존 인증·권한을 그대로 사용하고 토큰 복사, 인증 설정 변경, 공개 서비스 연결은 하지 마. 미확인 기능은 분리해 두고 Mock으로 계속 개발할 수 있게 해.

Mock과 실제 연동의 계약 테스트, 세션 복구, 잘못된 응답, 종료 처리 결과를 구분해 기록해. 실제 호출이 허용되지 않으면 원인과 확인이 필요한 사항을 보고하고 실제 통과로 표시하지 마. DEVELOPMENT_STATE.md, ENVIRONMENT_CHECK.md, CHANGELOG.md를 갱신해줘.
```

## V0.4 — 장기 기억과 개인화

```text
OpenDot V0.4 장기 기억을 구현해줘. AGENTS.md, ROADMAP.md와 docs의 ARCHITECTURE.md, SECURITY.md, DEVELOPMENT_STATE.md를 읽어. 초기 데이터는 가상 정보로만 테스트해.

SQLite에 선호도, 업무 사례, 지식, 절차를 유형과 출처·시간·상태와 함께 저장해. 기억 후보를 사용자에게 표시해 승인·수정·거절하게 하고, 승인된 관련 기억만 제한된 수와 길이로 엔진 컨텍스트에 제공해. 승인 환경에서 FTS5가 되면 사용하고 아니면 필요한 키워드 검색을 구현해. 목록·필터·검색·수정·삭제·자동 후보 OFF를 UI와 연결해. 전체 초기화가 필요한 경우 삭제 범위를 확인할 수 있게 해.

앱을 재시작한 뒤 선호도 반영, 키워드 검색, 사용자 간 격리, 삭제·OFF 이후 제외와 빈 결과를 테스트해. 모델 재훈련은 범위에 포함하지 마. 결과와 이행 상태를 DEVELOPMENT_STATE.md와 CHANGELOG.md에 남겨줘.
```

## V0.5 — Goals와 검증 가능한 실행

```text
OpenDot V0.5를 구현해줘. AGENTS.md와 PROJECT_SPEC.md, docs/ARCHITECTURE.md, SECURITY.md, TEST_PLAN.md, DEVELOPMENT_STATE.md를 읽어. 승인된 가상 프로젝트와 업무 유형만 사용해.

Goal/Task/Subtask와 선행 작업, 우선순위, 완료 조건, 실행 상태를 저장해. 목표를 계획으로 바꾸고 사용자가 검토한 뒤 실행 가능 Task를 하나씩 처리하도록 해. 실행 권한·경로·호출 수·시간·재시도 예산은 백엔드 규칙으로 검사해. 승인 범위를 넘는 동작은 차단하고 사용자가 중지·취소할 수 있게 해. 실행 답변을 완료 근거로 바로 채택하지 말고 지정 파일·검증 결과로 확인해. V0.5 기본 예제는 가상 CSV 비교, 요약 문서 생성처럼 정해진 업무를 사용해.

승인·거절·재시도 한도·중복 실행 방지·노출할 결과·재시작 복구를 검증해. 종료 중 수행 결과가 불명확하면 사람 확인이 필요한 상태로 남겨. 승인되지 않은 외부 접속, 원격 명령, 설비 제어와 발송은 연결하지 마. 테스트 결과와 다음 위험 항목을 DEVELOPMENT_STATE.md와 CHANGELOG.md에 기록해줘.
```

## V0.6 — Heartbeat와 백그라운드 실행

```text
OpenDot V0.6을 구현해줘. AGENTS.md, ROADMAP.md, docs/ARCHITECTURE.md, SECURITY.md, DEVELOPMENT_STATE.md의 상태와 제한을 확인해. 기존 실행 허용 범위를 넓히지 말고 승인된 테스트 환경에서만 검증해.

UI와 독립된 Worker, SQLite Queue, Heartbeat, 예약 실행을 구현해. 승인된 작업은 명시적으로 자동 실행을 켰을 때만 스케줄링해. 일시정지·개별 중지, 실행 시간대, 실행 예산을 UI와 연결해. 로컬 시간대와 UTC 저장 규칙을 명시하고 놓친 예약을 중복 실행하지 않도록 해. 처리할 일이 없으면 LLM 호출을 0건으로 유지해.

작업 Lease와 중복 실행 방지, 브라우저 종료 후 Worker 유지, Worker 재시작·강제 종료, 인증 실패와 호출 제한을 가상 데이터로 확인해. 불명확한 완료 상태는 자동 재실행 없이 확인 대상으로 보여줘. 확인한 테스트와 해당 PC에서 검증하지 못한 정책을 DEVELOPMENT_STATE.md와 CHANGELOG.md에 기록해줘.
```

## V0.7 — 선제 제안과 업무 브리핑

```text
OpenDot V0.7을 구현해줘. AGENTS.md, ROADMAP.md, docs/SECURITY.md와 DEVELOPMENT_STATE.md를 기준으로 승인된 프로젝트와 가상 자료만 사용해.

미완료 Task, 마감 임박, 반복 업무와 테스트 실패 등 구조화 데이터로 근거가 있는 제안을 만들어. 제안마다 발견 사실, 근거, 추천 업무, 우선순위와 필요한 사용자 행동을 표시해. 예상 효과는 추정 여부를 구분해. Daily Briefing의 설정 시간과 사내 앱 내 알림을 구현해. 제안 수락·보류·거절과 중복 방지 규칙을 연결하고 수락은 계획 검토 화면으로 이어지게 해.

대상 폴더 미등록, 같은 제안 중복, 거절 후 반복 방지, 예약 시간 변경과 승인 없이 작업이 자동 시작되지 않는지를 시험해. 메일·메신저 발송이나 PC 감시 기능은 연결하지 마. DEVELOPMENT_STATE.md와 CHANGELOG.md에 결과를 기록해줘.
```

## V0.8 — Skill과 역할별 업무 처리

```text
OpenDot V0.8을 구현해줘. AGENTS.md, ROADMAP.md, docs/ARCHITECTURE.md, SECURITY.md, DEVELOPMENT_STATE.md를 읽고 승인된 개발 폴더와 가상 자료에서 테스트해.

Skill ID·버전·입출력·권한·호환 버전·예산을 정의하고, 검증된 등록 목록에서만 실행하도록 해. 초기에는 Work Rewind 또는 Virtual Committee를 선택해 순차 역할 처리와 결과 취합을 구현해. Agent Factory는 업무용으로 검토된 템플릿을 조합하고, Red Team은 코드·보고서의 방어적 검토와 수정 제안에 한정해. 역할이나 Skill이 백엔드 권한을 변경할 수 없게 해. 다양한 모델이나 병렬화는 이번 구현의 전제 조건으로 두지 마.

새 Mock Skill을 등록해 Core 변경 없이 사용할 수 있는지, 권한 거절·예산 초과·입력 불일치·역할 실패와 재개를 검증해. 결과와 지원하는 초기 Skill을 DEVELOPMENT_STATE.md와 CHANGELOG.md에 남겨줘.
```

## V0.9 — Windows 트레이와 Portable 빌드

```text
OpenDot V0.9를 구현해줘. AGENTS.md, ROADMAP.md, docs/DEPLOYMENT.md, ENVIRONMENT_CHECK.md, DEVELOPMENT_STATE.md를 확인해. Windows EXE·트레이·백그라운드와 패키징 도구의 회사 허용 여부를 먼저 기록해.

승인된 경우 localhost UI를 여는 런처, 트레이 알림, 일시정지·재개, 정상 종료와 중복 실행 방지를 구현해. 사용자 데이터는 설치 디렉터리 밖에 분리해. PyInstaller onedir는 허용된 설치본으로 검증하고 OpenCode는 기존 승인 설치본을 연결해. 자동 시작 기본값은 꺼짐으로 유지해. 관리자 권한 없이 실행하고 포트 충돌·자식 프로세스 종료·데이터 저장을 처리해.

현재 PC 및 사용이 허가된 테스트 PC의 결과를 구분해 적어. 실행 차단 환경에서는 정책을 바꾸지 말고 개발 실행 방식과 차단 사유를 문서화해. DEVELOPMENT_STATE.md, ENVIRONMENT_CHECK.md, CHANGELOG.md를 갱신해줘.
```

## V0.10 — 사내 Pull 업데이트와 롤백

```text
OpenDot V0.10을 구현해줘. AGENTS.md, docs/DEPLOYMENT.md, SECURITY.md, TEST_PLAN.md와 DEVELOPMENT_STATE.md를 읽어. 승인된 실환경이 확인되기 전에는 가상 배포 저장소와 테스트 키만 사용해.

사용자 PC가 승인된 사내 저장소의 정해진 채널에서 버전을 확인하는 Pull 방식으로 구현해. 서명·해시·버전과 패키지 내부 경로를 검증해. 확인 화면에는 버전, 변경 내용, 적용 대기와 취소를 표시해. 실행 중 작업을 안전하게 저장하고 별도 버전 폴더에 적용한 뒤 Health Check를 해. 마이그레이션이나 시작 실패 시 이전 프로그램과 사용자 데이터를 복구해. 실제 서명 키를 소스·패키지에 넣지 말고 승인된 운영 채널을 이 단계에서 임의로 활성화하지 마.

정상 변경, 서명 불일치, 다운로드 중단, 손상 패키지, 프로세스 중단, DB Migration 실패와 롤백을 재현해. 사용자 데이터 보존의 근거와 미확인 배포 조건을 DEVELOPMENT_STATE.md, ENVIRONMENT_CHECK.md, CHANGELOG.md에 남겨줘.
```

## V0.11 — Admin Center

```text
OpenDot V0.11 Admin Center를 개발해줘. AGENTS.md, ROADMAP.md, docs/SECURITY.md, DEPLOYMENT.md, DEVELOPMENT_STATE.md를 읽고, 중앙 서비스와 수집 권한은 별도로 확인해.

Mock으로 버전 분포·업데이트 성공률·정제된 오류 코드·채널과 출시 이력을 구현해. 역할별 열람·편집 권한, 배포 일시중지와 변경 감사 기록을 검증해. 승인된 실제 연동이 있다면 화면에 필요한 설치 식별자, 버전, 채널, 시간과 정제된 결과만 사용해. 사용자 대화, 기억, 소스, 업무 파일, 원격 실행 기능은 수집 및 관리 범위에 포함하지 마.

권한 없는 계정, 빈 지표, 오류 집계, 채널 전환과 배포 중지 표시를 테스트해. 운영 수집을 하지 않았으면 Mock 결과임을 표시하고 사내 확인 항목을 DEVELOPMENT_STATE.md와 CHANGELOG.md에 남겨줘.
```

## V1.0 — 통합 검증과 사내 배포 준비

```text
OpenDot V1.0 통합 검증과 배포 준비를 수행해줘. AGENTS.md, ROADMAP.md, docs/DEVELOPMENT_STATE.md, TEST_PLAN.md, DEPLOYMENT.md를 읽고 단계별로 구현된 기능과 미해결 제약을 확인해.

Mock과 승인된 실제 엔진, 대화·기억·Goal, 실행·승인·워커·재시작, Skills, Portable, 업데이트·롤백, Admin 회귀를 검증해. 주요 화면과 오류 상태를 다시 캡처해. 동일한 가상 CSV 업무를 기존 OpenCode와 OpenDot으로 비교해 사용자 프롬프트 수, 개입 시간, 완료 시간, 확인 항목, 토큰과 복구를 실제 측정하거나 미측정으로 적어. 예상 절감치와 실측값을 구분해.

사용·관리·문제 해결 가이드, 시연 순서, Release Notes와 배포 산출물 목록을 작성해. 실제 배포가 승인된 범위와 미확인 사항을 분리하고, 중대한 데이터 손실·보안 결함이 있으면 배포 판정을 보류해. 자동 배포나 공개 업로드는 하지 마. README.md, ROADMAP.md, CHANGELOG.md와 DEVELOPMENT_STATE.md를 갱신해줘.
```

## 상황별 프롬프트

### 새 세션에서 이어가기

```text
현재 OpenDot 저장소에서 이전 작업을 이어가줘. AGENTS.md, ROADMAP.md, docs/DEVELOPMENT_STATE.md부터 읽고 Git 브랜치와 미커밋 변경, 마지막 검증 기록을 확인해. 기록된 다음 단계에 해당하는 docs/PROMPTS.md 블록과 미해결 항목을 읽어 한 단계만 진행해. 실제 환경이 필요한 부분은 Mock 진행 가능 여부를 함께 확인해. 승인된 범위에서 변경하고 결과와 재개 지점을 문서에 남겨줘.
```

### 코드와 아키텍처 전수 검토

```text
현재 OpenDot의 구현을 방어적 코드 검토 관점에서 읽어줘. AGENTS.md와 docs/ARCHITECTURE.md, SECURITY.md, TEST_PLAN.md를 기준으로 상태 전이, 중복 실행, 접근 경계, 비밀값 로그, 데이터 손실, UI 회귀를 확인해. 결함과 수정 방향을 파일·라인과 영향 수준으로 보고해. 이번 단계는 읽기 전용으로 진행하고 공격 코드나 재현용 페이로드를 만들지 마.
```

### 오류 해결

```text
OpenDot의 현재 실패를 해결해줘. AGENTS.md와 DEVELOPMENT_STATE.md를 읽고 가장 가까운 실패 로그와 변경을 확인해. 승인된 가상 데이터로 원인을 재현하고 수정 범위를 좁혀. 수정 후 같은 확인과 관련 회귀 테스트를 실행해. 실제 실행 권한이나 인증이 없는 경우 차단 원인과 Mock 검증 결과를 구분해 보고해줘.
```

### UI 개선

```text
OpenDot의 UI/UX를 개선해줘. docs/DESIGN_SYSTEM.md, UI_UX_SPEC.md, INTERACTION_SPEC.md, ACCESSIBILITY.md를 읽고 현재 화면의 Home → 요청 → 진행·승인 → 결과 흐름을 Mock으로 실행해. 정보 위계, 여백, 한국어·영어 줄바꿈, 캐릭터 상태와 다음 행동을 확인해 실제로 불편한 지점을 수정해. 승인·상태 로직은 보존하고 1920×1080, 2560×1440, 작은 창과 Dark/Light를 캡처해 변경 전후를 비교해줘.
```

### 리팩터링

```text
OpenDot의 현재 변경과 테스트 범위를 확인하고 동작을 보존하면서 응집도가 낮거나 실제로 중복된 부분만 정리해줘. UI 상태·엔진 어댑터·런타임 정책 간 경계를 유지해. 인터페이스 변경이 필요한 경우 기존 호출자와 저장 데이터에 미치는 영향을 확인해. 검증 결과와 남은 위험을 DEVELOPMENT_STATE.md에 기록해줘.
```

### 버전 완료와 Git 정리

```text
현재 OpenDot 단계가 ROADMAP.md의 완료 조건을 충족하는지 확인해. 소스와 테스트를 비교하고 사용 가능한 확인을 실행해. 변경 파일, 결과물, 실패·미실행 항목, 이어서 진행할 단계를 docs/DEVELOPMENT_STATE.md와 CHANGELOG.md에 기록해. 분리할 커밋과 권장 메시지를 제시하고, 이미 별도로 승인된 경우에만 커밋해. 승인 없는 푸시·태그·배포는 실행하지 마.
```
