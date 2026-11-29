using AmongUs.GameOptions;
using TONX.Modules;

namespace TONX.Roles.Crewmate;
public sealed class FortuneTeller : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(FortuneTeller),
            player => new FortuneTeller(player),
            CustomRoles.FortuneTeller,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            22200,
            SetupOptionItem,
            "ft|占卜師|占卜",
            "#882c83"
        );
    public FortuneTeller(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        DidVote = false;
    }

    static OptionItem OptionCheckNums;
    static OptionItem OptionAccurateCheck;
    enum OptionName
    {
        FortuneTellerSkillLimit,
        AccurateCheckMode
    }

    private int CheckLimit;
    private bool DidVote;
    public bool CompletedTaskImpostorExile { get; private set; }
    private byte DivinedTargetId = byte.MaxValue;
    private static void SetupOptionItem()
    {
        OptionCheckNums = IntegerOptionItem.Create(RoleInfo, 10, OptionName.FortuneTellerSkillLimit, new(1, 15, 1), 5, false)
            .SetValueFormat(OptionFormat.Times);
        OptionAccurateCheck = BooleanOptionItem.Create(RoleInfo, 11, OptionName.AccurateCheckMode, false, false);
        Options.OverrideTasksData.Create(RoleInfo, 20);
    }
    public override void Add() => CheckLimit = OptionCheckNums.GetInt();
    public override void OnStartMeeting()
    {
        DidVote = CheckLimit < 1;
        DivinedTargetId = byte.MaxValue;
    }
    public override void OnVotingComplete(MeetingVoteManager.VoteResult voteResult)
    {
        if (DivinedTargetId != byte.MaxValue && voteResult.Exiled?.PlayerId == DivinedTargetId
            && voteResult.Exiled.Object?.GetCustomRole().IsImpostor() == true
            && MeetingVoteManager.Instance.AllVotes.TryGetValue(Player.PlayerId, out var ownVote)
            && ownVote.VotedFor == DivinedTargetId)
            CompletedTaskImpostorExile = true;
    }
    public override bool CheckVoteAsVoter(PlayerControl votedFor)
    {
        if (!Player.IsAlive() || DidVote || CheckLimit < 1) return true;
        DidVote = true;
        if (votedFor == null)
        {
            ShowMsg(GetString("VoteBasedSkillGiveUpNotice") + GetString("SkillDoneAndYouCanVoteNormallyNow"));
            return false;
        }

        if (Is(votedFor))
        {
            ShowMsg(GetString("FortuneTellerCheckSelfMsg") + "\n\n" + string.Format(GetString("FortuneTellerCheckLimit"), CheckLimit) + GetString("SkillDoneAndYouCanVoteNormallyNow"));
            return false;
        }

        CheckLimit--;
        if (Player.AllTasksCompleted() && votedFor.GetCustomRole().IsImpostor())
            DivinedTargetId = votedFor.PlayerId;
        string msg;

        if (Player.AllTasksCompleted() || OptionAccurateCheck.GetBool())
        {
            msg = string.Format(GetString("FortuneTellerCheck.TaskDone"), votedFor.GetRealName(), GetString(votedFor.GetCustomRole().ToString()));
        }
        else
        {
            string text = votedFor.GetCustomRole() switch
            {
                CustomRoles.SuperStar or
                CustomRoles.Mayor or
                CustomRoles.Snitch or
                CustomRoles.JudgeTONX or
                CustomRoles.Observer or
                CustomRoles.DoveOfPeace or
                CustomRoles.Insider or
                CustomRoles.Collator
                => "HideMsg",

                CustomRoles.Luckey or
                CustomRoles.LazyGuy or
                CustomRoles.Repairman or
                CustomRoles.Jackal or
                CustomRoles.Sidekick or
                CustomRoles.Cleaner or
                CustomRoles.CrewPostor or
                CustomRoles.Penguin
                => "Honest",

                CustomRoles.SerialKiller or
                CustomRoles.BountyHunter or
                CustomRoles.KillingMachine or
                CustomRoles.Arrogance or
                CustomRoles.SpeedBooster or
                CustomRoles.Sheriff or
                CustomRoles.Arsonist or
                CustomRoles.Greedy
                => "Impulse",

                CustomRoles.Vampire or
                CustomRoles.Assassin or
                CustomRoles.Escapist or
                CustomRoles.Sniper or
                CustomRoles.Vigilante or
                CustomRoles.SoulCatcher or
                CustomRoles.Stealth
                => "Weirdo",

                CustomRoles.EvilGuesser or
                CustomRoles.Bomber or
                CustomRoles.NiceGuesser or
                CustomRoles.Grenadier or
                CustomRoles.Eraser or
                CustomRoles.PlagueDoctor or
                CustomRoles.Doomsayer or
                CustomRoles.EvilGrenadier or
                CustomRoles.Justice
                => "Blockbuster",

                CustomRoles.Warlock or
                CustomRoles.Hacker or
                CustomRoles.Doctor or
                CustomRoles.Transporter or
                CustomRoles.Veteran or
                CustomRoles.FortuneTeller or
                CustomRoles.QuickShooter or
                CustomRoles.Medium or
                CustomRoles.JudgeTONX or
                CustomRoles.BloodKnight or
                CustomRoles.Swapper
                => "Strong",

                CustomRoles.Witch or
                CustomRoles.Puppeteer or
                CustomRoles.ShapeMaster or
                CustomRoles.Paranoia or
                CustomRoles.Psychic or
                CustomRoles.Executioner or
                CustomRoles.BallLightning or
                CustomRoles.Workaholic or
                CustomRoles.SchrodingerCat
                => "Incomprehensible",

                CustomRoles.Fireworker or
                CustomRoles.EvilTracker or
                CustomRoles.Celebrity or
                CustomRoles.Bard
                => "Enthusiasm",

                CustomRoles.Zombie or
                CustomRoles.Mare or
                CustomRoles.DetectiveTONX or
                CustomRoles.TimeManager or
                CustomRoles.Jester or
                CustomRoles.Medic or
                CustomRoles.CursedWolf or
                CustomRoles.Butcher or
                CustomRoles.Hangman or
                CustomRoles.Mortician
                => "Disturbed",

                CustomRoles.Glitch or
                CustomRoles.Concealer
                => "Glitch",


                _ => "None",
            };
            msg = string.Format(GetString("FortuneTellerCheck." + text), votedFor.GetRealName());
        }

        ShowMsg(GetString("FortuneTellerCheck") + "\n" + msg + "\n\n" + string.Format(GetString("FortuneTellerCheckLimit"), CheckLimit) + GetString("SkillDoneAndYouCanVoteNormallyNow"));

        return false;

        void ShowMsg(string msg)
        {
            Player.ShowPopUp(msg);
            Utils.SendMessage(msg, Player.PlayerId, Utils.ColorString(Utils.GetRoleColor(CustomRoles.FortuneTeller), GetString("FortuneTellerCheckMsgTitle")));
        }
    }
}
