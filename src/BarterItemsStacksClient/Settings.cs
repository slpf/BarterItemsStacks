using System;
using BepInEx.Configuration;
using EFT;
using UnityEngine;

namespace BarterItemsStacksClient;

public static class Settings
{
    public static ConfigEntry<bool> StashOnlyStacking {get; private set;}
    public static ConfigEntry<bool> FirStackableResources {get; set;}
    public static ConfigEntry<bool> FirStackableMed {get; set;}
    public static ConfigEntry<bool> FirStackableFoodDrinks {get; set;}
    public static ConfigEntry<bool> FirStackableRepairKits {get; set;}

    public static void Init(ConfigFile config)
    {
        StashOnlyStacking = config.Bind("General", "Stash only stacking", false, new ConfigDescription(
            "Only stack modded items in the stash and containers inside it. Split stacks before moving them or their containers to your character. Vanilla stacks are unaffected. Can only be changed outside a raid.",
            new StashOnlyRestriction(), new ConfigurationManagerAttributes { CustomDrawer = DrawStashOnlyStacking, HideDefaultButton = true }));
        FirStackableResources = config.Bind("FiR & non-FiR stacking (behavior may be unpredictable)", "Barter items", false, new ConfigDescription("Allows you to stack FiR and non-FiR barter items. The resulting stack is always non-FiR."));
        FirStackableMed = config.Bind("FiR & non-FiR stacking (behavior may be unpredictable)","Medical items", false, new ConfigDescription("Allows you to stack FiR and non-FiR medical items. The resulting stack is always non-FiR."));
        FirStackableFoodDrinks = config.Bind("FiR & non-FiR stacking (behavior may be unpredictable)","Food/Drink items", false, new ConfigDescription("Allows you to stack FiR and non-FiR food/drink items. The resulting stack is always non-FiR."));
        FirStackableRepairKits = config.Bind("FiR & non-FiR stacking (behavior may be unpredictable)","Repair kit items", false, new ConfigDescription("Allows you to stack FiR and non-FiR repair kit items. The resulting stack is always non-FiR."));
    }

    private static void DrawStashOnlyStacking(ConfigEntryBase setting)
    {
        if (setting is not ConfigEntry<bool> entry) return;

        var label = entry.Value ? "Enabled" : "Disabled";
        if (InGameStatus.InRaid)
        {
            GUILayout.Label($"{label} (Locked in raid)");
            return;
        }

        bool value = GUILayout.Toggle(entry.Value, label, GUILayout.ExpandWidth(true));
        if (GUILayout.Button("Reset", GUILayout.ExpandWidth(false))) value = (bool)entry.DefaultValue;
        if (value != entry.Value) entry.Value = value;
    }

    private sealed class ConfigurationManagerAttributes
    {
        public Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton;
    }

    private sealed class StashOnlyRestriction() : AcceptableValueBase(typeof(bool))
    {
        public override bool IsValid(object value) =>
            value is bool enabled && (StashOnlyStacking == null || !InGameStatus.InRaid || enabled == StashOnlyStacking.Value);

        public override object Clamp(object value) => IsValid(value) ? value : StashOnlyStacking?.Value ?? false;

        public override string ToDescriptionString() => string.Empty;
    }
}
