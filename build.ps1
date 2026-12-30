Push-Location $PSScriptRoot
$f='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$f\csc.exe" /nologo /target:winexe /win32icon:app.ico /resource:Main.xaml,Main.xaml /out:拾声AI.exe  /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:"$f\WPF\PresentationCore.dll" /r:"$f\WPF\PresentationFramework.dll" /r:"$f\WPF\WindowsBase.dll" /r:System.Xaml.dll Studio.cs Editor.cs Review.cs Services.cs
if($LASTEXITCODE -ne 0){throw "Compile failed"}
Pop-Location

