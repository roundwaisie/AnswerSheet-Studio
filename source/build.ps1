$d="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
Set-Location $PSScriptRoot
$w="C:\Windows\System32\WinMetadata"
& "$d\csc.exe" /nologo /codepage:65001 /target:winexe /out:..\答题卡工坊-v2.1.exe /utf8output /r:System.Runtime.dll /r:System.Threading.Tasks.dll /r:$w\Windows.Data.winmd /r:$w\Windows.Foundation.winmd /r:$w\Windows.Storage.winmd /r:System.Runtime.WindowsRuntime.dll /win32icon:Card.ico /resource:sample.txt /resource:layout.xml /resource:heading.xml /resource:settings.xml /resource:footer.xml /resource:head.xml /resource:repeat.xml /resource:score.xml /resource:styles.xml /resource:theme1.xml /resource:notes.txt /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll *.cs
