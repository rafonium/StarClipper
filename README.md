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
  <a href="#flight-control-and-staging-plugin">Flight systems</a> |
  <a href="#rss-and-smurff-mission-budgets">Mission budgets</a> |
  <a href="#historical-lineage">Historical lineage</a> |
  <a href="#installation">Installation</a> |
  <a href="#building-from-source">Build</a>
</p>

<img src="docs/renders/01-LaunchStack-Context.png" alt="StarClipper LS 200-10 launch stack with wraparound V-droptank" width="900">

</div>

## Overview

StarClipper recreates Lockheed's June 1971 `LS 200-10` STAR Clipper lifting-body orbiter and wraparound V-droptank for Kerbal Space Program 1.12.5 at `0.64x` Kerbal scale. The orbiter spine measures `30.50 m` long and `9.517 m` wide across the aft body, expanding to `14.474 m` span across the 30-degree outward-canted tip fins. Twelve `.mu` models totaling `112,206` triangles use 60 box and capsule colliders, zero mesh colliders, and twelve ReStock-matched DDS textures occupying `45.67 MiB` VRAM.

Four custom `PartModule` classes drive Lockheed's 60-degree over-the-shoulder V-tank staging mechanism, split ventral body-flap trim and damping, canted tip-fin rudders with high-AoA bank coordination and split speed brakes, and radiator-interlocked payload bay doors. Balance is tuned natively for 1x Real Solar System with SMURFF while keeping stock LFO fallbacks when CryoTanks is not installed.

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
      <img src="docs/renders/04-Staging-60deg-Sweep.png" alt="StarClipper 60-degree over-the-shoulder V-tank staging" width="100%">
      <br><sub>60-degree over-the-shoulder wraparound V-droptank staging</sub>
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
| Orbiter dimensions | `30.50 m` long, `14.474 m` fin span, `2.60 x 11.20 m` cleared payload bay |
| Orbiter TPS finishes | Three B9PartSwitch liveries: `LS200_LI1500`, `L2S112_Metallic`, and `FullDark` |

## Part and IVA catalog

All eight orbiter thermal-protection parts share `scOrbiterTPS` finish switching across `1971 LS 200-10` LI-1500 silica tiles, `1969 L2S-112` metallic Rene 41, and `FullDark` high-crossrange charcoal.

| Part ID | Display name | Key geometry | Dry mass | Cost | Propulsion, capacity, and modules |
|---|---|---|---:|---:|---|
| `sc_cockpit` | SC-200 Forward Fuselage and Flight Deck | `11.00 m` long, `s = 0.00` to `11.00 m` | `6.65 t` (`3.325 t` SMURFF) | `32,100` | 4 crew, `sc_cockpit_iva`, `1,600` EC, `380` MonoPropellant, 12 flush RCS (`5.0 kN`, `285/120 s`), `55/45/35` reaction wheel, `12 EC/s` hydrolox fuel cell, `scNoseBallast` `+0 / +0.5 / +1.0 t`, `2600 / 2950 K`. |
| `sc_payloadBay` | SC-200 Delta Lifting-Body Payload Bay | `12.00 m` long, `2.81 x 2.88 x 11.7 m` bay | `4.20 t` | `19,500` | `125 deg` dual doors (`4.5 s`) bound to `ModuleCargoBay`, `12,000` radiator, `14,000` vol LH2/Ox chine tanks (`28.26 t`) or `5,800` vol stock LFO fallback, `deflectionLiftCoeff = 3.30`. |
| `sc_aftFuselage` | SC-200 Aft Fuselage and Deep Recessed Engine Bay | `7.50 m` long, `1.35 m` deep cove | `4.10 t` | `27,600` | `240` MonoPropellant, 14 flush 6-DOF RCS (`5.5 kN`, total orbiter 26 cavities), dorsal `vtankPivot` node, `16,000` vol LH2/Ox aft tank (`32.30 t`: `24.2 t` ascent plus `8.1 t` OMS) or `6,700` vol stock LFO, `deflectionLiftCoeff = 3.70`. |
| `sc_tipFinL` and `sc_tipFinR` | SC-200 Canted Lifting Wing and Tip Fin | `30 deg` outward cant, `4.65 m` wing span | `1.05 t` each | `5,600` each | `ClarkY` lifting surface (`3.20` lift coeff), `ModuleStarClipperTipFin` `+-25 deg` rudder (`4.5 m^2`) and `45 deg` split speed brake (`2.2 m^2`). |
| `sc_bodyFlap` | SC-200 Full-Span Split Ventral Body Flap | `7.30 m` split span, `1.55 m` chord, `+6.5 deg` reflex | `0.95 t` | `5,400` | `ModuleStarClipperBodyFlap` with `16 m^2` split elevon halves, `2600 / 2850 K` rating, `0.94` emissivity. |
| `sc_vTank` | SC-200 Wraparound V-Droptank and 60-Deg Pivot | Twin `4.00 m` x `31.40 m` legs, `9.98 deg` half-spread | `2.10 t` base | `46,000` | `244,000` vol (`492.6 t` LH2/Ox, `96.07%` wet mass fraction under SMURFF), `0.00 deg` CoM-to-thrust alignment, `ModuleStarClipperStaging`, three liveries (`SOFI_Orange`, `Painted_White`, `Bare_Al2219`). |
| `sc_engine_rs25_53` | SC-25-53 'Clipper' Shuttle-Mount Sustainer | `2.04 m` bell, `2.27 m` STS dome | `3.75 t` (`1.406 t` SMURFF) | `48,000` | `1,935 kN` base (`2,902.5 kN` vac / `2,517.7 kN` SL under SMURFF, `2,950 kN` without SMURFF), `445 / 386 s` Isp, `+-3.0 deg` gimbal. Clones `rmm_cotopaxi` if RocketMotorMenagerie is installed or uses bundled fallback mesh. |
| `sc_engine_oms_rl10` | SC-10A 'Clipper-OMS' Orbital Maneuvering Engine | `0.71 m` bell | `0.17 t` | `5,200` | `45 kN` base (`67.5 kN` SMURFF; four engines deliver `270 kN`), `442 / 160 s` Isp, `+-7.0 deg` gimbal, `1.2 EC/s` alternator. |
| `sc_gearNose` and `sc_gearMain` | SC-200 Flush Retractable Nose and Main Gear | `0.32 m` nose and `0.42 m` main twin wheels | `0.30 t` / `0.50 t` | `2,400` / `3,200` | Ceramic flush gear doors (`21.5 cm` nose and `17.6 cm` main stow depth), steerable nose gear (`32 deg` to `10 deg`), `22.77 deg` neutral tailscrape angle. |

