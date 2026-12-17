#!/usr/bin/env bash
# Builds the signed Play bundle (.aab) on Linux: the same steps and checks as scripts/Build-Aab.ps1.
# Usage: scripts/build-aab.sh [keystore] [alias]
#   keystore  default ~/keys/simblossom-upload.keystore    alias  default simblossom
# Asks for the keystore password (never put on the command line); or set SIMBLOSSOM_STORE_PASS first.
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
keystore="${1:-${SIMBLOSSOM_KEYSTORE:-$HOME/keys/simblossom-upload.keystore}}"
alias_="${2:-${SIMBLOSSOM_KEY_ALIAS:-simblossom}}"

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}" PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_OPENSSL_VERSION_OVERRIDE="${DOTNET_OPENSSL_VERSION_OVERRIDE:-4}"
export JAVA_HOME="${JAVA_HOME:-$(echo "$HOME"/.local/jdk/jdk-21*)}" ANDROID_HOME="${ANDROID_HOME:-$HOME/Android/Sdk}"
keytool="$JAVA_HOME/bin/keytool"
fail() { echo "FAIL: $*" >&2; exit 1; }

[ -f "$keystore" ] || fail "no keystore at $keystore"
name=$(sed -n 's:.*<SimblossomVersionName>\(.*\)</SimblossomVersionName>.*:\1:p' "$repo/Version.props")
code=$(sed -n 's:.*<SimblossomVersionCode>\(.*\)</SimblossomVersionCode>.*:\1:p' "$repo/Version.props")
echo "Building SimBlossom $name (version code $code) with key '$alias_' in $keystore"

if [ -z "${SIMBLOSSOM_STORE_PASS:-}" ]; then read -rsp "Keystore password: " SIMBLOSSOM_STORE_PASS; echo; fi
export SIMBLOSSOM_STORE_PASS SIMBLOSSOM_KEY_PASS="${SIMBLOSSOM_KEY_PASS:-$SIMBLOSSOM_STORE_PASS}"
"$keytool" -list -keystore "$keystore" -alias "$alias_" -storepass:env SIMBLOSSOM_STORE_PASS >/dev/null \
  || fail "the password was not accepted, or the keystore has no key '$alias_'"

echo "== Tests"
dotnet test "$repo/Simblossom.sln" --nologo -v q -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"

echo "== Publishing the signed Release bundle (a few minutes)"
started=$(date +%s)
dotnet publish "$repo/src/Simblossom.App/Simblossom.App.csproj" -f net10.0-android -c Release --nologo \
  -p:AndroidPackageFormat=aab -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore="$keystore" -p:AndroidSigningKeyAlias="$alias_" \
  -p:AndroidSigningStorePass=env:SIMBLOSSOM_STORE_PASS -p:AndroidSigningKeyPass=env:SIMBLOSSOM_KEY_PASS \
  -p:AndroidSdkDirectory="$ANDROID_HOME" -p:JavaSdkDirectory="$JAVA_HOME"

aab=$(find "$repo/src/Simblossom.App/bin/Release" -name '*-Signed.aab' -newermt "@$((started - 60))" | head -1)
[ -n "$aab" ] || fail "the build finished but no new signed .aab was found under bin/Release"

echo "== Checks"
cert=$("$keytool" -printcert -jarfile "$aab")
sha1=$(sed -n 's/^[[:space:]]*SHA1:[[:space:]]*//p' <<<"$cert" | head -1)
[ -n "$sha1" ] || fail "the bundle is unsigned"
grep -q 'CN=Android Debug' <<<"$cert" && fail "the bundle is signed with the Android debug key"
echo "Signed with SHA1 $sha1"
manifest=$(unzip -p "$aab" base/manifest/AndroidManifest.xml | tr -c '[:print:]' ' ')
grep -q 'android.permission.INTERNET' <<<"$manifest" && fail "the bundle requests INTERNET"
grep -qE 'DebugReceiver|com\.devcrafthouse\.simblossom\.DEBUG' <<<"$manifest" && fail "the bundle contains the test hooks"
names=$(unzip -Z1 "$aab")
grep -q 'libmono-component-diagnostics_tracing' <<<"$names" && fail "the bundle carries the .NET diagnostics library"
for f in assets/asset-manifest.json audio/GeneralUser-GS.sf2; do
  grep -qx "gameassets/assets/$f" <<<"$names" || fail "$f is missing from the gameassets pack"
  grep -qx "base/assets/$f" <<<"$names" && fail "$f is in the base app as well as the pack"
done
echo "PASS: signed, no INTERNET, no test hooks, no diagnostics library, art and SoundFont in the asset pack."

mkdir -p "$repo/artifacts/play"
dest="$repo/artifacts/play/SimBlossom-$name-code$code.aab"
cp "$aab" "$dest"
echo "DONE: $dest ($(du -m "$dest" | cut -f1) MB)"
