[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$outputDir = Join-Path $PSScriptRoot 'dist'
$cacheDir = Join-Path $PSScriptRoot 'build\installer-deps'
$app = Join-Path $outputDir '远控驱动开关.exe'
$icon = Join-Path $PSScriptRoot 'build\app.ico'
$recipe = Join-Path $PSScriptRoot 'packaging\RemoteDriverSwitch.iss'
if (!(Test-Path -LiteralPath $app -PathType Leaf) -or !(Test-Path -LiteralPath $icon -PathType Leaf)) {
    throw '请先运行 .\build.ps1 生成主程序及图标。'
}
[void][IO.Directory]::CreateDirectory($cacheDir)

function Get-PinnedFile($Name, $Url, $Hash, $Publisher) {
    $path = Join-Path $cacheDir $Name
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
        $partial = Join-Path $cacheDir ([guid]::NewGuid().ToString('N') + '.download')
        $client = New-Object Net.WebClient
        try {
            $client.Headers['User-Agent'] = 'RemoteDriverSwitch installer builder'
            $client.DownloadFile($Url, $partial)
            if ((Get-FileHash -LiteralPath $partial -Algorithm SHA256).Hash -ne $Hash) {
                throw "下载文件校验失败：$Name"
            }
            [IO.File]::Move($partial, $path)
        } finally {
            $client.Dispose()
            if (Test-Path -LiteralPath $partial) { Remove-Item -LiteralPath $partial }
        }
    }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $Hash) {
        throw "依赖文件校验失败，请核对或移除缓存后重试：$path"
    }
    if ($Publisher) {
        $signature = Get-AuthenticodeSignature -LiteralPath $path
        if ($signature.Status -ne 'Valid' -or
            $signature.SignerCertificate.GetNameInfo([Security.Cryptography.X509Certificates.X509NameType]::SimpleName, $false) -ne $Publisher) {
            throw "发布者签名核验失败：$Name"
        }
    }
    return $path
}

$runtimeHash = '0A3A390C47E639D0F7FC65B21195FEE6B7F65B066F80F70C60FAB191D14B7E40'
$runtime = Get-PinnedFile 'NDP48-x86-x64-AllOS-ENU.exe' `
    'https://download.microsoft.com/download/f/3/a/f3a6af84-da23-40a5-8d1c-49cc10c8e76f/NDP48-x86-x64-AllOS-ENU.exe' `
    $runtimeHash 'Microsoft Corporation'
$toolSetup = Get-PinnedFile 'innosetup-6.7.4.exe' `
    'https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/innosetup-6.7.4.exe' `
    'A549929319F9120716677C685535CA4671E4B937B5FDC87E2585F32D8EB30E8C' 'Pyrsys B.V.'
$messages = Get-PinnedFile 'ChineseSimplified.isl' `
    'https://raw.githubusercontent.com/jrsoftware/issrc/6ef32198ef1f7b7b375cd4b6b90896c2a58eb4c2/Files/Languages/ChineseSimplified.isl' `
    'E0B0B350E2245F3C5E65586DFE43D574F6E7F06F2261149ABA284954B3FC9A8D' ''

$toolDir = Join-Path $cacheDir 'inno-6.7.4'
$compiler = Join-Path $toolDir 'ISCC.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    $arguments = @('/PORTABLE=1','/CURRENTUSER','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-','/NOICONS',('/DIR="' + $toolDir + '"'))
    $extract = Start-Process -FilePath $toolSetup -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
    if ($extract.ExitCode -ne 0) { throw "解压安装包编译器失败，代码 $($extract.ExitCode)" }
}
$version = [Reflection.AssemblyName]::GetAssemblyName($app).Version
$versionMS = [uint32]([uint64]$version.Major * 65536 + $version.Minor)
$versionLS = [uint32]([uint64]$version.Build * 65536 + $version.Revision)
$definitions = @("/DAppExe=$app", "/DAppIcon=$icon", "/DAppVersion=$($version.ToString(3))",
    "/DFileVersion=$version", "/DVersionMS=$versionMS", "/DVersionLS=$versionLS", "/DOutputDir=$outputDir",
    "/DRuntimeFile=$runtime", "/DRuntimeHash=$runtimeHash", "/DChineseMessages=$messages")
& $compiler '/Q' @definitions $recipe
if ($LASTEXITCODE -ne 0) { throw "离线安装包编译失败，代码 $LASTEXITCODE" }
$installer = Join-Path $outputDir ("RemoteDriverSwitch-v{0}-Windows-x64-Offline-Setup.exe" -f $version.ToString(3))
Get-Item -LiteralPath $installer | Select-Object FullName, Length
