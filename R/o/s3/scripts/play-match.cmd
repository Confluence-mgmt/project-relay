@rem Double-click this to play a whole match. It runs play-match.ps1 beside it. Windows opens a .ps1 as text on a double-click. The bots are beginners. Better ones: play-match -Bots regular. Another hero: play-match -Hero kite
@powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0play-match.ps1" %*
