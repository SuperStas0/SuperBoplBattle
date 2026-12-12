using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;

namespace SuperBoplBattle;

public static class Presets {
    public const int slots = 10;
    public const int match = 0;
    public const int abilities = 1;
    public const int nameLimit = 24;

    private const char field = '|';
    private const char pair = ';';
    private const char equal = '=';
    private static readonly string[] partCodes = new string[] { "M", "A" };
    private const string abilitiesKey = "Match.NumberOfAbilities";

    private static readonly ConfigEntry<string>[] stored = new ConfigEntry<string>[slots];
    private static readonly string[] defaults = new string[] {
        "Competitive|MA|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=false;Match.RandomMirroring=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=15;Randomizer.SuddenDeathMax=60;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=13;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=20;Randomizer.HideAbilitiesUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=3;Randomizer.CastTimeMaxTenths=13;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=3;Randomizer.ProjectileScaleMaxTenths=18;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=3;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-5;Randomizer.PlayerScaleMaxTenths=5;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleUseCountMax=3;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleMax=-1;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerRandom=true;Abilities.GustPowerMinTenths=10;Abilities.DashLengthRandom=true;Abilities.DashSpeedRandom=true;Abilities.EnginePowerRandom=true;Abilities.EngineLifespanRandom=true;Abilities.BlinkGunDurationRandom=true;Abilities.RockDurationRandom=true;Abilities.RockScaleRandom=true;Abilities.RockScaleMinTenths=10;Abilities.MeteorPowerRandom=true;Abilities.BeamRotationSpeedRandom=true;Abilities.BeamDurationRandom=true;Abilities.GrenadeBlowTimeRandom=true;Abilities.SmokeCloudsRandom=true;Abilities.RollWindUpTimeRandom=true;Abilities.RollDurationRandom=true;Abilities.MineActivationTimeRandom=true;Abilities.MineBlowUpTimeRandom=true;Abilities.MineTriggerAreaRandom=true;Abilities.TeleportAreaRandom=true;Abilities.MagnetGunHoldDurationRandom=true;Abilities.SpikeSizeRandom=true;Abilities.GustCastTimeTenths=6;Abilities.Banned=Grappling hook,Growth ray,Invisibility,Platform,Push,Revival,Shrink ray,Time stop",
        "Relaxed|MA|Match.GuaranteeOffensiveWeapon=true;Match.JumpsAmount=2;Randomizer.SuddenDeathOn=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=8;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=8;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileSpeedOn=true;Randomizer.PlayerScaleOn=true;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=-1;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerTenths=14;Abilities.RockScaleTenths=15;Abilities.InvisibilityRechargeWhileInvisible=true;Abilities.BlackHolePushable=true;Abilities.TeleportPushable=true;Abilities.GustCastTimeTenths=6;Abilities.Banned=",
        "Mayhem|MA|Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.RerollAfterUse=true;Match.JumpsAmount=2;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=13;Randomizer.ProjectileSpeedMaxTenths=20;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.GrenadeBlowTimeTenths=7;Abilities.MineActivationTimeTenths=5;Abilities.MineTriggerAreaTenths=15;Abilities.Banned=Beam,Black hole,Drill,Engine,Grappling hook,Invisibility,Magnet gun,Platform,Push,Revival,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
        "Secrets|MA|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=15;Match.CastTimeTenths=13;Match.RerollAfterUse=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=60;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=false;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=11;Randomizer.CooldownMaxTenths=17;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=10;Randomizer.CastTimeMaxTenths=16;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=6;Randomizer.ProjectileSpeedMaxTenths=10;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.UniqueProperties=true;Abilities.GustPowerTenths=14;Abilities.RockScaleTenths=15;Abilities.GrenadeBlowTimeRandom=true;Abilities.MineBlowUpTimeRandom=true;Abilities.SmokeCloudsTenths=15;Abilities.GustCastTimeTenths=6;Abilities.Banned=",
        "Chaos|MA|Match.GuaranteeOffensiveWeapon=true;Match.RerollAfterUse=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=33;Randomizer.HideAbilitiesUnique=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.JumpsAmountOn=true;Randomizer.JumpsAmountMax=3;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerRandom=true;Abilities.GustPowerMinTenths=10;Abilities.GustPowerMaxTenths=25;Abilities.DashLengthRandom=true;Abilities.DashSpeedRandom=true;Abilities.EnginePowerRandom=true;Abilities.EngineLifespanRandom=true;Abilities.BlinkGunDurationRandom=true;Abilities.RockDurationRandom=true;Abilities.RockScaleRandom=true;Abilities.RockScaleMinTenths=10;Abilities.RockScaleMaxTenths=30;Abilities.MeteorPowerRandom=true;Abilities.BeamRotationSpeedRandom=true;Abilities.BeamDurationRandom=true;Abilities.GrenadeBlowTimeRandom=true;Abilities.SmokeCloudsRandom=true;Abilities.RollWindUpTimeRandom=true;Abilities.RollDurationRandom=true;Abilities.MineActivationTimeRandom=true;Abilities.MineBlowUpTimeRandom=true;Abilities.MineTriggerAreaRandom=true;Abilities.TeleportAreaRandom=true;Abilities.GrapplingHookLengthRandom=true;Abilities.MagnetGunHoldDurationRandom=true;Abilities.SpikeSizeRandom=true;Abilities.UniqueProperties=true;Abilities.InvisibilityRechargeWhileInvisible=true;Abilities.BlackHolePushable=true;Abilities.TeleportPushable=true;Abilities.RevivalPushable=true;Abilities.GustCastTimeTenths=6;Abilities.Banned="
    };

