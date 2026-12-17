<#
.SYNOPSIS
  Builds a signed Android App Bundle (.aab) of SimBlossom for upload to the Google Play Console.

.DESCRIPTION
  Google Play only accepts a bundle that is signed. For a NEW app the first bundle you upload registers its signing
  key as the app's "upload key" (with Play App Signing), and every later bundle must use the same key. This script:
    1. finds the keystore (or uses -Keystore) and prints the SHA1 fingerprint of every key in it,
    2. optionally insists on a given SHA1 (-ExpectedSha1, the "Upload key certificate" in Play Console once the app
       has been uploaded once),
    3. runs the tests, then publishes a signed Release .aab,
    4. checks the finished bundle carries a signing certificate and does NOT request INTERNET,
    5. copies it to artifacts\play\ with the version in its name and opens that folder.

  Passwords are never put on the command line or saved. Type them when asked, or set the SIMBLOSSOM_STORE_PASS and
  SIMBLOSSOM_KEY_PASS environment variables for the session. Keep the keystore OUTSIDE the repository and back it up
  somewhere safe: if it is lost you can only continue through a Play upload-key reset.

  Make a keystore once (keytool asks you for the passwords; run it in your own window):
      keytool -genkeypair -v -keystore E:\keys\simblossom-upload.keystore -alias simblossom -keyalg RSA -keysize 2048 -validity 10000

  If scripts are blocked, run this first (it only affects this window):
      Set-ExecutionPolicy -Scope Process Bypass

  Before every upload after the first, raise ApplicationVersion (and ApplicationDisplayVersion) in
  src\Simblossom.App\Simblossom.App.csproj. Play rejects a bundle whose version code is not higher than the last one.

.PARAMETER Keystore
  Path to the keystore to use. Without it the usual places are searched.

.PARAMETER KeyAlias
  Only consider this alias. Optional.

.PARAMETER ExpectedSha1
  SHA1 of the upload certificate Play expects. Leave empty for the very first upload. Afterwards, pass the value from
  Play Console > App integrity > App signing > Upload key certificate, so a wrong key can never be used by mistake.

.PARAMETER ListKeys
  Only list the keystores and key fingerprints found, then stop.

.PARAMETER OutputDir
  Where the finished .aab is copied. Default: artifacts\play (ignored by git).

.PARAMETER SkipTests
  Skip "dotnet test" (not recommended for a release).

.PARAMETER Clean
  Delete the Release build output first, for a completely fresh build.

.PARAMETER Yes
  Do not ask to confirm the version number.

.EXAMPLE
  .\scripts\Build-Aab.ps1 -Keystore E:\keys\simblossom-upload.keystore
#>
[CmdletBinding()]
param(
    [string]$Keystore = $env:SIMBLOSSOM_KEYSTORE,
    [string]$KeyAlias = $env:SIMBLOSSOM_KEY_ALIAS,
    [string]$ExpectedSha1 = '',
    [string]$OutputDir,
    [switch]$ListKeys,
    [switch]$SkipTests,
    [switch]$Clean,
    [switch]$Yes
)

$ErrorActionPreference = 'Stop'

$repo     = Split-Path -Parent $PSScriptRoot
$project  = Join-Path $repo 'src\Simblossom.App\Simblossom.App.csproj'
$solution = Join-Path $repo 'Simblossom.sln'
if (-not $OutputDir) { $OutputDir = Join-Path $repo 'artifacts\play' }

function Fail($message) { Write-Host "FAIL: $message" -ForegroundColor Red; exit 1 }
function Step($message) { Write-Host "`n== $message" -ForegroundColor Cyan }
function Hex($s) { if (-not $s) { return '' }; return (($s -replace '[^0-9A-Fa-f]', '').ToUpper()) }

function Read-Secret($prompt) {
    $secure = Read-Host -Prompt $prompt -AsSecureString
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
}

