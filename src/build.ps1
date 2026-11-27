$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$shared = Join-Path $PSScriptRoot 'Bridge.cs'
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$project\storysave-cli.exe" /r:System.Web.Extensions.dll $shared (Join-Path $PSScriptRoot 'Console.cs')
if ($LASTEXITCODE) { throw 'CLI build failed' }
& $compiler /nologo /optimize+ /platform:x64 /target:winexe "/out:$project\StorySave.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll $shared (Join-Path $PSScriptRoot 'Editor.cs')
if ($LASTEXITCODE) { throw 'GUI build failed' }

