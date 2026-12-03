@echo off
setlocal
cd /d "%~dp0"
if not defined VCPKG_ROOT set "VCPKG_ROOT=%VCPKG_INSTALLATION_ROOT%"
if not defined VCPKG_ROOT set "VCPKG_ROOT=C:\vcpkg"
set "PACKAGE_DIR=%CD%\Native\vcpkg_installed"
set "BUILD_DIR=%CD%\Native\build"
if not exist "%VCPKG_ROOT%\vcpkg.exe" (
    echo Set VCPKG_ROOT to your vcpkg installation.
    exit /b 1
)

"%VCPKG_ROOT%\vcpkg.exe" install "rmlui[svg]:x64-windows-static" "--x-install-root=%PACKAGE_DIR%" "--x-buildtrees-root=%BUILD_DIR%/vcpkg-buildtrees" "--x-packages-root=%BUILD_DIR%/vcpkg-packages" "--downloads-root=%BUILD_DIR%/downloads" || exit /b 1
cmake -S Native -B "%BUILD_DIR%/rmlui-6.3" -A x64 "-DCMAKE_TOOLCHAIN_FILE=%VCPKG_ROOT%/scripts/buildsystems/vcpkg.cmake" "-DVCPKG_INSTALLED_DIR=%PACKAGE_DIR%" -DVCPKG_TARGET_TRIPLET=x64-windows-static || exit /b 1
cmake --build "%BUILD_DIR%/rmlui-6.3" --config Release --parallel || exit /b 1
copy /y "%BUILD_DIR%\rmlui-6.3\Release\RmlUiWrapper.dll" "%BUILD_DIR%\" >nul || exit /b 1

if not "%~1"=="" (
    if not exist "%~1" mkdir "%~1" || exit /b 1
    copy /y "%BUILD_DIR%\RmlUiWrapper.dll" "%~1\" >nul || exit /b 1
)
