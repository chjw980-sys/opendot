# 여러 터미널에서 OpenDot 개발하기

사내 **제품 소스가 있는 폴더**에서 시작한다. T0는 배정과 통합을 맡는다. T1~T3는 서로 다른 OpenCode 세션이다. 동시 세션 한도가 2개라면 T0를 배정 후 쉬게 하고 T1·T2가 끝난 뒤 남은 일을 진행한다.

## 처음 실행하는 순서

1. T0에서 [사전 점검 프롬프트](prompts/PARALLEL-CHECK.md)를 실행한다. 기존 [V2 감사](prompts/00-audit.md)가 유효하면 재사용한다. 워크트리 지원 여부를 몰라도 시작할 수 있다.
2. 아래 표에서 허용된 작업 방식을 고른다. 독립 폴더를 준비할 수 있을 때만 여러 세션이 동시에 코드를 쓴다. Git 명령 지원, 사내 복제 정책, OpenCode 동시 호출 한도는 각각 확인한다.
3. T0가 출력한 **터미널별 배정문 한 개**를 해당 폴더의 새 채팅에 붙인다. 각 배정문은 [작업자 지침](prompts/PARALLEL-WORKER.md)과 해당 Phase 파일을 읽도록 구성된다. 복사본에서 문서가 보이지 않으면 두 파일의 코드 블록을 배정문과 함께 전달한다.
4. 한 차수가 끝나면 T0에 작업별 결과와 [통합 프롬프트](prompts/PARALLEL-INTEGRATE.md)를 입력한다. 다음 차수는 검증한 통합 커밋에서 출발한다. 중간에 끊긴 작업은 [재개 프롬프트](prompts/RESUME.md)를 사용한다.

| 환경 | 작업 방법 | 동시에 할 수 있는 일 |
| --- | --- | --- |
| A · 워크트리 미확인, 사내 로컬 복제 허용 | 같은 커밋을 새 로컬 폴더마다 복제 | 폴더별 독립 구현과 시험 |
| B · 워크트리 허용 | 각각 다른 브랜치와 작업 폴더 사용 | 폴더별 독립 구현과 시험 |
| C · 폴더 하나만 허용, 복제 정책 미확인 | 쓰기 담당 한 명, 나머지는 읽기 전용 | 구현 한 건과 분석·리뷰·테스트 설계 |
| 동시 호출 제한 또는 미확인 | 한 세션부터 시작해 확인된 수까지만 운영 | 대기 작업은 순서대로 처리 |

## 차수별 배정

| 차수 | T1 | T2 | T3 | T0 통합 확인 |
| --- | --- | --- | --- | --- |
| 1 | [11 업데이트](prompts/11-remote-update.md) | [12 세션 관제](prompts/12-live-monitoring.md) | [13 반복 업무](prompts/13-task-discovery.md) | 데이터 복구, 완료 중복 제거, 출처 수 |
| 2 | [12A 행성](prompts/12a-companion.md) | [14 Factory](prompts/14-agent-factory.md) | [15 브리핑](prompts/15-daily-briefing.md) | A 작업·B 답변·C 승인, 등록 복구, 이월 |
| 3 | [12B 작업대](prompts/12b-workspace-ui.md) | [16 프로젝트 연계](prompts/16-cross-project.md) | [19 충돌 방지](prompts/19-safety-guard.md) | 대상 답변 열기, 권한 철회, 두 번째 쓰기 차단 |
| 4 | [17 지식 그래프](prompts/17-knowledge-graph.md) | [18 분석](prompts/18-productivity.md) | 읽기 전용 회귀 검토 | 관계 삭제, 월간 집계와 원본 대조 |
| 최종 | T0에서 [20 통합 QA](prompts/20-prompt-intelligence.md) 단독 진행 | 대기 | 대기 | 실제 시험과 미실행 항목별 출시 판단 |

이 표는 독립 작업을 배정하는 순서다. 실제 코드에서 같은 파일을 수정해야 한다면 T0가 공통 변경을 먼저 반영하고 기준을 다시 배정한다. 예를 들어 12A는 알림과 행성 상태, 15는 브리핑 데이터, 12B는 통합된 Today 화면과 이동을 맡는다. 19 이전에도 기존 승인·잠금 검사를 유지한다. 서명이나 실제 API가 막힌 시험은 보류하고 독립적인 합성 시험은 진행할 수 있다.

