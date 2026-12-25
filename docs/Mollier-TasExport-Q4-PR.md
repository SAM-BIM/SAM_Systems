# Mollier systems that Tas Systems can simulate (Q4) - SAM_Systems

Branch `fix/mollier-tas-export-q4` -> base `sow/2026-Q4` (base `f0838ca`). Record date: 2026-12-25.
Companion: SAM_Tas, same branch name (reporting in `Convert.ToTPD`). Each works without the other.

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
- New warnings `MOLLIER-015`, `-016`, `-017`. New overloads with `spaceName`; the existing public ones are kept.
- Grasshopper `SAMSystems.CreateEnergyCentreByMollier` 1.0.0 -> 1.0.1: optional `spaceName_`, appended last, and conversion
  warnings and errors shown on the node. GUID and existing parameters unchanged.

## Decisions and assumptions

- Unequal supply and extract airflows give a warning. No relief air path is added and no airflow is changed.
- Plant set points copy the `MVRE.json` circuits. Boiler and chiller efficiencies stay at the Tas defaults.
- Saved models: a boiler saved from now on keeps three values that earlier files lost. Reading is unchanged.

## Files changed

`SAM.Analytical.Systems.Mollier`: `Create/LiquidSystem.cs`, `RoomGroup.cs`, `SupplyExtract.cs`, `SystemEnergyCentre.cs`,
`SystemEnergyCentreByTemplate.cs`, `Classes/ConversionDiagnostic.cs`. `SAM.Analytical.Systems`: `SystemBoiler.cs`. The Grasshopper
component above. Tests: `LiquidLoopTests.cs`, `ConversionDiagnosticTests.cs`, new `TasSimulationReadinessTests.cs`.
Docs: `Mollier-Systems-Bridge.md` and this record.

## Tests and results (local; tested head `d2fe3d65455d0f65b50c65905cc08eadd33cc1be`)

- `dotnet test SAM.Analytical.Systems.Mollier.Tests -c Release`: 136 passed, 0 failed. Three tests that pinned the old piping and
  counts were replaced or updated.
- `dotnet test SAM.Analytical.Systems.Tests -c Release`: 305 passed, 0 failed.
- `msbuild SAM_Systems.sln -p:Configuration=Release`: 0 errors (run before the commit; only a licence header was added after).

Licensed Tas runs (local, not repeatable in CI; same code before the commit; twin-wheel example, zone West3, 2.5 m3/s both ways):

| Case | Period | Tas answer | Heating demand | Cooling demand |
|---|---|---|---:|---:|
| Default plant | full year | Done | 82 067.55 kWh | 58 560.39 kWh |
| `Plantroom-Only.json` template | full year | Done | 82 067.55 kWh | 58 560.39 kWh |
| Room given the lowest identifier | one week | simulated, one room | - | - |
| 2.5 / 2.3 m3/s | one week | Sizing Flow Failed, warned | - | - |
| No space name | one week | Sizing Flow Failed, warned | - | - |

These show that the model simulates and reports energy. They are not a validation against a manually built Tas model.
Evidence is machine-local (`_p122_fix/results`, `_p122_fix/logs`), not in the repository.

## Unresolved, risks

- **Owner decision:** no controllers are created, and Tas does not treat the Mollier coil duties as limits.
- The twin-wheel example's default 2.5 / 2.3 m3/s still cannot be sized by Tas; it is now a warning.
- Humidifiers are not linked to an electrical group. A supply-only system gets no room.
- The Grasshopper node was compiled, not opened in Rhino.
- The same inverted `NaN` checks remain in `SystemDamper`, `SystemEconomiser`, `SystemExchanger`, `SystemMixingBox` and
  `SystemSpaceResult`. Not changed here, because that alters saved data of unrelated models.

## Next step

Owner review, then merge before the SAM_Tas companion.
