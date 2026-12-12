"""Builds the app for the suite: Debug apk (functional run) or Profile bundle (Release speed + test hooks, installed Play-style)."""
from __future__ import annotations

import os
import subprocess
from pathlib import Path


def env() -> dict:
    e = dict(os.environ)
    home = Path.home()
    e.setdefault("DOTNET_ROOT", str(home / ".dotnet"))
    e["PATH"] = f"{e['DOTNET_ROOT']}{os.pathsep}{e['PATH']}"
    e.setdefault("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
    e.setdefault("DOTNET_OPENSSL_VERSION_OVERRIDE", "4")
    jdks = sorted((home / ".local" / "jdk").glob("jdk-21*")) if (home / ".local" / "jdk").exists() else []
    if jdks:
        e.setdefault("JAVA_HOME", str(jdks[0]))
    e.setdefault("ANDROID_HOME", str(home / "Android" / "Sdk"))
    return e


def build_debug_apk(repo: Path, log: Path) -> Path:
    e = env()
    cmd = ["dotnet", "build", "src/Simblossom.App/Simblossom.App.csproj", "-c", "Debug", f"-p:AndroidSdkDirectory={e['ANDROID_HOME']}",
           f"-p:JavaSdkDirectory={e.get('JAVA_HOME', '')}"]
    with open(log, "w") as f:
        rc = subprocess.run(cmd, cwd=repo, env=e, stdout=f, stderr=subprocess.STDOUT).returncode
    if rc:
        raise RuntimeError(f"debug build failed, see {log}")
    apks = sorted((repo / "src/Simblossom.App/bin/Debug").rglob("*-Signed.apk"), key=lambda p: p.stat().st_mtime)
    if not apks:
        apks = sorted((repo / "src/Simblossom.App/bin/Debug").rglob("*.apk"), key=lambda p: p.stat().st_mtime)
    return apks[-1]


def build_profile_aab(repo: Path, log: Path) -> Path:
    """Release + AOT + test hooks, as an .aab so the asset pack is delivered the way Play does it (bundletool --local-testing)."""
    e = env()
    cmd = ["dotnet", "build", "src/Simblossom.App/Simblossom.App.csproj", "-c", "Release", "-p:AndroidPackageFormat=aab", "-p:SimblossomTestHooks=true",
           f"-p:AndroidSdkDirectory={e['ANDROID_HOME']}", f"-p:JavaSdkDirectory={e.get('JAVA_HOME', '')}"]
    with open(log, "w") as f:
        rc = subprocess.run(cmd, cwd=repo, env=e, stdout=f, stderr=subprocess.STDOUT).returncode
    if rc:
        raise RuntimeError(f"profile build failed, see {log}")
    aabs = sorted((repo / "src/Simblossom.App/bin/Release").rglob("*-Signed.aab"), key=lambda p: p.stat().st_mtime) or \
        sorted((repo / "src/Simblossom.App/bin/Release").rglob("*.aab"), key=lambda p: p.stat().st_mtime)
    return aabs[-1]


def install_bundle(adb, aab: Path, work: Path, repo: Path) -> None:
    """bundletool build-apks --local-testing + install-apks, which wires up the fast-follow asset pack like Play does."""
    e = env()
    jar = next((Path.home() / ".dotnet" / "packs").glob("Microsoft.Android.Sdk.*/*/tools/bundletool.jar"))
    aapt2 = next((Path.home() / ".dotnet" / "packs").glob("Microsoft.Android.Sdk.*/*/tools/Linux/aapt2"), None)
    ks = Path.home() / ".local/share/Xamarin/Mono for Android/debug.keystore"
    apks = work / "profile.apks"
    apks.unlink(missing_ok=True)
    java = str(Path(e.get("JAVA_HOME", "")) / "bin" / "java") if e.get("JAVA_HOME") else "java"
    cmd = [java, "-jar", str(jar), "build-apks", f"--bundle={aab}", f"--output={apks}", "--local-testing", f"--ks={ks}", "--ks-key-alias=androiddebugkey",
           "--ks-pass=pass:android", "--key-pass=pass:android", "--overwrite"] + ([f"--aapt2={aapt2}"] if aapt2 else [])
    subprocess.run(cmd, check=True, env=e, capture_output=True)
    subprocess.run([java, "-jar", str(jar), "install-apks", f"--apks={apks}", f"--device-id={adb.serial}", f"--adb={adb.adb}"], check=True, env=e, capture_output=True)