function Find-Keytool {
    $cmd = Get-Command keytool -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $patterns = @()
    if ($env:JAVA_HOME) { $patterns += (Join-Path $env:JAVA_HOME 'bin\keytool.exe') }
    $patterns += "$env:ProgramFiles\Microsoft\jdk-*\bin\keytool.exe"
    $patterns += "$env:ProgramFiles\Android\jdk\*\bin\keytool.exe"
    $patterns += "$env:ProgramFiles\Android\Android Studio\jbr\bin\keytool.exe"
    $patterns += "$env:ProgramFiles\Eclipse Adoptium\*\bin\keytool.exe"
    $patterns += "$env:ProgramFiles\Java\*\bin\keytool.exe"
    foreach ($p in $patterns) {
        $hit = Get-ChildItem -Path $p -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    return $null
}

# Runs keytool and returns its output lines and exit code. Never throws on keytool's stderr (Windows PowerShell 5.1 would).
function Invoke-Keytool([string[]]$Arguments, [bool]$EmptyStdin = $false) {
    $saved = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try {
        if ($EmptyStdin) { $out = '' | & $script:Keytool '-J-Duser.language=en' @Arguments 2>&1 }
        else { $out = & $script:Keytool '-J-Duser.language=en' @Arguments 2>&1 }
        $code = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $saved }
    return [pscustomobject]@{ Lines = @($out | ForEach-Object { "$_" }); Code = $code }
}

# Lists the private keys in a keystore with their SHA1.
function Get-KeystoreKeys([string]$Path, [string]$Password) {
    $r = $null; $passwordOk = $false
    if ($Password) {
        $env:SIMBLOSSOM_SCAN_PASS = $Password
        try { $r = Invoke-Keytool @('-list', '-v', '-keystore', $Path, '-storepass:env', 'SIMBLOSSOM_SCAN_PASS') }
        finally { Remove-Item Env:\SIMBLOSSOM_SCAN_PASS -ErrorAction SilentlyContinue }
        $passwordOk = ($r.Code -eq 0)
    }
    if (-not $passwordOk) { $r = Invoke-Keytool @('-list', '-v', '-keystore', $Path) $true }

    $keys = @(); $alias = $null; $isKey = $false
    if ($r.Code -eq 0) {
        foreach ($l in $r.Lines) {
            if ($l -match '^Alias name:\s*(.+)$') { $alias = $Matches[1].Trim(); $isKey = $false; continue }
            if ($l -match '^Entry type:\s*(.+)$') { $isKey = ($Matches[1] -match 'PrivateKeyEntry'); continue }
            if ($alias -and $l -match '^\s*SHA1:\s*([0-9A-Fa-f:]+)') {
                if ($isKey) { $keys += [pscustomobject]@{ Alias = $alias; Sha1 = $Matches[1].ToUpper() } }
                $alias = $null
            }
        }
    }
    return [pscustomobject]@{ Opened = ($r.Code -eq 0); PasswordOk = $passwordOk; Keys = $keys }
}

function Find-Keystores {
    $dirs = @(
        (Join-Path $env:LOCALAPPDATA 'Xamarin\Mono for Android\Keystore'),   # where Visual Studio keeps keys it creates
        (Join-Path $env:USERPROFILE 'Documents'), (Join-Path $env:USERPROFILE 'Desktop'), (Join-Path $env:USERPROFILE 'Downloads'),
        (Join-Path $env:USERPROFILE '.android'), (Join-Path $env:USERPROFILE 'keys'),
        $env:OneDrive, $env:OneDriveConsumer, $env:OneDriveCommercial
    )
    $roots = @(Get-PSDrive -PSProvider FileSystem -ErrorAction SilentlyContinue | Where-Object { $_.Root -and $_.Root -ne "$env:SystemDrive\" } | ForEach-Object { $_.Root })
    $found = @()
    foreach ($d in ($dirs | Where-Object { $_ -and (Test-Path $_) } | Select-Object -Unique)) {
        $found += Get-ChildItem -Path $d -Include '*.keystore', '*.jks', '*.p12', '*.pfx' -Recurse -Depth 4 -File -ErrorAction SilentlyContinue
    }
    foreach ($d in $roots) {
        $found += Get-ChildItem -Path $d -Include '*.keystore', '*.jks', '*.p12', '*.pfx' -Recurse -Depth 3 -File -ErrorAction SilentlyContinue
    }
    return @($found | Sort-Object FullName -Unique)
}

# ---- Checks ---------------------------------------------------------------------------------
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Fail 'dotnet was not found. Install the .NET 10 SDK / Visual Studio 2026.' }
if (-not (Test-Path $project)) { Fail "Project not found: $project" }
$script:Keytool = Find-Keytool
if (-not $script:Keytool) { Fail 'keytool (part of the JDK that Visual Studio installs) was not found. Install a JDK or set JAVA_HOME.' }
$expected = Hex $ExpectedSha1

# ---- Find the key ---------------------------------------------------------------------------
Step 'Looking for keystores'
if ($Keystore -and (Test-Path $Keystore)) { $candidates = @(Get-Item $Keystore) }
else {
    if ($Keystore) { Write-Host "Keystore not found at: $Keystore (searching instead)" -ForegroundColor Yellow }
    $candidates = Find-Keystores
}
if (-not $candidates.Count) {
    Write-Host 'No keystore files found. Make one (see "Get-Help .\scripts\Build-Aab.ps1 -Full") or use -Keystore <path>.' -ForegroundColor Yellow
    exit 1
}
Write-Host ("Found {0} keystore file(s)." -f $candidates.Count)

$typedPass = $env:SIMBLOSSOM_STORE_PASS
if (-not $typedPass) { $typedPass = Read-Secret 'Keystore password (used to read the keystore; just press Enter if you do not know it)' }

$rows = @(); $unreadable = @()
foreach ($c in $candidates) {
    $r = Get-KeystoreKeys $c.FullName $typedPass
    # A wrong password still lets keytool list the key names, but without their SHA1, so ask again here.
    for ($try = 0; -not $r.PasswordOk -and $try -lt 3; $try++) {
        $msg = if ($typedPass -or $try -gt 0) { 'That password was not accepted for {0}. Try again (Enter to skip)' } else { 'Password for {0} (Enter to skip)' }
        $other = Read-Secret ($msg -f $c.FullName)
        if (-not $other) { break }
        $r = Get-KeystoreKeys $c.FullName $other
        if ($r.PasswordOk) { $typedPass = $other }
    }
    if (-not $r.PasswordOk) { $unreadable += $c.FullName; continue }
    foreach ($k in $r.Keys) {
        if ($KeyAlias -and $k.Alias -ine $KeyAlias) { continue }
        $rows += [pscustomobject]@{
            Path = $c.FullName; Alias = $k.Alias; Sha1 = $k.Sha1
            Match = ((-not $expected) -or ((Hex $k.Sha1) -eq $expected))
        }
    }
}

Write-Host ''
if ($expected) { Write-Host "Play expects SHA1: $ExpectedSha1" }
foreach ($row in $rows) {
    $tag = if ($expected -and $row.Match) { 'MATCH' } else { '     ' }
    $colour = if ($expected -and $row.Match) { 'Green' } else { 'Gray' }
    Write-Host ("  {0}  alias {1}  SHA1 {2}`n         {3}" -f $tag, $row.Alias, $row.Sha1, $row.Path) -ForegroundColor $colour
}
foreach ($u in $unreadable) { Write-Host "  (password not accepted, so its keys could not be read) $u" -ForegroundColor Yellow }
if ($ListKeys) { exit 0 }

$matches2 = @($rows | Where-Object { $_.Match })
if (-not $matches2.Count) {
    Write-Host ''
    if ($expected) { Write-Host 'None of the keys found has the SHA1 that Play expects, so a bundle built now would be rejected.' -ForegroundColor Red }
    else { Write-Host 'No usable private key was found.' -ForegroundColor Red }
    exit 1
}
$chosen = $matches2[0]
if ($matches2.Count -gt 1) {
    Write-Host ''
    Write-Host 'More than one key could be used. Pick the one made for SimBlossom (do NOT reuse another app''s key by accident):' -ForegroundColor Yellow
    for ($i = 0; $i -lt $matches2.Count; $i++) { Write-Host ("  [{0}] {1} (alias {2})" -f ($i + 1), $matches2[$i].Path, $matches2[$i].Alias) }
    $pick = Read-Host 'Which number?'
    if ($pick -match '^\d+$' -and [int]$pick -ge 1 -and [int]$pick -le $matches2.Count) { $chosen = $matches2[[int]$pick - 1] }
    else { Fail 'No valid choice made.' }
}
$Keystore = $chosen.Path
$KeyAlias = $chosen.Alias
Write-Host "`nUsing key '$KeyAlias' in $Keystore" -ForegroundColor Green

# Passwords for the chosen key (checked now, before the long build).
$storePass = $typedPass
for ($try = 0; $try -lt 3; $try++) {
    $env:SIMBLOSSOM_SCAN_PASS = $storePass
    try { $check = Invoke-Keytool @('-list', '-keystore', $Keystore, '-storepass:env', 'SIMBLOSSOM_SCAN_PASS') }
    finally { Remove-Item Env:\SIMBLOSSOM_SCAN_PASS -ErrorAction SilentlyContinue }
    if ($storePass -and $check.Code -eq 0) { break }
    $storePass = Read-Secret 'Password of this keystore'
}
if (-not $storePass -or $check.Code -ne 0) { Fail 'The keystore password was not accepted.' }
# A PKCS12 keystore (what keytool makes today) has one password for the file and the key, so ask only once.
$isPkcs12 = [bool]($check.Lines | Where-Object { $_ -match '^Keystore type: *PKCS12' })
$keyPass = $env:SIMBLOSSOM_KEY_PASS
if (-not $keyPass -and $isPkcs12) { $keyPass = $storePass }
if (-not $keyPass) {
    $keyPass = Read-Secret 'Key password (press Enter if it is the same as the keystore password)'
    if (-not $keyPass) { $keyPass = $storePass }
}

# ---- Version being built --------------------------------------------------------------------
$versionProps = Join-Path (Split-Path -Parent $PSScriptRoot) 'Version.props'
[xml]$versionXml = Get-Content $versionProps
$displayVersion = ($versionXml.Project.PropertyGroup.SimblossomVersionName | Where-Object { $_ } | Select-Object -First 1)
$versionCode    = ($versionXml.Project.PropertyGroup.SimblossomVersionCode | Where-Object { $_ } | Select-Object -First 1)
Write-Host "Building SimBlossom $displayVersion (version code $versionCode)"
if (-not $Yes) {
    $answer = Read-Host 'Is that the version you mean to upload? Play needs a higher version code than the last upload. (y/N)'
    if ($answer -notmatch '^(y|yes)$') { Write-Host 'Stopped. Edit SimblossomVersionCode / SimblossomVersionName in Version.props and run again.'; exit 1 }
}

$prevStore = $env:SIMBLOSSOM_STORE_PASS; $prevKey = $env:SIMBLOSSOM_KEY_PASS
$started = Get-Date
try {
    # ---- Tests -----------------------------------------------------------------------------
    if (-not $SkipTests) {
        Step 'Running tests'
        & dotnet test $solution --nologo
        if ($LASTEXITCODE -ne 0) { Fail 'Tests failed. Fix them before releasing (or use -SkipTests at your own risk).' }
    }

    # ---- Clean -----------------------------------------------------------------------------
    if ($Clean) {
        Step 'Cleaning Release output'
        Remove-Item -Recurse -Force (Join-Path $repo 'src\Simblossom.App\bin\Release') -ErrorAction SilentlyContinue
        Remove-Item -Recurse -Force (Join-Path $repo 'src\Simblossom.App\obj') -ErrorAction SilentlyContinue
    }

    # ---- Publish a signed .aab -------------------------------------------------------------
    # The project defaults Release to .apk, so the format is set here. Passwords are passed as
    # "env:NAME", which MSBuild reads from the environment, so they never appear on the command line.
    Step 'Publishing signed Release bundle (this takes a few minutes)'
    $env:SIMBLOSSOM_STORE_PASS = $storePass
    $env:SIMBLOSSOM_KEY_PASS = $keyPass
    $publishArgs = @(
        'publish', $project,
        '-f', 'net10.0-android',
        '-c', 'Release',
        '-p:AndroidPackageFormat=aab',
        '-p:AndroidKeyStore=true',
        "-p:AndroidSigningKeyStore=$Keystore",
        "-p:AndroidSigningKeyAlias=$KeyAlias",
        '-p:AndroidSigningStorePass=env:SIMBLOSSOM_STORE_PASS',
        '-p:AndroidSigningKeyPass=env:SIMBLOSSOM_KEY_PASS',
        '--nologo'
    )
    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { Fail 'dotnet publish failed. See the errors above.' }
}
finally {
    if ($null -eq $prevStore) { Remove-Item Env:\SIMBLOSSOM_STORE_PASS -ErrorAction SilentlyContinue } else { $env:SIMBLOSSOM_STORE_PASS = $prevStore }
    if ($null -eq $prevKey)   { Remove-Item Env:\SIMBLOSSOM_KEY_PASS   -ErrorAction SilentlyContinue } else { $env:SIMBLOSSOM_KEY_PASS = $prevKey }
}

# ---- Find the bundle ------------------------------------------------------------------------
Step 'Locating the bundle'
$found = Get-ChildItem -Path (Join-Path $repo 'src\Simblossom.App\bin\Release') -Recurse -Filter '*.aab' -ErrorAction SilentlyContinue |
    Where-Object { $_.LastWriteTime -ge $started.AddMinutes(-1) } |
    Sort-Object @{ Expression = { $_.Name -like '*-Signed.aab' }; Descending = $true }, LastWriteTime -Descending |
    Select-Object -First 1
if (-not $found) { Fail 'The build finished but no new .aab was found under bin\Release.' }

# ---- Is it signed (and with the key we meant)? ----------------------------------------------
Step 'Checking the signing certificate'
$cert = Invoke-Keytool @('-printcert', '-jarfile', $found.FullName)
$actual = $null
foreach ($l in $cert.Lines) { if ($l -match '^\s*SHA1:\s*([0-9A-Fa-f:]+)') { $actual = $Matches[1].ToUpper(); break } }
if (-not $actual) { Fail 'The bundle carries no signing certificate (it is unsigned). Not copied.' }
# Play rejects a bundle signed with the Android debug key ("signed in debug mode"), so never hand one over.
if ($cert.Lines | Where-Object { $_ -match 'Owner:.*CN=Android Debug' }) {
    Fail 'The bundle is signed with the Android DEBUG key, not your keystore. Play would reject it. Not copied.'
}
Write-Host "Bundle is signed with SHA1 $actual"
if ($expected -and (Hex $actual) -ne $expected) {
    Fail "The bundle is signed with SHA1 $actual but Play expects $ExpectedSha1. Not copied."
}
if ($expected) { Write-Host 'PASS: signing certificate is the one Play expects.' -ForegroundColor Green }
else { Write-Host 'Note: write this SHA1 down. It becomes the upload key once Play has your first bundle.' -ForegroundColor Yellow }

# ---- No-internet check (the game promises it never uses the network) ------------------------
Step 'Checking the manifest for INTERNET'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($found.FullName)
try {
    $entry = $zip.GetEntry('base/manifest/AndroidManifest.xml')
    if (-not $entry) { Fail 'base/manifest/AndroidManifest.xml is missing from the bundle.' }
    $stream = $entry.Open()
    $memory = New-Object IO.MemoryStream
    $stream.CopyTo($memory); $stream.Dispose()
    # The bundle manifest is protobuf; permission names are stored as plain text, so a text search is enough.
    $text = [Text.Encoding]::GetEncoding(28591).GetString($memory.ToArray())
}
finally { $zip.Dispose() }
if ($text -match 'android\.permission\.INTERNET') {
    Fail 'The bundle requests android.permission.INTERNET. Something added it; remove it and rebuild. Not copied.'
}
Write-Host 'PASS: no INTERNET permission.' -ForegroundColor Green

# ---- No test hooks (a Play bundle must never carry the adb debug receiver) ------------------
# The receiver (com.devcrafthouse.simblossom.DebugReceiver, action ...DEBUG) is compiled in only when SB_HOOKS is defined:
# Debug builds, or -p:SimblossomTestHooks=true. A bundle with it lets any app on the phone send game commands.
if ($text -match 'DebugReceiver' -or $text -match 'com\.devcrafthouse\.simblossom\.DEBUG') {
    Fail 'The bundle contains the test hooks (the adb debug receiver). Build it in Release without -p:SimblossomTestHooks=true. Not copied.'
}
Write-Host 'PASS: no test hooks in the bundle.' -ForegroundColor Green

# ---- The art and SoundFont must be in the asset pack Play downloads after install -----------
Step 'Checking the asset pack'
$zip = [IO.Compression.ZipFile]::OpenRead($found.FullName)
try { $names = @($zip.Entries | ForEach-Object { $_.FullName }) }
finally { $zip.Dispose() }
# A heap-snapshot build (-p:AndroidEnableProfiler=true) carries Mono's diagnostics library; it must never reach Play.
if ($names | Where-Object { $_ -match 'libmono-component-diagnostics_tracing' }) {
    Fail 'The bundle carries the .NET diagnostics library (built with AndroidEnableProfiler). Build it without that property. Not copied.'
}
foreach ($file in 'assets/asset-manifest.json', 'audio/GeneralUser-GS.sf2') {
    if ($names -notcontains "gameassets/assets/$file") { Fail "$file is missing from the gameassets pack. Not copied." }
    if ($names -contains "base/assets/$file") { Fail "$file is in the base app as well as the pack. Not copied." }
}
Write-Host 'PASS: art and SoundFont are in the gameassets pack.' -ForegroundColor Green

# ---- Copy to the output folder, then go there -----------------------------------------------
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$destination = Join-Path (Resolve-Path $OutputDir).Path ("SimBlossom-{0}-code{1}.aab" -f $displayVersion, $versionCode)
Copy-Item $found.FullName $destination -Force
$sizeMb = [math]::Round((Get-Item $destination).Length / 1MB, 1)

Write-Host ''
Write-Host 'DONE. Your bundle for the Play Console:' -ForegroundColor Green
Write-Host "  $destination  ($sizeMb MB)" -ForegroundColor Green
Write-Host 'Upload it in Play Console: Release > Production (or Testing) > Create new release > Upload.'

Set-Location (Split-Path -Parent $destination)
Start-Process explorer.exe -ArgumentList "/select,`"$destination`""
Write-Host "Now in: $(Get-Location)"
