@echo off
rem Builds and packs the Lottie packages for .NET 11 (needs the .NET 11 SDK with the
rem android, ios and maui workloads: dotnet workload install android ios maui).
rem Output: artifacts\nuget\*.nupkg + *.snupkg, log in artifacts\pack.log. Pass --no-pause to run unattended.
cd /d "%~dp0"
if not exist artifacts\nuget mkdir artifacts\nuget
set LOG=artifacts\pack.log
echo LottieXamarin build started %DATE% %TIME% > %LOG%
dotnet --list-sdks >> %LOG% 2>&1
dotnet workload list >> %LOG% 2>&1
for %%P in (Lottie.Android\Lottie.Android.csproj Lottie.iOS\Lottie.iOS.csproj Lottie.Maui\Lottie.Maui.csproj) do (
  echo --- pack %%P >> %LOG%
  dotnet pack %%P -c Release -o artifacts\nuget >> %LOG% 2>&1
  if errorlevel 1 (echo RESULT=PACK_FAILED %%P >> %LOG% & goto end)
)
echo --- sample (Android, net11.0) >> %LOG%
dotnet build Samples\Maui\Lottie.Sample\Lottie.Sample.csproj -c Release -f net11.0-android >> %LOG% 2>&1
if errorlevel 1 (echo RESULT=SAMPLE_FAILED net11.0-android >> %LOG% & goto end)
echo RESULT=OK >> %LOG%
:end
type %LOG%
if /i not "%~1"=="--no-pause" pause
