// SPDX-License-Identifier: LGPL-3.0-or-later
// Copyright (c) 2020-2026 Michal Dengusiak & Jakub Ziolkowski and contributors
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SAM.Core.Mollier;
using SAM.Core.Systems;
using Xunit;
using Bridge = SAM.Analytical.Systems.Mollier.Create;

namespace SAM.Analytical.Systems.Mollier.Tests.Integration
{
    /// <summary>
    /// What a converted system must carry for Tas Systems to simulate it. Each condition here was found by a failed
    /// licensed run; the runs themselves are in the PR record, because CI has no Tas licence.
    /// </summary>
    public class TasSimulationReadinessTests
    {
        private static SystemEnergyCentre Convert(double supplyAirflow, double extractAirflow, SystemEnergyCentre template, string spaceName, out List<ConversionDiagnostic> diagnostics)
        {
            TwinWheelExample.MollierProcesses(out List<IMollierProcess> supply, out List<IMollierProcess> extract);
            SystemEnergyCentre result = Bridge.SystemEnergyCentre(supply, extract, supplyAirflow, extractAirflow, "AHU", template, spaceName, out diagnostics);
            Assert.NotNull(result);

            // Everything is asserted on what a saved file gives back, which is what is exported.
            return new SystemEnergyCentre(result.ToJsonObject());
        }

