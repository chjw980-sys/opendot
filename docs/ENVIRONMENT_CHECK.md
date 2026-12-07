# 사내 환경 확인

초기 상태는 `미확인`입니다. 공유 대화에서 명령이 보인다는 언급이 있었지만 해당 설치본의 버전·비대화형 실행·실제 인증 연동은 사내 작업 환경에서 확인합니다.

## STEP 00 읽기 전용 확인

아래 명령은 사내 OpenDot 작업 폴더에서 사용합니다. 승인된 프로그램이 있는 경우에만 버전과 도움말을 조회합니다. 설치·갱신·서버 시작이나 설정 변경은 각 단계에서 다룹니다.

```powershell
git status --short --branch
Get-Command git, python, py, opencode -ErrorAction SilentlyContinue | Select-Object Name, CommandType
python --version
opencode --version
opencode --help
opencode run --help
```

없는 명령은 건너뛰고 결과와 대안을 기록합니다. Python이 `py`로만 제공될 경우 `py --version`으로 확인합니다. 도움말 출력에서 설정이나 비밀값이 발견되면 기록 전에 가립니다.

| 확인 항목 | 초기 상태 | 1차 확인 단계 |
| --- | --- | --- |
| 사내 Git·VS Code·Codemate 및 별도 작업 폴더 | 미확인 | STEP 00 |
| Python·FastAPI·테스트 도구와 승인된 의존성 공급 | 미확인 | STEP 00 / V0.1 |
| OpenCode CLI 버전, JSON/이벤트, 세션, 취소 | 미확인 | 읽기 확인 STEP 00, 연동 검증 V0.3 |
| 기존 인증 환경과 비대화형/Server 연동 지원 | 미확인 | V0.3 |
| 브라우저 테스트, 승인된 테스트 데이터 위치 | 미확인 | STEP 00 / V0.2 |
| 사용자별 지속 저장, 워커·백그라운드 실행 | 미확인 | V0.4 / V0.6 |
| EXE 실행·서명·트레이·보안 프로그램 정책 | 미확인 | V0.9 |
| 서명된 배포물과 사내 Git Release·S3Drive·파일 서버 접근 | 미확인 | V0.10 |
| 최소 운영 지표의 수집, 보존 기간과 이용 권한 | 미확인 | V0.11 |

기록에는 확인 날짜·대상 버전·확인 방법·판정·다음 단계에 미치는 영향을 적습니다. 검증하지 않은 작업은 `미확인`으로 둡니다. 공개 문서와 사내 설치본의 차이는 공개 OpenCode 명령을 사내 설치본에 강제로 적용하지 않고 별도로 기록합니다.
