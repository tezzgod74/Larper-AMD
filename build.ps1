<#
.SYNOPSIS
    Builds LarperAMD.exe and optionally packages a portable LarperAMD.zip.
.EXAMPLE
    .\build.ps1
    .\build.ps1 -RuntimeDir "C:\path\to\bin" -Zip
#>
param(
    [string]$RuntimeDir = '',
    [switch]$Zip
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$distDir = Join-Path $root 'dist\Larper AMD'
$distBin = Join-Path $distDir 'bin'
New-Item -ItemType Directory -Path $distBin -Force | Out-Null

$src = Join-Path $root 'src\LarperAMD.cs'
$outExe = Join-Path $distDir 'LarperAMD.exe'

Write-Host "Compiling LarperAMD.exe..."
& $csc /nologo /target:winexe /optimize+ /out:$outExe /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll $src
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

Copy-Item (Join-Path $root 'README.txt') (Join-Path $distDir 'README.txt') -Force
Copy-Item (Join-Path $root 'larper.env.example') (Join-Path $distDir 'larper.env.example') -Force

if ($RuntimeDir) {
    $rtExe = Join-Path $RuntimeDir 'larper-runtime.exe'
    if (-not (Test-Path $rtExe)) { $rtExe = Join-Path $RuntimeDir 'larp.exe' }
    if (Test-Path $rtExe) {
        Copy-Item $rtExe (Join-Path $distBin 'larper-runtime.exe') -Force
    } else {
        Write-Warning "Runtime executable not found in $RuntimeDir"
    }

    foreach ($f in @('SDL3.dll', 'msvcp140.dll', 'vcruntime140.dll', 'vcruntime140_1.dll')) {
        $srcFile = Join-Path $RuntimeDir $f
        if (Test-Path $srcFile) {
            Copy-Item $srcFile (Join-Path $distBin $f) -Force
        }
    }

    foreach ($d in @('D3D12', 'shader-replace', 'fsr')) {
        $srcSub = Join-Path $RuntimeDir $d
        if (Test-Path $srcSub) {
            $dstSub = Join-Path $distBin $d
            if (Test-Path $dstSub) { Remove-Item $dstSub -Recurse -Force }
            Copy-Item $srcSub $dstSub -Recurse -Force
        }
    }

    $bindingsSrc = Join-Path $RuntimeDir 'bindings.ini'
    if (Test-Path $bindingsSrc) {
        Copy-Item $bindingsSrc (Join-Path $distDir 'bindings.ini') -Force
    }
}

Write-Host "Built: $outExe"

if ($Zip) {
    $zipPath = Join-Path $root 'dist\LarperAMD.zip'
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path $distDir -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host "Packaged: $zipPath"
}
