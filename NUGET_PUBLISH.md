# NuGet 패키지 공개 배포 지침

Windows 11 명령 프롬프트(CMD)에서 SDK 스타일 .NET 프로젝트를 패키징하고 **nuget.org에 공개**하는 절차입니다. 처음 배포할 때는 1절에서 소유자와 패키지 설정을 정합니다. 다음 버전부터는 프로젝트의 버전을 갱신하고 2절에서 시작합니다. 사내 전용 패키지는 해당 저장소의 피드 주소와 인증 절차를 사용해 주세요.

## 1. 처음 한 번 정할 내용

문서를 다른 저장소에 복사하면 아래 두 칸을 그 프로젝트 기준으로 작성해 주세요. 여러 패키지를 배포하는 저장소라면 패키지마다 한 줄을 둡니다.

| 패키지를 만들 프로젝트 파일 경로(저장소 루트 기준) | nuget.org 소유자(개인 또는 조직의 계정명) |
| --- | --- |
| `[프로젝트 경로 입력]` | `[소유자 계정명 입력]` |

**소유자부터 확인합니다.** 조직 패키지는 누가 로그인해 업로드하더라도 웹의 `Owner`에서 해당 조직을 선택해야 합니다. `Authors`는 갤러리에 표시할 작성자명입니다. 기존 패키지는 버전 페이지의 `Owners`를 확인해 표에 기록하고, 첫 배포에서 개인과 조직 중 어느 쪽인지 정해지지 않았다면 패키지를 만들기 전에 확인합니다.

