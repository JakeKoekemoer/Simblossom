# Sends one set-up command to the Debug build's receiver (never compiled into Release).
#   .\scripts\ui\Send-Debug.ps1 "coins 500"      Commands: newfarm, chapter <id>, coins <n>, item <id> <n>,
#   day <n>, weekday <name>, level <building> <n>, screen <id>, teleport <target>
param([Parameter(Mandatory = $true)][string]$Command, [int]$WaitMs = 500)
. "$PSScriptRoot\..\env.ps1"
& $SbAdb shell am broadcast -a "$SbAppId.DEBUG" -p $SbAppId --es cmd "'$Command'" | Out-Null
if ($WaitMs -gt 0) { Start-Sleep -Milliseconds $WaitMs }