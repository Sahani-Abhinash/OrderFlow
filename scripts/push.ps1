# Commits all changes on the current branch and pushes them to GitHub.
#
#   .\scripts\push.ps1                      Uses the message in scripts\push-message.txt
#   .\scripts\push.ps1 "Add Order entity"   Uses this message instead
#   .\scripts\push.ps1 -Branch feature/x    Creates the branch first
#
# push-message.txt is not committed. It is emptied after each commit, so an old message is never reused.

param(
    [string]$Message,
    [string]$Branch,
    [switch]$Yes    # Skip the confirmation question
)

function Stop-IfFailed($Step) {
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Stopped: $Step failed. Read the Git message above." -ForegroundColor Red
        exit 1
    }
}

# Work from the repo root, wherever the script is called from
Set-Location (Split-Path $PSScriptRoot -Parent)

$messageFile = Join-Path $PSScriptRoot "push-message.txt"
if (-not $Message -and (Test-Path $messageFile)) {
    $Message = "$(Get-Content $messageFile -Raw)".Trim()
}

# 1. Choose the branch
if ($Branch) {
    git switch -c $Branch
    Stop-IfFailed "creating the branch"
}

$current = git branch --show-current
if (-not $current) {
    Write-Host "Stopped: you are not on a branch." -ForegroundColor Red
    exit 1
}
if ($current -eq "main") {
    Write-Host "Stopped: you are on main. Add -Branch feature/some-name to create a branch." -ForegroundColor Red
    exit 1
}

# 2. Commit, if there is anything to commit
$changes = git status --short
if ($changes) {
    Write-Host "`nBranch: $current`nThese changes will be committed:" -ForegroundColor Cyan
    $changes | ForEach-Object { Write-Host "  $_" }

    if (-not $Message) {
        Write-Host "`nStopped: no message. Write one in scripts\push-message.txt and run this again." -ForegroundColor Red
        exit 1
    }
    Write-Host "`nMessage: $Message" -ForegroundColor Cyan
    if (-not $Yes -and (Read-Host "`nCommit and push? (y/n)") -ne "y") {
        Write-Host "Cancelled. Nothing was committed or pushed."
        exit 0
    }

    git add --all
    Stop-IfFailed "git add"
    git commit -m $Message
    Stop-IfFailed "git commit"
    if (Test-Path $messageFile) { Clear-Content $messageFile }
}
else {
    Write-Host "Nothing new to commit. Pushing existing commits." -ForegroundColor Cyan
}

# 3. Push
git push -u origin $current
Stop-IfFailed "git push"

Write-Host "`nDone: $current is on GitHub." -ForegroundColor Green
