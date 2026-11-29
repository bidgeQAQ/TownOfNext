# 极简版，全英文，绝对不报引号错误
Write-Host "=== Start fixing Git line endings ===" -ForegroundColor Cyan

if (-not (Test-Path .git)) {
    Write-Host "Error: Not a Git repository!" -ForegroundColor Red
    exit
}

if (-not (Test-Path .gitattributes)) {
    Write-Host "Creating .gitattributes..."
    "* text=auto" | Out-File -Encoding utf8 .gitattributes
}

Write-Host "Renormalizing files..." -ForegroundColor Cyan
git add --renormalize .

Write-Host "`n=== Done ===" -ForegroundColor Cyan
Write-Host "Run the following commands:"
Write-Host "  git status"
Write-Host "  git commit -m `"chore: normalize line endings`""