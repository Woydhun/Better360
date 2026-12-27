@echo off
rem Uses the C# compiler that ships with Windows, nothing to install. "build test" also builds Test.exe.
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set REFS=/r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll
if "%1"=="test" (
  "%FW%\csc.exe" /nologo /platform:x64 /out:Test.exe /res:placeholder.png,placeholder.png %REFS% Test.cs Package.cs Library.cs
  exit /b
)
"%FW%\csc.exe" /nologo /platform:x64 /optimize /target:winexe /win32icon:app.ico /win32manifest:app.manifest /out:AvatarGallery.exe /res:placeholder.png,placeholder.png /res:Window.xaml,Window.xaml %REFS% App.cs FolderPicker.cs Package.cs Library.cs
