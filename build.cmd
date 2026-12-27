@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework C# compiler not found.
  goto fail
)
"%CSC%" /nologo /codepage:65001 /optimize+ /out:MakeIcon.exe MakeIcon.cs || goto fail
.\MakeIcon.exe || goto fail
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:DualHeadphones.ico /out:AudioSwitch.exe AudioSwitch.cs || goto fail
echo DualHeadphones is ready. Run AudioSwitch.exe to choose your outputs.
popd
exit /b 0
:fail
popd
exit /b 1
