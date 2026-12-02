# Starts the freshly built app, waits for its window, and captures it with PrintWindow.
# Runs on the GitHub Windows runner, so no interactive desktop is needed.

$ErrorActionPreference = 'Stop'

$exe = Join-Path $PWD 'Politanism\bin\Release\Politanism.exe'
if (-not (Test-Path $exe)) { throw "Build output missing: $exe" }

New-Item -ItemType Directory -Force -Path 'docs' | Out-Null

Add-Type -AssemblyName System.Drawing

Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class Win32Screen
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint flags);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int cmd);
}
'@

function Capture-Politanism {
    param(
        [string[]] $Arguments = @(),
        [string] $OutFile
    )

    Write-Host "Starting $exe $($Arguments -join ' ')"
    if ($Arguments.Count -gt 0) {
        $proc = Start-Process -FilePath $exe -ArgumentList $Arguments -PassThru
    }
    else {
        $proc = Start-Process -FilePath $exe -PassThru
    }

    Start-Sleep -Seconds 4

    $proc.Refresh()
    if ($proc.HasExited) {
        throw "Politanism exited on startup with code $($proc.ExitCode) - it crashed before drawing anything."
    }

    $hwnd = [IntPtr]::Zero
    for ($i = 0; $i -lt 30 -and $hwnd -eq [IntPtr]::Zero; $i++) {
        Start-Sleep -Milliseconds 500
        $proc.Refresh()
        if ($proc.HasExited) { throw "Politanism exited while waiting for its window (code $($proc.ExitCode))." }
        $hwnd = $proc.MainWindowHandle
    }

    if ($hwnd -eq [IntPtr]::Zero) { throw 'Politanism started but never created a window.' }

    [Win32Screen]::ShowWindow($hwnd, 5) | Out-Null
    Start-Sleep -Seconds 3

    $rect = New-Object Win32Screen+RECT
    [Win32Screen]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) { throw "Window reported no size ($width x $height)." }

    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    $captured = [Win32Screen]::PrintWindow($hwnd, $hdc, 2)
    $graphics.ReleaseHdc($hdc)
    $graphics.Dispose()

    if (-not $captured) { throw 'PrintWindow failed.' }

    $bitmap.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()

    $proc.Kill()
    $proc.Dispose()
    Write-Host "Captured $width x $height to $OutFile"
}

Capture-Politanism -Arguments @() -OutFile (Join-Path $PWD 'docs\preview.png')
Start-Sleep -Seconds 1
Capture-Politanism -Arguments @('--page', 'editor') -OutFile (Join-Path $PWD 'docs\preview-editor.png')
