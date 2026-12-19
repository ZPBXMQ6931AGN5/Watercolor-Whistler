@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (
  echo Microsoft .NET Framework compiler not found.
  popd
  exit /b 1
)
"%FX%\csc.exe" /nologo /target:winexe /codepage:65001 /optimize+ /platform:anycpu /out:"..\WhistlerStart.exe" /win32manifest:WhistlerStart.manifest /win32icon:Whistler.ico /resource:StartButton.bmp,StartButton.bmp /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:"%FX%\WPF\WindowsBase.dll" /r:"%FX%\WPF\UIAutomationClient.dll" /r:"%FX%\WPF\UIAutomationTypes.dll" ButtonArt.cs ThemeScope.cs ShellButton.cs WhistlerStart.cs
set "STATUS=%errorlevel%"
popd
exit /b %STATUS%