        private static SystemEnergyCentre Template(string name)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "files", "resources", "Analytical", "Systems", "SystemEnergyCentre", name);
            Assert.True(File.Exists(path), path);
            return SAM.Analytical.Systems.Query.SystemEnergyCentre(path);
        }

        private static AnalyticalSystemsProperties Properties(SystemEnergyCentre energyCentre)
        {
            return energyCentre.GetValue<AnalyticalSystemsProperties>(SystemEnergyCentreParameter.AnalyticalSystemsProperties);
        }

        [Fact]
        public void BalancedAndAssigned_ConvertsWithoutWarnings()
        {
            Convert(2.5, 2.5, null, "Office", out List<ConversionDiagnostic> diagnostics);
            Assert.DoesNotContain(diagnostics, x => x.Severity != DiagnosticSeverity.Info);
        }

        [Fact]
        public void Room_CarriesSpaceNameAndDesignFlow_AndDamperFollowsIt()
        {
            SystemPlantRoom plantRoom = Convert(2.5, 2.5, null, "Office", out _).GetSystemPlantRooms().Single();

            SystemSpace room = Assert.Single(plantRoom.GetSystemComponents<SystemSpace>());
            Assert.Equal("Office", room.GetValue<string>(SystemSpaceParameter.SpaceName));
            DesignConditionSizedFlowValue flow = Assert.IsType<DesignConditionSizedFlowValue>(room.FlowRate);
            Assert.Equal(2500, flow.Value, 6);
            Assert.Equal(SizingType.Value, flow.SizingType);

            Assert.Equal(FlowRateType.NearestZoneFlowRate, Assert.Single(plantRoom.GetSystemComponents<SystemDamper>()).DesignFlowType);
        }

        [Fact]
        public void RoomGroupMembers_EachHaveTheirOwnGroupIndex()
        {
            SystemPlantRoom plantRoom = Convert(2.5, 2.5, null, "Office", out _).GetSystemPlantRooms().Single();
            AirSystemGroup group = Assert.Single(plantRoom.GetSystemGroups<AirSystemGroup>());

            List<int> indexes = new List<int>();
            foreach (SystemComponent member in plantRoom.GetRelatedObjects<SystemComponent>(group))
            {
                Assert.True(member.TryGetValue(AirSystemComponentParameter.GroupIndex, out int index), member.Name);
                indexes.Add(index);
            }

            Assert.Equal(4, indexes.Count);
            Assert.Equal(4, indexes.Distinct().Count());
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public void MissingSpaceName_IsAWarning(string spaceName)
        {
            Convert(2.5, 2.5, null, spaceName, out List<ConversionDiagnostic> diagnostics);
            Assert.Equal(DiagnosticSeverity.Warning, Assert.Single(diagnostics, x => x.Code == DiagnosticCodes.SpaceNotAssigned).Severity);
        }

        [Fact]
        public void UnequalAirflows_AreAWarning_AndAreNotChanged()
        {
            SystemPlantRoom plantRoom = Convert(2.5, 2.3, null, "Office", out List<ConversionDiagnostic> diagnostics).GetSystemPlantRooms().Single();
            Assert.Equal(DiagnosticSeverity.Warning, Assert.Single(diagnostics, x => x.Code == DiagnosticCodes.UnbalancedAirflow).Severity);
            Assert.Equal(new double[] { 2300, 2500 }, plantRoom.GetSystemComponents<SystemFan>().Select(x => x.DesignFlowRate.Value).OrderBy(x => x));
        }

        [Fact]
        public void CoilDuties_AreFixedCapacities_NotUnlimited()
        {
            TwinWheelExample.MollierProcesses(out List<IMollierProcess> supply, out _);
            SystemPlantRoom plantRoom = Convert(2.5, 2.5, null, "Office", out _).GetSystemPlantRooms().Single();

            SizableValue heating = Assert.IsType<SizableValue>(Assert.Single(plantRoom.GetSystemComponents<SystemHeatingCoil>()).Duty);
            Assert.Equal(SizingType.Value, heating.SizingType);
            Assert.Equal(supply.OfType<HeatingProcess>().Single(x => !(x is FanProcess)).Duty(2.5), heating.ModifiableValue.Value, 6);

            SizableValue cooling = Assert.IsType<SizableValue>(Assert.Single(plantRoom.GetSystemComponents<SystemCoolingCoil>()).Duty);
            Assert.Equal(SizingType.Value, cooling.SizingType);
            Assert.Equal(supply.OfType<CoolingProcess>().Single().Duty(2.5), cooling.ModifiableValue.Value, 6);
        }

        [Fact]
        public void DefaultPlant_IsSizedOnADesignConditionThatExists()
        {
            SystemEnergyCentre energyCentre = Convert(2.5, 2.5, null, "Office", out _);
            DesignCondition designCondition = Assert.Single(Properties(energyCentre).DesignConditions);
            Assert.Equal(0, designCondition.StartHour);
            Assert.Equal(8759, designCondition.EndHour);

            SystemPlantRoom plantRoom = energyCentre.GetSystemPlantRooms().Single();
            SystemBoiler boiler = Assert.Single(plantRoom.GetSystemComponents<SystemBoiler>());
            SystemAirSourceChiller chiller = Assert.Single(plantRoom.GetSystemComponents<SystemAirSourceChiller>());

            foreach (ISizableValue duty in new ISizableValue[] { boiler.Duty, chiller.Duty })
            {
                DesignConditionSizableValue sized = Assert.IsType<DesignConditionSizableValue>(duty);
                Assert.Equal(SizingType.Sized, sized.SizingType);
                Assert.Equal(designCondition.Name, Assert.Single(sized.DesignConditionNames));
            }

            // A zero design temperature difference makes Tas answer "Sizing Flow Failed".
            Assert.Equal(11, boiler.DesignTemperatureDifference);
            Assert.Equal(25, boiler.DesignPressureDrop);
            Assert.Equal(6, chiller.DesignTemperatureDifference);
        }

        [Theory]
        [InlineData("Plantroom-Only.json")]
        [InlineData("MVRE.json")]
        public void Template_NewCoilsAndFans_AreLinkedToItsGroups(string name)
        {
            SystemEnergyCentre template = Template(name);
            SystemEnergyCentre energyCentre = Convert(2.5, 2.5, template, "Office", out List<ConversionDiagnostic> diagnostics);
            Assert.DoesNotContain(diagnostics, x => x.Code == DiagnosticCodes.CollectionNotLinked);

            SystemPlantRoom plantRoom = energyCentre.GetSystemPlantRooms().Single();
            Assert.All(plantRoom.GetSystemComponents<SystemHeatingCoil>(), x => Assert.Equal("Heating Circuit Group", x.GetValue<CollectionLink>(SystemHeatingColiParameter.HeatingCollection)?.Name));
            Assert.All(plantRoom.GetSystemComponents<SystemCoolingCoil>(), x => Assert.Equal("Cooling Circuit Group", x.GetValue<CollectionLink>(SystemCoolingCoilParameter.CoolingCollection)?.Name));
            Assert.All(plantRoom.GetSystemComponents<SystemFan>(), x => Assert.Equal("Electrical Group - Fans", x.GetValue<CollectionLink>(AirSystemComponentParameter.ElectricalCollection)?.Name));
        }

        [Fact]
        public void TemplateWithoutDesignConditions_GetsTheAnnualOne_AndTheTemplateIsNotMutated()
        {
            SystemEnergyCentre template = Template("Plantroom-Only.json");
            string before = template.ToJsonObject().ToJsonString();

            SystemEnergyCentre energyCentre = Convert(2.5, 2.5, template, "Office", out _);
            string annual = Assert.Single(Properties(energyCentre).DesignConditions).Name;

            SystemPlantRoom plantRoom = energyCentre.GetSystemPlantRooms().Single();
            List<ISizableValue> duties = plantRoom.GetSystemComponents<SystemMultiBoiler>().Select(x => x.Duty)
                .Concat(plantRoom.GetSystemComponents<SystemMultiChiller>().Select(x => x.Duty)).ToList();
            Assert.Equal(3, duties.Count);
            Assert.All(duties, x => Assert.Equal(annual, Assert.Single(Assert.IsType<DesignConditionSizableValue>(x).DesignConditionNames)));

            Assert.Equal(before, template.ToJsonObject().ToJsonString());
        }

        [Fact]
        public void TemplateWithDesignConditions_KeepsThem()
        {
            SystemEnergyCentre template = Template("MVRE.json");
            SystemEnergyCentre energyCentre = Convert(2.5, 2.5, template, "Office", out _);
            Assert.Equal(Properties(template).DesignConditions.Select(x => x.Name), Properties(energyCentre).DesignConditions.Select(x => x.Name));
        }

        [Fact]
        public void TemplateWithoutPlant_WarnsForEveryCoilAndFan()
        {
            SystemEnergyCentre template = new SystemEnergyCentre("Empty");
            template.Add(new SystemPlantRoom("Plant Room"));

            Convert(2.5, 2.5, template, "Office", out List<ConversionDiagnostic> diagnostics);
            Assert.Equal(4, diagnostics.Count(x => x.Code == DiagnosticCodes.CollectionNotLinked && x.Severity == DiagnosticSeverity.Warning));
        }

        [Fact]
        public void Boiler_SavedAndLoaded_KeepsItsDesignValues()
        {
            SystemBoiler boiler = new SystemBoiler("Boiler") { DesignTemperatureDifference = 11, DesignPressureDrop = 25, Capacity = 0.5 };
            SystemBoiler loaded = new SystemBoiler(boiler.ToJsonObject());
            Assert.Equal(11, loaded.DesignTemperatureDifference);
            Assert.Equal(25, loaded.DesignPressureDrop);
            Assert.Equal(0.5, loaded.Capacity);
        }
    }
}
