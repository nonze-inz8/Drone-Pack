param([string]$Out = "NONZE_DRONE_pack.dll")

$ErrorActionPreference = 'Stop'
$w    = 'C:\Users\MSI\Desktop\no-skills\AtlasShahed_work'
$game = 'D:\Steam\steamapps\common\Nuclear Option'
$m    = "$game\NuclearOption_Data\Managed"
$b    = "$game\BepInEx\core"
$csc  = (Get-ChildItem 'C:\Program Files\dotnet\sdk\8.0.427\Roslyn\bincore\csc.dll').FullName

$refs = @()
Get-ChildItem $m -Filter *.dll | Where-Object { $_.Name -ne '0Harmony20.dll' } | ForEach-Object { $refs += "-r:$($_.FullName)" }
Get-ChildItem $b -Filter *.dll | Where-Object { $_.Name -ne '0Harmony20.dll' } | ForEach-Object { $refs += "-r:$($_.FullName)" }

$src = Get-ChildItem "$w\src\*.cs" | ForEach-Object { $_.FullName }
$res = @("-resource:$w\res\shahed.bin.gz,AtlasShahed.shahed.bin.gz")

$outPath = Join-Path $w $Out
$args = @($csc, '-nologo', '-nostdlib', '-noconfig', '-target:library', '-langversion:latest',
          '-optimize+', '-deterministic',
          '-nowarn:CS0618,CS0649,CS0169,CS0414,CS1701,CS0162,CS0219,CS0067',
          "-out:$outPath") + $refs + $src + $res

& dotnet $args
if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED ($LASTEXITCODE)"; exit $LASTEXITCODE }
Write-Host ("BUILD OK: {0} ({1} bytes)" -f $outPath, (Get-Item $outPath).Length)
