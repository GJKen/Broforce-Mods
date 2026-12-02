@echo off
setlocal
if exist "%~dp0start-dual-workshop.local.cmd" call "%~dp0start-dual-workshop.local.cmd"
node "%~dp0scripts\start-dual-workshop.js" %*
exit /b %errorlevel%
