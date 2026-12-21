$ErrorActionPreference = 'Stop'
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (!(Test-Path $compiler)) {
    choco install innosetup -y --no-progress
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
$version = if ($env:GITHUB_REF_TYPE -eq 'tag') { $env:GITHUB_REF_NAME.TrimStart('v') } else { '0.0.0' }
& $compiler "/DGameVersion=$version" packaging/windows.iss
if ($LASTEXITCODE) { exit $LASTEXITCODE }

function Invoke-CheckedProcess($file, $arguments) {
    $process = Start-Process -FilePath $file -ArgumentList $arguments -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "$file returned $($process.ExitCode)" }
}
if ($env:GITHUB_ACTIONS -eq 'true') {
    $app = "$env:LOCALAPPDATA\Programs\Bun Run"
    $link = Join-Path ([Environment]::GetFolderPath('Programs')) 'Bun Run.lnk'
    $silent = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART'
    Invoke-CheckedProcess 'dist/BunRun-win-x64-setup.exe' $silent
    if (!(Test-Path $link)) { throw 'Missing Start menu shortcut' }
    Invoke-CheckedProcess "$app\BunRun.exe" '--test'
    if ((Get-FileHash tools/regression.bin).Hash -ne (Get-FileHash "$app\route.bin").Hash) { throw 'Installed replay changed' }
    Invoke-CheckedProcess "$app\unins000.exe" $silent
    if ((Test-Path "$app\BunRun.exe") -or (Test-Path $link)) { throw 'Uninstall incomplete' }
}
