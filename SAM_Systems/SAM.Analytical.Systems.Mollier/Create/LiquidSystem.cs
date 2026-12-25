// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (c) 2020-2026 Michal Dengusiak & Jakub Ziolkowski and contributors
using System.Collections.Generic;
using SAM.Core;
using SAM.Core.Systems;
using SAM.Geometry.Planar;
using SAM.Geometry.Systems;

namespace SAM.Analytical.Systems.Mollier
{
    public static partial class Create
    {
        // Default energy source names mirror the MVRE.json reference project; SAM_Tas resolves fuel sources by
        // these names via SystemObjectParameter.EnergySourceName when exporting to TPD.
        internal const string NaturalGasEnergySourceName = "Natural Gas";
        internal const string GridElectricityEnergySourceName = "Grid Supplied Electricity";

        // Collection names mirror the shipped plant-room templates (MVRE.json, Plantroom-Only.json), so a unit is linked
        // the same way whether its plant is generated here or supplied by a template.
        internal const string HeatingCollectionName = "Heating Circuit Group";
        internal const string CoolingCollectionName = "Cooling Circuit Group";
        internal const string FansCollectionName = "Electrical Group - Fans";

        // Default plant sizing data, mirroring the heating and cooling circuits of the shipped MVRE.json template.
        internal const string AnnualDesignConditionName = "Annual Design Condition";
        private const double BoilerSetpoint = 71; // [C]
        private const double BoilerDesignTemperatureDifference = 11; // [K]
        private const double ChillerSetpoint = 10; // [C]
        private const double ChillerDesignTemperatureDifference = 6; // [K]
        private const double PlantDesignPressureDrop = 25; // [kPa]
        private const double CollectionDesignPressureDrop = 19.5; // [kPa]
        private const double PumpPressure = 62.5; // [kPa]

        // Pumps, boilers, chillers and collections all define their liquid connectors In-then-Out.
        private const int LiquidInIndex = 0;
        private const int LiquidOutIndex = 1;

