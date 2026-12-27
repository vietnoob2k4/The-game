# Full Unity, Android SDK/NDK, Caches & ALL Settings Migration (C: -> D:)
# Uses Robocopy + NTFS Directory Junctions + auto-deletes originals on C: after verification.
# Logs every step to d:\The-game\move_unity.log so results can be inspected cleanly.

param(
    [switch]$KeepBackup
)

$ErrorActionPreference = "Stop"
$LogFile = "D:\The-game\move_unity.log"
try { Start-Transcript -Path $LogFile -Force | Out-Null } catch {}

function Finish($code = 0) {
    try { Stop-Transcript | Out-Null } catch {}
    Write-Host "`nDa luu log day du tai: $LogFile" -ForegroundColor DarkGray
    Read-Host "Nhan Enter de dong cua so"
    exit $code
}

function Fast-CountFiles($dir) {
    $stack = New-Object System.Collections.Generic.Stack[string]
    $stack.Push($dir)
    [long]$count = 0
    while ($stack.Count -gt 0) {
        $cur = $stack.Pop()
        try {
            $count += [System.IO.Directory]::GetFiles($cur).Length
        } catch {}
        try {
            foreach ($sub in [System.IO.Directory]::GetDirectories($cur)) {
                $attr = [System.IO.File]::GetAttributes($sub)
                if (-not ($attr -band [System.IO.FileAttributes]::ReparsePoint)) {
                    $stack.Push($sub)
                }
            }
        } catch {}
    }
    return $count
}

# 1. Verify Administrator privileges
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "[LOI] Script can quyen Administrator de chuyen & xoa Unity trong C:\Program Files\Unity." -ForegroundColor Red
    Finish 1
}

Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "  CHUYEN TOAN BO UNITY + CACHE + SETTING SANG O D: & XOA O C:" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan

$cBefore = [Math]::Round((Get-PSDrive C).Free / 1GB, 2)
$dBefore = [Math]::Round((Get-PSDrive D).Free / 1GB, 2)
Write-Host ("Truoc khi chuyen -> C: trong {0} GB | D: trong {1} GB" -f $cBefore, $dBefore)

# 2. Stop Unity / Unity Hub / ADB / build helper processes so zero files are locked
$running = Get-Process | Where-Object {
    $_.ProcessName -match "^(Unity|Unity Hub|Unity\.Licensing\.Client|bee_backend|VBCSCompiler|adb|robocopy)$"
}
if ($running) {
    Write-Host "`nDang dong cac tien trinh Unity dang chay..." -ForegroundColor Yellow
    $running | Select-Object ProcessName, Id | Format-Table -AutoSize
    $running | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 3
}

