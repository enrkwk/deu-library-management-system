# 도서관리 시스템 (.NET 10 / WPF)

기존 `library_support_system` (.NET Framework 4.7.2 WinForms)을 기능은 그대로 두고 새 기술로 옮긴 버전입니다.

| 영역 | 기존 | 현재 |
|---|---|---|
| 런타임 | .NET Framework 4.7.2 | .NET 10 (LTS), C# 최신 |
| UI | WinForms + MVP | WPF (Fluent 테마) + MVVM (CommunityToolkit.Mvvm 소스 생성기) |
| 구성 | `app.config` / `ConfigurationManager` | Generic Host + DI, `appsettings.json` |
| DB | ODP.NET (Framework), 생성자에서 연결을 열어 유지 | ODP.NET Core + Dapper, 비동기, 호출마다 연결(풀) |
| 프로젝트 | 구형 csproj + packages.config | SDK 스타일, `.slnx`, 중앙 패키지 관리 |
| 테스트 | 없음 | xUnit v3 + Microsoft.Testing.Platform |

## 화면과 기능

| 메뉴 | 기능 |
|---|---|
| 홈 | 도서 검색(→ 도서조회), 서가(대여 중인 책은 빈자리, 누르면 도서조회), 반납 확인 필요 목록, 대여 중·연체·보유 도서·회원 현황 |
| 도서조회 | 제목·저자·출판사·ISBN 검색, 대여 상태 표시, 상세, 수정(더블클릭), 삭제(대여 중이면 불가), 링크 열기 |
| 도서등록 | ISBN(10/13자리)·제목 필수, 가격 숫자 검사, ISBN 중복 확인, 표지 이미지, 수정 모드 |
| 회원조회 | 이름·전화번호·이메일 검색, 상세, 대여 중 도서와 연체 표시, 수정, 탈퇴/취소, 삭제(대여 중이면 불가) |
| 회원등록 | 기존 팝업 그대로 + 전화번호·생년월일·이메일 형식 검사, 중복 확인, 수정 모드 |
| 도서대여 | 회원 선택 → 도서 선택 → 기간(7/14/21/30일) → 대여. 탈퇴 회원, 연체 중인 회원, 이미 대여 중인 도서는 거절 |
| 도서반납 | 대여 중 목록(급한 순), 연체만 보기, 반납 처리(연체 일수 안내) |

## 디자인

- 바탕은 무채색, 강조색은 학교 로고의 동의 블루(`#00509F`) 하나만 씁니다. 빨강·주황·초록은 연체, 반납 임박, 대여 가능 같은 상태 표시에만 씁니다.
- 화려한 색은 책이 맡습니다. 표지 이미지가 없는 책은 ISBN으로 정한 색과 무늬의 표지를 앱이 그려서 서가·목록·상세에 똑같이 보여줍니다. (`Controls/BookCover.cs`, `BookSpine.cs`, 색은 `BookCloth.cs`)
- 홈 서가에는 최대 14권이 꽂힙니다. 보유 도서가 더 많으면 날마다 다른 구간을 보여줍니다.
- 글꼴: Pretendard(앱에 포함, SIL OFL 1.1, `Assets/Fonts/LICENSE.txt`). ISBN·전화번호·날짜는 고정폭 글꼴(Cascadia Mono, 없으면 Consolas)로 표시합니다.
- 공통 색·버튼·입력칸·표 스타일은 모두 `src/LibrarySupport.App/App.xaml`에 있습니다.

## 데모 모드 (DB 없이 실행)

```
dotnet run --project src/LibrarySupport.App -- --demo
```

메모리에 샘플 데이터(도서 12권, 회원 6명, 대여 5건)를 올려 실행합니다. 사이드바 아래에 "데모 데이터" 표시가 붙고, 종료하면 변경 내용은 사라집니다.

## DB 해석 (확인 필요)

기존 코드에 값의 의미가 정의돼 있지 않아 다음과 같이 해석했습니다. 실제 DB와 다르면 `LibrarySupport.Core/Models`의 상수만 바꾸면 됩니다.

- `Rental_Status`: 0 = 대여 중, 1 = 반납 (기존 기본값 0)
- `Rental_Return_Date`: 대여 중에는 반납 예정일, 반납 후에는 실제 반납일
- `Rental_Seq`: 대여 시 `MAX + 1`로 발급 (DB 시퀀스가 있으면 그쪽으로 바꾸는 것이 좋습니다)
- `User_WithDR`: 1 = 정상, 0 = 탈퇴 (기존 기본값 1)
- `User_Gender`: 0 = 미선택, 1 = 남, 2 = 여 (기존 콤보박스 순서)

## 오류 로그

처리되지 않은 오류는 `%LOCALAPPDATA%\LibrarySupport\error.log`에 남습니다.

## 구조

```
src/LibrarySupport.Core   모델, 리포지토리·대화상자 인터페이스, 뷰모델 (UI 의존 없음)
src/LibrarySupport.Data   Oracle 리포지토리 (Books / Users / Rentals), 데모용 메모리 저장소
src/LibrarySupport.App    WPF 창·페이지, DialogService / WindowService, 호스트 구성
tests/LibrarySupport.Tests 뷰모델 테스트
```

## DB 연결 설정

`appsettings.json`의 `ConnectionStrings:OracleDb`는 비워 두었습니다. 다음 중 하나로 넣으세요.

- `src/LibrarySupport.App/appsettings.Local.json` (git에서 제외됨)
- 환경 변수 `ConnectionStrings__OracleDb`

## 실행 / 테스트

```
dotnet run --project src/LibrarySupport.App
dotnet test --solution LibrarySupport.slnx
```

Visual Studio 2026 (또는 17.14 이상)에서 `LibrarySupport.slnx`를 열어도 됩니다.
