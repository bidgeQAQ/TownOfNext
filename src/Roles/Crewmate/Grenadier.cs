using AmongUs.GameOptions;
using TONX.Modules;

namespace TONX.Roles.Crewmate;
public sealed class Grenadier : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Grenadier),
            player => new Grenadier(player),
            CustomRoles.Grenadier,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            22000,
            SetupOptionItem,
            "gr|擲雷兵|掷雷|闪光弹",
            "#3c4a16"
        );
    public Grenadier(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        CustomRoleManager.OnCheckMurderPlayerOthers_After.Add(OnCheckMurderPlayerOthers_After);
    }

    static OptionItem OptionSkillCooldown;
    static OptionItem OptionSkillDuration;
    public static OptionItem OptionCauseVision;
    static OptionItem OptionCanAffectNeutral;
    enum OptionName
    {
        GrenadierSkillCooldown,
        GrenadierSkillDuration,
        GrenadierCauseVision,
        GrenadierCanAffectNeutral,
    }

    private long BlindingStartTime;
    public bool BlindKillOfImpostor { get; private set; }
    private int BlindedImpostors;
    private bool IsMadGrenadier => Player.Is(CustomRoles.Madmate);
    private static void SetupOptionItem()
    {
        OptionSkillCooldown = FloatOptionItem.Create(RoleInfo, 10, OptionName.GrenadierSkillCooldown, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionSkillDuration = FloatOptionItem.Create(RoleInfo, 11, OptionName.GrenadierSkillDuration, new(2.5f, 180f, 2.5f), 20f, false)
            .SetValueFormat(OptionFormat.Seconds);
        OptionCauseVision = FloatOptionItem.Create(RoleInfo, 12, OptionName.GrenadierCauseVision, new(0f, 5f, 0.05f), 0.3f, false)
            .SetValueFormat(OptionFormat.Multiplier);
        OptionCanAffectNeutral = BooleanOptionItem.Create(RoleInfo, 13, OptionName.GrenadierCanAffectNeutral, false, false);
    }
    public override void Add()
    {
        BlindingStartTime = 0;
        BlindKillOfImpostor = false;
        BlindedImpostors = 0;
    }
    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = BlindingStartTime != 0 ?
            OptionSkillDuration.GetFloat() + 1 : OptionSkillCooldown.GetFloat();
        AURoleOptions.EngineerInVentMaxTime = 1f;
    }
    public override bool GetAbilityButtonText(out string text)
    {
        text = GetString("GrenadierVetnButtonText");
        return true;
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (BlindingStartTime != 0) return false;
        BlindingStartTime = Utils.GetTimeStamp();
        if (IsMadGrenadier)
        {
            Main.AllPlayerControls.Where(x => x.IsModClient()).Where(x => !x.IsImp() && !x.Is(CustomRoles.Madmate)).Do(x => x.RPCPlayCustomSound("FlashBang"));
        }
        else
        {
            Main.AllPlayerControls.Where(x => x.IsModClient()).Where(x => x.IsImp() || (x.IsNeutral() && OptionCanAffectNeutral.GetBool())).Do(x => x.RPCPlayCustomSound("FlashBang"));
            BlindedImpostors = Main.AllAlivePlayerControls.Count(x => x.IsImp());
            if (Main.AllAlivePlayerControls.Any(x => x.IsImp()))  { };
        }
        if (!Player.IsModClient()) Player.RpcProtectedMurderPlayer();
        Player.RPCPlayCustomSound("FlashBang");
        Player.Notify(GetString("GrenadierSkillInUse"), OptionSkillDuration.GetFloat());
        Utils.MarkEveryoneDirtySettings();
        return false;
    }
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (BlindingStartTime == 0) return;
        if (BlindingStartTime + (long)OptionSkillDuration.GetFloat() < Utils.GetTimeStamp())
        {
            BlindingStartTime = 0;
            Player.RpcProtectedMurderPlayer();
            Player.Notify(GetString("GrenadierSkillStop"));
            Utils.MarkEveryoneDirtySettings();
            Player.SyncSettings();
            Player.RpcResetAbilityCooldown();
        }
    }
    public static bool IsBlinding(PlayerControl target)
    {
        foreach (var pc in Main.AllAlivePlayerControls.Where(x => x.Is(CustomRoles.Grenadier)))
        {
            if (pc.GetRoleClass() is not Grenadier roleClass) continue;
            if (roleClass.BlindingStartTime != 0 && roleClass.BlindingStartTime + (long)OptionSkillDuration.GetFloat() >= Utils.GetTimeStamp())
            {
                if (roleClass.IsMadGrenadier)
                {
                    if (!target.IsImp() && !target.Is(CustomRoles.Madmate))
                        return true;
                }
                else
                {
                    if (target.IsImp() || target.Is(CustomRoles.Madmate) || (target.IsNeutral() && OptionCanAffectNeutral.GetBool()))
                        return true;
                }
            }
        }
        return false;
    }
    private static bool OnCheckMurderPlayerOthers_After(MurderInfo info)
    {
        if (!info.CanKill || !info.DoKill || !info.AttemptKiller.GetCustomRole().IsCrewmate()
            || !info.AttemptTarget.GetCustomRole().IsImpostor()) return true;
        foreach (var pc in Main.AllAlivePlayerControls.Where(x => x.Is(CustomRoles.Grenadier)))
        {
            if (pc.GetRoleClass() is Grenadier role && role.BlindedImpostors >= 2 && IsBlinding(info.AttemptTarget))
            {
                role.BlindKillOfImpostor = true;
                break;
            }
        }
        return true;
    }
}