    private static readonly string[][] previous = new string[][] {
        new string[] {
            "Competitive|MA|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=false;Match.RandomMirroring=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=15;Randomizer.SuddenDeathMax=60;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=13;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=20;Randomizer.HideAbilitiesUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=3;Randomizer.CastTimeMaxTenths=13;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=3;Randomizer.ProjectileScaleMaxTenths=18;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=3;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-5;Randomizer.PlayerScaleMaxTenths=5;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleUseCountMax=3;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleMax=2;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerRandom=true;Abilities.DashLengthRandom=true;Abilities.DashSpeedRandom=true;Abilities.EnginePowerRandom=true;Abilities.EngineLifespanRandom=true;Abilities.BlinkGunDurationRandom=true;Abilities.RockDurationRandom=true;Abilities.RockScaleRandom=true;Abilities.MeteorPowerRandom=true;Abilities.BeamRotationSpeedRandom=true;Abilities.BeamDurationRandom=true;Abilities.GrenadeBlowTimeRandom=true;Abilities.SmokeCloudsRandom=true;Abilities.RollWindUpTimeRandom=true;Abilities.RollDurationRandom=true;Abilities.MineActivationTimeRandom=true;Abilities.MineBlowUpTimeRandom=true;Abilities.MineTriggerAreaRandom=true;Abilities.TeleportAreaRandom=true;Abilities.MagnetGunHoldDurationRandom=true;Abilities.SpikeSizeRandom=true;Abilities.Banned=Grappling hook,Growth ray,Invisibility,Platform,Push,Revival,Shrink ray,Time stop",
            "Competitive|MA|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=false;Match.RandomMirroring=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=15;Randomizer.SuddenDeathMax=60;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=13;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=20;Randomizer.HideAbilitiesUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=3;Randomizer.CastTimeMaxTenths=13;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=3;Randomizer.ProjectileScaleMaxTenths=18;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=3;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-5;Randomizer.PlayerScaleMaxTenths=5;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleUseCountMax=3;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleMax=2;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerRandom=true;Abilities.DashLengthRandom=true;Abilities.DashSpeedRandom=true;Abilities.EnginePowerRandom=true;Abilities.EngineLifespanRandom=true;Abilities.BlinkGunDurationRandom=true;Abilities.RockDurationRandom=true;Abilities.RockScaleRandom=true;Abilities.MeteorPowerRandom=true;Abilities.BeamRotationSpeedRandom=true;Abilities.BeamDurationRandom=true;Abilities.UniqueProperties=true;Abilities.Banned=Grappling hook,Growth ray,Invisibility,Platform,Push,Revival,Shrink ray,Time stop",
            "Competitive|MRB|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=false;Match.RandomMirroring=true;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=15;Randomizer.SuddenDeathMax=60;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=13;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=3;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-5;Randomizer.BlackHoleScaleMax=2;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=20;Randomizer.HideAbilitiesUnique=true;Randomizer.RerollAfterUseOn=false;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=3;Randomizer.CastTimeMaxTenths=13;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=3;Randomizer.ProjectileScaleMaxTenths=18;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=3;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.GustOn=true;Randomizer.DashOn=true;Randomizer.EngineOn=true;Randomizer.BlinkGunOn=true;Randomizer.RockOn=true;Randomizer.MeteorOn=true;Randomizer.BeamOn=true;Randomizer.UniqueAbilityProperties=true;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-5;Randomizer.PlayerScaleMaxTenths=5;Randomizer.PlayerScaleUnique=false;Abilities.Banned=Grappling hook,Growth ray,Invisibility,Platform,Push,Revival,Shrink ray,Time stop"
        },
        new string[] {
            "Relaxed|MA|Match.GuaranteeOffensiveWeapon=true;Match.JumpsAmount=2;Randomizer.SuddenDeathOn=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=8;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=8;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileSpeedOn=true;Randomizer.PlayerScaleOn=true;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.InvisibilityRechargeWhileInvisible=true;Abilities.BlackHolePushable=true;Abilities.TeleportPushable=true;Abilities.Banned=",
            "Relaxed|MA|Match.GuaranteeOffensiveWeapon=true;Randomizer.SuddenDeathOn=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=10;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=10;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileSpeedOn=true;Randomizer.PlayerScaleOn=true;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.Banned=",
            "Relaxed|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=30;Randomizer.SuddenDeathMax=90;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=3;Randomizer.CooldownMaxTenths=10;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=5;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=false;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=10;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=5;Randomizer.ProjectileScaleMaxTenths=15;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=5;Randomizer.ProjectileSpeedMaxTenths=15;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=false;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned="
        },
        new string[] {
            "Mayhem|MA|Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.RerollAfterUse=true;Match.JumpsAmount=2;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=13;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.DisplayRandomizations=true;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.GrenadeBlowTimeTenths=7;Abilities.MineActivationTimeTenths=5;Abilities.MineTriggerAreaTenths=15;Abilities.Banned=Beam,Black hole,Drill,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
            "Mayhem|MA|Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.RerollAfterUse=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=12;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.DisplayRandomizations=true;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.Banned=Beam,Black hole,Drill,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
            "Mayhem|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=false;Randomizer.SuddenDeathMin=30;Randomizer.SuddenDeathMax=90;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=false;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=5;Randomizer.BlackHoleScaleOn=false;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=12;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=false;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned=Beam,Black hole,Drill,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
            "Mayhem|MA|Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.RerollAfterUse=true;Match.JumpsAmount=2;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=13;Randomizer.ProjectileSpeedMaxTenths=20;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.GrenadeBlowTimeTenths=7;Abilities.MineActivationTimeTenths=5;Abilities.MineTriggerAreaTenths=15;Abilities.Banned=Beam,Black hole,Drill,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop",
            "Explosions|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUses=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=5;Match.CastTimeTenths=5;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=false;Randomizer.SuddenDeathMin=30;Randomizer.SuddenDeathMax=90;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=2;Randomizer.CooldownMaxTenths=7;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=false;Randomizer.BlackHoleUsesMin=1;Randomizer.BlackHoleUsesMax=5;Randomizer.BlackHoleScaleOn=false;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=2;Randomizer.CastTimeMaxTenths=6;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=13;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=12;Randomizer.ProjectileSpeedMaxTenths=18;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=false;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned=Beam,Black hole,Drill,Duplicator,Engine,Grappling hook,Gust,Invisibility,Magnet gun,Platform,Push,Revival,Rock,Roll,Smoke,Spike,Teleport,Tesla coil,Throw,Time stop"
        },
        new string[] {
            "Secrets|MA|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=15;Match.CastTimeTenths=13;Match.RerollAfterUse=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=60;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=false;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=11;Randomizer.CooldownMaxTenths=17;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=10;Randomizer.CastTimeMaxTenths=16;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=6;Randomizer.ProjectileSpeedMaxTenths=10;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.UniqueProperties=true;Abilities.GrenadeBlowTimeRandom=true;Abilities.MineBlowUpTimeRandom=true;Abilities.SmokeCloudsTenths=15;Abilities.Banned=",
            "Secrets|MA|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.AbilityCooldownTenths=15;Match.CastTimeTenths=13;Match.RerollAfterUse=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=60;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=false;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=12;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=10;Randomizer.CastTimeMaxTenths=16;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=6;Randomizer.ProjectileSpeedMaxTenths=10;Abilities.BlackHoleUseCountMax=5;Abilities.BlackHoleScaleMin=-3;Abilities.BlackHoleScaleMax=0;Abilities.BlackHoleScaleUnique=true;Abilities.Banned=",
            "Secrets|MRB|Match.HideAbilities=true;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=15;Match.CastTimeTenths=13;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=60;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=false;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=12;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=false;Randomizer.AbilityAmountTwoChance=20;Randomizer.AbilityAmountOneChance=10;Randomizer.BlackHoleUsesOn=false;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=5;Randomizer.BlackHoleScaleOn=false;Randomizer.BlackHoleScaleMin=-3;Randomizer.BlackHoleScaleMax=0;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=false;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=false;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=false;Randomizer.JumpHeightMinTenths=5;Randomizer.JumpHeightMaxTenths=15;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=10;Randomizer.CastTimeMaxTenths=16;Randomizer.ProjectileScaleOn=false;Randomizer.ProjectileScaleMinTenths=5;Randomizer.ProjectileScaleMaxTenths=15;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=6;Randomizer.ProjectileSpeedMaxTenths=10;Randomizer.GustOn=false;Randomizer.DashOn=false;Randomizer.EngineOn=false;Randomizer.BlinkGunOn=false;Randomizer.RockOn=false;Randomizer.MeteorOn=false;Randomizer.BeamOn=false;Randomizer.UniqueAbilityProperties=false;Randomizer.DisplayRandomizations=false;Randomizer.PlayerScaleOn=false;Randomizer.PlayerScaleMinTenths=-10;Randomizer.PlayerScaleMaxTenths=10;Randomizer.PlayerScaleUnique=false;Abilities.Banned="
        },
        new string[] {
            "Chaos|MA|Match.GuaranteeOffensiveWeapon=true;Match.RerollAfterUse=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=33;Randomizer.HideAbilitiesUnique=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.JumpsAmountOn=true;Randomizer.JumpsAmountMax=3;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerRandom=true;Abilities.DashLengthRandom=true;Abilities.DashSpeedRandom=true;Abilities.EnginePowerRandom=true;Abilities.EngineLifespanRandom=true;Abilities.BlinkGunDurationRandom=true;Abilities.RockDurationRandom=true;Abilities.RockScaleRandom=true;Abilities.MeteorPowerRandom=true;Abilities.BeamRotationSpeedRandom=true;Abilities.BeamDurationRandom=true;Abilities.GrenadeBlowTimeRandom=true;Abilities.SmokeCloudsRandom=true;Abilities.RollWindUpTimeRandom=true;Abilities.RollDurationRandom=true;Abilities.MineActivationTimeRandom=true;Abilities.MineBlowUpTimeRandom=true;Abilities.MineTriggerAreaRandom=true;Abilities.TeleportAreaRandom=true;Abilities.GrapplingHookLengthRandom=true;Abilities.MagnetGunHoldDurationRandom=true;Abilities.SpikeSizeRandom=true;Abilities.UniqueProperties=true;Abilities.InvisibilityRechargeWhileInvisible=true;Abilities.BlackHolePushable=true;Abilities.TeleportPushable=true;Abilities.RevivalPushable=true;Abilities.Banned=",
            "Chaos|MA|Match.GuaranteeOffensiveWeapon=true;Match.RerollAfterUse=true;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=33;Randomizer.HideAbilitiesUnique=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.BlackHoleUseCountRandom=true;Abilities.BlackHoleScaleRandom=true;Abilities.BlackHoleScaleUnique=true;Abilities.GustPowerRandom=true;Abilities.DashLengthRandom=true;Abilities.DashSpeedRandom=true;Abilities.EnginePowerRandom=true;Abilities.EngineLifespanRandom=true;Abilities.BlinkGunDurationRandom=true;Abilities.RockDurationRandom=true;Abilities.RockScaleRandom=true;Abilities.MeteorPowerRandom=true;Abilities.BeamRotationSpeedRandom=true;Abilities.BeamDurationRandom=true;Abilities.UniqueProperties=true;Abilities.Banned=",
            "Chaos|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUseCount=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUseCountMin=1;Randomizer.BlackHoleUseCountMax=0;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-5;Randomizer.BlackHoleScaleMax=5;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=33;Randomizer.HideAbilitiesUnique=true;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.GustOn=true;Randomizer.DashOn=true;Randomizer.EngineOn=true;Randomizer.BlinkGunOn=true;Randomizer.RockOn=true;Randomizer.MeteorOn=true;Randomizer.BeamOn=true;Randomizer.UniqueAbilityProperties=true;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.Banned=",
            "Chaos|MRB|Match.HideAbilities=false;Match.GuaranteeOffensiveWeapon=true;Match.NaturalAbilitySpawning=true;Match.RandomMirroring=false;Match.BlackHoleUses=1;Match.BlackHoleScale=0;Match.AbilityCooldownTenths=10;Match.CastTimeTenths=10;Match.PlayerScaleTenths=0;Match.SuddenDeathSeconds=-2;Match.NumberOfAbilities=3;Randomizer.SuddenDeathOn=true;Randomizer.SuddenDeathMin=10;Randomizer.SuddenDeathMax=120;Randomizer.SuddenDeathExposeTime=true;Randomizer.CooldownOn=true;Randomizer.CooldownMinTenths=1;Randomizer.CooldownMaxTenths=20;Randomizer.CooldownUnique=true;Randomizer.AbilityAmountOn=true;Randomizer.AbilityAmountTwoChance=15;Randomizer.AbilityAmountOneChance=15;Randomizer.BlackHoleUsesOn=true;Randomizer.BlackHoleUsesMin=1;Randomizer.BlackHoleUsesMax=6;Randomizer.BlackHoleScaleOn=true;Randomizer.BlackHoleScaleMin=-5;Randomizer.BlackHoleScaleMax=5;Randomizer.BlackHoleScaleUnique=true;Randomizer.HideAbilitiesOn=true;Randomizer.HideAbilitiesChance=50;Randomizer.HideAbilitiesUnique=true;Randomizer.RerollAfterUseOn=true;Randomizer.JumpHeightOn=true;Randomizer.JumpHeightMinTenths=3;Randomizer.JumpHeightMaxTenths=20;Randomizer.CastTimeOn=true;Randomizer.CastTimeMinTenths=0;Randomizer.CastTimeMaxTenths=20;Randomizer.ProjectileScaleOn=true;Randomizer.ProjectileScaleMinTenths=2;Randomizer.ProjectileScaleMaxTenths=20;Randomizer.ProjectileSpeedOn=true;Randomizer.ProjectileSpeedMinTenths=2;Randomizer.ProjectileSpeedMaxTenths=20;Randomizer.GustOn=true;Randomizer.DashOn=true;Randomizer.EngineOn=true;Randomizer.BlinkGunOn=true;Randomizer.RockOn=true;Randomizer.MeteorOn=true;Randomizer.BeamOn=true;Randomizer.UniqueAbilityProperties=true;Randomizer.DisplayRandomizations=true;Randomizer.PlayerScaleOn=true;Randomizer.PlayerScaleMinTenths=-15;Randomizer.PlayerScaleMaxTenths=20;Randomizer.PlayerScaleUnique=true;Abilities.Banned="
        }
    };

