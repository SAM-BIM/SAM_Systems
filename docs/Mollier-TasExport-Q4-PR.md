# Mollier systems that Tas Systems can simulate (Q4) - SAM_Systems

Branch `fix/mollier-tas-export-q4` -> base `sow/2026-Q4` (base `f0838ca`). Record date: 2026-12-25.
PR [SAM_Systems #40](https://github.com/SAM-BIM/SAM_Systems/pull/40) accompanies
[SAM_Tas #108](https://github.com/SAM-BIM/SAM_Tas/pull/108) on the same branch name.

## Status

PR open, **not merged**; merging needs owner approval.

## Why

A system converted from Mollier processes was exported to Tas Systems without its boiler, chiller and pipes, and Tas
answered "Plant room has no components". Further faults behind that one stopped the simulation or its energy results.

## Work done

- Default plant: closed heating and cooling circuits (group, pump, boiler or chiller) and a fan group, all drawable.
- Coils and fans are linked to the groups by `CollectionLink`, also when a plant template is used. They are no longer piped.
- Room: building space name, design flow, damper that follows it; own `GroupIndex` for each member of the room group.
- An annual design condition is added only when the model has none; boilers and chillers naming none are sized on it.
- `SystemBoiler.ToJsonObject` had inverted `NaN` checks and lost the temperature difference, capacity and pressure drop.
- Heating and cooling coil duties are capacity limits in Tas (`SizingType.Value`); before, Tas received them as "no limit".
- New warnings `MOLLIER-015`, `-016`, `-017`. New overloads with `spaceName`; the existing public ones are kept.
- Grasshopper `SAMSystems.CreateEnergyCentreByMollier` 1.0.0 -> 1.1.0: optional `spaceName_`, appended last, and conversion
  warnings and errors shown on the node. GUID and existing parameters unchanged.
  The other three Mollier nodes also go to 1.1.0, because their coils now carry limits (minor bump, GH-H2; owner to confirm).

## Decisions and assumptions

- **Owner decision, 2026-12-25:** Mollier coil duties are limits in Tas. Applied to both coils, not to the steam humidifier.
- Unequal supply and extract airflows give a warning. No relief air path is added and no airflow is changed.
- Plant set points copy the `MVRE.json` circuits. Boiler and chiller efficiencies stay at the Tas defaults.
- Saved models: a boiler saved from now on keeps three values that earlier files lost. Reading is unchanged.

## Files changed

`SAM.Analytical.Systems.Mollier`: `Create/SystemComponent.cs`, `LiquidSystem.cs`, `RoomGroup.cs`, `SupplyExtract.cs`, `SystemEnergyCentre.cs`,
`SystemEnergyCentreByTemplate.cs`, `Classes/ConversionDiagnostic.cs`. `SAM.Analytical.Systems`: `SystemBoiler.cs`. The four Mollier
Grasshopper components. Tests: `LiquidLoopTests.cs`, `ConversionDiagnosticTests.cs`, new `TasSimulationReadinessTests.cs`.
Docs: `Mollier-Systems-Bridge.md` and this record.

## Tests and results (local; tested head `bc8d1c0febd06de10321064e0cc5f608936c36b4`)

- `dotnet test SAM.Analytical.Systems.Mollier.Tests -c Release`: 137 passed, 0 failed. Three tests that pinned the old piping and
  counts were replaced or updated.
- `dotnet test SAM.Analytical.Systems.Tests -c Release`: 305 passed, 0 failed.
- `msbuild SAM_Systems.sln -p:Configuration=Release`: 0 errors.

Licensed Tas runs (local, not repeatable in CI; same code before the commit; twin-wheel example, zone West3, 2.5 m3/s both ways):

| Case | Period | Tas answer | Heating demand | Cooling demand |
|---|---|---|---:|---:|
| Default plant | full year | Done | 82 067.55 kWh | 58 560.39 kWh |
| `Plantroom-Only.json` template | full year | Done | 82 067.55 kWh | 58 560.39 kWh |
| Room given the lowest identifier | one week | simulated, one room | - | - |
| 2.5 / 2.3 m3/s | one week | Sizing Flow Failed, warned | - | - |
| No space name | one week | Sizing Flow Failed, warned | - | - |

The preceding runs used code `d2fe3d6`, before the coil limits. Both plant routes completed the full year with the limits.

| | No limit | Duties as limits |
|---|---:|---:|
| Heating demand | 82 067.55 kWh | 80 153.55 kWh |
| Cooling demand | 58 560.39 kWh | 58 487.60 kWh |
| Heating coil peak (duty 9 436 W) | 16 758 W | 9 436 W |
| Hours above the heating duty | 1 090 | 0 |
| Cooling coil peak (duty 53 094 W) | 30 461 W | 30 461 W |
| Lowest supply air temperature | 16.0 °C | 8.1 °C |
| Room supply air below 16 °C | 0 h | 1 125 h |
| Room supply air below 15.9 °C | 0 h | 1 076 h |

### Independent repeat, 2026-12-25

At Systems `130a88d` (same code as `bc8d1c0`) with Tas `2d83f800`, both test suites passed again (137 + 305).
SAM_Tas TM59 passed 1 262 tests. Both annual runs reproduced the table. The comparison covers simulation
and energy reporting only. There was no manually built reference model.

The corrected bridge guide example uses the supply and extract factories with percentage efficiencies,
balanced flows and a named zone. The extracted C# example compiled and ran with zero conversion diagnostics.
Reading its saved JSON confirmed both fixed duties and unit size fractions.

Machine-local prerequisites are licensed Tas, `_p122_fix/w/missingwalls.tsd` and the isolated Stage2fix harness
in `_p122_fix/harness/verify25`. Run `conv <json> <template> West3 2.5 2.5` with `-` or the shipped
`Plantroom-Only.json` path, then `exportsim <json> <tpd> <tsd> 0 8759`, `dump <tpd>` and
`read <tpd> <csv> 1 8760`. Use fresh absolute output paths. Evidence is local under `_p122_fix/results`
and `_p122_fix/logs` (V25default, V25template, V25cool). Count strict inequalities on the 8 760 hourly
`Room:SupplyAirTemperature` values. The previous 1 076 h figure used 15.9 °C.

The original cooling duty exceeded peak load. To exercise the limit, repeat the default run with only the
cooling duty in a copy of the converted JSON changed from 53 093.993 W to 15 000 W. Tas read back a fixed
15 000 W. Sensible plus latent load exceeded 15 001 W in three hours. At hour 3 232 it reached 15 016.3 W
(15 000 W sensible and 16.3 W latent), also reported by the cooling group. This is a separate sensitivity test.

## Unresolved, risks

- **Heating:** the summer reheat duty is inadequate in winter despite zero Tas unmet hours. Check the winter design state.
- **Cooling:** the fixed Tas input does not guarantee a strict ceiling on combined hourly load. The cause of the small
  excess in the 15 kW test is unresolved.
- **Owner decision:** no controllers are created.
- The twin-wheel example's default 2.5 / 2.3 m3/s still cannot be sized by Tas; it is now a warning.
- Humidifiers are not linked to an electrical group. A supply-only system gets no room.
- The Grasshopper node was compiled, not opened in Rhino.
- The same inverted `NaN` checks remain in `SystemDamper`, `SystemEconomiser`, `SystemExchanger`, `SystemMixingBox` and
  `SystemSpaceResult`. Not changed here, because that alters saved data of unrelated models.

## Next step

Owner review of the coil behaviour and version changes. If approved, merge #40 first, then verify #108 against merged Q4.
