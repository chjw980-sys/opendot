# Phase 09 · EXE & Update

```text
OpenDot Phase 09만 수행해. AGENTS.md와 docs/v2/README.md, PRD.md, ROADMAP.md, 관련 설계/보안/테스트 문서, docs/DEVELOPMENT_STATE.md를 먼저 읽어. 현재 Git 상태와 이전 단계 결과를 확인하고 기존 작업을 보존해. 계획과 변경 범위를 정리해.

목표: 설치형과 Portable.
구현/검증: 승인된 빌드 도구, 사용자별 데이터 분리, standard-user clean Windows 시험, Installer 업데이트/Portable 교체, signer/manifest 검증, 백업·DB migration·rollback. 승인 없으면 테스트만.
완료 증거: UP-01, 빌드와 실제 테스트 구분, 배포 승인 상태.

UI 관련 변경은 docs/v2/UI_UX.md, DESIGN_SYSTEM.md, design/tokens.css, design/preview.html 및 SVG를 기준으로 한다. 모든 화면은 실제 상태를 사용하고 Mock/live를 구별한다. 오류, 취소, 접근성, 한영 및 테마를 회귀 확인한다. 허용된 합성 데이터만 사용하고 승인되지 않은 설치/실행/전송/배포/푸시를 하지 않는다. 
실제 실행한 테스트와 실패/미실행을 구분하고 증거 경로, 차단 사항, 변경 파일, 다음 재개 지점을 docs/DEVELOPMENT_STATE.md와 CHANGELOG.md에 기록해. 다음 Phase를 자동 시작하지 마.
```
