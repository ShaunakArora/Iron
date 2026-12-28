@echo off
setlocal
cd /d "%~dp0IronveilServer"
where py >nul 2>&1
if errorlevel 1 (set "PYTHON=python") else (set "PYTHON=py -3")
if not exist .venv\Scripts\python.exe %PYTHON% -m venv .venv
if not exist .venv\Scripts\python.exe goto failed
.venv\Scripts\python.exe -c "import aiohttp" >nul 2>&1
if errorlevel 1 .venv\Scripts\python.exe -m pip install -r requirements.txt
if errorlevel 1 goto failed
.venv\Scripts\python.exe edge_server.py %*
pause
exit /b
:failed
echo Setup failed. Install Python 3.12 with pip and the Windows launcher, then check your connection.
pause
exit /b 1
