using EFT;
using HarmonyLib;
using SameSideIsFriendly.Codebase;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace SameSideIsFriendly.Patches
{
    internal class SAINDontBeMeanPlease
    {
        public static bool IsSAINInstalled()
        {
            var directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            directory = Path.Combine(directory, "SAIN");
            return Directory.Exists(directory);
            //return AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "SAIN");
        }
        private static Type squadType = null;
        private static Type SAINEnableClass = null;
        private static Type GroupClass = null;

        private static Type BotHearingClass = null;

        private static Type EnemyListController = null;

        public static void SSIFPatchSAINIfInstalled(Harmony harmony)
        {
            if (IsSAINInstalled())
            {
                Plugin.Log.LogInfo("SSIF detected SAIN, trying to patch it");
                if (squadType == null)
                {
                    squadType = Type.GetType("SAIN.BotController.Classes.Squad, SAIN");
                }

                if (SAINEnableClass == null)
                {
                    SAINEnableClass = Type.GetType("SAIN.SAINEnableClass, SAIN");
                }

                if (GroupClass == null)
                {
                    GroupClass = Type.GetType("SAIN.SAINComponent.Classes.Talk.GroupTalk, SAIN");
                }

                if (BotHearingClass == null)
                {
                    BotHearingClass = Type.GetType("SAIN.Components.BotControllerSpace.Classes.BotHearingClass, SAIN");
                }

                if (EnemyListController == null)
                {
                    EnemyListController = Type.GetType("SAIN.SAINComponent.Classes.EnemyClasses.EnemyListController, SAIN");
                }

                if (squadType != null)
                {
                    // disable this for followers
                    harmony.Patch(AccessTools.Method(squadType, "clearPlayerPlace"), new HarmonyMethod(typeof(SAINDontBeMeanPlease).GetMethod(nameof(PatchClearPlayerPlace), BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)));
                }

                if (SAINEnableClass != null)
                {
                    harmony.Patch(AccessTools.Method(SAINEnableClass, "isBotExcluded"), new HarmonyMethod(typeof(SAINDontBeMeanPlease).GetMethod(nameof(PatchisBotExcluded), BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)));
                }


                /*if (EnemyListController != null)
                {
                    harmony.Patch(AccessTools.Method(EnemyListController, "CheckAddEnemy"), new HarmonyMethod(typeof(SAINPatch).GetMethod(nameof(PatchCheckAddEnemy), BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)));
                }*/

                if (squadType != null && SAINEnableClass != null)
                {
                    Plugin.Log.LogInfo("SSIF Patched SAIN");
                }
            }
            else Plugin.Log.LogInfo("SSIF did not detect SAIN.");
        }
        [HarmonyPrefix]
        private static bool PatchClearPlayerPlace(object __instance, IPlayer player)
        {

            PropertyInfo membersProperty = squadType.GetProperty("Members");

            if (membersProperty == null)
            {
                return true;
            }

            var Members = membersProperty.GetValue(__instance);

            if (Members == null)
            {
                return true;
            }

            bool allow = true;

            try
            {
                // Get the type of the dictionary
                Type dictionaryType = Members.GetType();
                // Get the enumerator method
                MethodInfo getEnumeratorMethod = dictionaryType.GetMethod("GetEnumerator");
                // Get the enumerator
                var enumerator = getEnumeratorMethod.Invoke(Members, null);
                // Get the type of the enumerator
                Type enumeratorType = enumerator.GetType();
                // Get the MoveNext method
                MethodInfo moveNextMethod = enumeratorType.GetMethod("MoveNext");
                // Get the Current property
                PropertyInfo currentProperty = enumeratorType.GetProperty("Current");

                while ((bool)moveNextMethod.Invoke(enumerator, null))
                {
                    var current = currentProperty.GetValue(enumerator);

                    // Get the KeyValuePair type
                    Type kvpType = current.GetType();

                    // Get the Value property
                    PropertyInfo valueProperty = kvpType.GetProperty("Value");

                    var bot = valueProperty.GetValue(current);
                    if (bot != null)
                    {

                        Type botType = bot.GetType();
                        PropertyInfo botOwnerProperty = botType.GetProperty("BotOwner");

                        if (botOwnerProperty != null)
                        {

                            BotOwner botOwner = botOwnerProperty.GetValue(bot) as BotOwner;

                            if (botOwner == null)
                            {

                                return true;
                            }

                            if (botOwner != null && DiscountFriendlyPMC.friendlyBots.Contains(botOwner))
                            {
                                allow = false;
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("Failed to run SAIN clearPlayerPlace Patch");
                Plugin.Log.LogError(ex);
            }
            return allow;
        }


        [HarmonyPrefix]
        private static bool PatchCheckAddEnemy(object __instance, IPlayer IPlayer)
        {
            BotOwner botOwner = EnemyListController.GetProperty("BotOwner").GetValue(__instance) as BotOwner;
            if (botOwner != null && DiscountFriendlyPMC.friendlyBots.Contains(botOwner))
            {
                Plugin.Log.LogInfo($"Returning false on bot {botOwner.Profile.Nickname} in PatchCheckAddEnemy. Is this correct?");
                return false;
            }

            return true;
        }
        [HarmonyPrefix]
        private static bool PatchisBotExcluded(BotOwner botOwner, ref bool __result)
        {
            if (DiscountFriendlyPMC.friendlyBots.Contains(botOwner))
            {
                Plugin.Log.LogInfo($"Returning false on bot {botOwner.Profile.Nickname} in PatchIsBotExcluded. Is this correct?");
                __result = true;
                return false;
            }
            return true;
        }
    }
}
