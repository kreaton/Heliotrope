# Third-party notices

**Heliotrope** is © 2026 Per Hejndorf and is licensed under the [MIT License](LICENSE), except where stated below. This file lists the third-party components and assets it uses, each under its own licence. Licence texts and copyright notices are kept by the upstream projects at the *Source* links; where a licence requires its notice to travel with binaries, the upstream package already carries it.

_Last reviewed: 2026-12-29. Versions are the ones resolved in this repository at that date; Dependabot keeps them current, so check the project files for the exact version of a given release._

## Libraries included in the application

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| .NET runtime and Blazor WebAssembly (shipped in `_framework/`) | 10.0 | MIT | [dotnet/runtime](https://github.com/dotnet/runtime), [dotnet/aspnetcore](https://github.com/dotnet/aspnetcore) | No |
| Microsoft.AspNetCore.Components.WebAssembly | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.WebAssembly/10.0.16) | No |
| Leaflet (vendored in `src/Heliotrope/wwwroot/lib/leaflet`) | 1.9.4 | BSD-2-Clause | [Leaflet/Leaflet](https://github.com/Leaflet/Leaflet) | No |

<details>
<summary>Indirect (transitive) dependencies — 27 packages</summary>

These packages are pulled in by the libraries above and are shipped with the application. All are used unmodified.

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Microsoft.AspNetCore.App.Internal.Assets | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.App.Internal.Assets/10.0.16) | No |
| Microsoft.AspNetCore.Authorization | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Authorization/10.0.16) | No |
| Microsoft.AspNetCore.Components | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components/10.0.16) | No |
| Microsoft.AspNetCore.Components.Analyzers | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Analyzers/10.0.16) | No |
| Microsoft.AspNetCore.Components.Forms | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Forms/10.0.16) | No |
| Microsoft.AspNetCore.Components.Web | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Web/10.0.16) | No |
| Microsoft.AspNetCore.Metadata | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Metadata/10.0.16) | No |
| Microsoft.Extensions.Configuration | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration/10.0.16) | No |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Abstractions/10.0.16) | No |
| Microsoft.Extensions.Configuration.Binder | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Binder/10.0.16) | No |
| Microsoft.Extensions.Configuration.FileExtensions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.FileExtensions/10.0.16) | No |
| Microsoft.Extensions.Configuration.Json | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Json/10.0.16) | No |
| Microsoft.Extensions.DependencyInjection | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection/10.0.16) | No |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection.Abstractions/10.0.16) | No |
| Microsoft.Extensions.Diagnostics | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics/10.0.16) | No |
| Microsoft.Extensions.Diagnostics.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Diagnostics.Abstractions/10.0.16) | No |
| Microsoft.Extensions.FileProviders.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.FileProviders.Abstractions/10.0.16) | No |
| Microsoft.Extensions.FileProviders.Physical | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.FileProviders.Physical/10.0.16) | No |
| Microsoft.Extensions.FileSystemGlobbing | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing/10.0.16) | No |
| Microsoft.Extensions.Logging | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Logging/10.0.16) | No |
| Microsoft.Extensions.Logging.Abstractions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Abstractions/10.0.16) | No |
| Microsoft.Extensions.Options | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Options/10.0.16) | No |
| Microsoft.Extensions.Options.ConfigurationExtensions | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Options.ConfigurationExtensions/10.0.16) | No |
| Microsoft.Extensions.Primitives | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Primitives/10.0.16) | No |
| Microsoft.Extensions.Validation | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.Extensions.Validation/10.0.16) | No |
| Microsoft.JSInterop | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.JSInterop/10.0.16) | No |
| Microsoft.JSInterop.WebAssembly | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.JSInterop.WebAssembly/10.0.16) | No |

</details>

## Build, test and tooling (not distributed)

| Library | Version | Licence | Source | Modified |
|---|---|---|---|---|
| Microsoft.AspNetCore.Components.WebAssembly.DevServer | 11.0.1 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.WebAssembly.DevServer/11.0.1) | No |
| Microsoft.NET.ILLink.Tasks | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.NET.ILLink.Tasks/10.0.16) | No |
| Microsoft.NET.Sdk.WebAssembly.Pack | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.NET.Sdk.WebAssembly.Pack/10.0.16) | No |

## Online services

| Service | Used for | Terms |
|---|---|---|
| [OpenStreetMap](https://www.openstreetmap.org/copyright) tiles | The map | Map data © OpenStreetMap contributors, ODbL; [tile usage policy](https://operations.osmfoundation.org/policies/tiles/) |
| [Open-Meteo](https://open-meteo.com) | Place search and time zones | Data CC BY 4.0, free for non-commercial use; place names from [GeoNames](https://www.geonames.org) (CC BY 4.0) |
| Cloudflare Web Analytics | Anonymous page-view counts (no cookies), loaded from `static.cloudflareinsights.com` in `index.html` | [Cloudflare terms](https://www.cloudflare.com/website-terms/) and [privacy policy](https://www.cloudflare.com/privacypolicy/) |
| Google Maps | Only a link that opens Street View on Google's own page | Google's terms apply there |

## Algorithms and reference data

- Sun and moon positions follow the methods and coefficients in Jean Meeus, *Astronomical Algorithms* (2nd ed.). The code was written for this project.
- The tests compare with times from the US Naval Observatory's Astronomical Applications API (US government work).

## Icons, images, audio and video

| Asset(s) | Origin | Licence |
|---|---|---|
| `art/icon.svg` and the PNG icons in `src/Heliotrope/wwwroot/icons/` | Drawn as SVG for this project with an AI coding agent, rendered by `tools/make-icons.ps1`. No image-generation tool was used | MIT, like the project |
| `images/banner.png` | Screenshot of the app; the map in it is © OpenStreetMap contributors | ODbL attribution for the map |
| `src/Heliotrope/wwwroot/bmc-logo.svg` | Buy Me a Coffee logo | Trademark of its owner, used to link to the service |
| `src/Heliotrope/wwwroot/lib/leaflet/images/` | Leaflet 1.9.4 marker and control images | BSD-2-Clause (Leaflet) |

There is no audio or video.

## Trademarks

Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.
