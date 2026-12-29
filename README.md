<div align="center">

<h1>StarClipper</h1>

<p>Lockheed Missiles and Space Company's 1971 stage-and-one-half LS 200-10 STAR Clipper lifting-body spaceplane for Kerbal Space Program 1.12.5 at 0.64x Kerbal scale.</p>

<p>
  <img src="https://img.shields.io/badge/KSP-1.12.5-0f172a?style=flat-square" alt="KSP 1.12.5">
  <img src="https://img.shields.io/badge/version-0.1.0-0284c7?style=flat-square" alt="Version 0.1.0">
  <img src="https://img.shields.io/badge/.NET-4.7.2-1e293b?style=flat-square" alt=".NET 4.7.2">
  <img src="https://img.shields.io/badge/B9PartSwitch-required-334155?style=flat-square" alt="B9PartSwitch required">
  <img src="https://img.shields.io/badge/1x%20RSS%20%2B%20SMURFF-balanced-334155?style=flat-square" alt="1x RSS and SMURFF balanced">
  <img src="https://img.shields.io/badge/license-MIT-15803d?style=flat-square" alt="License MIT">
</p>

<p>
  <a href="#overview">Overview</a> |
  <a href="#part-and-iva-catalog">Parts and IVA</a> |
  <a href="#flight-control-and-staging-systems">Flight systems</a> |
  <a href="#rss-and-smurff-mission-budgets">Mission budgets</a> |
  <a href="#historical-lineage">Historical lineage</a> |
  <a href="#installation">Installation</a> |
  <a href="#building-from-source">Build</a>
</p>

<img src="docs/renders/01-LaunchStack-Context.png" alt="StarClipper LS 200-10 launch stack with wraparound V-droptank" width="900">

</div>

## Overview

StarClipper recreates Lockheed's June 1971 `LS 200-10` STAR Clipper lifting-body orbiter and wraparound V-droptank for Kerbal Space Program 1.12.5 at `0.64x` Kerbal scale. The orbiter spine measures `30.50 m` long and `9.517 m` wide across the aft body, expanding to `14.415 m` span across the 60-degree canted lifting wings. Twelve `.mu` models totaling `121,090` triangles use `58` box and capsule colliders, zero mesh colliders, and twelve ReStock-matched DDS textures occupying `45.67 MiB` VRAM.

Flight handling and staging intentionally use **pure standard Stock KSP modules** with zero overcomplicated gimmicks: native `ModuleLiftingSurface` and `ModuleControlSurface` on the delta lifting body, thick 60-degree auto-canted wings with seamless integrated control surfaces, and compact `-10%` ventral body flap, paired with a normal `ModuleDecouple` + 4x integrated UP-FORWARD Sepratron solid separation motors on the wraparound V-droptank. Only the radiator-interlocked payload bay doors use a lightweight C# `PartModule`. Balance is tuned natively for 1x Real Solar System with SMURFF while keeping stock LFO fallbacks when CryoTanks is not installed.

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/renders/02-Orbiter-Approach-3Quarter.png" alt="StarClipper orbiter three-quarter approach view" width="100%">
      <br><sub>Orbiter in LI-1500 silica TPS finish with canted tip fins</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/renders/03-Orbiter-OpenBay-and-9Engines.png" alt="StarClipper open payload bay and recessed engine cove" width="100%">
      <br><sub>12 m payload bay with radiator doors and recessed engine cove</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/renders/04-Staging-60deg-Sweep.png" alt="StarClipper UP-FORWARD Sepratron V-tank separation and compact Stock body flap" width="100%">
      <br><sub>28-deg UP-FORWARD Sepratron V-droptank separation & compact Stock body flap</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/renders/06-Kerbal-4Seat-IVA.png" alt="StarClipper four-seat flight deck IVA with six stock gauges" width="100%">
      <br><sub>Four-seat flight deck IVA with six live stock instruments</sub>
    </td>
  </tr>
