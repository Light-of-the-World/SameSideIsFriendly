using Comfort.Common;
using EFT;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace SameSideIsFriendly.Codebase
{
    public class DiscountFriendlyPMC : MonoBehaviour
    {
        public static bool isRaidOver = false;
        private GameWorld gWorld;
        public static bool hasKilledTeammate;
        public Player rPlayer;
        public static IPlayer rPlayerForPatchCheck;
        //private List<Player> botsUpdated;
        public List<BotOwner> botsChecked;
        public List<BotOwner> botsDChecked;
        public static List<BotOwner> botsSpawned = new List<BotOwner>();
        public static List<BotOwner> friendlyBots = new List<BotOwner>();
        public List<BotOwner> botsFixed;
        public static Dictionary<BotOwner, BotsGroup> BotsThatHaveSpawned = new Dictionary<BotOwner, BotsGroup>();
        public static string playerFactionString = "null";
        public void Init(GameWorld world, Player realPlayer)
        {
            gWorld = Singleton<GameWorld>.Instance;
            rPlayer = realPlayer;
            rPlayerForPatchCheck = realPlayer;
            playerFactionString = rPlayer.Side.ToString().ToLower();
            botsChecked = new List<BotOwner>();
            botsFixed = new List<BotOwner>();
            botsDChecked = new List<BotOwner>();
            hasKilledTeammate = false;
            //botsUpdated.Add(rPlayer);
            InvokeRepeating("SetTeamToFriendly", 1f, 5f);
            InvokeRepeating("DoubleCheckFixedBots", 2f, 10f);
            labelStyle = new GUIStyle
            {
                fontSize = 50,
                fontStyle = FontStyle.Bold,
                normal = new GUIStyleState { textColor = Color.white },
                alignment = TextAnchor.MiddleCenter
            };
        }

        private void DoubleCheckFixedBots()
        {
            foreach (var bot in botsChecked)
            {
                if (botsDChecked.Contains(bot)) continue;
                Plugin.Log.LogInfo($"Double checking bot {bot.Profile.Nickname}");
                BotEnemiesController enemiesGroup = bot.EnemiesController;
                BotsGroup botGroup = bot.BotsGroup;
                //if (botsUpdated.Contains(bot.Key)) continue;
                if (enemiesGroup.EnemyInfos.ContainsKey(rPlayer))
                {
                    if (bot.Side == rPlayer.Side)
                    {
                        Plugin.Log.LogWarning($"(SSIF) This bot was already set to be friendly, but still isn't. updating again.");
                        //botGroup.RemoveEnemy(rPlayer, EBotEnemyCause.addPlayer);
                        enemiesGroup.EnemyInfos.Remove(rPlayer);
                        bool flag = enemiesGroup.EnemyInfos.Remove(rPlayer);
                        if (!flag) Plugin.Log.LogWarning("We were unsuccessful in removing the player the second time.");
                        if (bot.BotsGroup.Enemies.ContainsKey(rPlayer)) bot.BotsGroup.RemoveEnemy(rPlayer);
                        if (!bot.BotsGroup.Allies.Contains(rPlayer)) bot.BotsGroup.AddAlly(rPlayer);
                        if (botGroup.IsAlly(rPlayer) == false)
                        {
                            botGroup.AddAlly(rPlayer);
                            botsFixed.Add(bot);
                        }
                        Plugin.Log.LogInfo($"(SSIF) Successfully double checked bot {bot.Profile.Nickname}");
                    }
                }
                botsDChecked.Add(bot);
            }
        }
        
        private void SetTeamToFriendly()
        {
            if (hasKilledTeammate) return;
            if (gWorld == null || rPlayer == null) return;
            //Plugin.Log.LogInfo("(SSIF) Running the ForEach. This is a debug logger, remove this logger before publishing.");
            List<Player> players = Singleton<GameWorld>.Instance.AllAlivePlayersList;
            foreach (var guy in players)
            {
                if (guy.IsAI)
                {
                    BotOwner bot = guy.AIData.BotOwner;
                    BotEnemiesController enemiesGroup = bot.EnemiesController;
                    if (botsChecked.Contains(bot)) continue;
                    Plugin.Log.LogInfo($"Checking bot {bot.Profile.Nickname}");
                    //if (botsUpdated.Contains(bot.Key)) continue;
                    if (enemiesGroup.EnemyInfos.ContainsKey(rPlayer))
                    {
                        if (bot.Side == rPlayer.Side)
                        {
                            Plugin.Log.LogInfo($"(SSIF) This bot should be friendly but isn't, updating.");
                            bool flag = enemiesGroup.EnemyInfos.Remove(rPlayer);
                            if (!flag) Plugin.Log.LogWarning("We were unsuccessful in removing the player");
                            if (bot.BotsGroup.Enemies.ContainsKey(rPlayer)) bot.BotsGroup.RemoveEnemy(rPlayer);
                            if (!bot.BotsGroup.Allies.Contains(rPlayer)) bot.BotsGroup.AddAlly(rPlayer);
                            friendlyBots.Add(bot);
                            /*
                            botGroup.RemoveEnemy(rPlayer);
                            if (botGroup.IsAlly(rPlayer) == false)
                            {
                                botGroup.AddAlly(rPlayer);
                                botsFixed.Add(bot);
                            }
                            */
                            Plugin.Log.LogInfo($"(SSIF) Successfully updated bot {bot.Profile.Nickname}");
                            
                        }
                        else Plugin.Log.LogInfo("Bot should be an enemy, keeping it");
                    }
                    botsChecked.Add(bot);
                }
            }
            return;
            //Plugin.Log.LogInfo("Trying the BotsThatHaveSpawned list...");
            foreach (var bot in BotsThatHaveSpawned.Keys)
            {
                if (botsChecked.Contains(bot)) continue;
                Plugin.Log.LogInfo($"Checking bot {bot.Profile.Nickname}");
                //if (botsUpdated.Contains(bot.Key)) continue;
                if (bot.BotsGroup.IsPlayerEnemy(rPlayer) == true)
                {
                    if (bot.Side == rPlayer.Side)
                    {
                        Plugin.Log.LogInfo($"(SSIF) This bot should be friendly but isn't, updating.");
                        bot.BotsGroup.RemoveEnemy(rPlayer);
                        if (bot.BotsGroup.IsAlly(rPlayer) == false)
                        {
                            bot.BotsGroup.AddAlly(rPlayer);
                        }
                        Plugin.Log.LogInfo($"(SSIF) Successfully updated bot {bot.Profile.Nickname}");
                    }
                    else Plugin.Log.LogInfo("Bot should be an enemy, keeping it");
                }
                botsChecked.Add(bot);
            }
            return;
            //Singleton<GameWorld>.Instance.AllAlivePlayersList[0].AIData.BotOwner.BotsGroup
            foreach (var bot in DiscountFriendlyPMC.BotsThatHaveSpawned)
            {
                if (botsChecked.Contains(bot.Key)) continue;
                Plugin.Log.LogInfo($"Checking bot {bot.Key.Profile.Nickname}");
                //if (botsUpdated.Contains(bot.Key)) continue;
                if (bot.Value.IsPlayerEnemy(rPlayer) == true)
                {
                    if (bot.Key.Side == rPlayer.Side)
                    {
                        Plugin.Log.LogInfo($"(SSIF) This bot should be friendly but isn't, updating.");
                        bot.Value.RemoveEnemy(rPlayer);
                        if (bot.Value.IsAlly(rPlayer) == false)
                        {
                            bot.Value.AddAlly(rPlayer);
                        }
                        Plugin.Log.LogInfo($"(SSIF) Successfully updated bot {bot.Key.Profile.Nickname}");
                    }
                    else Plugin.Log.LogInfo("Bot should be an enemy, keeping it");
                }
                botsChecked.Add(bot.Key);
            }
        }
        /*
        public void CleanBot(BotOwner bot)
        {
            Plugin.Log.LogInfo($"Bot {bot.Profile.Nickname} just spawned, checking it");
            if (bot.GetPlayer == rPlayer) return;
            if (bot.BotsGroup.IsPlayerEnemy(rPlayer) == true)
            {
                if (bot.Side == rPlayer.Side)
                {
                    Plugin.Log.LogInfo($"(SSIF) Found a bot ({bot.Profile.Nickname}) that should be friendly but isn't, updating.");
                    bot.BotsGroup.RemoveEnemy(rPlayer);
                    if (bot.BotsGroup.IsAlly(rPlayer) == false)
                    {
                        bot.BotsGroup.AddAlly(rPlayer);
                    }
                    Plugin.Log.LogInfo($"(SSIF) Successfully updated bot {bot.Profile.Nickname}");
                }
            }
            botsUpdated.Add(bot);
        }
        */

        private void AddPlayerAsEnemy(BotOwner OGbot)
        {
            foreach (var bot in friendlyBots)
            {
                if (bot == null || bot.BotsGroup == null) continue;
                if (bot.IsDead) continue;
                if (bot == OGbot) continue;
                try
                {
                    bot.BotsGroup.AddEnemy(rPlayer, EBotEnemyCause.byKill);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError(ex);
                    Plugin.Log.LogError("Bot " + bot.name + " was the bot that threw the error, is this the same as " + OGbot.name);
                }
            }
        }

        private string displayText;
        private GUIStyle labelStyle;
        private Color displayColor = Color.red;

        public void PlayerKilledFriendly(Player enemy)
        {
            if (hasKilledTeammate == false)
            {
                BotOwner bot = enemy.AIData.BotOwner;
                if (friendlyBots.Contains(bot)) friendlyBots.Remove(bot);
                hasKilledTeammate = true;
                DisplayTeamkillMessage();
                Invoke("DisableTeamkillMessage", 10);
                CancelInvoke("SetTeamToFriendly");
                CancelInvoke("DoubleCheckFixedBots");
                AddPlayerAsEnemy(bot);
            }
        }

        private void DisplayTeamkillMessage()
        {
            displayText = "Oops...";
        }

        private void DisableTeamkillMessage()
        {
            displayText = null;
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(displayText))
            {
                labelStyle.normal.textColor = displayColor;
                float x = Screen.width / 2f;
                float y = Screen.height * 0.1f; // Near the top of the screen
                GUI.Label(new Rect(x - 100, y, 200, 40), displayText, labelStyle);
            }
        }

        public void OnDestroy()
        {
            gWorld = null;
            rPlayer = null;
            hasKilledTeammate = false;
            botsChecked.Clear();
            botsFixed.Clear();
        }
    }
}
