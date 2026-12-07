# 아키텍처

OpenDot은 브라우저 UI와 로컬 API, 업무 상태 관리, OpenCode 어댑터를 분리합니다. 초기 화면은 같은 이벤트 계약을 구현한 Mock으로 동작합니다. Python 표준 환경과 FastAPI·SQLite를 기본으로 하고, 승인된 기존 스택을 재사용할 수 있습니다.

## 구성과 책임

```text
frontend/         상단 탐색, Agent, Chat, Goals, Memory, Activity, 설정
backend/          로컬 HTTP API, 인증·승인 입구, 이벤트 전달
engine/           공통 Engine 계약, Mock, 설치 환경에서 확인한 CLI 또는 Server 어댑터
core/             Goal/Task 상태, 실행 정책, 검증, 워커·예약
memory/           저장 후보, 사용자 확인, 검색, 삭제
skills/           사전 등록한 업무용 Skill
desktop/          사용자별 런처, 트레이, 종료·복구
updater/          서명 검증, 버전 전환, 마이그레이션, 롤백
admin/            승인 범위의 배포 관리, 가상 지표 우선
tests/            계약·도메인·회귀·UI 테스트와 가상 자료
```

활성 단계에 필요한 파일부터 추가합니다. `desktop`, `updater`, `admin`은 해당 단계에서 만듭니다.

초기 Skill 후보는 중단한 업무를 잇는 Work Rewind, 관점별 의견을 비교하는 Virtual Committee, 개선 효과의 근거를 모으는 Impact Miner, 승인된 템플릿으로 업무 도구를 만드는 Agent Factory, 코드와 보고서를 방어적으로 점검하는 Red Team입니다. V0.8의 첫 실행 예제로 등록·인가·결과 규격을 확인한 뒤 나머지를 같은 방식으로 추가합니다.

## UI와 엔진 계약

- UI는 `sessionId`, `taskId`, `runId`, `eventId`, `timestamp`, `type`, `payload`를 포함한 정규화 이벤트를 받습니다. 승인·완료·오류 이벤트는 구조화하고, 사용자에게 보이는 요약과 결과만 전송합니다.
- 이벤트의 예는 `message_delta`, `plan_ready`, `task_started`, `approval_required`, `verification_result`, `completed`, `failed`, `cancelled`입니다. 연결이 끊기면 마지막 확인 이벤트 이후 상태를 다시 읽습니다.
- 엔진 계약은 상태 점검, 세션 시작·재개, 메시지/허용 작업 요청, 취소와 결과 반환입니다. 설치본의 CLI/Server 출력과 예외를 이 계약으로 변환합니다. CLI와 Server를 모두 구현하는 것은 검증 결과 필요성이 확인된 경우에 진행합니다.
- API 초안은 `GET /api/health`, `POST /api/sessions`, `POST /api/sessions/{id}/messages`, `GET /api/runs/{id}/events`, `POST /api/runs/{id}/cancel`, `GET /api/goals`, `POST /api/approvals/{id}/decision`입니다. 단계마다 필요한 경로만 도입합니다. 세션·승인·결과 접근은 서버에서 확인합니다.

## 상태와 저장

- SQLite에는 Session, Message, Goal, Task, Run, Event, Approval, Memory와 Scheduler 상태를 저장합니다. 실행 자료 원본은 승인된 폴더에서 유지하고 DB에는 필요한 식별자와 요약만 저장합니다.
- Task 상태는 `PENDING`, `READY`, `RUNNING`, `VERIFYING`, `WAITING_APPROVAL`, `BLOCKED`, `PAUSED`, `COMPLETED`, `FAILED`, `CANCELLED`로 관리합니다. 프로그램 규칙으로 전이를 검사합니다.
- 워커가 Task를 가져올 때 Lease와 실행 식별자를 저장합니다. 실행 로그·완료 증거와 함께 상태를 갱신합니다. 만료된 Lease의 작업은 이전 결과를 확인하고, 결과가 불명확하면 `BLOCKED`로 표시합니다.
- 사용자가 보는 진행률은 완료 조건이 정해진 하위 Task의 완료 가중치로 계산합니다. 중단·재시도 횟수와 예산은 실행 단위로 기록합니다.
- SQLite 사용자 데이터는 설치 파일 밖 사용자별 경로에 저장합니다. 스키마 버전, 백업·복원 시험과 데이터 보존 범위는 배포 문서와 함께 관리합니다.

공개 OpenCode 문서는 인터페이스 참고용입니다. 사내 Codemate 설치본에서 CLI·API·권한 지원에 차이가 있을 수 있습니다. [OpenCode CLI](https://opencode.ai/docs/cli/) · [OpenCode API](https://opencode.ai/docs/build/api) · [OpenCode 권한](https://opencode.ai/docs/permissions/)