        /// <summary>
        /// Injects the default plant for the coils and fans of the plant room - a closed heating circuit, a closed
        /// cooling circuit and an electrical group for the fans - and links the coils and fans to it. Returns the
        /// default <see cref="SystemEnergySource"/>s that the caller must add to the owning
        /// <see cref="SAM.Core.Systems.SystemEnergyCentre"/> - energy sources live at the energy-centre level, not in
        /// the plant room.
        /// </summary>
        /// <remarks>
        /// Each circuit is <c>collection -> pump -> boiler or chiller -> collection</c>. A coil is an air-side
        /// component: it is not piped into the circuit but takes its load to the circuit's collection through a
        /// <see cref="CollectionLink"/>. This is how the shipped templates are built and the only form Tas Systems
        /// can represent.
        /// </remarks>
        internal static void InjectLiquidSystems(SystemPlantRoom systemPlantRoom, out List<SystemEnergySource> systemEnergySources, out List<ConversionDiagnostic> diagnostics)
        {
            systemEnergySources = new List<SystemEnergySource>();
            diagnostics = new List<ConversionDiagnostic>();
            if (systemPlantRoom == null)
            {
                return;
            }

            bool heating = Any(systemPlantRoom.GetSystemComponents<SystemHeatingCoil>());
            bool cooling = Any(systemPlantRoom.GetSystemComponents<SystemCoolingCoil>());
            bool fans = Any(systemPlantRoom.GetSystemComponents<SystemFan>());

            DisplaySystemManager displaySystemManager = systemPlantRoom is DisplaySystemPlantRoom ? SAM.Analytical.Systems.Query.DefaultDisplaySystemManager() : null;

            // Plant is drawn in rows above the air side.
            Point2D origin = PlantOrigin(systemPlantRoom);

            if (heating)
            {
                SystemBoiler systemBoiler = new SystemBoiler("Boiler")
                {
                    Setpoint = BoilerSetpoint,
                    Duty = AnnualSizedDuty(),
                    DesignTemperatureDifference = BoilerDesignTemperatureDifference,
                    DesignPressureDrop = PlantDesignPressureDrop
                };
                // Parameters must be stamped before Add: SystemPlantRoom.Add stores a clone.
                systemBoiler.SetValue(SystemObjectParameter.EnergySourceName, NaturalGasEnergySourceName);

                HeatingSystemCollection heatingSystemCollection = new HeatingSystemCollection(HeatingCollectionName)
                {
                    SizeFraction = 1,
                    Distribution = new Distribution(100, true),
                    DesignPressureDrop = CollectionDesignPressureDrop
                };

                InjectLiquidLoop(systemPlantRoom, "Heating Hot Water", heatingSystemCollection, "Heating Circuit Pump", systemBoiler, displaySystemManager, origin, diagnostics);
                systemEnergySources.Add(NaturalGasEnergySource());
            }

            if (cooling)
            {
                SystemAirSourceChiller systemAirSourceChiller = new SystemAirSourceChiller("Chiller")
                {
                    Setpoint = ChillerSetpoint,
                    Duty = AnnualSizedDuty(),
                    DesignTemperatureDifference = ChillerDesignTemperatureDifference,
                    DesignPressureDrop = PlantDesignPressureDrop
                };
                systemAirSourceChiller.SetValue(SystemObjectParameter.EnergySourceName, GridElectricityEnergySourceName);
                systemAirSourceChiller.SetValue(SystemObjectParameter.FanEnergySourceName, GridElectricityEnergySourceName);

                CoolingSystemCollection coolingSystemCollection = new CoolingSystemCollection(CoolingCollectionName)
                {
                    MaximumReturnTemperature = 100,
                    SizeFraction = 1,
                    Distribution = new Distribution(100, true),
                    DesignPressureDrop = CollectionDesignPressureDrop
                };

                InjectLiquidLoop(systemPlantRoom, "Chilled Water", coolingSystemCollection, "Cooling Circuit Pump", systemAirSourceChiller, displaySystemManager, new Point2D(origin.X, origin.Y + 1), diagnostics);
            }

            if (fans)
            {
                ElectricalSystemCollection electricalSystemCollection = new ElectricalSystemCollection(FansCollectionName, ElectricalSystemCollectionType.Fans);
                electricalSystemCollection.SetValue(SystemObjectParameter.ElectricalEnergySourceName, GridElectricityEnergySourceName);

                LiquidSystem liquidSystem = new LiquidSystem("Electrical");
                systemPlantRoom.Add(liquidSystem);
                AddPlantComponent(systemPlantRoom, liquidSystem, electricalSystemCollection, new Point2D(origin.X, origin.Y + 2), displaySystemManager, diagnostics);
            }

            // The circuit pumps, the chiller and the fans all take grid electricity.
            if (heating || cooling || fans)
            {
                systemEnergySources.Add(GridElectricityEnergySource());
            }

            LinkCollections(systemPlantRoom, systemPlantRoom, diagnostics);
        }

