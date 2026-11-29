using AmongUs.GameOptions;
using Hazel;
using TONX.Modules;
using TONX.Roles.Core.Interfaces;
using UnityEngine;

namespace TONX.Roles.Impostor;
public sealed class Cleaner : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Cleaner),
            player => new Cleaner(player),
            CustomRoles.Cleaner,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            3300,
            SetupOptionItem,
            "cl|清潔工|清洁工|清理|清洁"
        );
    public Cleaner(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        BodiesCleanedUp = new();
    }

    static OptionItem OptionKillCooldown;
    static OptionItem OptionResetKillCooldownAfterClean;
    enum OptionName
    {
        CleanerResetKillCooldownAfterClean
    }

    private const float CleanRange = 2.2f;

    private List<byte> BodiesCleanedUp;
    public int CleanedBodies => BodiesCleanedUp.Distinct().Count();
    private static void SetupOptionItem()
    {
        OptionKillCooldown = FloatOptionItem.Create(RoleInfo, 10, GeneralOption.KillCooldown, new(2.5f, 180f, 2.5f), 30f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionResetKillCooldownAfterClean = BooleanOptionItem.Create(RoleInfo, 11, OptionName.CleanerResetKillCooldownAfterClean, false, false);
    }
    public float CalculateKillCooldown() => OptionKillCooldown.GetFloat();
    public override void Add()
    {
        BodiesCleanedUp = new();
    }
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = OptionKillCooldown.GetFloat();
        AURoleOptions.ShapeshifterDuration = 1f;
        AURoleOptions.ShapeshifterLeaveSkin = false;
    }
    public override bool GetAbilityButtonText(out string text)
    {
        text = GetString("CleanerReportButtonText");
        return true;
    }
    public override bool GetAbilityButtonSprite(out string buttonName)
    {
        buttonName = "CleanButton";
        return true;
    }
    public override void OnShapeshift(PlayerControl target)
    {
        if (Is(target)) return;
        if (!AmongUsClient.Instance.AmHost) return;

        var nearest = FindNearestCorpse();
        if (nearest == null)
        {
            Player.Notify(GetString("CleanerNoBodyNearby"));
            return;
        }
        CleanBody(nearest.PlayerId);
    }
    private PlayerControl FindNearestCorpse()
    {
        PlayerControl nearest = null;
        var minDistance = CleanRange;
        foreach (var pc in Main.AllPlayerControls)
        {
            if (pc == null || pc.Data == null || pc.Data.Disconnected) continue;
            if (!pc.Data.IsDead || pc.PlayerId == Player.PlayerId) continue;
            if (BodiesCleanedUp.Contains(pc.PlayerId)) continue;
            var distance = Vector2.Distance(Player.GetTruePosition(), pc.GetTruePosition());
            if (distance > minDistance) continue;
            minDistance = distance;
            nearest = pc;
        }
        return nearest;
    }
    private void CleanBody(byte targetId)
    {
        if (!BodiesCleanedUp.Contains(targetId)) BodiesCleanedUp.Add(targetId);
        ReportDeadBodyPatch.CanReport[targetId] = false;
        HideCorpse(targetId);
        SendRPC(targetId);
        if (OptionResetKillCooldownAfterClean.GetBool()) Player.SetKillCooldownV2();
        Player.Notify(GetString("CleanerCleanBody"));
        Player.RPCPlayCustomSound("Clothe");
        Logger.Info($"{Player.GetRealName()} 清理了 {targetId} 的尸体", "Cleaner.CleanBody");
    }
    private void SendRPC(byte targetId)
    {
        using var sender = CreateSender();
        sender.Writer.Write(targetId);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        var targetId = reader.ReadByte();
        if (!BodiesCleanedUp.Contains(targetId)) BodiesCleanedUp.Add(targetId);
        ReportDeadBodyPatch.CanReport[targetId] = false;
        HideCorpse(targetId);
    }
    private static void HideCorpse(byte targetId)
    {
        foreach (var body in UnityEngine.Object.FindObjectsOfType<DeadBody>())
        {
            if (body == null || body.ParentId != targetId) continue;
            body.Reported = true;
            body.gameObject.SetActive(false);
        }
    }
    public override bool OnCheckReportDeadBody(PlayerControl reporter, NetworkedPlayerInfo target)
    {
        if (target != null && BodiesCleanedUp.Contains(target.PlayerId))
        {
            reporter.Notify(Utils.ColorString(RoleInfo.RoleColor, GetString("ReportCleanedBodies")));
            Logger.Info($"{target.Object.GetNameWithRole()} 的尸体已被清理，无法被报告", "Cleaner.OnCheckReportDeadBody");
            return false;
        }
        return true;
    }
}
