namespace TONX;

[HarmonyPatch]
public class GameStartAnnouncement
{
    private static bool firstLaunch = true;

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start)), HarmonyPostfix, HarmonyPriority(Priority.LowerThanNormal)]
    public static void StartPostfix()
    {
        if (!firstLaunch)
        {
            return;
        }
        firstLaunch = false;
        CustomPopup.Show("Announcement", getAnnouncement(), new List<(string, Action)>
        {
            (GetString(StringNames.Okay), null)
        });
    }

    public static string getAnnouncement()
    {
        return "欢迎使用 TONX (bidgeQAQ二次开发)，感谢您的支持！\n\n" +
               "如果你没有使用正版登录(Steam 或 Epic)，就会打开bidgeQAQ开发的访客账户选项。\n" +
               "届时你不能加入官方服务器和带有验证的服务器。\n"+
               "没有验证的服务器: Modded Asia, Modded EU, GMIA Beijing";
    }
}