    public static void init(ConfigFile config) {
        for (var i = 0; i < slots; i++) {
            stored[i] = config.Bind("Presets", "Slot" + (i + 1), i < defaults.Length ? defaults[i] : "", "Saved preset. Written by the presets popup of the settings menu.");
            var migrated = migrate(stored[i].Value);
            if (migrated != stored[i].Value) stored[i].Value = migrated;
            if (builtIn(i) && (fields(i) == null || old(i))) stored[i].Value = defaults[i];
        }
    }

    private static bool old(int slot) {
        foreach (var text in previous[slot]) {
            if (stored[slot].Value == migrate(text)) return true;
        }
        return false;
    }

    private static string codes(string text) {
        if (!text.Contains("R") && !text.Contains("B")) return text;
        var result = "";
        if (text.Contains("M") || text.Contains("R")) result += partCodes[match];
        if (text.Contains("B") || text.Contains("R")) result += partCodes[abilities];
        return result;
    }

    private static string migrate(string text) {
        if (string.IsNullOrEmpty(text)) return text;
        var parts = text.Split(new char[] { field }, 3);
        if (parts.Length < 3) return text;
        parts[1] = codes(parts[1]);
        var items = parts[2].Split(pair);
        for (var i = 0; i < items.Length; i++) {
            var split = items[i].IndexOf(equal);
            if (split > 0) items[i] = OldKeys.presetItem(items[i].Substring(0, split), items[i].Substring(split + 1));
        }
        return parts[0] + field + parts[1] + field + string.Join(pair.ToString(), items);
    }

