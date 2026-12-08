# V3 아키텍처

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

## 세 화면과 하나의 상태

Workspace의 Today에는 브리핑, 진행 중 세션, 알림과 승인 대기를 모은다. For You에는 추천의 근거, Agents & Skills에는 정의의 버전과 등록 상태를 둔다. 그래프는 Memory, 통계는 Analytics에서 연다. Companion은 전경 포커스를 유지하며 상태를 알리고 Tray는 열기·방해 금지·Dream 시작/중지·업데이트·종료를 제공한다. 추천 및 업데이트는 기존 SVG에 상태 문구를 조합한다. 한영, 시스템/밝은/어두운 테마, 다중 모니터와 DPI를 기존 [디자인 기준](../v2/UI_UX.md)에 맞춘다.

## 세션에서 추천까지

Observer는 동의한 프로젝트의 최근 세션부터 읽고 커서를 저장한다. Adapter에서 확인된 이벤트를 Core가 상태로 변환하면 세 화면이 같은 결과를 표시한다. 최종 답변은 중복 제거 후 알림으로 보낸다. Memory는 원문 참조·정정·제외를 관리한다. Dream은 유휴 시간에 변경분만 읽어 반복 패턴과 프로젝트 간 관계를 찾고, Discovery는 출처와 제안 이유를 묶는다. 사용자가 돌아오거나 CPU·메모리·일일 토큰 예산에 닿으면 체크포인트를 남긴다.

## 승인에서 검증까지

Orchestrator는 추천, 초안, 승인 대기, 실행, 검증 상태를 관리한다. Factory는 업무 절차를 Agent 정의와 Skill로 제안한다. Safety는 읽기 전 동의, 실행 전 대상·도구·만료·계획 버전을 검사한다. 승인 뒤 Executor가 제한된 Adapter를 통해 OpenCode engine을 호출하고 Reviewer가 실제 산출물과 기대 결과를 대조한다. 이벤트·권한 검사·집계는 코드로 처리하고 의미 분석·추천·초안 생성에 필요한 경우에만 모델을 호출한다.

## 저장과 배포 경계

사용자별 SQLite에 커서, 기억의 출처, 추천 지문, 승인·작업·체크포인트·비식별 감사 이벤트를 저장한다. 철회와 삭제를 파생 그래프·추천·검색에도 반영한다. UI는 허용된 IPC만 호출하며 파일·명령 실행은 Core가 중재한다. 설치된 OpenCode가 제공하는 기능만 활성화한다. 연결 실패 시 확인 시각과 미지원 상태를 표시한다. 쓰기 결과가 불명확하면 현재 결과를 대조한 뒤 재개한다.

사내 Git은 구현 소스와 승인된 릴리스의 경계다. Updater는 읽기 권한으로 배포물을 가져와 서명·해시를 검증하고 데이터 백업 뒤 설치한다. 개인 토큰을 배포물에 포함하지 않는다. 공개 GitHub에는 사내 주소, 원문, 인증정보, 로그, 바이너리를 게시하지 않는다. [V2 프로세스·저장 계약](../v2/ARCHITECTURE.md) · [배포 기준](../v2/DEPLOYMENT.md)
