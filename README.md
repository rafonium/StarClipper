# StarClipper

StarClipper recreates Lockheed Missiles and Space Company's stage-and-one-half LS 200-10 STAR Clipper spaceplane for Kerbal Space Program 1.12.5 at 0.64x Kerbal scale. The mod includes 11 parts, a four-seat flight deck IVA, ReStock-matched DDS artwork, custom flight-control modules, and native balance for 1x Real Solar System with SMURFF.

![StarClipper launch stack](docs/renders/01-LaunchStack-Context.png)
![StarClipper orbiter approach](docs/renders/02-Orbiter-Approach-3Quarter.png)
![StarClipper payload bay and engine cove](docs/renders/03-Orbiter-OpenBay-and-9Engines.png)
![StarClipper 60-degree V-tank staging sweep](docs/renders/04-Staging-60deg-Sweep.png)
![StarClipper four-seat flight deck IVA](docs/renders/06-Kerbal-4Seat-IVA.png)

## Orbiter architecture

- **Three-part lifting-body spine (30.50 m).** `sc_cockpit` (0 to 11 m), `sc_payloadBay` (11 to 23 m), and `sc_aftFuselage` (23 to 30.5 m) assemble with zero hull seams. The spine includes a flat dorsal deck, flush four-pane cockpit windows, dorsal V-tank trunnion fairings, and open ventral wheel wells whose ceramic doors stow nose and main landing gear 18 to 21 cm inside the belly. Three B9PartSwitch TPS finishes are included: 1971 LI-1500 Silica, 1969 L2S-112 Metallic Rene 41, and High-Crossrange All-Charcoal.
- **Payload bay (`sc_payloadBay`).** The bay provides a 2.81 m by 2.88 m by 11.7 m clear cargo cavity with flush split radiator doors and centered internal stack nodes cleared for 2.60 m payloads.
- **Four-seat flight deck IVA (`sc_cockpit_iva`).** The interior fits inside the exterior hull with 50 mm clearance, four windows aligned to the exterior windshield, four portrait cameras (`Camera_PilotL`, `Camera_PilotR`, `Camera_SpecL`, and `Camera_SpecR`), dual throttles, and six interactive Stock flight gauges.
- **Recessed seven-engine thrust bay.** `sc_aftFuselage` contains a 1.35 m deep titanium cove that aligns all seven nozzle exits within 2.4 mm. Three `SC-25-53` sustainers (`sc_engine_rs25_53`, 3-degree gimbal, 1,935 kN vacuum base or 2,902.5 kN under SMURFF, 445 s vacuum and 386 s sea-level Isp) clone RocketMotorMenagerie's Shuttle Mount RS-25 when installed and fall back to a bundled `.mu` model otherwise. Four nested `SC-10A` RL10 OMS engines (`sc_engine_oms_rl10`, 7-degree gimbal, 45 kN vacuum base or 67.5 kN under SMURFF, 442 s vacuum Isp) handle circularization and deorbit burns.
- **Flush 26-cavity 6-DOF RCS.** Twelve forward thrusters on `sc_cockpit` and fourteen aft thrusters on `sc_aftFuselage` are recessed into the curved hull with color-matched chamfered lips and zero belly-tile openings. Plumes bind to Waterfall and upgrade automatically under `z_BetterRCS`.
- **Canted 60-degree lifting fins and automatic body flap.** Dedicated left (`sc_tipFinL`) and right (`sc_tipFinR`) fins provide vertical lift, yaw stability, active rudder force, high-AoA roll-to-yaw coordination, yaw damping, and split speed brakes via `ModuleStarClipperTipFin`. The full-span split ventral body flap (`sc_bodyFlap`, `ModuleStarClipperBodyFlap`) defaults to `Auto (Smart Flight)`: it retracts to -42 degrees during powered ascent, deploys to `Reentry (Thermal Limit)` above Mach 1.6 and 22 km, and switches to `Landing (Full)` for subsonic glide (169 to 182 knots, L/D 5.7) and 22-degree flare touchdown at 145 knots (74.5 m/s).
- **Wraparound V-droptank (`sc_vTank`).** One click snaps the constant-diameter wraparound tank onto the dorsal `vtankPivot` node of `sc_aftFuselage`. Its calibrated center-of-mass offset keeps the launch stack aligned on the three-sustainer thrust axis with 0.00-degree vertical trim, 96.07% SMURFF wet mass fraction, SOFI Orange, Moonraker White, and Bare Al-2219 liveries, and a 60-degree over-the-shoulder self-decoupling pivot managed by `ModuleStarClipperStaging`.

## VAB assembly order

1. Build the three-part spine from `sc_cockpit`, `sc_payloadBay`, and `sc_aftFuselage`.
2. Attach `sc_tipFinL`, `sc_tipFinR`, and `sc_bodyFlap` to `sc_aftFuselage`.
3. Mount three `sc_engine_rs25_53` sustainers and four `sc_engine_oms_rl10` OMS engines inside the aft cove.
4. Install `sc_gearNose` into `sc_cockpit` and two `sc_gearMain` units into `sc_aftFuselage`.
5. Snap `sc_vTank` onto the dorsal `vtankPivot` node of `sc_aftFuselage`.

## Performance in 1x RSS with SMURFF

| Mission profile | Payload | GLOW | Liftoff T/W | Ascent delta-v | OMS delta-v |
|---|---:|---:|---:|---:|---:|
| 55-degree by 270 nm reference | 12.0 t | 610.8 t | 1.26 | 10,228 m/s | 846 m/s |
| Due East LEO | 20.0 t | 618.8 t | 1.24 | 9,644 m/s | 709 m/s |
| Heavy East LEO | 25.0 t | 623.8 t | 1.23 | 9,326 m/s plus OMS assist | 644 m/s |

## Requirements and installation

Required:

- Kerbal Space Program 1.12.5
- ModuleManager
- B9PartSwitch

Optional integrations activate automatically via `:NEEDS` patches: CryoTanks, CryoEngines, SMURFF, RealSolarSystem, RocketMotorMenagerie, Waterfall, `z_BetterRCS`, Firefly, CommunityTechTree, and `zzz_Deferred`.

Installation:

1. Download `StarClipper.zip` from [GitHub Releases](https://github.com/rafonium/StarClipper/releases).
2. Extract `GameData/StarClipper/` into `<KSP>/GameData/`.

## Building from source

Compile `src/StarClipper.csproj` targeting `.NET Framework 4.7.2` against KSP 1.12.5 managed assemblies with `<Private>false</Private>` on all KSP and Unity references.

## License

MIT License. See [LICENSE](LICENSE).
