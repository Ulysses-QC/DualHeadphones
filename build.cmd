@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework C# compiler not found.
  popd
  exit /b 1
)
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /out:AudioSwitch.exe AudioSwitch.cs
set "RC=%ERRORLEVEL%"
popd
exit /b %RC%