        /// <summary>
        /// Links every coil and fan of <paramref name="airSystemPlantRoom"/> to the heating, cooling and fan
        /// collections of <paramref name="plantSystemPlantRoom"/>. Without the link Tas Systems still conditions the
        /// air but reports no energy for it, so a missing collection is a warning. Existing links are kept.
        /// </summary>
        internal static void LinkCollections(SystemPlantRoom airSystemPlantRoom, SystemPlantRoom plantSystemPlantRoom, List<ConversionDiagnostic> diagnostics)
        {
            if (airSystemPlantRoom == null || plantSystemPlantRoom == null)
            {
                return;
            }

            foreach (SystemHeatingCoil systemHeatingCoil in airSystemPlantRoom.GetSystemComponents<SystemHeatingCoil>() ?? new List<SystemHeatingCoil>())
            {
                if (systemHeatingCoil.GetValue<CollectionLink>(SystemHeatingColiParameter.HeatingCollection) == null
                    && TryGetCollectionLink(plantSystemPlantRoom.GetSystemComponents<HeatingSystemCollection>(), CollectionType.Heating, HeatingCollectionName, systemHeatingCoil, diagnostics, out CollectionLink collectionLink))
                {
                    systemHeatingCoil.SetValue(SystemHeatingColiParameter.HeatingCollection, collectionLink);
                    airSystemPlantRoom.Add(systemHeatingCoil);
                }
            }

            foreach (SystemCoolingCoil systemCoolingCoil in airSystemPlantRoom.GetSystemComponents<SystemCoolingCoil>() ?? new List<SystemCoolingCoil>())
            {
                if (systemCoolingCoil.GetValue<CollectionLink>(SystemCoolingCoilParameter.CoolingCollection) == null
                    && TryGetCollectionLink(plantSystemPlantRoom.GetSystemComponents<CoolingSystemCollection>(), CollectionType.Cooling, CoolingCollectionName, systemCoolingCoil, diagnostics, out CollectionLink collectionLink))
                {
                    systemCoolingCoil.SetValue(SystemCoolingCoilParameter.CoolingCollection, collectionLink);
                    airSystemPlantRoom.Add(systemCoolingCoil);
                }
            }

            List<ElectricalSystemCollection> electricalSystemCollections = plantSystemPlantRoom.GetSystemComponents<ElectricalSystemCollection>()?.FindAll(x => x.ElectricalSystemCollectionType == ElectricalSystemCollectionType.Fans);
            foreach (SystemFan systemFan in airSystemPlantRoom.GetSystemComponents<SystemFan>() ?? new List<SystemFan>())
            {
                if (systemFan.GetValue<CollectionLink>(AirSystemComponentParameter.ElectricalCollection) == null
                    && TryGetCollectionLink(electricalSystemCollections, CollectionType.Electrical, FansCollectionName, systemFan, diagnostics, out CollectionLink collectionLink))
                {
                    systemFan.SetValue(AirSystemComponentParameter.ElectricalCollection, collectionLink);
                    airSystemPlantRoom.Add(systemFan);
                }
            }
        }

        /// <summary>
        /// Picks the collection with the standard template name, otherwise the only one there is. Several collections
        /// with none carrying the standard name are ambiguous, so nothing is linked and the warning says so.
        /// </summary>
        private static bool TryGetCollectionLink<T>(List<T> collections, CollectionType collectionType, string defaultName, ISystemComponent systemComponent, List<ConversionDiagnostic> diagnostics, out CollectionLink collectionLink) where T : SystemObject
        {
            T collection = collections?.Find(x => x.Name == defaultName) ?? (collections?.Count == 1 ? collections[0] : null);
            collectionLink = collection == null ? null : new CollectionLink(collectionType, collection.Name);
            if (collectionLink != null)
            {
                return true;
            }

            string reason = collections == null || collections.Count == 0 ? "the plant room has none" : $"the plant room has {collections.Count} and none is named '{defaultName}'";
            diagnostics?.Add(new ConversionDiagnostic(DiagnosticSeverity.Warning, DiagnosticCodes.CollectionNotLinked, $"'{ComponentName(systemComponent)}' is not linked to a {collectionType.ToString().ToLowerInvariant()} group because {reason}; its energy use will not be reported.", null));
            return false;
        }