### Four-seat flight deck IVA

`Spaces/sc_cockpit_iva.cfg` loads `sc_cockpit_iva.mu` strictly on Unity Layer 16 `InternalSpace` with at least `50 mm` hull clearance, four exterior-matched windows, four helmetless crew seats named `Commander Left`, `Pilot Right`, `Mission Specialist 1`, and `Mission Specialist 2` with dedicated portrait cameras, and six live stock `PROP` gauges including two `NavBall` instruments, `AltimeterThreeHands`, `RadarAltimeter`, `VSI`, and `IndicatorPanel`.

## Flight control and staging plugin

```mermaid
flowchart LR
    V[V-Tank Staging\nModuleStarClipperStaging] -->|Cut crossfeed and ignore collisions| S[Rotate PivotArm -60 deg at 28 deg/s]
    S -->|Decouple at 60 deg| R[Apply 2.8 m/s dorsal, 1.4 m/s aft, 12 deg/s pitch]
    R -->|2.5 s grace timer| C[Restore orbiter-tank collisions]
```

- **Split ventral body flap (`ModuleStarClipperBodyFlap`).** Runs in `Auto`, `Ascent` retracted to `-42 deg`, `Reentry` capped at `-5 deg` windward deflection, or `Landing` full range down to `-15 deg`. In `Auto` mode, the flap retracts automatically while the V-tank is attached or during Stage-2 ascent between `20 km` and `175 km` with throttle above `15%`, enters `Reentry` above `Mach 1.6` or `22 km`, and transitions to `Landing` below that envelope. Computes split left and right aero forces with active pitch `0.65` and roll `0.45` rate damping, reports positive `ITorqueProvider` authority to SAS and MechJeb2, contributes CoL via `ILiftProvider`, and drives thermal leading-edge glow from `800 K` to `2600 K`.
- **Canted tip fins (`ModuleStarClipperTipFin`).** Drives `+-25 deg` rudders and `45 deg` inward split speed brakes at `55 deg/s`, bound directly to KSP's `Brakes` action group. Blends active yaw rate damping at `0.75` with Space-Shuttle-style roll-to-yaw bank coordination at `0.50` whenever `sin(AoA) > 0.30` and `Mach > 1.5`, while reporting yaw authority through `ITorqueProvider`.
- **60-degree over-the-shoulder V-tank staging (`ModuleStarClipperStaging`).** Triggered via normal staging, PAW, or action group. Cuts fuel crossfeed, disables orbiter-to-tank collisions, swings `PivotArm` `-60 deg` at `28 deg/s`, decouples at `60 deg` with `2.8 m/s` dorsal, `1.4 m/s` aft, and `12 deg/s` pitch-up separation impulse, and restores collisions after `2.5 s`. Includes an editor `Preview 60 deg Swing` slider and an `Emergency Instant Jettison` fallback.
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
