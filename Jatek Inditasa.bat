@echo off
title Garage Rally - Rallycross Legends
cd /d "%~dp0"
if exist "Build\GarageRally.exe" (
    start "" "Build\GarageRally.exe"
) else (
    echo A Build\GarageRally.exe nem talalhato!
    echo Nyisd meg a projektet Unityben es futtasd a Rally / Teljes epites menut.
    pause
)
