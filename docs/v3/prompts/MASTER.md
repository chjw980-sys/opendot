# OpenDot V3 개발 세션 시작

아래 블록 전체를 사내 Codemate with OpenCode에 붙여넣으세요.

```text
OpenDot V3 개발 세션 시작
사내 구현 저장소에서 AGENTS.md, README.md, docs/v2/ROADMAP.md, docs/v3/ARCHITECTURE.md와 docs/v3/ROADMAP.md를 읽어라. 목표는 Remember·Monitor·Notify·Discover·Act·Evolve를 기존 Windows Workspace·Companion·Tray에 통합하는 것이다. V2의 실행 환경·권한 경계·디자인 자산을 기준으로 삼아라.

1. 현재 브랜치와 변경 파일을 확인하고 공개 설계 키트와 사내 구현을 구분하라. 실제 사내 데이터, 주소, 인증정보, 바이너리 및 실행 기록은 공개 Git으로 보내지 마라.
2. 사내 docs/v3/IMPLEMENTATION_AUDIT.md가 없거나 기반 구현이 달라졌으면 docs/v3/prompts/00-audit.md의 감사를 수행하고 결과를 보고하라.
3. 감사가 유효하면 docs/v3/DEVELOPMENT_STATE.md에서 검증된 마지막 단계와 차단 요인을 찾아라. 실행 요청이 특정 Phase를 지정한 경우에만 그 파일의 조건·작업·검증을 수행하라. 지정이 없으면 다음 프롬프트 한 개와 준비 근거를 보고하라.
4. 세션 감지·저장·정책 검사는 일반 코드로, 의미 분석에는 허용된 엔진을 사용하라. 수락한 추천과 쓰기·실행 승인을 구분하라. UI 토큰과 로컬 자산, OS 사용자별 저장소, 전경 작업 우선순위를 유지하라.
5. 단계 종료 시 실제 동작과 Mock·실패·미실행을 분리하고 변경 파일, 재현 입력, 결과, 복구 방법과 다음 조건을 기록하라. 실패한 배포·쓰기의 결과가 불분명하면 상태를 먼저 조회하라. 자동으로 다음 단계에 진입하지 마라.
```
