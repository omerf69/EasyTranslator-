@echo off

:: Zaten çalışıyorsa tekrar açma
tasklist /FI "IMAGENAME eq EasyTranslator.exe" 2>NUL | find /I /N "EasyTranslator.exe" >NUL
if "%ERRORLEVEL%"=="0" (
    echo EasyTranslator zaten calisıyor!
    timeout /t 2 /nobreak >nul
    exit
)

:: Derlenmiş exe'yi direkt çalıştır (dotnet run kullanmıyoruz - çok yavaş)
start "" "%~dp0publish\EasyTranslator.exe"

exit