# 3. Full migration table (Editors + SDK/NDK/OpenJDK + Gradle + ALL Settings & Hub config)
$moves = @(
    @{ Label = "Unity Editor 6000.7.1f1 + Android/WebGL (~26.3 GB)"; Src = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1"; Dst = "D:\Unity\Hub\Editor\6000.7.1f1" },
    @{ Label = "Unity Editor 6000.0.33f1 metadata";                   Src = "C:\Program Files\Unity\Hub\Editor\6000.0.33f1"; Dst = "D:\Unity\Hub\Editor\6000.0.33f1" },
    @{ Label = "Gradle Android Cache (~1.15 GB)";                      Src = "C:\Users\vietn\.gradle";                        Dst = "D:\UnityCache\.gradle" },
    @{ Label = "Local Unity Data & UPM Cache (~0.90 GB)";              Src = "C:\Users\vietn\AppData\Local\Unity";            Dst = "D:\UnitySettings\Local_Unity" },
    @{ Label = "LocalLow Unity Data & Editor Logs";                    Src = "C:\Users\vietn\AppData\LocalLow\Unity";         Dst = "D:\UnitySettings\LocalLow_Unity" },
    @{ Label = "Roaming Unity Editor Settings";                        Src = "C:\Users\vietn\AppData\Roaming\Unity";          Dst = "D:\UnitySettings\Roaming_Unity" },
    @{ Label = "Roaming UnityHub Settings & Licenses (~0.32 GB)";      Src = "C:\Users\vietn\AppData\Roaming\UnityHub";       Dst = "D:\UnitySettings\Roaming_UnityHub" },
    @{ Label = "Android Keystore & ADB Config (.android)";             Src = "C:\Users\vietn\.android";                       Dst = "D:\UnitySettings\.android" },
    @{ Label = "Unity CLI / MCP Config (.unity)";                      Src = "C:\Users\vietn\.unity";                         Dst = "D:\UnitySettings\.unity" }
)

$totalFreedSteps = 0

foreach ($m in $moves) {
    $src = $m.Src
    $dst = $m.Dst
    $lbl = $m.Label

    Write-Host "`n--- [$lbl] ---" -ForegroundColor Cyan
    Write-Host "  Nguon: $src"
    Write-Host "  Dich : $dst"

    if (-not (Test-Path -LiteralPath $src)) {
        Write-Host "  [BO QUA] Khong ton tai tren o C:." -ForegroundColor DarkGray
        continue
    }

    $srcItem = Get-Item -LiteralPath $src -Force
    if ($srcItem.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        Write-Host "  [DA XONG] Da la Junction tro sang: $($srcItem.Target -join ', ')" -ForegroundColor Green
        continue
    }

    $dstParent = Split-Path -Path $dst -Parent
    New-Item -ItemType Directory -Force -Path $dstParent | Out-Null

    # 3a. Sync missing/changed files only (already-copied files in 6000.7.1f1 are skipped INSTANTLY!)
    Write-Host "  [1/4] Dang dong bo file sang o D:..." -ForegroundColor White
    $rcLog = "D:\The-game\move_unity_robocopy_last.log"
    $robocopyArgs = @($src, $dst, "/E", "/COPY:DAT", "/DCOPY:DAT", "/XJ", "/FFT", "/R:2", "/W:1", "/MT:8", "/NFL", "/NDL", "/NP", "/LOG:$rcLog")
    & robocopy @robocopyArgs | Out-Null
    $rc = $LASTEXITCODE
    Write-Host "  Robocopy exit code: $rc"
    if ($rc -ge 8) {
        Write-Host "  [LOI] Robocopy gap loi (exit code $rc). Chi tiet cuoi file log:" -ForegroundColor Red
        Get-Content $rcLog -Tail 25 | ForEach-Object { Write-Host "    $_" -ForegroundColor Red }
        Write-Host "  Giu nguyen thu muc goc de an toan!" -ForegroundColor Yellow
        Finish 1
    }

    # 3b. Fast file count check via .NET Directory API (much faster than Get-ChildItem)
    Write-Host "  [2/4] Dang kiem tra so luong file..." -ForegroundColor White
    $srcCount = Fast-CountFiles $src
    $dstCount = Fast-CountFiles $dst
    Write-Host "  So file -> Nguon: $srcCount | Dich: $dstCount"
    if ($dstCount -lt $srcCount) {
        Write-Host "  [LOI] So file o dich thap hon nguon ($dstCount < $srcCount). Giu nguyen goc de an toan!" -ForegroundColor Red
        Finish 1
    }

    # 3c. Rename original folder on C: to temp backup, then link Junction -> D:
    $backup = "$src.old_backup"
    if (Test-Path -LiteralPath $backup) {
        $backup = "$src.old_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
    }

    Write-Host "  [3/4] Dang doi ten tam va tao Junction sang o D:..." -ForegroundColor White
    try {
        Rename-Item -LiteralPath $src -NewName (Split-Path -Path $backup -Leaf) -ErrorAction Stop
    } catch {
        Write-Host "  [LOI] Khong doi ten duoc '$src': $($_.Exception.Message)" -ForegroundColor Red
        Write-Host "  Co the co file dang bi khoa boi ung dung khac. Thu dong het app va chay lai." -ForegroundColor Yellow
        Finish 1
    }

    try {
        New-Item -ItemType Junction -Path $src -Target $dst -ErrorAction Stop | Out-Null
    } catch {
        Write-Host "  [LOI] Tao Junction that bai: $($_.Exception.Message). Dang khoi phuc..." -ForegroundColor Red
        Rename-Item -LiteralPath $backup -NewName (Split-Path -Path $src -Leaf) -ErrorAction SilentlyContinue
        Finish 1
    }

    # Confirm junction resolves to destination before deleting backup!
    $chk = Get-Item -LiteralPath $src -Force
    if (-not ($chk.Attributes -band [IO.FileAttributes]::ReparsePoint) -or -not (Test-Path -LiteralPath $src)) {
        Write-Host "  [LOI] Xac minh Junction that bai! Dang khoi phuc..." -ForegroundColor Red
        Remove-Item -LiteralPath $src -Force -ErrorAction SilentlyContinue
        Rename-Item -LiteralPath $backup -NewName (Split-Path -Path $src -Leaf) -ErrorAction SilentlyContinue
        Finish 1
    }

    # 3d. Delete real files inside .old_backup on C: to actually free disk space
    if (-not $KeepBackup) {
        Write-Host "  [4/4] Dang xoa ban goc tren o C: ($backup)..." -ForegroundColor Yellow
        cmd /c "rd /s /q `"$backup`""
        if (Test-Path -LiteralPath $backup) {
            cmd /c "attrib -r -s -h `"$backup`" /S /D" 2>$null | Out-Null
            cmd /c "rd /s /q `"$backup`""
        }
        if (Test-Path -LiteralPath $backup) {
            Write-Host "  [CANH BAO] Chua xoa het $backup (co the con file khoa). Ban co the xoa sau." -ForegroundColor Yellow
        } else {
            Write-Host "  [OK] Da xoa sach ban goc tren o C: va tao Junction thanh cong!" -ForegroundColor Green
        }
    } else {
        Write-Host "  [OK] Da tao Junction; giu lai backup tam: $backup" -ForegroundColor Green
    }
    $totalFreedSteps++
}

# 4. Also remove UnityHub installer in Downloads if present? Keep Downloads safe (just inform).
$cAfter = [Math]::Round((Get-PSDrive C).Free / 1GB, 2)
$dAfter = [Math]::Round((Get-PSDrive D).Free / 1GB, 2)
$cGain = [Math]::Round($cAfter - $cBefore, 2)

Write-Host "`n==================================================================" -ForegroundColor Cyan
Write-Host ("HOAN TAT ({0} muc)! O C: trong {1} GB (+{2} GB) | O D: trong {3} GB" -f $totalFreedSteps, $cAfter, $cGain, $dAfter) -ForegroundColor Green
Write-Host "Tat ca du lieu that hien nam tai:" -ForegroundColor White
Write-Host "  - D:\Unity\Hub\Editor" -ForegroundColor White
Write-Host "  - D:\UnitySettings  (Hub, Editor, Local, LocalLow, Roaming, .android, .unity)" -ForegroundColor White
Write-Host "  - D:\UnityCache     (.gradle)" -ForegroundColor White
Write-Host "Luu y: Rieng goi cai Unity Hub MSIX (trong C:\Program Files\WindowsApps) do Windows bao ve nen giu nguyen." -ForegroundColor DarkGray
Write-Host "==================================================================" -ForegroundColor Cyan
Finish 0
