param([string]$OutputFolder='dist')
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$buildDirectory = Join-Path $projectRoot 'build'
$outputDirectory = Join-Path $projectRoot $OutputFolder
New-Item -ItemType Directory -Path $buildDirectory,$outputDirectory -Force | Out-Null
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
$testFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'tests') -Filter '*.cs' | ForEach-Object FullName)
$references = @('/reference:System.dll','/reference:System.Core.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.ServiceProcess.dll','/reference:System.Management.dll','/reference:System.Web.Extensions.dll','/reference:System.IO.Compression.dll','/reference:Microsoft.CSharp.dll')
$sourceIcon = Join-Path $projectRoot 'docs\images\app-icon.ico'
if (!(Test-Path -LiteralPath $sourceIcon -PathType Leaf)) { throw "缺少应用图标文件：$sourceIcon" }
$iconFile = Join-Path $buildDirectory 'app.ico'
Copy-Item -LiteralPath $sourceIcon -Destination $iconFile -Force
$iconResources = @()
foreach ($brand in @('brand','uu','td','oray')) {
    $brandFile = Join-Path $projectRoot ("assets\icons\$brand.png")
    if (!(Test-Path -LiteralPath $brandFile -PathType Leaf)) { throw "缺少图标资源文件：$brandFile" }
    $iconResources += ('/resource:' + $brandFile + ',RemoteDriverSwitch.Icons.' + $brand + '.png')
}
$common = @('/nologo','/utf8output','/langversion:5','/platform:x64','/optimize+',('/win32icon:'+$iconFile)) + $iconResources + $references
& $compiler @common '/target:winexe' ('/win32manifest:'+(Join-Path $projectRoot 'app.manifest')) ('/out:'+(Join-Path $outputDirectory '远控驱动开关.exe')) @sourceFiles
if($LASTEXITCODE -ne 0){throw '主程序编译失败'}
& $compiler @common '/target:exe' '/define:TESTS' ('/out:'+(Join-Path $buildDirectory 'RemoteDriverSwitch.Tests.exe')) @sourceFiles @testFiles
if($LASTEXITCODE -ne 0){throw '测试程序编译失败'}
& $compiler @common '/target:winexe' '/define:PREVIEW' ('/win32manifest:'+(Join-Path $projectRoot 'preview.manifest')) ('/out:'+(Join-Path $buildDirectory 'RemoteDriverSwitch.Preview.exe')) @sourceFiles
if($LASTEXITCODE -ne 0){throw '预览程序编译失败'}
Get-Item -LiteralPath (Join-Path $outputDirectory '远控驱动开关.exe') | Select-Object FullName,Length
