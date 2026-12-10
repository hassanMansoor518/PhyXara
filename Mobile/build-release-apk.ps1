# Builds the release APK. Gradle needs JDK 17 (Unity's bundled one); the system Java is too new.
$env:JAVA_HOME = 'C:\Program Files\Unity\Hub\Editor\6000.0.84f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK'
# The real SDK path has a space ("Muhammad Rohaan"); Windows then calls clang++ by its 8.3 name, which links C++ as plain C.
$sdk = 'D:\test\asdk'
if (-not (Test-Path "$sdk\platform-tools")) { cmd /c mklink /J $sdk "$env:LOCALAPPDATA\Android\Sdk" | Out-Null }
$env:ANDROID_HOME = $sdk; $env:ANDROID_SDK_ROOT = $sdk
# C++ build caches keep the old NDK path; drop them so CMake reconfigures.
Get-ChildItem (Join-Path $PSScriptRoot 'node_modules'), (Join-Path $PSScriptRoot 'android'), (Join-Path $PSScriptRoot 'unity') -Recurse -Directory -Filter .cxx -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force
Set-Location (Join-Path $PSScriptRoot 'android')
.\gradlew.bat assembleRelease
if ($LASTEXITCODE -eq 0) {
  Get-ChildItem app\build\outputs\apk\release\*.apk | ForEach-Object { "APK READY: $($_.FullName)  ($([math]::Round($_.Length / 1MB)) MB)" }
} else { "BUILD FAILED (exit $LASTEXITCODE)" }
