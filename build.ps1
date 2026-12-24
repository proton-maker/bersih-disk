$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
& $csc /nologo /target:winexe /codepage:65001 /optimize+ "/out:$PSScriptRoot\dist\BersihDisk.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$PSScriptRoot\src\Cleaner.cs" "$PSScriptRoot\src\Program.cs"
if ($LASTEXITCODE) { throw "Build gagal" }
"Jadi: $PSScriptRoot\dist\BersihDisk.exe"
