@echo off
rem Uses the C# compiler that ships with Windows, nothing to install. "build test" builds Test.exe instead.
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set REFS=/r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.Security.dll
set RES=/res:res\X360.Properties.Resources.resources,X360.Properties.Resources.resources /res:..\AvatarGallery\placeholder.png,placeholder.png
set CODE=/recurse:core\*.cs /recurse:engine\*.cs ..\AvatarGallery\Library.cs ..\AvatarGallery\Package.cs
rem The engine folder is decompiled code; its style warnings are switched off.
set OPT=/nologo /platform:x64 /unsafe /nowarn:0162,0168,0219,0649,0169,0414,0108,0675,0660,0661
if "%1"=="test" (
  "%FW%\csc.exe" %OPT% /out:Test.exe %RES% %REFS% Test.cs %CODE%
  exit /b
)
"%FW%\csc.exe" %OPT% /optimize /define:BETTER360 /target:winexe /main:Better360.Program /win32icon:res\app.ico /win32manifest:..\AvatarGallery\app.manifest /out:Better360.exe %RES% /res:ui\Theme.xaml,Theme.xaml /res:..\AvatarGallery\Window.xaml,Window.xaml %REFS% /recurse:ui\*.cs ..\AvatarGallery\App.cs ..\AvatarGallery\FolderPicker.cs %CODE%
