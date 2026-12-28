dotnet restore generate_ref_docs.sln -v minimal /m
dotnet build generate_ref_docs.sln --no-restore -c Release -v minimal /m

dotnet restore "$PSScriptRoot/../src/CommandLine.sln" -v minimal /m
dotnet build "$PSScriptRoot/../src/CommandLine.sln" --no-restore -c Release -v minimal /m

if (Test-Path "build/ref") { Remove-Item "build/ref" -Recurse -Force }

& "$PSScriptRoot/../src/CommandLine/bin/Release/net10.0/Roslynator" generate-doc generate_ref_docs.sln `
 --properties Configuration=Release `
 -o "build/ref" `
 --host docusaurus `
 --heading "Roslynator .NET API Reference" `
 --group-by-common-namespace `
 --ignored-common-parts content `
 --max-derived-types 10 `
 --root-file-path "build/ref.md"
