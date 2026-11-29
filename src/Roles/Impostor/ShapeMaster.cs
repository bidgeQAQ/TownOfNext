using AmongUs.GameOptions;
using TONX.Roles.Core.Interfaces;
using UnityEngine;

namespace TONX.Roles.Impostor;
public sealed class ShapeMaster : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(ShapeMaster),
            player => new ShapeMaster(player),
            CustomRoles.ShapeMaster,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            1300,
            SetupOptionItem,
            "sha|千面鬼|千面"
        );
    public ShapeMaster(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        shapeshiftDuration = OptionShapeshiftDuration.GetFloat();
    }
    private static OptionItem OptionShapeshiftDuration;

    private static float shapeshiftDuration;

    private readonly HashSet<byte> ShiftedTargets = new();
    public int ShiftedTargetCount { get; private set; }
    public bool KilledWithinShiftWindow { get; private set; }
    private float lastShiftEndTime = float.MinValue;

    public override void Add()
    {
        ShiftedTargets.Clear();
        ShiftedTargetCount = 0;
        KilledWithinShiftWindow = false;
        lastShiftEndTime = float.MinValue;
    }
    public static bool IsCamoActive => Camouflage.ShapeMasterCamo;

    public override void OnShapeshift(PlayerControl target)
    {
        if (Is(target))
        {
            EndCamo();
            return;
        }
        ShiftedTargets.Add(target.PlayerId);
        ShiftedTargetCount = ShiftedTargets.Count;
        lastShiftEndTime = Time.time + shapeshiftDuration;
        StartCamo();
        if (ShiftedTargets.Count >= 2)  { };
    }

    public void BeforeMurderPlayerAsKiller(MurderInfo info)
    {
        if (info.IsSuicide) return;
        if (Time.time >= lastShiftEndTime && Time.time - lastShiftEndTime <= 10f)
            KilledWithinShiftWindow = true;
    }

    public static void SetupOptionItem()
    {
        OptionShapeshiftDuration = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.ShapeshiftDuration, new(1, 1000, 1), 10, false)
            .SetValueFormat(OptionFormat.Seconds);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = 0f;
        AURoleOptions.ShapeshifterLeaveSkin = false;
        AURoleOptions.ShapeshifterDuration = shapeshiftDuration;
    }
    private void StartCamo()
    {
        Camouflage.ShapeMasterCamo = true;
        if (AmongUsClient.Instance.AmHost) ApplyCamoToAll();
        _ = new LateTask(() =>
        {
            if (!Camouflage.ShapeMasterCamo) return;
            if (!AmongUsClient.Instance.AmHost) return;
            if (!GameStates.IsInTask) { EndCamo(); return; }
            ApplyCamoToAll();
        }, 1.2f, "ShapeMasterCamoRefresh");
    }
    private static void ApplyCamoToAll()
    {
        foreach (var pc in Main.AllPlayerControls)
        {
            if (pc == null || pc.Data == null || pc.Data.IsDead) continue;
            Camouflage.RpcSetSkin(pc, ForceChange: true);
        }
        Utils.NotifyRoles(NoCache: true);
    }
    public void EndCamo()
    {
        if (!Camouflage.ShapeMasterCamo) return;
        Camouflage.ShapeMasterCamo = false;
        if (!AmongUsClient.Instance.AmHost) return;
        foreach (var pc in Main.AllPlayerControls)
        {
            if (pc == null || pc.Data == null) continue;
            Camouflage.RpcSetSkin(pc, ForceRevert: true, RevertToDefault: true);
        }
        Utils.NotifyRoles(NoCache: true);
    }
    public override void OnStartMeeting() => EndCamo();
    public override void OnPlayerDeath(PlayerControl player, CustomDeathReason deathReason, bool isOnMeeting = false)
    {
        if (player != null && Is(player)) EndCamo();
    }
}