## A · 로컬 복제 방식

아래 PowerShell 예시는 T0의 사내 저장소 루트에서 실행한다. 현재 기준 커밋에 필요한 소스가 모두 들어 있어야 한다. 미커밋 파일, 로컬 환경 설정과 설치된 패키지는 새 복제본에 포함되지 않는다. 회사에서 허용한 새 경로만 사용한다. 이전 차수 폴더를 덮어쓰지 않는다.

```powershell
git status --short --branch
$base = git rev-parse HEAD
git clone --no-local --no-checkout . ../OpenDot-R1-T1
git -C ../OpenDot-R1-T1 switch -c parallel/r1-11 $base
git -C ../OpenDot-R1-T1 rev-parse --show-toplevel HEAD
```

각 명령의 성공을 확인하고 실패 시 해당 폴더 준비를 멈춘다. T2는 폴더 끝을 R1-T2, 브랜치를 parallel/r1-12로, T3는 R1-T3와 parallel/r1-13으로 바꾼다. 새 터미널의 작업 경로가 서로 다르고 HEAD는 기준과 같아야 한다. 복제본의 origin은 T0 로컬 폴더를 가리킨다. 결과 수집은 T0에서 아래와 같이 한다.

## B · 워크트리 방식

설치본과 정책에서 지원을 확인한 경우에만 A 대신 사용한다. T0에서 같은 기준 커밋을 지정하고, 작업자마다 새 이름을 쓴다.

```powershell
$base = git rev-parse HEAD
git worktree add -b parallel/r1-11 ../OpenDot-R1-T1 $base
git worktree list
```

## C · 한 폴더에서 작업하기

T1이 11을 수정하는 동안 T2는 12의 이벤트 경로를 조사하고 T3는 13의 중복 입력과 기대값을 채팅으로 정리한다. 읽기 담당자는 파일 저장·브랜치 변경·빌드·DB 실행을 하지 않는다. 수정 중인 파일이 필요하면 T0가 고정한 커밋에서 읽는다. 예를 들어 저장소 루트에서 `git show <기준SHA>:<상대경로>`에 배정받은 값을 넣는다.

T1 종료 후 T0가 변경과 시험 결과를 확인하고 기준을 갱신한다. 그 다음 T2가 새 기준을 확인하고 쓰기를 인계받는다. T3도 동일하게 진행한다. 별도 브랜치 병합은 생략한다. 공유 폴더에서 터미널마다 브랜치를 전환하면 다른 세션이 보는 파일도 바뀐다.

## 결과 수집과 다음 차수

독립 폴더에서는 작업자가 합의한 파일만 로컬 커밋하고 SHA를 전달한다. 로컬 커밋 권한이 없으면 변경 목록과 미반영 상태를 T0에 보고한다. T0는 깨끗한 작업 상태에서 통합용 브랜치를 한 번 만들고 각 결과를 차례로 검토한다.

```powershell
git switch -c integrate/r1 $base
git fetch ../OpenDot-R1-T1 refs/heads/parallel/r1-11
git rev-parse FETCH_HEAD
git diff --stat HEAD...FETCH_HEAD
```

A에서는 FETCH_HEAD가 보고된 SHA와 일치할 때만 다음 명령을 실행한다. 다른 결과를 가져오면 FETCH_HEAD가 바뀌므로 한 건씩 끝낸다.

```powershell
git merge --no-ff --no-edit FETCH_HEAD
```

B에서는 로컬 브랜치를 공유하므로 fetch를 생략하고 위 명령의 FETCH_HEAD 자리에 검토한 브랜치명 또는 SHA를 사용한다. 충돌 시 다음 병합을 멈추고 양쪽 의도를 대조한 뒤 재시험한다. 검증한 통합 브랜치에서 다음 기준을 다시 읽고 R2 등 새 이름으로 작업을 배정한다. 원격 반영과 기존 작업 폴더 정리는 별도 요청 범위다.
