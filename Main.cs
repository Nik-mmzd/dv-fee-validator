using DV.ThingTypes;
using DV.ServicePenalty;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityModManagerNet;

namespace DerailValleyFeeValidator
{
    [EnableReloading]
    public static class Main
    {
        private static bool _enabled;
        private static Settings _settings;
        private static UnityModManager.ModEntry _mod;
        
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            _mod = modEntry;
            
            try { _settings = UnityModManager.ModSettings.Load<Settings>(modEntry); }
            catch (Exception e) {
                _mod.Logger.LogException("Error loading saved settings", e);
                // ignored
            }
            _mod.Logger.Log($"Settings loaded: Validation Type: {_settings.SelectedValidationType}, Ignore all fees: {_settings.IgnoreAllFees}, Debug logging: {_settings.IsLoggingEnabled}");

            var harmony = new Harmony(modEntry.Info.Id);
            harmony.PatchAll();
            
            DebugLog("Harmony Patches applied");
            
            modEntry.OnGUI = OnGui;
            modEntry.OnSaveGUI = OnSaveGui;
            modEntry.OnToggle = OnToggle;
            modEntry.OnUnload = OnUnload;

            DebugLog("Mod loading is finished");

            return true;
        }

        private static void OnGui(UnityModManager.ModEntry modEntry)
        {
            _settings.Draw(modEntry);
        }

        private static void OnSaveGui(UnityModManager.ModEntry modEntry)
        {
            _settings.Save(modEntry);
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            _enabled = value;
            return true;
        }

        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            var harmony = new Harmony(modEntry.Info.Id);
            harmony.UnpatchAll(modEntry.Info.Id);
            return true;
        }

        private static void DebugLog(string message)
        {
            if (_settings.IsLoggingEnabled)
                _mod.Logger.Log(message);
        }

        private static readonly ResourceType[] NonComsumableTypes = ((ResourceType[]) Enum.GetValues(typeof(ResourceType)))
            .Except(ResourceTypes.ConsumableResources)
            .ToArray();

        public static float GetTotalDebtForJobPurposes(DisplayableDebt debt)
        {
            if (!_enabled)
                return debt.GetTotalPrice();

            switch (_settings.SelectedValidationType)
            {
                case FeeValidationType.LastLoco:
                    return GetTotalDebtForFeeValidationTypeLastLoco(debt);
                case FeeValidationType.ExistingLocos:
                    return GetTotalDebtForFeeValidationTypeExistingLocos(debt);
                default:
                    _mod.Logger.Error($"This should never happen. In case it does, the selected fee type is {_settings.SelectedValidationType}.");
                    return debt.GetTotalPrice();
            }
        }

        private static float GetNonIgnoredFees(DisplayableDebt debt)
        {
            if (_settings.IgnoreAllFees)
                return 0;
            
            return debt.GetTotalPriceOfResources(NonComsumableTypes);
        }

        private static float GetTotalDebtForFeeValidationTypeLastLoco(DisplayableDebt debt)
        {
            // Only apply custom logic to Loco Debt
            if (!(debt is ExistingLocoDebt))
                return debt.GetTotalPrice();
            
            var locoInTrainset = PlayerManager.LastLoco?.trainset?.cars?.Find(car => car.ID == debt.ID);
            if (locoInTrainset == null)
            {
                DebugLog($"Locomotive {debt.ID} not found in last trainset.");
                return debt.GetTotalPrice();
            }

            var fees = GetNonIgnoredFees(debt);
            DebugLog($"Locomotive {locoInTrainset.ID} is in player's last trainset. Fees = {fees}, ignore all = {_settings.IgnoreAllFees}.");
            return fees;
        }

        private static float GetTotalDebtForFeeValidationTypeExistingLocos(DisplayableDebt debt)
        {
            if (!(debt is ExistingLocoDebt))
                return debt.GetTotalPrice();
            
            var fees = GetNonIgnoredFees(debt);
            DebugLog($"Locomotive {debt.ID} still exists. Fees = {fees}, ignore all = {_settings.IgnoreAllFees}.");
            return fees;
        }

        [HarmonyPatch(typeof(CareerManagerDebtController), "IsPlayerAllowedToTakeJob")]
        public static class IsPlayerAllowedToTakeJobPatch
        {
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                return instructions.MethodReplacer(
                    typeof(DisplayableDebt).GetMethod("GetTotalPrice"),
                    typeof(Main).GetMethod("GetTotalDebtForJobPurposes"));
            }
        }
    }
    
    [SuppressMessage("ReSharper", "FieldCanBeMadeReadOnly.Global")]
    [SuppressMessage("ReSharper", "ConvertToConstant.Global")]
    public class Settings : UnityModManager.ModSettings, IDrawable
    {
        [Draw("Enable debug logging")]
        public bool IsLoggingEnabled = false;

        [Draw("Ignore all fees", Tooltip = "Ignores all loco fees completely, not only the consumable ones")]
        public bool IgnoreAllFees = false;
        
        [Draw(Label = "Fee Validation Type", Type = DrawType.ToggleGroup, Vertical = true, Tooltip = "LastLoco ignores consumable fees for all locomotives from latest entered trainset.\nExistingLocos - for all non-despawned locomotives.")]
        public FeeValidationType SelectedValidationType = FeeValidationType.LastLoco;

        public override void Save(UnityModManager.ModEntry entry)
        {
            Save<Settings>(this, entry);
        }

        public void OnChange() { /* Do nothing */ }
    }
    
    public enum FeeValidationType
    {
        [Description("Ignore fees from all locomotives coupled to the last entered locomotive")]
        LastLoco,
        [Description("Ignore fees from all locomotives that have not yet despawned")]
        ExistingLocos,
    }
}