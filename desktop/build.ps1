param([switch]$Stage)
$ErrorActionPreference="Stop"
Push-Location -LiteralPath $PSScriptRoot
try {
New-Item -ItemType Directory -Path ../release,../checks/native -Force | Out-Null
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$exe = Join-Path (Resolve-Path ../release) '后悔牌碎纸机.exe'
if ($Stage) { $exe = Join-Path (Resolve-Path ../checks/native) 'next.exe' }
$opts=@("/nologo","/optimize+","/codepage:65001","/platform:anycpu","/win32icon:assets/brand.ico",
"/reference:$net\WPF\PresentationCore.dll","/reference:$net\WPF\PresentationFramework.dll","/reference:$net\WPF\WindowsBase.dll","/reference:$net\WPF\UIAutomationClient.dll","/reference:$net\WPF\UIAutomationTypes.dll","/reference:$net\System.Xaml.dll",
"/resource:assets/art.bin,art","/resource:assets/cut.wav,cut","/resource:assets/fire.wav,fire","/resource:assets/reverse.wav,reverse","Vault.cs","AppDrop.cs","AppMenuStyle.cs","TrayExit.cs","AppActions.cs","AppTarget.cs","AppArt.cs","Machine.cs","Expressions.cs","Settings.cs","SkinPicker.cs","Recycle.cs","App.cs")
& "$net\csc.exe" "/target:winexe" "/out:$exe" @opts
if($LASTEXITCODE){throw 'build failed'}
if(Test-Path 'Harness.cs'){
    & "$net\csc.exe" "/define:HARNESS" "/target:exe" "/out:../checks/native/verify.exe" @opts Harness.cs
    if($LASTEXITCODE){throw 'test build failed'}
}
} finally { Pop-Location }
