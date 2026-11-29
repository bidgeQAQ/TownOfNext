using AmongUs.Data;
using TONX.Attributes;
using TONX.Modules;
using TONX.Roles.Neutral;

namespace TONX;

static partial class ExileControllerWrapUpPatch
{
    public static List<Action> ActionsOnWrapUp = new();
    public static NetworkedPlayerInfo AntiBlackout_LastExiled;
    public static int ExiledImpostorCount = 0;
    public static int ExiledCrewCount = 0;
    [GameModuleInitializer]
    public static void Init()
    {
        ExiledImpostorCount = 0;
        ExiledCrewCount = 0;
    }
    [HarmonyPatch(typeof(ExileController), nameof(ExileController.WrapUp))]
    class BaseExileControllerPatch
    {
        public static void Postfix(ExileController __instance)
        {
            try
            {
                WrapUpPostfix(__instance.initData.networkedPlayer);
            }
            finally
            {
                WrapUpFinalizer(__instance.initData.networkedPlayer);
            }
        }
    }

    [HarmonyPatch(typeof(AirshipExileController._WrapUpAndSpawn_d__11), nameof(AirshipExileController._WrapUpAndSpawn_d__11.MoveNext))]
    class AirshipExileControllerPatch
    {
        private static int _LastInstance = -1;
        public static void Postfix(AirshipExileController._WrapUpAndSpawn_d__11 __instance)
        {
            var key = __instance.GetHashCode();
            if (key == _LastInstance) return;
            _LastInstance = key;

            var airshipExileController = __instance.__4__this;
            try
            {
                WrapUpPostfix(airshipExileController.initData.networkedPlayer);
            }
            finally
            {
                WrapUpFinalizer(airshipExileController.initData.networkedPlayer);
            }
        }
    }
    static void WrapUpPostfix(NetworkedPlayerInfo exiled)
    {
        if (AntiBlackout.OverrideExiledPlayer)
        {
            exiled = AntiBlackout_LastExiled;
        }
        var mapId = Main.NormalOptions.MapId;
        // エアシップではまだ湧かない
        if ((MapNames)mapId != MapNames.Airship)
        {
            foreach (var state in PlayerState.AllPlayerStates.Values)
            {
                state.HasSpawned = true;
            }
        }
        bool DecidedWinner = false;
        if (!AmongUsClient.Instance.AmHost) return; //ホスト以外はこれ以降の処理を実行しません
        AntiBlackout.RestoreIsDead(doSend: false);
        if (exiled != null)
        {
            var role = exiled.GetCustomRole();
            var info = role.GetRoleInfo();
            //霊界用暗転バグ対処
            if (!AntiBlackout.OverrideExiledPlayer && info?.IsDesyncImpostor == true)
                exiled.Object?.ResetPlayerCam(1f);

            exiled.IsDead = true;
            PlayerState.GetByPlayerId(exiled.PlayerId).DeathReason = CustomDeathReason.Vote;

            if (role.IsImpostorTeam()) ExiledImpostorCount++;
            else if (role.IsCrewmate()) ExiledCrewCount++;

            ActionsOnWrapUp.Do(f => f.Invoke());
            ActionsOnWrapUp = new();

            foreach (var roleClass in CustomRoleManager.AllActiveRoles.Values.ToList())
            {
                roleClass.OnExileWrapUp(exiled, ref DecidedWinner);
            }

            PlayerState.GetByPlayerId(exiled.PlayerId).SetDead();
        }

        foreach (var pc in Main.AllPlayerControls)
        {
            pc.ResetKillCooldown();
        }
        if (RandomSpawn.IsRandomSpawn())
        {
            RandomSpawn.Spawn(mapId, includeAirship: false);
        }
        FallFromLadder.Reset();
        Utils.CountAlivePlayers(true);
        Utils.AfterMeetingTasks();
        if (mapId != 4)
        {
            foreach (var pc in Main.AllPlayerControls)
            {
                pc.GetRoleClass()?.OnSpawn();
                pc.SyncSettings();
                pc.RpcResetAbilityCooldown();
            }
        }
        if (Camouflage.IsCamouflage && Utils.IsActive(SystemTypes.Comms)) foreach (var pc in Main.AllPlayerControls) Camouflage.RpcSetSkin(pc); // 会议结束后恢复小黑人
        Utils.NotifyRoles();
    }

    static void WrapUpFinalizer(NetworkedPlayerInfo exiled)
    {
        //WrapUpPostfixで例外が発生しても、この部分だけは確実に実行されます。
        if (AmongUsClient.Instance.AmHost)
        {
            _ = new LateTask(() =>
            {
                exiled = AntiBlackout_LastExiled;
                AntiBlackout.SendGameData();
                if (AntiBlackout.OverrideExiledPlayer && // 追放対象が上書きされる状態 (上書きされない状態なら実行不要)
                    exiled != null && //exiledがnullでない
                    exiled.Object != null) //exiled.Objectがnullでない
                {
                    exiled.Object.RpcExile();
                }
            }, 0.5f, "Restore IsDead Task");
            _ = new LateTask(() =>
            {
                Main.AfterMeetingDeathPlayers.Do(x =>
                {
                    var player = Utils.GetPlayerById(x.Key);
                    var roleClass = CustomRoleManager.GetByPlayerId(x.Key);
                    var requireResetCam = player?.GetCustomRole().GetRoleInfo()?.IsDesyncImpostor == true;
                    var state = PlayerState.GetByPlayerId(x.Key);
                    var wasPhysicallyAlive = player?.Data != null && !player.Data.IsDead && !player.Data.Disconnected;
                    Logger.Info($"{player.GetNameWithRole()}を{x.Value}で死亡させました", "AfterMeetingDeath");
                    state.DeathReason = x.Value;
                    state.SetDead();
                    player?.RpcExile();
                    if (x.Value == CustomDeathReason.Vote && wasPhysicallyAlive && player?.Data?.IsDead == true)
                    {
                        var role = player.GetCustomRole();
                        if (role.IsImpostorTeam()) ExiledImpostorCount++;
                        else if (role.IsCrewmate()) ExiledCrewCount++;
                        foreach (var activeRole in CustomRoleManager.AllActiveRoles.Values.ToList())
                            if (activeRole is TONX.Roles.Crewmate.Justice justice) justice.RecordMeetingExile(player);
                    }
                    if (x.Value == CustomDeathReason.Suicide)
                        player?.SetRealKiller(player, true);
                    if (requireResetCam)
                        player?.ResetPlayerCam(1f);
                    if (roleClass is Executioner executioner && executioner.TargetId == x.Key)
                        Executioner.ChangeRoleByTarget(x.Key);
                });
                Main.AfterMeetingDeathPlayers.Clear();
            }, 0.5f, "AfterMeetingDeathPlayers Task");
        }

        GameStates.AlreadyDied |= !Utils.IsAllAlive;
        RemoveDisableDevicesPatch.UpdateDisableDevices();
        SoundManager.Instance.ChangeAmbienceVolume(DataManager.Settings.Audio.AmbienceVolume);

        GameStates.InTask = true;
        Logger.Info("タスクフェイズ開始", "Phase");
    }
}

[HarmonyPatch(typeof(PbExileController), nameof(PbExileController.PlayerSpin))]
class PolusExileHatFixPatch
{
    public static void Prefix(PbExileController __instance)
    {
        __instance.Player.cosmetics.hat.transform.localPosition = new(-0.2f, 0.6f, 1.1f);
    }
}
