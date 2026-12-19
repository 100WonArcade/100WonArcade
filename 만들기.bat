@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo.
echo  ==== 100 Won Arcade 만들기 (build) ====
echo.
where dotnet >nul 2>nul
if errorlevel 1 goto install
dotnet --list-sdks | findstr /r "^[89]\. ^1[0-9]\." >nul
if errorlevel 1 goto install

echo  [1/2] 프로그램을 만드는 중입니다. 처음에는 몇 분 걸려요...
dotnet publish "HundredWonArcade\HundredWonArcade.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "dist"
if errorlevel 1 goto fail

if exist "dist\100WonArcade.exe" del "dist\100WonArcade.exe"
ren "dist\HundredWonArcade.exe" "100WonArcade.exe"
echo.
echo  [2/2] 완성! dist 폴더의 100WonArcade.exe 를 실행하세요.
echo        (mame.exe 가 있는 폴더에 넣어 두면 마메를 자동으로 찾아요)
start "" explorer "dist"
pause
exit /b 0

:install
echo  .NET SDK 가 없어서 먼저 설치합니다. (무료, Microsoft 공식 / free, official)
winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
echo.
echo  설치가 끝났으면 이 창을 닫고, 만들기.bat 을 다시 실행해 주세요.
echo  If winget is missing, install ".NET 8 SDK" from https://dotnet.microsoft.com/download
pause
exit /b 0

:fail
echo.
echo  만들기에 실패했어요. 위의 빨간 오류 글자를 복사해서 Claude 에게 보내 주세요.
pause
exit /b 1
