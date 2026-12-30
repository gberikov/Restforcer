# Restforcer

A Windows tray app that makes you take breaks. When it's time to rest, it covers every monitor and blocks the
keyboard and mouse until the break is over. The interface is in 20 languages.

> **There is no way out of a break.** No skip, no postpone, no emergency exit. You are warned in advance: save
> your work.

## Install

Get it from the [Microsoft Store](https://apps.microsoft.com/detail/9PFZWJGLPMS4), or with one command:

```powershell
winget install --id 9PFZWJGLPMS4 --source msstore
```

It needs 64-bit Windows 10 or 11. The Store keeps it up to date.

### Without the Store

Download the setup from the [latest release](https://github.com/gberikov/Restforcer/releases/latest) and run it:
`win-x64-Setup` for most computers, `win-arm64-Setup` for the ones with an ARM processor, such as Snapdragon. It needs no
administrator rights and nothing else. New versions appear here first.

This setup isn't signed, so Windows may warn that it protected your PC: choose "More info", then "Run anyway".

It updates itself. A new version is downloaded in the background, a notification tells you about it, and it is installed after
you restart the computer, so it never gets in the way of your work or a break.

Version 0.1.0 can't update itself and has a different setup: [remove](#remove) it first.

## How it works

- **Schedules:** 25/5, 50/10 or 100/20 minutes of work and rest.
- **Two ways to count:** after continuous work, where time away from the computer counts as rest, or strictly by the
  clock (50/10 breaks at :50 of every hour).
- **Calls are not interrupted.** While an app from your list is using the microphone, the break waits. When breaks go by the clock, only
  what is left of it follows the call, if anything. Pick
  from the ones you have installed (browsers, Zoom, Teams, Telegram, WhatsApp, WeChat, LINE and others) or add your own.
- **Ideas for the break.** Below the countdown there is a new suggestion every minute: water the plants, stretch, call
  a friend. The lists are in [ideas](ideas); see [Suggest an idea](#suggest-an-idea).
- **A gentle warning.** You choose how it looks: a small timer at the top of the screen for the last 3 minutes, a card in the
  corner 3, 2 and 1 minute before, a glow at the edges in the last minute, or a card followed by a timer. The timer and the card
  shake and flash at every full minute, to be noticed. They are seen in "Do not disturb" too and don't get in the way of the
  mouse and the keyboard.
- **Sounds.** Chimes 3, 2 and 1 minute before a break, each more uneasy than the last, a device powering down when it starts and,
  loud enough for another room, a device put on charge when it ends. Choose one of eight themes, make your own from audio files, or turn them off.
- **OLED-friendly mode.** The break screen is black and its text is barely visible. Moving the mouse or pressing a key makes the
  text brighter for a few seconds.
- **Works without a mouse.** Win+B goes to the tray, Enter on the icon opens the settings. There, Alt shows the keys, in any
  keyboard layout, and Enter saves.
- **Changes wait.** New settings and "quit" take effect after the next break. Only the first setup, the
  interface language, the warning, the sounds and OLED mode apply at once.
- **It comes back.** Killing the process or rebooting doesn't end a break. The app starts with Windows.

It doesn't need administrator rights, so it can't block Ctrl+Alt+Del or Win+L, and ending both of its processes in
Task Manager stops it. It is there to help you keep your own rule, not to lock down someone else's computer.

## Build

Needs Windows 10 or 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet publish src/Restforcer -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o artifacts
```

Put `artifacts\Restforcer.exe` where it will stay, because Windows will start it from there, and run it.

To try it safely, `dotnet run --project src/Restforcer -- --demo` works for 20 seconds, blocks for 6 and quits.

To release a version, set it in `src/Restforcer/Restforcer.csproj` and push a tag with the same number. GitHub Actions
builds the setups, tries installing and updating, and drafts the release. Installed copies get it once you publish it.
The package for the Microsoft Store is made at the same time; see [store](store/README.md).

## Suggest an idea

Edit the list of your language in [ideas](ideas) and open a pull request: one idea per line, up to 45
characters, something to do away from the screen. Installed copies pick up the change within a day or so, without an update.

The app goes online for two things only, both on GitHub: this list, once a day, and a new version, a few times a day. It sends
nothing about you, though GitHub sees your IP address, as with any download. Offline, the app uses the last list it got or the
built-in one. See the [privacy policy](PRIVACY.md).

## Translate

Arabic, Chinese (Simplified and Traditional), Dutch, English, French, German, Hindi, Indonesian, Italian, Japanese,
Kazakh, Korean, Polish, Portuguese, Russian, Spanish, Turkish, Ukrainian and Vietnamese are there. Except for English and
Russian, they are machine-made and wait for a native speaker's eye: corrections are welcome.

To add a language:

Copy `src/Restforcer/Strings.resx` to `Strings.<language code>.resx`, for example `Strings.de.resx`, and translate the
values. Do the same with `ideas/en.txt`. Then add the code to `Languages` in `src/Restforcer/Strings.cs`. `dotnet test` checks that nothing is missing.

## Remove

Choose "Quit after the next break" in the tray menu and wait for the break to end. Then remove Restforcer in Windows
Settings, under Apps. Your settings go too.

If you built it yourself, delete the exe, the `%APPDATA%\Restforcer` folder and the `Restforcer` value in
`HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.

## License

[MIT](LICENSE). The tray icon uses [H.NotifyIcon](https://github.com/HavenDV/H.NotifyIcon), and the setup and updates use
[Velopack](https://github.com/velopack/velopack), both also MIT. The break screen is set in
[Roboto](https://github.com/googlefonts/roboto-2), under the [Apache License 2.0](src/Restforcer/Fonts/LICENSE.txt).
