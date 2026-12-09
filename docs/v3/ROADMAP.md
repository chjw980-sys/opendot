# V3 실행 순서

사내 구현 체크아웃에서 [MASTER](prompts/MASTER.md)로 시작한다. 먼저 [선행 감사](prompts/00-audit.md)에서 V2 00~10을 점검한다. 이미 유효한 감사가 있다면 그 결과를 재사용한다. 아래 표에서 한 단계씩 열어 코드 블록 전체를 붙여넣는다.

| Phase | 독립 복사용 프롬프트 | 완료를 판정할 핵심 관측 |
| --- | --- | --- |
| 11 | [사내 Git 원격 업데이트](prompts/11-remote-update.md) | 시험 업데이트 전후 기억·설정 보존과 복구 |
| 12 | [실시간 프로젝트 관제와 완료 알림](prompts/12-live-monitoring.md) | 3개 동시 세션의 최종 답변별 알림 1건 |
| 12A | [보라행성 Companion UI](prompts/12a-companion.md) | A 작업 고리·B 답변 알림·C 승인 배지 공존, 키보드로 상세 열기와 복귀 |
| 12B | [미니 패널·오늘의 업무 노트·프로젝트 작업대](prompts/12b-workspace-ui.md) | B 알림에서 해당 답변·파일로 이동, C 승인 상태가 세 화면에서 일치 |
| 13 | [반복 업무 발견과 자동화 추천](prompts/13-task-discovery.md) | 중복을 제거한 반복 횟수와 접근 가능한 출처 |
| 14 | [Agent 및 Skill 생성·등록](prompts/14-agent-factory.md) | 승인한 Agent와 Skill 등록 및 실제 호출 |
| 15 | [출퇴근 브리핑과 미완료 업무](prompts/15-daily-briefing.md) | 여러 날짜의 미완료 이월과 세션 이어가기 |
| 16 | [프로젝트 간 기술 재활용](prompts/16-cross-project.md) | 권한 있는 두 프로젝트의 해결 근거 대조 |
| 17 | [개인 업무 지식 그래프](prompts/17-knowledge-graph.md) | 관계에서 원본 대화로 이동·철회 반영 |
| 18 | [개인 AI 활용 성과 분석](prompts/18-productivity.md) | 로컬 활동 수동 합계와 월간 보고서 일치 |
| 19 | [동시 작업 충돌 감지와 복구](prompts/19-safety-guard.md) | 두 번째 쓰기 차단과 기존 변경 보존 |
| 20 | [프롬프트 개선과 최종 통합 검증](prompts/20-prompt-intelligence.md) | 사용자 의도 보존 및 전체 흐름의 시험 증거 |

새 세션은 [RESUME](prompts/RESUME.md)에서 시작한다. 감사·개발 상태·실행 증거는 사내 구현 저장소에서 생성한다. 이 목록은 개발 순서를 나타내며 기능별 실제 통과 여부는 사내 시험 결과에 기록한다.
