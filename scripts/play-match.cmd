@rem Double-click this to play a whole match. It runs play-match.ps1 beside it. Windows opens a .ps1 as text on a double-click. Easier bots: play-match -Bots beginner. Another hero: play-match -Hero kite
@powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0play-match.ps1" %*
