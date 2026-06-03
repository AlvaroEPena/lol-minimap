# run.ps1 - normalize file encodings to UTF-8, then build & run the app.
#
# The editor used to create this project saves files as UTF-16 WITHOUT a BOM.
# This converter detects that by looking for null bytes and decodes explicitly
# as UTF-16, so it works where BOM-based detection fails. Re-run any time after
# files are edited.
#
# Usage:  .\run.ps1            (build and launch)
#         .\run.ps1 -Publish   (build the portable single .exe instead)

param([switch]$Publish)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

$utf8NoBom = New-Object System.Text.UTF8Encoding $false
$patterns = '*.cs', '*.csproj', '*.manifest', '*.md', '*.json'
$fixed = 0

Get-ChildItem -Recurse -File -Include $patterns |
    Where-Object { $_.FullName -notmatch '\\(bin|obj|\.git)\\' } |
    ForEach-Object {
        $bytes = [System.IO.File]::ReadAllBytes($_.FullName)
        if ($bytes.Length -eq 0) { return }

        $needsFix = $false
        $text = $null
        if ($bytes.Length -ge 2 -and $bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) {
            $text = [System.Text.Encoding]::Unicode.GetString($bytes, 2, $bytes.Length - 2)
            $needsFix = $true
        }
        elseif ($bytes.Length -ge 2 -and $bytes[0] -eq 0xFE -and $bytes[1] -eq 0xFF) {
            $text = [System.Text.Encoding]::BigEndianUnicode.GetString($bytes, 2, $bytes.Length - 2)
            $needsFix = $true
        }
        elseif ($bytes -contains 0) {
            # UTF-16 LE with no BOM (the common case here): null bytes present.
            $text = [System.Text.Encoding]::Unicode.GetString($bytes).TrimEnd([char]0)
            $needsFix = $true
        }

        if ($needsFix) {
            [System.IO.File]::WriteAllText($_.FullName, $text, $utf8NoBom)
            Write-Host ("  fixed  " + $_.FullName.Substring($PSScriptRoot.Length + 1)) -ForegroundColor DarkGray
            $script:fixed++
        }
    }

Write-Host "Normalized $fixed file(s) to UTF-8." -ForegroundColor Green
Write-Host ""

if ($Publish) {
    Write-Host "Publishing portable single .exe (Release)..." -ForegroundColor Cyan
    dotnet publish -c Release
}
else {
    Write-Host "Building and launching..." -ForegroundColor Cyan
    dotnet run
}
