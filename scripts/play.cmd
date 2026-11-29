@echo off
rem Double-click to play the Godot game on Windows (see play-godot.ps1).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0play-godot.ps1" %*
