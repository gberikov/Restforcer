# Microsoft Store

The [Store workflow](../.github/workflows/store.yml) makes the package, installs, updates and removes it on x64 and ARM64,
and runs the Windows App Certification Kit. The Store signs the package itself.

## Once

1. Open a developer account at [storedeveloper.microsoft.com](https://storedeveloper.microsoft.com) and reserve the name Restforcer
   in Partner Center as an MSIX app.
2. Copy the values from Product identity to the repository variables on GitHub (Settings, Secrets and variables, Actions, Variables):

   | Variable | Value in Partner Center |
   |---|---|
   | `STORE_NAME` | Package/Identity/Name |
   | `STORE_PUBLISHER` | Package/Identity/Publisher, with `CN=` |
   | `STORE_PUBLISHER_NAME` | Package/Properties/PublisherDisplayName |

## Every version

Pushing a tag runs the workflow; it can also be started by hand. Download `store` from the results of the run and upload the
`.msixbundle` in Partner Center. The Store doesn't accept versions that start with 0, so there 0.2.0 is 1.2.0.

## Submission

- **Category:** Productivity
- **Price:** free
- **Privacy policy:** https://github.com/gberikov/Restforcer/blob/master/PRIVACY.md
- **Website:** https://github.com/gberikov/Restforcer

**Description**

> Restforcer makes you take breaks. When it's time to rest, it covers every monitor and blocks the keyboard and mouse until the
> break is over.
>
> THERE IS NO WAY OUT OF A BREAK: no skip, no postpone, no emergency exit. You are warned in advance, so that you can save your
> work. If you may need the computer at any moment, this app is not for you.
>
> • 25/5, 50/10 or 100/20 minutes of work and rest
> • Counts continuous work, where time away is rest, or goes strictly by the clock
> • Doesn't interrupt calls in the apps you choose
> • Suggests what to do in the break
> • Warns before a break in the way you choose: a timer, a card or a glow at the edges of the screen
> • Sounds before a break, when it starts and when it ends. Choose one of eight themes, use your own files or turn them off
> • OLED-friendly break screen
> • Starts with Windows. You can turn this off in Windows Settings, under Apps, Startup
> • Changes to the schedule and calls, and "quit", take effect after the next break
> • 20 languages, free and open source, no ads, no accounts

**Screenshot captions**

> 1. Time to rest: the screen, keyboard and mouse are locked until the break is over
> 2. Choose how long to work and rest, and how to count the time
> 3. 20 languages, light and dark themes, and an OLED-friendly break screen
> 4. The OLED-friendly break screen: black background and dim text

**Other languages**

[listings](listings) has the description and, below the line, the captions in the other 19 languages, under the language codes of the
Store. Keep them in step with the English text. To enter them all at once, use Export listing and Import listings in Partner Center.

**Why the app needs runFullTrust**

> Restforcer is a WPF desktop app. During a break the user has scheduled, it covers all monitors and holds back keyboard and mouse
> input with low-level hooks (SetWindowsHookEx), which only full trust desktop apps can do. It also checks which apps are using the
> microphone, through Core Audio, so as not to interrupt calls. It never records sound or input.

**Notes for certification**

> The purpose of the app is to make the user rest: during a break it blocks the keyboard and mouse on purpose, and there is no skip
> button. This is stated at the start of the description. Every break ends by itself after 5, 10 or 20 minutes. Ctrl+Alt+Del and
> Win+L always work.
>
> To see a break soonest: at the first start choose 25/5 and "Strictly by the clock", then Save. The breaks are at :25 and :55 of every
> hour and last 5 minutes. A small timer appears at the top of the screen 3 minutes before.
>
> To quit: right-click the tray icon, choose "Quit after the next break" and wait for the break to end. The app starts a second process
> of its own, which starts it again if it crashes or is killed. Removing the app stops both at once and leaves nothing behind.