    public static bool builtIn(int slot) {
        return slot >= 0 && slot < defaults.Length;
    }

    public static bool modified(int slot) {
        return builtIn(slot) && stored[slot].Value != defaults[slot];
    }

    public static bool empty(int slot) {
        return fields(slot) == null;
    }

    public static string defaultName(int slot) {
        return builtIn(slot) ? defaults[slot].Substring(0, defaults[slot].IndexOf(field)) : "Slot " + (slot - defaults.Length + 1);
    }

    public static string name(int slot) {
        var parts = fields(slot);
        return parts == null ? defaultName(slot) : parts[0];
    }

    public static bool contains(int slot, int part) {
        var parts = fields(slot);
        return parts != null && parts[1].Contains(partCodes[part]);
    }

    public static string clean(string text) {
        var builder = new StringBuilder();
        foreach (var character in text ?? "") {
            if (character == field || character == pair || character == equal || char.IsControl(character)) continue;
            builder.Append(character);
        }
        var result = builder.ToString().Trim();
        return result.Length > nameLimit ? result.Substring(0, nameLimit) : result;
    }

    private static List<ConfigEntryBase> entriesOf(int part) {
        var list = new List<ConfigEntryBase>();
        if (part == match) {
            list.AddRange(Features.matchEntries());
            list.AddRange(Rando.all);
        }
        else list.AddRange(AbilitySettings.all);
        return list;
    }

