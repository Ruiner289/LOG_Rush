# LOG Rush

절므니 보스전 Unity 프로젝트와 Windows 64비트 실행판입니다.

## 실행판 다운로드

[Releases](https://github.com/Ruiner289/LOG_Rush/releases)에서 원하는 ZIP을 다운로드하세요.

- [v0.1.19 일반판](https://github.com/Ruiner289/LOG_Rush/releases/tag/v0.1.19): 장신구 없음.
- [v0.1.19-vampire 뱀파이어 투쓰판](https://github.com/Ruiner289/LOG_Rush/releases/tag/v0.1.19-vampire): 원본 회복 장신구 기본 장착.

ZIP 전체를 압축 해제하고 폴더 안의 실행 파일을 실행하세요. 데이터 폴더와 DLL 파일이 함께 필요합니다. D로 입장/부활, Esc로 일시정지합니다.

## Unity 프로젝트

- Unity **6000.6.9f1**
- `Assets`: 코드, 스프라이트, 사운드, 폰트, 씬 및 리소스.
- `Packages`: 패키지 목록 및 잠금 파일.
- `ProjectSettings`: Unity 프로젝트 설정.

저장소를 내려받고 Unity Hub의 프로젝트 추가에서 저장소 폴더를 선택하세요. 필요한 패키지와 Library는 Unity가 생성합니다. 기본 씬은 `Assets/Scenes/Demo.unity`입니다.

## 두 버전 빌드

Unity 메뉴 `LOG Rush`에서 다음 항목을 사용합니다.

- `Build Windows Release`: 일반판.
- `Build Vampire Tooth Release`: 뱀파이어 투쓰판.
- `Build Both Release Variants`: 두 실행판을 순서대로 빌드.

두 실행판은 하나의 프로젝트를 공유합니다. `BossArena/LoadoutProfile` 리소스가 장신구를 선택하며, 뱀투 빌드는 빌드 중에만 프로필을 변경하고 원래 설정으로 복원합니다. 빌드 결과는 프로젝트 폴더 옆 `LOG_Rush_Release/v버전/`에 각각 생성됩니다.

## 플레이 기록

플레이 시간, 재도전, 기술 사용, 보스 공격 대응 등의 게임 플레이 기록은 Unity Analytics로 자동 전송됩니다. 일반판과 뱀투판은 로컬 기록과 클라이언트 버전이 구분됩니다.

## v0.1.19

- 종료 및 씬 전환 시 보스 렌더러와 레이지 리소스 정리를 보완했습니다.
- 플레이 기록 전송 시 과거 파일을 반복해서 읽던 방식을 개선했습니다.
- 보스전에서 숨겨진 데미지·가드 표시 객체 생성을 줄였습니다.
- 실제 Unity 리소스 생성·해제 30회, 기존 기록·전송 검사와 추가 스트리밍 검사를 통과했습니다.

에디터의 `LOG Rush/Verify Memory Lifecycle` 메뉴로 접근맵에서 리소스 반복 해제를 검사할 수 있습니다. 장시간 전체 전투 메모리 검증과는 별개입니다.
