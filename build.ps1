<#
.SYNOPSIS
    Builds LarperAMD.exe and optionally packages a portable LarperAMD.zip.
.DESCRIPTION
    With -RuntimeDir, the runtime and its files are copied into the package.
    The shader replacements (bin\shader-replace) come from -ShaderReplaceDir
    when given, else from the build's own output: the nearest folder above
    -RuntimeDir that holds target\shader-replace (the runtime's build.rs
    compiles them there, whatever CARGO_TARGET_DIR is), else from
    -RuntimeDir\shader-replace. The package's old copy is always replaced;
    the build stops if no compiled replacements are found or if a source
    in <repo>\shaders\replace is newer than its compiled output.
.EXAMPLE
    .\build.ps1
    .\build.ps1 -RuntimeDir "C:\path\to\bin" -Zip
    .\build.ps1 -RuntimeDir "C:\path\to\bin" -ShaderReplaceDir "C:\path\to\shader-replace" -Zip
#>
param(
    [string]$RuntimeDir = '',
    [string]$ShaderReplaceDir = '',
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
    # Shader replacements: the build's current output, never a stale copy.
    # Checked before anything is copied, so a refused build leaves the package as it was.
    $replaceSrc = $null
    $repoRoot = $null
    if ($ShaderReplaceDir) {
        if (-not (Test-Path $ShaderReplaceDir -PathType Container)) {
            throw "Shader replacement folder not found: $ShaderReplaceDir"
        }
        $replaceSrc = (Resolve-Path $ShaderReplaceDir).Path
    } else {
        $dir = (Resolve-Path $RuntimeDir).Path
        while ($dir) {
            $candidate = Join-Path $dir 'target\shader-replace'
            if (Test-Path $candidate -PathType Container) {
                $replaceSrc = $candidate
                $repoRoot = $dir
                break
            }
            $dir = Split-Path $dir -Parent
        }
        if (-not $replaceSrc) {
            $candidate = Join-Path $RuntimeDir 'shader-replace'
            if (Test-Path $candidate -PathType Container) { $replaceSrc = $candidate }
        }
    }
    if (-not $replaceSrc) {
        throw "No compiled shader replacements found (looked for target\shader-replace above $RuntimeDir, and $RuntimeDir\shader-replace). Build the runtime, or pass -ShaderReplaceDir."
    }
    $compiled = @(Get-ChildItem $replaceSrc -Recurse -File -Filter '*.dxil')
    if ($compiled.Count -eq 0) {
        throw "No .dxil files in $replaceSrc"
    }
    if ($repoRoot) {
        $sources = Join-Path $repoRoot 'shaders\replace'
        if (Test-Path $sources) {
            $newestSource = Get-ChildItem $sources -Recurse -File | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
            $newestOutput = $compiled | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
            if ($newestSource -and $newestSource.LastWriteTimeUtc -gt $newestOutput.LastWriteTimeUtc) {
                throw "Shader replacements are stale: $($newestSource.Name) is newer than every compiled file in $replaceSrc. Build the runtime again first."
            }
        }
    }
    $rtExe = Join-Path $RuntimeDir 'larper-runtime.exe'
    if (-not (Test-Path $rtExe)) { $rtExe = Join-Path $RuntimeDir 'larp.exe' }
    if (-not (Test-Path $rtExe)) { $rtExe = Join-Path $RuntimeDir 'vodka.exe' }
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

    $dstReplace = Join-Path $distBin 'shader-replace'
    if (Test-Path $dstReplace) { Remove-Item $dstReplace -Recurse -Force }
    Copy-Item $replaceSrc $dstReplace -Recurse -Force
    $copied = @(Get-ChildItem $dstReplace -Recurse -File)
    Write-Host ("Shader replacements: {0} files ({1} compiled) from {2}" -f $copied.Count, $compiled.Count, $replaceSrc)

    foreach ($d in @('D3D12', 'fsr')) {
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
