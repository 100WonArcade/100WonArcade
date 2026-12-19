# 100 Won Arcade

A colourful launcher for [MAME](https://www.mamedev.org/) — for people who grew up feeding 100-won coins into arcade cabinets.
한 판 100원, 그 시절 오락실 그대로. MAME용 오락실 런처입니다.

> This project is not affiliated with MAMEDev. MAME is a registered trademark of Gregory Ember.
> No ROMs, BIOS files or MAME itself are included — use your own legally obtained files.

## Download
Grab `100WonArcade.zip` from **Releases**, unzip, and run `100WonArcade.exe`.
Put it next to `mame.exe` and it finds MAME by itself.

## Features
- Game list straight from `mame -listxml` (coin-operated arcade games only), list / card views, search
- Folder tree: genre (catver.ini), maker, year, players, screen, controls, favourites, recently played, your own folders
- Import M+GUI / MAMEUI folder files, Korean names lists
- Snapshot / title / cabinet / flyer / marquee / PCB / control panel pictures, looping video snaps
- History, move lists (command.dat) and story.dat
- 8 languages, 4 themes, your own background pictures (`backgrounds` folder)

## Build
Windows + .NET 8 SDK: run `만들기.bat`, or
`dotnet publish HundredWonArcade/HundredWonArcade.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true`
