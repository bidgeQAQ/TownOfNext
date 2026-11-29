using AmongUs.GameOptions;
using TONX.Roles.Core.Interfaces;

namespace TONX.Roles.Impostor;
public sealed class Bard : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Bard),
            player => new Bard(player),
            CustomRoles.Bard,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            4900,
            null,
            "ba|吟游詩人|诗人"
#if RELEASE
            ,
            Hidden: new HiddenRoleInfo(5, CustomRoles.Arrogance)
#endif

        );

    public Bard(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    { }

    private float KillCooldown;
    public int CooldownReductions { get; private set; }
    public bool KilledAfterSecondReduction { get; private set; }
    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (CooldownReductions >= 2 && !info.IsSuicide && info.AttemptTarget.Data.IsDead)
            KilledAfterSecondReduction = true;
    }
    public override void Add() => KillCooldown = Options.DefaultKillCooldown;
    public float CalculateKillCooldown() => KillCooldown;
    public override void OnExileWrapUp(NetworkedPlayerInfo exiled, ref bool DecidedWinner)
    {
        if (exiled == null) return;

        var previousCooldown = KillCooldown;
        KillCooldown /= 2;
        if (KillCooldown < previousCooldown)
        {
            CooldownReductions++;
            if (CooldownReductions == 1)  { };
        }
    }
}