</table>

| Property | Value |
|---|---|
| Target game | Kerbal Space Program 1.12.5 |
| Runtime framework | .NET Framework 4.7.2 |
| Required dependencies | `ModuleManager` and `B9PartSwitch` |
| Optional integrations | `CryoTanks`, `SMURFF`, `RealSolarSystem`, `RocketMotorMenagerie`, `Waterfall`, `z_BetterRCS`, `CommunityTechTree`, `Firefly`, `zzz_Deferred` |
| Orbiter dimensions | `30.50 m` long, `14.415 m` wing span, `2.60 x 11.20 m` cleared payload bay |
| Orbiter TPS finishes | Three B9PartSwitch liveries: `LS200_LI1500`, `L2S112_Metallic`, and `FullDark` |

## Part and IVA catalog

All eight orbiter thermal-protection parts share `scOrbiterTPS` finish switching across `1971 LS 200-10` LI-1500 silica tiles, `1969 L2S-112` metallic Rene 41, and `FullDark` high-crossrange charcoal.

| Part ID | Display name | Key geometry | Dry mass | Cost | Propulsion, capacity, and modules |
|---|---|---|---:|---:|---|
| `sc_cockpit` | SC-200 Forward Fuselage and Flight Deck | `11.00 m` long, `s = 0.00` to `11.00 m` | `6.65 t` (`3.325 t` SMURFF) | `32,100` | 4 crew, `sc_cockpit_iva`, `1,600` EC, `380` MonoPropellant, 12 flush RCS (`5.0 kN`, `285/120 s`), `55/45/35` reaction wheel, `12 EC/s` hydrolox fuel cell, `scNoseBallast` `+0 / +0.5 / +1.0 t`, `2600 / 2950 K`. |
| `sc_payloadBay` | SC-200 Delta Lifting-Body Payload Bay | `12.00 m` long, `2.81 x 2.88 x 11.7 m` bay | `4.20 t` | `19,500` | `125 deg` dual doors (`4.5 s`) bound to `ModuleCargoBay`, `12,000` radiator, `14,000` vol LH2/Ox chine tanks (`28.26 t`) or `5,800` vol stock LFO fallback, `deflectionLiftCoeff = 3.30`. |
| `sc_aftFuselage` | SC-200 Aft Fuselage and Deep Recessed Engine Bay | `7.50 m` long, `1.35 m` deep cove | `4.10 t` | `27,600` | `240` MonoPropellant, 14 flush 6-DOF RCS (`5.5 kN`, total orbiter 26 cavities), dorsal `vtankPivot` node, `16,000` vol LH2/Ox aft tank (`32.30 t`: `24.2 t` ascent plus `8.1 t` OMS) or `6,700` vol stock LFO, `deflectionLiftCoeff = 3.70`. |
| `sc_tipFinL` and `sc_tipFinR` | SC-200 Canted Lifting Wing and Tip Fin | `60 deg` auto-canted thick airfoil (`0.48 -> 0.21 m`), `4.65 m` span | `1.05 t` each | `5,600` each | Pure Stock `ModuleControlSurface` on seamless integrated `CtrlSurfacePivot` (`3.00` lift coeff, `+-24 deg` range, `34%` area, cleared `-36..+36 deg` against wing & hull). |
| `sc_bodyFlap` | SC-200 Compact Split Ventral Body Flap | `6.58 m` split span (`-10%`), `1.44 m` chord, neutral `0 deg` | `0.86 t` | `5,400` | Pure Stock `ModuleControlSurface` on `TrimFlapPivot` (`3.02` lift coeff, `+-20 deg` pitch/trim/deploy range, `2600 / 2850 K` rating, `0.94` emissivity). |
| `sc_vTank` | SC-200 Wraparound V-Droptank & Separation Motors | Twin `4.00 m` x `31.40 m` legs, `9.98 deg` half-spread, 4x Sepratrons | `2.10 t` base | `46,000` | `244,000` vol (`492.6 t` LH2/Ox, `96.07%` wet mass fraction under SMURFF), `0.00 deg` CoM-to-thrust alignment, normal `ModuleDecouple` + 4x integrated `360 kN` UP-FORWARD (`28 deg`) `SolidFuel` separation SRMs (`48` SF), three liveries (`SOFI_Orange`, `Painted_White`, `Bare_Al2219`). |
| `sc_engine_rs25_53` | SC-25-53 'Clipper' Shuttle-Mount Sustainer | `2.04 m` bell, `2.27 m` STS dome | `3.75 t` (`1.406 t` SMURFF) | `48,000` | `1,935 kN` base (`2,902.5 kN` vac / `2,517.7 kN` SL under SMURFF, `2,950 kN` without SMURFF), `445 / 386 s` Isp, `+-3.0 deg` gimbal. Clones `rmm_cotopaxi` if RocketMotorMenagerie is installed or uses bundled fallback mesh. |
| `sc_engine_oms_rl10` | SC-10A 'Clipper-OMS' Orbital Maneuvering Engine | `0.71 m` bell | `0.17 t` | `5,200` | `45 kN` base (`67.5 kN` SMURFF; four engines deliver `270 kN`), `442 / 160 s` Isp, `+-7.0 deg` gimbal, `1.2 EC/s` alternator. |
| `sc_gearNose` and `sc_gearMain` | SC-200 Flush Retractable Nose and Main Gear | `0.32 m` nose and `0.42 m` main twin wheels | `0.30 t` / `0.50 t` | `2,400` / `3,200` | Ceramic flush gear doors (`21.5 cm` nose and `17.6 cm` main stow depth), steerable nose gear (`32 deg` to `10 deg`), `22.77 deg` neutral tailscrape angle. |

