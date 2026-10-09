@echo off
rem ビルドクエスト を起動する。dist が無ければ発行してから起動する。
chcp 65001 >nul
pushd "%~dp0"
if not exist "dist\BuildQuest.exe" (
  echo dist が無いので発行します...
  dotnet publish src\BuildQuest.App -c Release -o dist -nologo -v:q || pause
)
start "" "dist\BuildQuest.exe"
popd