        /// <summary>
        /// Adds the whole-year design condition when the energy centre has none, and sizes on it any boiler or chiller
        /// that asks to be sized without naming a design condition (as in the shipped Plantroom-Only.json). Tas Systems
        /// refuses a plant room holding such equipment. An energy centre with its own design conditions is not touched.
        /// </summary>
        private static void AddDefaultDesignCondition(SystemEnergyCentre systemEnergyCentre)
        {
            if (systemEnergyCentre == null)
            {
                return;
            }

            AnalyticalSystemsProperties analyticalSystemsProperties = systemEnergyCentre.GetValue<AnalyticalSystemsProperties>(SystemEnergyCentreParameter.AnalyticalSystemsProperties);
            if (Any(analyticalSystemsProperties?.DesignConditions))
            {
                return;
            }

            analyticalSystemsProperties = analyticalSystemsProperties == null ? new AnalyticalSystemsProperties() : new AnalyticalSystemsProperties(analyticalSystemsProperties);
            analyticalSystemsProperties.Add(new DesignCondition(AnnualDesignConditionName, string.Empty, 48, 0, 8759));
            systemEnergyCentre.SetValue(SystemEnergyCentreParameter.AnalyticalSystemsProperties, analyticalSystemsProperties);

            foreach (SystemPlantRoom systemPlantRoom in systemEnergyCentre.GetSystemPlantRooms() ?? new List<SystemPlantRoom>())
            {
                bool modified = false;
                foreach (ISystemComponent systemComponent in systemPlantRoom.GetSystemComponents<ISystemComponent>() ?? new List<ISystemComponent>())
                {
                    if (TrySizeOnAnnualDesignCondition(systemComponent))
                    {
                        systemPlantRoom.Add(systemComponent);
                        modified = true;
                    }
                }

                if (modified)
                {
                    systemEnergyCentre.Add(systemPlantRoom);
                }
            }
        }

        private static bool TrySizeOnAnnualDesignCondition(ISystemComponent systemComponent)
        {
            ISizableValue duty = (systemComponent as SystemMultiBoiler)?.Duty
                ?? (systemComponent as SystemBoiler)?.Duty
                ?? (systemComponent as SystemMultiChiller)?.Duty
                ?? (systemComponent as SystemChiller)?.Duty;

            if (!(duty is DesignConditionSizableValue designConditionSizableValue)
                || designConditionSizableValue.SizingType != SizingType.Sized
                || (designConditionSizableValue.DesignConditionNames?.Count ?? 0) != 0)
            {
                return false;
            }

            designConditionSizableValue.DesignConditionNames = new HashSet<string>() { AnnualDesignConditionName };
            return true;
        }

        private static DesignConditionSizableValue AnnualSizedDuty()
        {
            return new DesignConditionSizableValue(0, 1, new string[] { AnnualDesignConditionName })
            {
                SizingType = SizingType.Sized,
                SizeMethod = SizeMethod.AddLoadAllAttached
            };
        }

        private static bool Any<T>(List<T> values)
        {
            return values != null && values.Count != 0;
        }

        /// <summary>
        /// Default gas tariff mirroring the MVRE.json reference: CO2 0.216 kg/kWh, peak cost 0.05, PEF 0.
        /// </summary>
        private static SystemEnergySource NaturalGasEnergySource()
        {
            SystemEnergySource result = new SystemEnergySource(NaturalGasEnergySourceName);
            result.CO2Factor = new IndexedDoubles();
            result.CO2Factor.Add(0, 0.216);
            result.PeakCost = new IndexedDoubles();
            result.PeakCost.Add(0, 0.05);
            result.PrimaryEnergyFactor = new IndexedDoubles();
            result.PrimaryEnergyFactor.Add(0, 0.0);
            return result;
        }

        /// <summary>
        /// Default grid-electricity tariff mirroring the MVRE.json reference: CO2 0.519 kg/kWh, peak cost 0.13,
        /// PEF 0. An <see cref="ElectricalEnergySource"/> so SAM_Tas exports it as an electrical FuelSource.
        /// </summary>
        private static SystemEnergySource GridElectricityEnergySource()
        {
            ElectricalEnergySource result = new ElectricalEnergySource(GridElectricityEnergySourceName);
            result.CO2Factor = new IndexedDoubles();
            result.CO2Factor.Add(0, 0.519);
            result.PeakCost = new IndexedDoubles();
            result.PeakCost.Add(0, 0.13);
            result.PrimaryEnergyFactor = new IndexedDoubles();
            result.PrimaryEnergyFactor.Add(0, 0.0);
            return result;
        }

