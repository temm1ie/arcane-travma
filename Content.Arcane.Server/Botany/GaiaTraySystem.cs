using Content.Arcane.Shared.Botany;
using Content.Shared.Botany.Components;
using Content.Shared.Botany.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Arcane.Server.Botany;

/// <summary>
/// Upgrades a hydroponics tray into a Gaia tray when enough earth blood is poured into it,
/// and keeps the upgraded tray self-sustaining.
/// </summary>
public sealed partial class GaiaTraySystem : EntitySystem
{
    [Dependency] private PlantTraySystem _plantTray = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedSolutionContainerSystem _solutionContainer = default!;
    [Dependency] private MetaDataSystem _metaData = default!;

    private static readonly ProtoId<ReagentPrototype> EarthBlood = "EarthBlood";

    [SubscribeLocalEvent]
    private void OnStartup(Entity<GaiaTrayComponent> ent, ref ComponentStartup args)
    {
        _appearance.SetData(ent.Owner, GaiaTrayVisuals.IsGaia, ent.Comp.Upgraded);
    }

    [SubscribeLocalEvent]
    private void OnSolutionTransferred(Entity<GaiaTrayComponent> ent, ref SolutionTransferredEvent args)
    {
        if (ent.Comp.Upgraded || args.To != ent.Owner)
            return;

        if (!TryComp<PlantTrayComponent>(ent.Owner, out var tray)
            || !_solutionContainer.ResolveSolution(ent.Owner, tray.SoilSolutionName, ref tray.SoilSolution, out var solution))
            return;

        AccumulateEarthBlood(ent, solution);
        TryUpgrade(ent, (ent.Owner, tray));
    }

    [SubscribeLocalEvent]
    private void OnTrayUpdate(Entity<GaiaTrayComponent> ent, ref TrayUpdateEvent args)
    {
        if (!TryComp<PlantTrayComponent>(ent.Owner, out var tray))
            return;

        if (ent.Comp.Upgraded)
        {
            MaintainGaiaTray((ent.Owner, tray));
            return;
        }

        if (!_solutionContainer.ResolveSolution(ent.Owner, tray.SoilSolutionName, ref tray.SoilSolution, out var solution))
            return;

        AccumulateEarthBlood(ent, solution);
        TryUpgrade(ent, (ent.Owner, tray));
    }

    private void AccumulateEarthBlood(Entity<GaiaTrayComponent> ent, Solution solution)
    {
        var current = solution.GetTotalPrototypeQuantity(EarthBlood).Float();
        var added = current - ent.Comp.LastEarthBloodQuantity;
        if (added > 0f)
            ent.Comp.EarthBloodAccumulated += added;

        ent.Comp.LastEarthBloodQuantity = current;
    }

    private void TryUpgrade(Entity<GaiaTrayComponent> ent, Entity<PlantTrayComponent> tray)
    {
        if (ent.Comp.Upgraded || ent.Comp.EarthBloodAccumulated < ent.Comp.EarthBloodRequired)
            return;

        ent.Comp.Upgraded = true;
        DirtyField(ent.AsNullable(), nameof(ent.Comp.Upgraded));

        if (_solutionContainer.ResolveSolution(ent.Owner, tray.Comp.SoilSolutionName, ref tray.Comp.SoilSolution, out var solution))
        {
            var present = solution.GetTotalPrototypeQuantity(EarthBlood).Float();
            var toRemove = MathF.Min(present, ent.Comp.EarthBloodRequired);
            if (toRemove > 0f)
                _solutionContainer.RemoveReagent(tray.Comp.SoilSolution.Value, EarthBlood.Id, FixedPoint2.New(toRemove));
        }

        MaintainGaiaTray(tray);

        _metaData.SetEntityName(ent.Owner, Loc.GetString("gaia-tray-name"));
        _metaData.SetEntityDescription(ent.Owner, Loc.GetString("gaia-tray-description"));

        _appearance.SetData(ent.Owner, GaiaTrayVisuals.IsGaia, true);
    }

    private void MaintainGaiaTray(Entity<PlantTrayComponent> tray)
    {
        // Parts can be refreshed after the upgrade, so the gaia values are re-applied every tick.
        if (tray.Comp.TrayConsumptionMultiplier != 0f)
        {
            tray.Comp.TrayConsumptionMultiplier = 0f;
            DirtyField(tray.AsNullable(), nameof(tray.Comp.TrayConsumptionMultiplier));
        }

        if (tray.Comp.WeedGrowthChance != 0f)
        {
            tray.Comp.WeedGrowthChance = 0f;
            DirtyField(tray.AsNullable(), nameof(tray.Comp.WeedGrowthChance));
        }

        if (tray.Comp.WaterLevel < tray.Comp.MaxWaterLevel)
            _plantTray.AdjustWater(tray.AsNullable(), tray.Comp.MaxWaterLevel - tray.Comp.WaterLevel);

        if (tray.Comp.NutritionLevel < tray.Comp.MaxNutritionLevel)
            _plantTray.AdjustNutrient(tray.AsNullable(), tray.Comp.MaxNutritionLevel - tray.Comp.NutritionLevel);

        if (tray.Comp.WeedLevel > 0f)
            _plantTray.AdjustWeed(tray.AsNullable(), -tray.Comp.WeedLevel);

        if (tray.Comp.PestLevel > 0f)
            _plantTray.AdjustPest(tray.AsNullable(), -tray.Comp.PestLevel);
    }
}
