@echo off
setlocal
pushd "%~dp0"
if exist "Windows\build-ok.txt" if exist "Windows\Ngo13.exe" if exist "Windows\Ngo13_Data\globalgamemanagers" goto play
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe"
if not exist "%EDITOR%" goto missing
echo Dang dung Ngo 13 lan dau. Vui long giu cua so nay mo.
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%CD%\Unity" -buildTarget Win64 -executeMethod Ngo13Release.Build -logFile "%CD%\Build.log"
if errorlevel 1 goto failed
if not exist "Windows\Ngo13.exe" goto failed
:play
start "" /d "%CD%\Windows" "%CD%\Windows\Ngo13.exe" -screen-fullscreen 0 -screen-width 1280 -screen-height 720
popd
exit /b 0
:missing
echo Can Unity Editor 6000.6.7f1 va Windows Build Support.
goto stop
:failed
echo Chua tao duoc ban Windows. Xem Build.log trong thu muc nay.
echo Neu bao license, mo Unity Hub, dang nhap va kiem tra Settings / Licenses.
:stop
pause
popd
exit /b 1

