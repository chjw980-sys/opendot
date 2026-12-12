# OpenDot Windows 데스크톱

Windows x64에서 PowerShell로 ./build.ps1을 실행하면 .NET Framework WPF 앱 OpenDot.exe가 생성됩니다. 릴리스 ZIP의 engine 폴더를 실행 파일 옆에 두세요. 홈에서 설정을 열어 모델을 연결합니다.

업무 기록에서 실제 요청과 비교 결과를 검색하고 원본을 열 수 있습니다. 이전 날짜의 미결 검토, 같은 문구로 반복한 요청, 이번 달 건수를 확인할 수 있습니다. 진행 중 요청은 홈·대화 창에서 중단할 수 있고 5분 후 자동으로 종료됩니다.

UI 검사는 OpenDot.exe --self-test <시험폴더>, 합성 모델 연동 검사는 node verification/check-opencode.cjs로 실행합니다.