### Four-seat flight deck IVA

`Spaces/sc_cockpit_iva.cfg` loads `sc_cockpit_iva.mu` strictly on Unity Layer 16 `InternalSpace` with at least `50 mm` hull clearance, four exterior-matched windows, four helmetless crew seats named `Commander Left`, `Pilot Right`, `Mission Specialist 1`, and `Mission Specialist 2` with dedicated portrait cameras, and six live stock `PROP` gauges including two `NavBall` instruments, `AltimeterThreeHands`, `RadarAltimeter`, `VSI`, and `IndicatorPanel`.

## Flight control and staging systems

```mermaid
flowchart LR
    S[Single Stage Event on sc_vTank] --> D[Normal ModuleDecouple\n120 kN dorsal push]
    S --> M[4x Integrated Sepratron SRMs\n360 kN at 28 deg UP-FORWARD]
    D & M --> C[Clean separation UP & FORWARD\nclearing thick wings and fuselage]
```

- **Pure Stock KSP Spaceplane Controls (`sc_bodyFlap`, `sc_tipFinL`, `sc_tipFinR`).** Both thick 60-degree auto-canted wings and the compact `-10%` (`6.58 m`) ventral body flap use standard Stock KSP `ModuleControlSurface` with custom hypersonic-to-subsonic Mach-matched lift/drag curves shared identically across the 3-part delta lifting body (`sc_cockpit`, `sc_payloadBay`, `sc_aftFuselage`). Pitch, yaw, roll, authority limiter, and deploy work natively like any standard KSP aircraft — statically stable across `10 deg` landing approach (`171–185 kts`, `L/D 5.45`) through `Mach 22` high-AoA reentry (`34–45 deg`, `L/D 1.96`).
- **Normal Decoupler + 4x Integrated UP-FORWARD Sepratrons (`sc_vTank`).** Triggered in a single normal stage icon: standard `ModuleDecouple` (`120 kN`) fires simultaneously with four balanced outboard solid separation motors (`360 kN`, `48` SolidFuel, `ActivatesEvenIfDisconnected = True`, `exhaustDamage = False`), pushing the empty V-droptank cleanly **UP (`88%`) and FORWARD (`46%`)** away from the orbiter and canted wings.
- **Payload bay doors (`ModuleStarClipperPayloadDoors`).** Implements `IScalarModule` with smooth-step dual doors opening up to `125 deg` over `4.5 s`, driving `ModuleCargoBay` shielding and shutting down the bay radiator automatically whenever door opening drops below `70%`.

