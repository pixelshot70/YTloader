@echo off
chcp 65001 >nul
echo Компиляция YTloader...

set csc="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if exist %csc% (
    %csc% /nologo /target:winexe /out:YTloader.exe /win32icon:icon.ico Script.cs
    if %errorlevel% equ 0 (
        echo Успешно! Запускаю программу...
        start YTloader.exe
    ) else (
        echo Ошибка компиляции! Проверьте код.
        pause
    )
) else (
    echo Не найден компилятор C#! Убедитесь, что установлен .NET Framework.
    pause
)