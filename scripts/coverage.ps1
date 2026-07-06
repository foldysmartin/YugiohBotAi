param(
    [switch]$NoReport
)

$ErrorActionPreference = "Stop"

$Root = Resolve-Path (Join-Path $PSScriptRoot "..")
$CoverageDir = Join-Path $Root "coverage"
$TestProject = Join-Path $Root "tests\YugiohBot.Tests\YugiohBot.Tests.fsproj"
$RunSettings = Join-Path $Root "coverlet.runsettings"

if (Test-Path $CoverageDir) {
    Remove-Item $CoverageDir -Recurse -Force
}

Push-Location $Root
try {
    dotnet tool restore

    dotnet test $TestProject `
        -c Release `
        --settings $RunSettings `
        --collect:"XPlat Code Coverage" `
        --results-directory $CoverageDir

    if (-not $NoReport) {
        $ReportDir = Join-Path $CoverageDir "report"
        dotnet reportgenerator `
            "-reports:$CoverageDir/**/coverage.cobertura.xml" `
            "-targetdir:$ReportDir" `
            "-reporttypes:Html;TextSummary"

        $SummaryPath = Join-Path $ReportDir "Summary.txt"
        if (Test-Path $SummaryPath) {
            Write-Host ""
            Get-Content $SummaryPath
        }

        Write-Host ""
        Write-Host "HTML report: $ReportDir\index.html"
    }
}
finally {
    Pop-Location
}