## RSS and SMURFF mission budgets

Verified for 1x Real Solar System with SMURFF and CryoTanks using the three sustainer plus four OMS configuration:

| Mission profile | Payload mass | Launch GLOW | Sea-level T/W | Ascent delta-V | Remaining OMS delta-V |
|---|---:|---:|---:|---:|---:|
| `55 deg` inclination, `270 nm` reference | `12.0 t` | `610.8 t` | `1.26` | `10,228 m/s` | `846 m/s` |
| Due East low Earth orbit | `20.0 t` | `618.8 t` | `1.24` | `9,644 m/s` | `709 m/s` |
| Heavy Due East low Earth orbit | `25.0 t` | `623.8 t` | `1.23` | `9,326 m/s` | `644 m/s` |

## Historical lineage

<details>
<summary>Lockheed LS 200-10 full-scale NASA contract NAS8-26362 June 1971 baseline</summary>

StarClipper is modeled from six primary Lockheed Missiles and Space Company NASA NTRS engineering reports, including `LMSC-A959837`, `LMSC-A989142`, `LMSC-A989204`, `LMSC-A990949`, and `LMSC-A995931`, tracing Max Hunter's 1966 to 1971 STAR Clipper lineage:

- **Full-scale geometry.** `47.70 m` orbiter length, `28.04 m` fin span, `78 deg` leading-edge sweep, `4.57 x 18.29 m` payload bay, `69.80 m` composite stack height, and twin `8.23 x 58.52 m` Al-2219-T81 wraparound V-droptank legs reaching `96.51%` gross wet mass fraction.
- **Full-scale mass and propulsion.** `1,731.1 t` GLOW, `133.5 t` orbiter dry mass, nine `612,000 lbf` vacuum SSME-class sustainers, two `RL10A-3-3A` OMS engines, forty `1,500 lbf` GH2/GO2 RCS thrusters, and six deployable `JTF-22-A4` turbofans.
- **Aerothermodynamics.** Backed by `3,712` wind-tunnel hours, achieving `1.87` hypersonic L/D for `1,100 nm` crossrange at `34 deg` entry AoA, `5.45` to `5.85` subsonic L/D, a Tantalum-10W nose cap rated to `2,800 deg F`, and `LI-1500` rigid silica tiles rated to `2,300 deg F`.
- **Program impact.** Lower total program cost of `$6.6B` to `$6.8B` compared to `$9.0B` to `$9.8B` for two-stage fully reusable designs convinced NASA and OMB to adopt an expendable external propellant tank for the Space Shuttle, while Lockheed's delta lifting-body lineage later led to the `X-33` and `VentureStar`.

</details>

## Installation

1. Install `ModuleManager` and [B9PartSwitch](https://github.com/blowfishpro/B9PartSwitch).
2. Install `CryoTanks`, `SMURFF`, `RocketMotorMenagerie`, `Waterfall`, and `z_BetterRCS` for full hydrolox, RSS, and plume support.
3. Download the latest release archive from [GitHub Releases](https://github.com/rafonium/StarClipper/releases) and extract `StarClipper` into `GameData/`.

## Building from source

Targets `.NET Framework 4.7.2` against KSP 1.12.5 core assemblies with zero third-party DLL compile dependencies.

From the `ksp-mod-dev` workspace root:

```powershell
.\ksp-dev.cmd build StarClipper -Configuration Release
```

## License

Released under the [MIT License](LICENSE). Copyright 2026 rafonium.
