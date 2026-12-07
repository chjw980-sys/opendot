> 최신 개발 프롬프트는 [v2 Prompt Library](v2/PROMPTS.md)와 [Master](v2/prompts/MASTER.md)를 사용합니다. 아래 기존 v0.x 프롬프트는 역사적 참고용입니다.

# 단계별 복사용 프롬프트

현재 단계 링크를 열고 코드 블록 오른쪽의 복사 버튼을 눌러 사내 Codemate에 붙여넣습니다. 한 번에 한 단계를 진행합니다.

| 단계 | 작업 목표 |
|---|---|
| [STEP 00](prompts/step-00.md) | 초기 설계와 환경 확인 |
| [V0.1](prompts/v0.1.md) | UI/UX 프로토타입 |
| [V0.2](prompts/v0.2.md) | UI 화면과 상호작용 완성 |
| [V0.3](prompts/v0.3.md) | 사내 OpenCode 실제 연동 |
| [V0.4](prompts/v0.4.md) | 장기 기억과 개인화 |
| [V0.5](prompts/v0.5.md) | Goals와 검증 가능한 실행 |
| [V0.6](prompts/v0.6.md) | Heartbeat와 백그라운드 실행 |
| [V0.7](prompts/v0.7.md) | 선제 제안과 업무 브리핑 |
| [V0.8](prompts/v0.8.md) | Skill과 역할별 업무 처리 |
| [V0.9](prompts/v0.9.md) | Windows 트레이와 Portable 빌드 |
| [V0.10](prompts/v0.10.md) | 사내 Pull 업데이트와 롤백 |
| [V0.11](prompts/v0.11.md) | Admin Center |
| [V1.0](prompts/v1.0.md) | 통합 검증과 사내 배포 준비 |

## 상황별 프롬프트

### 새 세션에서 이어가기

```text
현재 OpenDot 저장소에서 이전 작업을 이어가줘. AGENTS.md, ROADMAP.md, docs/DEVELOPMENT_STATE.md부터 읽고 Git 브랜치와 미커밋 변경, 마지막 검증 기록을 확인해. 기록된 다음 단계에 해당하는 docs/PROMPTS.md 목차에 연결된 개별 파일의 코드 블록과 미해결 항목을 읽어 한 단계만 진행해. 실제 환경이 필요한 부분은 Mock 진행 가능 여부를 함께 확인해. 승인된 범위에서 변경하고 결과와 재개 지점을 문서에 남겨줘.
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
