@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist "%~dp0DrunkGodTrainer.exe" (
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0构建.ps1"
  if errorlevel 1 (
    echo 构建失败，请查看上方原因。
    pause
    exit /b 1
  )
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0安装.ps1"
if errorlevel 1 (
  echo 安装失败，请查看上方原因。
  pause
  exit /b 1
)
start "" "%~dp0DrunkGodTrainer.exe"
