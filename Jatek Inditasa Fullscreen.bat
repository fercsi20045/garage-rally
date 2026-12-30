@echo off
title Garage Rally - Fullscreen
cd /d "%~dp0"
if exist "Build\GarageRally.exe" (
    start "" "Build\GarageRally.exe" -screen-fullscreen 1
) else (
    echo A Build\GarageRally.exe nem talalhato!
    pause
)