**패키지 값은 프로젝트 설정에서 관리합니다.** 대상 프로젝트, `Directory.Build.props`, 기존 릴리스 워크플로를 확인하고 이미 버전을 정하는 곳이 있으면 그대로 사용합니다. `PackageVersion`이 지정돼 있으면 `Version`보다 우선합니다. [NuGet 패키징 속성](https://learn.microsoft.com/nuget/reference/msbuild-targets)

| 확인할 값 | 확인 기준 |
| --- | --- |
| ID와 버전 | `PackageId`는 사용자가 설치할 이름입니다. 처음에는 같은 ID의 기존 소유자를 확인하고, 후속 배포에는 아직 게시하지 않은 버전을 사용합니다. 미리보기는 `1.0.0-preview.1` 같은 형식을 사용합니다. |
| 작성자와 설명 | `Authors`와 `Description`에 공개할 값을 지정합니다. |
| 프레임워크와 의존성 | `TargetFramework` 또는 `TargetFrameworks`와 직접 의존성의 버전을 확인합니다. 중앙 패키지 관리를 쓰면 `Directory.Packages.props`도 확인합니다. |
| 라이선스와 저장소 | 프로젝트 라이선스에 맞는 `PackageLicenseExpression`(SPDX) 또는 패키지에 포함한 `PackageLicenseFile` 중 하나를 사용합니다. `RepositoryUrl`과 `PackageProjectUrl`에는 이 프로젝트의 주소를 넣습니다. |
| README | 설치 명령에 실제 패키지 ID를 사용합니다. `PackageReadmeFile`에 지정한 이름과 패키지 안의 경로가 일치해야 합니다. |

설정이 없는 프로젝트라면 아래 XML을 출발점으로 사용합니다. `[ ]` 안의 예시 항목을 실제 값으로 바꾸고, 공통 설정이나 CI가 지정하는 속성은 그곳에서 관리합니다. README가 프로젝트 파일의 **상위 폴더**에 있는 예시입니다. 같은 폴더에 있고 SDK가 이미 `None`으로 포함했다면 `<None Update="README.md" Pack="true" PackagePath="/" />`를 사용합니다. 라이선스 파일을 동봉할 때도 실제 위치에 맞춰 포함합니다. [NuGet 패키지에 README 포함하기](https://learn.microsoft.com/nuget/reference/msbuild-targets#packagereadmefile)

```xml
<PropertyGroup>
  <PackageId>[공개 패키지 ID]</PackageId>
  <Version>[배포 버전]</Version>
  <Authors>[공개 작성자명]</Authors>
  <Description>[패키지 기능 설명]</Description>
  <PackageLicenseExpression>[프로젝트의 SPDX 라이선스 식별자]</PackageLicenseExpression>
  <RepositoryUrl>[소스 저장소 URL]</RepositoryUrl>
  <PackageReadmeFile>README.md</PackageReadmeFile>
</PropertyGroup>
<ItemGroup>
  <None Include="..\README.md" Pack="true" PackagePath="/" />
</ItemGroup>
```

## 2. 이번 버전 패키지 만들기

저장소 루트에서 CMD를 엽니다. 다음 첫 줄의 예시 경로만 1절 표의 값으로 바꿉니다. `dotnet --version`으로 저장소의 `global.json`과 대상 프레임워크에 맞는 SDK가 선택됐는지 확인합니다.

```bat
set "NUGET_PROJECT=src\MyLibrary\MyLibrary.csproj"
dotnet --version
```

ID나 버전을 공통 설정에서 가져온다면 다음 명령으로 Release 구성의 값을 빌드 없이 확인할 수 있습니다(MSBuild 17.8 이상). CI나 빌드 중에 버전을 계산하는 프로젝트는 기존 릴리스 절차로 패키지를 만들고, 3절에서 최종 버전을 확인합니다. [MSBuild 속성 조회](https://learn.microsoft.com/visualstudio/msbuild/evaluate-items-and-properties)

```bat
dotnet msbuild "%NUGET_PROJECT%" -nologo -p:Configuration=Release -getProperty:IsPackable,PackageId,PackageVersion,Authors,TargetFramework,TargetFrameworks
```

nuget.org의 해당 버전 페이지와 로그인 계정의 패키지 관리 화면에서 **같은 ID·버전**의 게시 상태를 먼저 확인합니다. 이미 공개됐다면 기존 URL을 사용하고, 검증 중이면 5절에서 상태를 확인합니다. 새 버전을 배포할 때는 다음 명령을 실행합니다.

```bat
dotnet pack "%NUGET_PROJECT%" -c Release
```

`pack`은 필요한 복원과 빌드를 함께 수행합니다. CI가 이번 릴리스의 `.nupkg`를 이미 만들었다면 그 파일로 3절부터 진행합니다. 복원이나 빌드가 실패했다면 오류를 해결한 뒤 패키징합니다.

## 3. 게시할 파일 한 개 확인하기

`pack` 성공 메시지에서 **이번에 생성된 기본 `.nupkg`의 전체 경로**를 복사합니다. 아래 명령을 한 줄씩 실행하고 두 번째 줄에서 경로를 따옴표 없이 붙여넣습니다. 이 CMD 창에서 `NUPKG`를 게시까지 재사용합니다. `.snupkg`와 `.symbols.nupkg`는 심볼 파일입니다.

```bat
set "NUPKG="
set /p "NUPKG=.nupkg 전체 경로 입력: "
tar -tf "%NUPKG%"
tar -xOf "%NUPKG%" "*.nuspec"
```

- 매니페스트(`.nuspec`)에서 **ID, 버전, 작성자, 라이선스, 프레임워크별 의존성**을 릴리스 의도와 대조합니다. 이후 검색과 설치에는 여기서 확인한 ID와 버전을 사용합니다.
- 일반 라이브러리는 지원하는 각 프레임워크의 `lib/` 또는 `ref/` 자산을 확인합니다. 분석기·도구·빌드 전용 패키지는 각각 `analyzers/`, `tools/`, `build/` 등 해당 유형의 파일을 확인합니다. 목록에서 README와 동봉할 라이선스 파일도 확인합니다.

## 4. 한 가지 방법으로 게시하기

**로그인된 브라우저에서 게시** — 첫 배포나 수동 릴리스에 간단하며 API 키가 필요 없습니다. 업로드 화면에서 3절의 파일을 선택하고 `Verify`에 나온 ID·버전과 README 미리보기를 확인합니다. `Owner`를 1절의 계정에 맞추고, 공개 검색이 목적이면 `List package in search results`를 선택한 뒤 `Submit`을 한 번 누릅니다. [nuget.org 업로드 화면](https://www.nuget.org/packages/manage/upload)

**CLI 또는 CI에서 게시** — 키를 발급할 때 1절의 소유자와 정확한 패키지 ID로 범위를 제한합니다. 최초 등록에는 새 패키지 생성 권한이, 후속 배포에는 기존 패키지의 새 버전 게시 권한이 필요합니다. 비밀 저장소에서 현재 프로세스의 `NUGET_API_KEY` 환경 변수로 키를 주입합니다. 키 원문은 문서·명령 기록·로그에 남기지 않습니다. [API 키 권한 설정](https://learn.microsoft.com/nuget/nuget-org/scoped-api-keys)

NuGet 7.6 이상(.NET SDK 10.0.300부터)은 환경 변수의 키를 직접 읽습니다. 구버전 CLI에서는 아래 명령 끝에 `--api-key "%NUGET_API_KEY%"`를 추가합니다. GitHub Actions에서 반복 배포한다면 nuget.org의 Trusted Publishing으로 워크플로 실행 시 단기 키를 발급받을 수 있습니다. [CLI 게시 방법](https://learn.microsoft.com/nuget/nuget-org/publish-a-package#use-the-dotnet-cli) · [Trusted Publishing 설정](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)

```bat
dotnet nuget push "%NUPKG%" --source "https://api.nuget.org/v3/index.json"
```

### GitHub Actions에서 수동으로 배포

저장소의 [수동 배포 워크플로](.github/workflows/publish-nuget.yml)는 `workflow_dispatch`로 시작합니다. 실행자가 **Run workflow**를 누르면 선택한 브랜치의 프로젝트로 Release 패키지를 만들고, 기본 `.nupkg`가 하나인지 확인한 뒤 nuget.org에 게시합니다.

**최초 설정**

1. 워크플로 파일과 패키지 설정을 GitHub 저장소의 기본 브랜치에 반영합니다. 다른 프로젝트에 복사할 때는 워크플로도 같은 위치에 복사하고, YAML의 `NUGET_PROJECT`와 `dotnet-version`을 대상 프로젝트에 맞춥니다.
2. GitHub 저장소의 **Settings → Environments**에서 `nuget` 환경을 만듭니다. 이 환경의 **Environment variables**에 `NUGET_USER`를 추가하고, 값으로 **다음 단계에서 정책을 만드는 개인의 nuget.org 프로필 이름**을 입력합니다. 조직 패키지의 소유자는 다음 단계에서 별도로 지정합니다.
3. 해당 개인 계정으로 nuget.org에 로그인해 **Trusted Publishing**에서 GitHub 정책을 추가합니다. **Package owner**에는 1절에서 정한 소유자, **Repository Owner**와 **Repository**에는 GitHub 저장소 주소의 소유자명과 저장소명을 입력합니다. **Workflow File**에는 파일명만 `publish-nuget.yml`, **Environment**에는 `nuget`을 입력합니다. 이 정책을 이용해 실행 때마다 단기 게시 키를 발급받습니다. [NuGet Trusted Publishing 설정](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)

**버전을 배포할 때**

1. 프로젝트의 새 패키지 버전과 배포할 변경 사항을 GitHub의 대상 브랜치에 반영합니다. 이미 게시한 ID·버전을 다시 실행하면 NuGet이 중복 오류를 반환합니다.
2. 저장소 쓰기 권한이 있는 계정으로 **Actions → NuGet 수동 배포 → Run workflow**를 열고 대상 브랜치를 선택해 실행합니다. 버전은 해당 브랜치의 프로젝트 설정을 따릅니다. [GitHub 수동 실행 안내](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
3. **nuget.org에 게시** 단계가 성공하면 업로드가 접수된 것입니다. 다운로드와 검색 반영은 5절에서 확인합니다.

## 5. 접수·다운로드·검색 확인하기

| 확인할 상태 | 확인 방법 |
| --- | --- |
| 업로드 접수 | 웹 성공 메시지 또는 CLI의 푸시 성공 응답을 확인합니다. 버전 페이지의 `Validating`은 NuGet 서버가 검사 중이라는 뜻입니다. 이 페이지의 `Owners`도 확인합니다. |
| 정확한 버전 다운로드 | 버전 페이지(`https://www.nuget.org/packages/패키지ID/버전`)에서 **Download package**로 해당 파일을 받을 수 있는지 확인합니다. |
| 공개 검색 반영 | nuget.org 검색창에 `packageid:패키지ID`를 입력합니다. 이번 버전이 검색되고 버전 페이지에서 색인 대기 안내가 사라졌는지 확인합니다. 미리보기 버전은 **Include prerelease**를 켭니다. |

다운로드가 먼저 열리고 검색 색인이 뒤따를 수 있습니다. 접수된 버전은 같은 버전 페이지를 간격을 두고 확인합니다. 자동화에서는 NuGet 서비스 인덱스의 `SearchQueryService`에 정확한 ID로 질의하고, 그 ID의 `versions` 배열에 이번 버전이 들어왔는지 확인합니다. 검색 요청에 `semVerLevel=2.0.0`을 지정하고 미리보기 버전이면 `prerelease=true`도 추가합니다. [NuGet 검색 API](https://learn.microsoft.com/nuget/api/search-query-service-resource)

공개 후에는 **패키지 ID·버전·소유자·버전 페이지 URL**을 해당 프로젝트의 릴리스 기록에 남깁니다. 소비자 설치까지 확인할 때는 호환되는 별도 프로젝트에서 아래 예시의 ID와 버전을 실제 값으로 바꿉니다. [NuGet 게시 후 검증과 색인](https://learn.microsoft.com/nuget/nuget-org/publish-a-package)

```bat
dotnet add package MyLibrary --version 1.2.3 --source "https://api.nuget.org/v3/index.json"
```

### 문제가 생겼을 때

| 상황 | 다음 조치 |
| --- | --- |
| `401` / `403` 또는 원하는 조직이 선택지에 없음 | 로그인 계정의 조직 소속·게시 권한을 확인합니다. CLI라면 키의 소유자, 만료일, ID 범위와 새 패키지 생성 권한도 확인합니다. |
| `409 Conflict` 또는 제출 도중 연결 끊김 | 소유자 관리 화면에서 같은 ID·버전의 접수 여부를 확인합니다. 접수됐다면 5절로 이동합니다. 이미 게시한 파일을 수정할 때는 새 버전을 만듭니다. |
| 접수 직후 다운로드 `404` 또는 검색 결과 없음 | 버전 페이지의 검증 상태를 확인합니다. 서버가 검증 실패를 표시하면 해당 오류를 해결하고, 검증·색인 중이면 기존 업로드를 기다립니다. |
| 복원 중 `NU1102` | 오류에 나온 의존성 버전을 구성된 패키지 소스에서 제공하는지 확인합니다. 의존성을 변경할 때는 지원 프레임워크와 호환성도 확인합니다. |
