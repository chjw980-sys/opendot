# [터미널 0 (T0) · 개발 시작] OpenDot V3 개발 세션 시작

아래 블록 전체를 사내 Codemate with OpenCode에 붙여넣으세요.

```text
[터미널 0 (T0) · 개발 시작]
OpenDot V3 개발 세션 시작
여러 터미널로 진행하라는 요청이면 T0에서 docs/v3/prompts/PARALLEL-CHECK.md의 읽기 점검과 배정부터 수행하고 이 블록의 단독 구현 절차는 건너뛴다. 이미 T1~T3 배정문이 있으면 docs/v3/prompts/PARALLEL-WORKER.md로 이동한다.
사내 구현 폴더에서 AGENTS.md, README.md, docs/v2/ROADMAP.md, docs/v3/ARCHITECTURE.md와 docs/v3/ROADMAP.md를 읽어라. 목표는 Remember·Monitor·Notify·Discover·Act·Evolve를 기존 Windows Workspace·Companion·Tray에 통합하는 것이다. V2의 실행 환경·권한 경계·디자인 자산을 기준으로 삼아라.

한 번에 적용할 문서는 요청된 Phase 하나다. 처음에는 현재 파일 상태, 실행 안내와 사내 상태 기록을 대조한다. 예시 명령·모듈명이 실제 설치본에 없으면 그 사실을 적고 존재하는 진입점을 찾는다.

1. 현재 작업 폴더와 수정 중인 파일을 확인하고 공개 설계 키트와 사내 구현을 구분하라. 실제 사내 데이터, 주소, 인증정보, 바이너리 및 실행 기록은 외부로 보내지 마라.
2. 사내 docs/v3/IMPLEMENTATION_AUDIT.md가 없거나 기반 구현이 달라졌으면 docs/v3/prompts/00-audit.md의 감사를 수행하고 결과를 보고하라.
3. 감사가 유효하면 docs/v3/DEVELOPMENT_STATE.md에서 검증된 마지막 단계와 차단 요인을 찾아라. 실행 요청이 특정 Phase를 지정한 경우에만 그 파일의 조건·작업·검증을 수행하라. 지정이 없으면 다음 프롬프트 한 개와 준비 근거를 보고하라.
선택 예시
• ‘Phase 12B’와 유효한 감사 → docs/v3/prompts/12b-workspace-ui.md만 연다. 12A 결과가 일부 없으면 12B의 합성 화면과 실제 연동을 별도로 판정한다.
• ‘Phase 12’ → 12-live-monitoring.md. ‘12A’ → 12a-companion.md. 번호 접두사가 같은 파일을 한꺼번에 실행하지 않는다.
• 특정 단계 지정 없음 + 유효한 감사 → 다음 후보·근거만 보고한다. 감사 없음 → 00-audit.md를 실행하고 감사 결과를 남긴다.
• 사용자가 ‘2번만’ 지정 → 대상 Phase와 번호를 확인해 해당 번호의 입력·기대값만 진행한다. 선행 결과가 없으면 필요한 최소 점검부터 한다.

4. 세션 감지·저장·정책 검사는 일반 코드로, 의미 분석에는 허용된 엔진을 사용하라. 수락한 추천과 쓰기·실행 승인을 구분하라. UI 토큰과 로컬 자산, OS 사용자별 데이터 분리, 전경 작업 우선순위를 유지하라.
착수 출력 예시 — 요청=12B / 선택=12b-workspace-ui.md / 근거=감사에서 기존 Projects 확인 / 첫 확인=패널에서 B/R1로 이동할 진입점. 이는 형식 예시이며 실제 근거를 채운다.

5. 단계 종료 시 실제 동작과 Mock·실패·미실행을 분리하고 변경 파일, 재현 입력, 결과, 복구 방법과 다음 조건을 기록하라. 실패한 배포·쓰기의 결과가 불분명하면 상태를 먼저 조회하라. 자동으로 다음 단계에 진입하지 마라.
```
