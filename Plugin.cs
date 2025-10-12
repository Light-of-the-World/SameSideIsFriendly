using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using SameSideIsFriendly.Patches;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SameSideIsFriendly
{
    [BepInPlugin("Light.SameSideIsFriendly", "SameSideIsFriendly", "1.0.1")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;

        // BaseUnityPlugin inherits MonoBehaviour, so you can use base unity functions like Awake() and Update()
        private void Awake()
        {
            // save the Logger to variable so we can use it elsewhere in the project
            Log = Logger;
            var harmony = new Harmony("xyz.lotw.samesideisfriendly");
            new MatchStartedPatchSSIF().Enable();
            new MatchEndedPatchSSIF().Enable();
            new BotOwnerCatcherSSIF().Enable();
            new PreventFriendFromBecomingEnemy().Enable();
            new TestPatch().Enable();
            new SSIFKillPatch().Enable();

            //SAINDontBeMeanPlease.SSIFPatchSAINIfInstalled(harmony);
            Log.LogWarning("SameSideIsFriendly Loaded");
            //Don't forget to enable patches here!
        }
    }
}
