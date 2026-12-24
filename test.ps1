# Uji mesin hapus pada folder palsu. Tidak menyentuh data asli.
$ErrorActionPreference = 'Stop'
$box = Join-Path $env:TEMP ("bersihdisk-test-" + [guid]::NewGuid().ToString('N'))
$code = Get-Content -Raw "$PSScriptRoot\src\Cleaner.cs"
$head = '[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]'
Add-Type -TypeDefinition $code.Replace('namespace BersihDisk', "$head`nnamespace BersihDisk")

$fail = 0
function Check($name, $ok) { if ($ok) { "OK    $name" } else { "GAGAL $name"; $script:fail++ } }
function New-File($p) { New-Item -ItemType Directory -Force (Split-Path $p) | Out-Null; [IO.File]::WriteAllText($p, 'isi') }
function New-Target($path, $days) { New-Object BersihDisk.Target('uji', '', $path, $true, $days) }

$root = "$box\Temp"
$old = (Get-Date).AddDays(-10)
New-File "$box\luar\penting.txt"
foreach ($f in 'lama\a.txt', 'lama\readonly.txt', 'campur\baru.txt', 'claude\sesi.txt', 'kunci\dipakai.txt') { New-File "$root\$f" }
$deep = "\\?\$root\lama"
foreach ($i in 1..6) { $deep += '\' + ('x' * 60) }
[IO.Directory]::CreateDirectory($deep) | Out-Null
[IO.File]::WriteAllText("$deep\dalam.txt", 'isi')

# mundurkan waktu semuanya, kecuali campur\baru.txt
foreach ($f in 'lama\a.txt', 'lama\readonly.txt', 'claude\sesi.txt', 'kunci\dipakai.txt') { [IO.File]::SetLastWriteTime("$root\$f", $old) }
[IO.File]::SetLastWriteTime("$deep\dalam.txt", $old)
$p = $deep
foreach ($i in 1..6) { [IO.Directory]::SetLastWriteTime($p, $old); $p = $p.Substring(0, $p.LastIndexOf('\')) }
foreach ($d in 'lama', 'claude', 'kunci', 'campur') { [IO.Directory]::SetLastWriteTime("$root\$d", $old) }
(Get-Item "$root\lama\readonly.txt").IsReadOnly = $true
$lock = [IO.File]::Open("$root\kunci\dipakai.txt", 'Open', 'Read', 'None')

# 1. saringan umur
[BersihDisk.Cleaner]::Run((New-Target $root 2), $false) | Out-Null
Check 'pindai tidak menghapus' (Test-Path "$root\lama\a.txt")
$r = [BersihDisk.Cleaner]::Run((New-Target $root 2), $true)
Check 'folder lama terhapus (path panjang + read-only)' (-not (Test-Path "$root\lama"))
Check 'folder berisi file baru dibiarkan' (Test-Path "$root\campur\baru.txt")
Check 'folder claude dibiarkan' (Test-Path "$root\claude\sesi.txt")
Check 'file terkunci dilewati dan dihitung' ((Test-Path "$root\kunci\dipakai.txt") -and $r.Skipped -ge 1)
$lock.Close()

# 2. junction tidak ditelusuri
New-File "$box\cache\sub\b.txt"
cmd /c mklink /J "$box\cache\sub\link" "$box\luar" | Out-Null
$s = [BersihDisk.Cleaner]::Run((New-Target "$box\cache" 0), $false)
Check 'ukuran tidak menghitung isi junction' ($s.Bytes -eq 3)
[BersihDisk.Cleaner]::Run((New-Target "$box\cache" 0), $true) | Out-Null
Check 'isi cache terhapus, folder induk tetap' ((Test-Path "$box\cache") -and -not (Get-ChildItem "$box\cache" -Force))
Check 'file di balik junction SELAMAT' (Test-Path "$box\luar\penting.txt")

# 3. target yang berupa junction dan target yang tidak ada
cmd /c mklink /J "$box\pindahan" "$box\luar" | Out-Null
[BersihDisk.Cleaner]::Run((New-Target "$box\pindahan" 0), $true) | Out-Null
Check 'target junction tidak disentuh' (Test-Path "$box\luar\penting.txt")
$n = [BersihDisk.Cleaner]::Run((New-Target "$box\tidak-ada" 0), $true)
Check 'target tidak ada aman' ($n.Bytes -eq 0)

[IO.Directory]::Delete("$box\pindahan")
[IO.Directory]::Delete("\\?\$box", $true)
if ($fail) { "$fail uji gagal"; exit 1 } else { "Semua uji lolos"; exit 0 }
