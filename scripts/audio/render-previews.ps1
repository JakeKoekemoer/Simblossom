# Renders the soundtrack to WAV files for listening on the PC, using the game's own engine and SoundFont.
#   .\scripts\audio\render-previews.ps1                 every piece
#   .\scripts\audio\render-previews.ps1 -Only spring    pieces whose name contains "spring"
# The files go to artifacts\music (ignored by git).
param([string]$Only = '')
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$font = Join-Path $root 'src\Simblossom.App\Resources\Raw\audio\GeneralUser-GS.sf2'
$out = Join-Path $root 'artifacts\music'
$arguments = @('render', $font, $out)
if ($Only) { $arguments += $Only }
& dotnet run --project (Join-Path $root 'tools\Simblossom.MusicLab') -c Release -v q -- @arguments
