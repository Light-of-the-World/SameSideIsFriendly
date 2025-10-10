using Comfort.Common;
using EFT;
using HarmonyLib;
using SameSideIsFriendly;
using SameSideIsFriendly.Codebase;
using SPT.Reflection.Patching;
using SPT.Reflection.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

namespace SameSideIsFriendly.Patches
{
    internal class MatchStartedPatchSSIF : ModulePatch
    {
        public static DiscountFriendlyPMC thing;
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
        }

        [PatchPostfix]
        private static void Postfix(GameWorld __instance)
        {
            if (__instance.LocationId.ToLower() == "hideout") return;
            if (__instance is HideoutGameWorld) return;
            Plugin.Log.LogInfo("(SSIF) Match started. Beginning SSIF.");
            DiscountFriendlyPMC.isRaidOver = false;
            Player player = Singleton<GameWorld>.Instance.MainPlayer;
            DiscountFriendlyPMC code = __instance.GetOrAddComponent<DiscountFriendlyPMC>();
            thing = new DiscountFriendlyPMC();
            code.Init(__instance,  player);
        }
    }

    internal class MatchEndedPatchSSIF : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.UnregisterPlayer));
        }

        [PatchPostfix]

        private static void Postfix(GameWorld __instance, ref IPlayer iPlayer)
        {
            if (__instance.LocationId.ToLower() == "hideout") return;
            if (__instance is HideoutGameWorld) return;
            if (iPlayer.ProfileId == ClientAppUtils.GetClientApp().GetClientBackEndSession().Profile.ProfileId && !DiscountFriendlyPMC.isRaidOver)
            {
                DiscountFriendlyPMC.isRaidOver = true;
                Plugin.Log.LogInfo("Match over, SSIF is removing itself.");
                DiscountFriendlyPMC manager = __instance.GetOrAddComponent<DiscountFriendlyPMC>();
                DiscountFriendlyPMC.BotsThatHaveSpawned.Clear();
                DiscountFriendlyPMC.friendlyBots.Clear();
                manager.botsChecked.Clear();
                manager.botsDChecked.Clear();
                manager.botsFixed.Clear();
                manager.OnDestroy();
            }
        }
    }
    internal class BotOwnerCatcherSSIF : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotOwner), nameof(BotOwner.PreActivate));
        }

        [PatchPostfix]
        private static void Postfix(BotOwner __instance, BotsGroup group)
        {
            Plugin.Log.LogInfo("SSIF caught a bot spawning, adding it to the list");
            DiscountFriendlyPMC.BotsThatHaveSpawned.Add(__instance, group);
        }
    }
    internal class PreventFriendFromBecomingEnemy : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotEnemiesController), nameof(BotEnemiesController.AddNew));
        }

        [PatchPrefix]
        private static bool Prefix (BotEnemiesController __instance, IPlayer enemy)
        {
            if (enemy != DiscountFriendlyPMC.rPlayerForPatchCheck) return true;
            if (DiscountFriendlyPMC.friendlyBots.Contains(__instance.botOwner_0))
            {
                Plugin.Log.LogInfo($"Preventing the friendly bot {__instance.botOwner_0.Profile.Nickname} from becoming hostile to the player, attempted method was BotEnemiesController.AddNew");
                return false;
            }
            else return true;
        }
    }
    internal class TestPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BotsGroup), nameof(BotsGroup.AddEnemy));
        }
        [PatchPrefix]
        private static bool Prefix (BotsGroup __instance, IPlayer person)
        {
            if (person == null || (person.IsAI && person.AIData?.BotOwner?.GetPlayer == null))
            {
                return true;
            }
            if (DiscountFriendlyPMC.hasKilledTeammate) return true;
            if (person.Profile.Info.Side == __instance.Side)
            {
                Plugin.Log.LogInfo("A bot is trying to become hostile.");
                if (DiscountFriendlyPMC.friendlyBots.Contains(__instance._initialBot))
                {
                    Plugin.Log.LogInfo($"Preventing the friendly bot {__instance._initialBot.Profile.Nickname} from becoming hostile to the player, attempted method was BotsGroup.AddEnemy");
                    return false;
                }
                else return true;
            }
            else return true;
        }
    }

    internal class SSIFKillPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LocationStatisticsCollectorAbstractClass), nameof(LocationStatisticsCollectorAbstractClass.OnEnemyKill));
        }

        [PatchPostfix]
        private static void Postfix(LocationStatisticsCollectorAbstractClass __instance, ref DamageInfoStruct damage, ref string playerProfileId)
        {
            Player enemy3 = Singleton<GameWorld>.Instance.GetEverExistedPlayerByID(playerProfileId);
            if (enemy3.Side.ToString().ToLower() == DiscountFriendlyPMC.playerFactionString) Singleton<GameWorld>.Instance.GetComponent<DiscountFriendlyPMC>().PlayerKilledFriendly(enemy3);
        }
    }
}