    public static void save(int slot, string title, bool[] include) {
        var codes = new StringBuilder();
        var values = new List<string>();
        for (var part = 0; part < partCodes.Length; part++) {
            if (!include[part]) continue;
            codes.Append(partCodes[part]);
            foreach (var entry in entriesOf(part)) {
                values.Add(keyOf(entry) + equal + entry.GetSerializedValue());
            }
            if (part == abilities) values.Add(keyOf(BannedAbilities.stored) + equal + BannedAbilities.stored.GetSerializedValue());
            var settings = Settings.Get();
            if (part == match && settings != null) values.Add(abilitiesKey + equal + RandomAmountGetter.stored(settings));
        }
        if (codes.Length == 0) return;
        var named = clean(title);
        if (named.Length == 0) named = defaultName(slot);
        stored[slot].Value = named + field + codes + field + string.Join(pair.ToString(), values);
        Persist.dirty = true;
    }

    public static void load(int slot, bool[] include) {
        var parts = fields(slot);
        if (parts == null) return;
        var targets = new Dictionary<string, ConfigEntryBase>();
        var loaded = new bool[partCodes.Length];
        for (var part = 0; part < partCodes.Length; part++) {
            loaded[part] = include[part] && parts[1].Contains(partCodes[part]);
            if (!loaded[part]) continue;
            foreach (var entry in entriesOf(part)) {
                entry.BoxedValue = entry.DefaultValue;
                targets[keyOf(entry)] = entry;
            }
        }
        if (loaded[abilities]) targets[keyOf(BannedAbilities.stored)] = BannedAbilities.stored;
        if (loaded[match] && Settings.Get() != null) Settings.Get().NumberOfAbilities = 3;
        foreach (var item in parts[2].Split(pair)) {
            var split = item.IndexOf(equal);
            if (split <= 0) continue;
            var key = item.Substring(0, split);
            var value = item.Substring(split + 1);
            if (key == abilitiesKey) {
                int count;
                if (loaded[match] && int.TryParse(value, out count) && Settings.Get() != null) Settings.Get().NumberOfAbilities = UnityEngine.Mathf.Clamp(count, 1, 3);
                continue;
            }
            ConfigEntryBase entry;
            if (!targets.TryGetValue(key, out entry)) continue;
            try {
                entry.SetSerializedValue(value);
            }
            catch (System.Exception error) {
                Plugin.log.LogWarning("Preset value " + key + " skipped: " + error.Message);
            }
        }
        if (loaded[abilities]) BannedAbilities.reload();
        Persist.dirty = true;
    }

    public static void rename(int slot, string title) {
        var parts = fields(slot);
        if (parts == null) return;
        var named = clean(title);
        if (named.Length == 0) named = defaultName(slot);
        if (named == parts[0]) return;
        stored[slot].Value = named + field + parts[1] + field + parts[2];
        Persist.dirty = true;
    }

    public static void delete(int slot) {
        stored[slot].Value = "";
        Persist.dirty = true;
    }

    public static void reset(int slot) {
        if (!builtIn(slot)) return;
        stored[slot].Value = defaults[slot];
        Persist.dirty = true;
    }

    private static string keyOf(ConfigEntryBase entry) {
        return entry.Definition.Section + "." + entry.Definition.Key;
    }

    private static string[] fields(int slot) {
        if (slot < 0 || slot >= slots) return null;
        var parts = stored[slot].Value.Split(new char[] { field }, 3);
        if (parts.Length < 3 || parts[1].Length == 0) return null;
        return parts;
    }
}
