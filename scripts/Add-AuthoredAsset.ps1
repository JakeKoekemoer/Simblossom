# Registers an authored SVG in assets/asset-manifest.json (key, file, md5 blob, sha256, source), keeping the file's own layout.
# Running it again for the same key replaces that entry.
#   .\scripts\Add-AuthoredAsset.ps1 -Key portraits/foreman -Source "authored for 32.2 (10 Dec 2026)"
param([Parameter(Mandatory)][string]$Key, [Parameter(Mandatory)][string]$Source)
$root = Split-Path -Parent $PSScriptRoot
$manifestPath = Join-Path $root 'assets/asset-manifest.json'
$relative = "assets/$Key.svg"
$file = Join-Path $root $relative
if (-not (Test-Path $file)) { throw "No such file: $relative" }
$sha = (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant()
$blob = (Get-FileHash $file -Algorithm MD5).Hash.ToLowerInvariant()
$text = [System.IO.File]::ReadAllText($manifestPath)
$crlf = $text.Contains("`r`n")
$text = $text -replace "`r`n", "`n"
$escaped = [regex]::Escape($Key)
$text = [regex]::Replace($text, "  \{\n   ""key"": ""$escaped"",\n(?:   [^\n]*\n)*?  \},?\n", '')
$entry = "  {`n   ""key"": ""$Key"",`n   ""file"": ""$relative"",`n   ""blob"": ""$blob"",`n   ""present"": true,`n   ""sha256"": ""$sha"",`n   ""source"": ""$Source""`n  }"
$text = [regex]::Replace($text, "\n  \}\n \]\n\}", "`n  },`n$entry`n ]`n}")
if ($crlf) { $text = $text -replace "`n", "`r`n" }
[System.IO.File]::WriteAllText($manifestPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Registered $Key"