        /// <summary>
        /// Adds one closed circuit: <c>collection -> pump -> plant equipment -> collection</c>.
        /// </summary>
        private static void InjectLiquidLoop(SystemPlantRoom systemPlantRoom, string liquidSystemName, SystemComponent collection, string pumpName, SystemComponent plantEquipment, DisplaySystemManager displaySystemManager, Point2D location, List<ConversionDiagnostic> diagnostics)
        {
            SystemPump systemPump = new SystemPump(pumpName)
            {
                FanControlType = FanControlType.FixedSpeed,
                OverallEfficiency = 1,
                Pressure = PumpPressure
            };
            systemPump.SetValue(SystemObjectParameter.ElectricalEnergySourceName, GridElectricityEnergySourceName);

            LiquidSystem liquidSystem = new LiquidSystem(liquidSystemName);
            systemPlantRoom.Add(liquidSystem);

            ISystemComponent[] loop = new ISystemComponent[]
            {
                AddPlantComponent(systemPlantRoom, liquidSystem, collection, location, displaySystemManager, diagnostics),
                AddPlantComponent(systemPlantRoom, liquidSystem, systemPump, new Point2D(location.X + 1, location.Y), displaySystemManager, diagnostics),
                AddPlantComponent(systemPlantRoom, liquidSystem, plantEquipment, new Point2D(location.X + 2, location.Y), displaySystemManager, diagnostics)
            };

            for (int i = 0; i < loop.Length; i++)
            {
                ISystemComponent from = loop[i];
                ISystemComponent to = loop[(i + 1) % loop.Length];
                if (!systemPlantRoom.Connect(from, to, out _, liquidSystem, LiquidOutIndex, LiquidInIndex))
                {
                    diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Error, DiagnosticCodes.LiquidInjectionFailed, $"Liquid loop for '{liquidSystemName}' left partially wired: could not connect '{ComponentName(from)}' to '{ComponentName(to)}'.", null));
                }
            }
        }

        /// <summary>
        /// Adds a plant component to the plant room as its drawable equivalent and relates it to
        /// <paramref name="liquidSystem"/>. The Tas exporter reads drawable components only, so a component with no
        /// symbol is kept in its logical form and reported.
        /// </summary>
        private static ISystemComponent AddPlantComponent(SystemPlantRoom systemPlantRoom, LiquidSystem liquidSystem, SystemComponent systemComponent, Point2D location, DisplaySystemManager displaySystemManager, List<ConversionDiagnostic> diagnostics)
        {
            ISystemComponent result = SAM.Analytical.Systems.Create.DisplayObject<IDisplaySystemObject>(systemComponent, location, displaySystemManager) as ISystemComponent;
            if (result == null)
            {
                result = systemComponent;
                diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Info, DiagnosticCodes.DisplaySymbolMissing, $"No symbol for {systemComponent.GetType().Name} '{systemComponent.Name}'; logical component kept.", null));
            }

            systemPlantRoom.Add(result);
            if (!systemPlantRoom.Connect(liquidSystem, result))
            {
                diagnostics.Add(new ConversionDiagnostic(DiagnosticSeverity.Error, DiagnosticCodes.LiquidInjectionFailed, $"Could not relate '{ComponentName(result)}' to '{liquidSystem.Name}'.", null));
            }

            return result;
        }

        private static Point2D PlantOrigin(SystemPlantRoom systemPlantRoom)
        {
            BoundingBox2D boundingBox2D = DisplayBoundingBox2D(systemPlantRoom);
            return boundingBox2D == null ? new Point2D(0, 0) : new Point2D(boundingBox2D.Min.X, boundingBox2D.Max.Y + TemplateAirSideMargin);
        }
    }
}
