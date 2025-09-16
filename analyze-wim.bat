@echo off
echo ========================================
echo     WIM GetInfo - WIM Analyzer
echo ========================================
echo.

if "%~1"=="" (
    echo Usage: analyze-wim.bat ^<wim_path^> ^<image_index^>
    echo Example: analyze-wim.bat "C:\Windows\install.wim" 1
    echo.
    pause
    goto :end
)

if "%~2"=="" (
    echo Error: Please provide the image index
    echo Usage: analyze-wim.bat ^<wim_path^> ^<image_index^>
    echo Example: analyze-wim.bat "C:\Windows\install.wim" 1
    echo.
    pause
    goto :end
)

echo Analysis in progress...
echo.

"%~dp0bin\publish\WimGetInfo.exe" "%~1" %2

echo.
echo ========================================
echo Analysis complete
echo ========================================
pause

:end
