@echo off
setlocal
pushd "%~dp0.." || exit /b 1

dotnet tool restore && ^
dotnet build src/MovieApi/MovieApi.csproj --configuration Release -p:GenerateDocumentationFile=true -p:NoWarn=1591 && ^
dotnet docfx docs/docfx.json && ^
dotnet docfx serve docs/_site

set "docfxExitCode=%errorlevel%"
popd
exit /b %docfxExitCode%
