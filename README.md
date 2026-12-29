# Heliotrope

![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![Installable web app](https://img.shields.io/badge/PWA-installable-lightgrey)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/Heliotrope?style=flat&logo=github&color=yellow)](https://github.com/kreaton/Heliotrope/stargazers)

⭐ If Heliotrope helps you catch the light, [star it on GitHub](https://github.com/kreaton/Heliotrope). It's free, made by one developer, and stars are how other people find it. I'd also be grateful if you [buy me a coffee ☕](https://www.buymeacoffee.com/phejndorf) to show your appreciation.

![Heliotrope: the sun and moon paths on the map](images/banner.png)

**See where the sun and moon are, at any time and any place: for photography, events, gardens and solar panels.**

▶️ **Try it:** <https://kreaton.github.io/Heliotrope/>

It is a Blazor WebAssembly app (.NET 10) that runs entirely in the browser, with no server or backend. Your places, notes and settings are saved in the browser.

## What's in it

- **Map**: a compass over the map with the sun and moon paths, rise and set directions, and the solstice and equinox paths. Each can be switched on and off. Click or tap the map to move.
- **Sky**: the same paths in perspective. Drag to look around and pinch to zoom, or use the phone's camera and motion sensors to see them over your surroundings. A button opens Google Street View facing the sun.
- **Calendar**: rise and set times, day length and moon phases by month, with all events and an hourly table for each day.
- **Shadow**: how long a shadow is and where it falls, or how tall something is from its shadow.
- **Alerts**: twilight, golden hour, blue hour, rise, set, moon phases, perigee and apogee, as a calendar file with reminders or as browser notifications.
- **Places**: search by name, paste coordinates, use your location, and save places with notes.

## Caveats

- Rise and set times are for a flat horizon at sea level. Hills and buildings are not taken into account.
- The camera view is only as good as the phone's compass, which often points to magnetic rather than true north. Drag sideways, or use *Line up with the sun*, to correct it.
- Browser notifications only come while the app is open. Use the calendar file for reminders you depend on.
- The app needs a connection to load, and for the map and the place search.
- The live site counts page views with Cloudflare Web Analytics, without cookies. Your places and notes are not part of that.

## Project layout

```
Heliotrope.slnx
src/Heliotrope/
  Models/            Astronomy, day and moon events, shadows, coordinates, calendar file (plain C#, no Blazor)
  Components/        Compass, time bar, moon disc, event list
  Pages/             Map, sky, calendar, shadow, alerts, places
  Services/          Place and time, place search, alerts, browser access
  BuildInfo.cs       Version, build time and commit shown in the footer
  wwwroot/           Host page, css/app.css, js/tracker.js (map, sky view, sensors), Leaflet, icons
tests/Heliotrope.Tests/   Checks the model code without a browser
art/icon.svg         Source of the app icon
tools/               make-icons.ps1 and make-banner.ps1
```

## Running locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/Heliotrope
```

Then open http://localhost:5196. The camera and motion sensors need HTTPS on a phone, so try those on the published site.

Stop the app before building it again. A running dev server keeps the list of files it started with, and after a rebuild the page can hang while loading.

## Tests

```bash
dotnet run --project tests/Heliotrope.Tests
```

The checks compare positions with the worked examples in Meeus, and rise, set, transit and phase times with the US Naval Observatory. They also cover polar days, daylight saving time, shadows, pasted coordinates and the calendar file. The exit code is the number of failed checks.

## Publishing

Pushing to `main` runs the tests, builds the app and deploys it to GitHub Pages (<https://kreaton.github.io/Heliotrope/>) with [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml). The version is `1.0.<run number>`, set in [`Directory.Build.props`](Directory.Build.props).

Pages serves the app from `/Heliotrope/`, so the workflow rewrites `<base href="/" />` in `index.html` to match.

## Icons and banner

Both are made with Windows PowerShell and headless Edge:

```bash
powershell -File tools/make-icons.ps1
powershell -File tools/make-banner.ps1   # with the app running on localhost:5196
```

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/Heliotrope/blob/changelog/CHANGELOG.md) for what changed in each deployed version. It is rebuilt from the commit history after every deploy (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

Heliotrope is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by OpenStreetMap, Open-Meteo, Cloudflare, Google, Apple, Microsoft or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library, font and online service the project uses, with version, licence, source and whether it was modified. It also records where the icons, images, audio and video came from and how they are licensed.
<!-- notices:end -->
