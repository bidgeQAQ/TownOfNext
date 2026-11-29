using TMPro;
using TONX.Templates;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TONX;

[HarmonyPatch]
public class MainMenuManagerPatch
{
    public static MainMenuManager Instance { get; private set; }

    public static GameObject QuitButton;
    public static GameObject WebsiteButton;
    public static GameObject UpdateButton;
    public static GameObject PlayButton;

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.OpenGameModeMenu))]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.OpenAccountMenu))]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.OpenCredits))]
    [HarmonyPrefix, HarmonyPriority(Priority.Last)]
    public static void ShowRightPanel() => ShowingPanel = true;

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Open))]
    [HarmonyPatch(typeof(AnnouncementPopUp), nameof(AnnouncementPopUp.Show))]
    [HarmonyPrefix, HarmonyPriority(Priority.Last)]
    public static void HideRightPanel()
    {
        ShowingPanel = false;
        AccountManager.Instance?.transform?.FindChild("AccountTab/AccountWindow")?.gameObject?.SetActive(false);
    }

    public static void ShowRightPanelImmediately()
    {
        ShowingPanel = true;
        TitleLogoPatch.RightPanel.transform.localPosition = TitleLogoPatch.RightPanelOp;
        Instance.OpenGameModeMenu();
    }

    private static bool isOnline = false;
    public static bool ShowedBak = false;
    private static bool ShowingPanel = false;
    [HarmonyPatch(typeof(SignInStatusComponent), nameof(SignInStatusComponent.SetOnline)), HarmonyPostfix]
    public static void SetOnline_Postfix() { _ = new LateTask(() => { isOnline = true; NameTagManager.Init(); }, 0.1f, "Set Online Status"); }
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.LateUpdate)), HarmonyPostfix]
    public static void MainMenuManager_LateUpdate(MainMenuManager __instance)
    {
        var asa1 = QuitButton?.GetComponent<PassiveButton>()?.GetComponent<AspectScaledAsset>() ?? null;
        asa1?.ScaleObject(Utils.GetAspectRatio(Screen.width, Screen.height));
        
        var asa2 = WebsiteButton?.GetComponent<PassiveButton>()?.GetComponent<AspectScaledAsset>() ?? null;
        asa2?.ScaleObject(Utils.GetAspectRatio(Screen.width, Screen.height));

        CustomPopup.Update();

        if (GameObject.Find("MainUI") == null) ShowingPanel = false;

        if (TitleLogoPatch.RightPanel != null)
        {
            var pos1 = TitleLogoPatch.RightPanel.transform.localPosition;
            var pos3 = new Vector3(TitleLogoPatch.RightPanelOp.x * Utils.GetAspectRatio(Screen.width, Screen.height), TitleLogoPatch.RightPanelOp.y, TitleLogoPatch.RightPanelOp.z);
            Vector3 lerp1 = Vector3.Lerp(pos1, ShowingPanel ? pos3 : TitleLogoPatch.RightPanelOp + new Vector3(20f, 0f, 0f), Time.deltaTime * (ShowingPanel ? 3f : 2f));
            if (ShowingPanel
                ? TitleLogoPatch.RightPanel.transform.localPosition.x > pos3.x + 0.03f
                : TitleLogoPatch.RightPanel.transform.localPosition.x < TitleLogoPatch.RightPanelOp.x + 19f
                ) TitleLogoPatch.RightPanel.transform.localPosition = lerp1;
        }

        if (ShowedBak || !isOnline) return;
        var bak = GameObject.Find("BackgroundTexture");
        if (bak == null || !bak.active) return;
        var pos2 = bak.transform.position;
        Vector3 lerp2 = Vector3.Lerp(pos2, new Vector3(pos2.x, 7.1f, pos2.z), Time.deltaTime * 1.4f);
        bak.transform.position = lerp2;
        if (pos2.y > 7f) ShowedBak = true;

    }

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start)), HarmonyPostfix]
    public static void Start_Postfix(MainMenuManager __instance)
    {
        Instance = __instance;

        Try("SetBase", () => SimpleButton.SetBase(__instance.quitButton));

        if (Main.IsAprilFools)
        {
            var bq = new GameObject("title_BQ");
            bq.transform.position = new Vector3(4.1f, -2f, 0f);
            bq.transform.localScale *= 1.8f;
            var bqRenderer = bq.AddComponent<SpriteRenderer>();
            bqRenderer.sprite = Utils.LoadSprite("TONX.Resources.Images.BQ.png", 300f);
        }

        int row = 0; int col = 0;

        GameObject CreatButton(string text, Action action)
        {
            col++; if (col > 2) { col = 1; row++; }
            var template = col == 1 ? __instance.creditsButton.gameObject : __instance.quitButton.gameObject;
            var button = Object.Instantiate(template, template.transform.parent);
            button.transform.transform.FindChild("FontPlacer").GetChild(0).gameObject.DestroyTranslator();
            var buttonText = button.transform.FindChild("FontPlacer").GetChild(0).GetComponent<TextMeshPro>();
            buttonText.text = text;
            PassiveButton passiveButton = button.GetComponent<PassiveButton>();
            passiveButton.OnClick = new();
            passiveButton.OnClick.AddListener(action);
            AspectPosition aspectPosition = button.GetComponent<AspectPosition>();
#if Android
            var yPosition = col == 1 ? 0.5f - 0.08f * row : 0.5f - 0.08f * (row - 1);
#else
            var yPosition = 0.5f - 0.08f * row;
#endif

            aspectPosition.anchorPoint = new Vector2(
                col == 1 ? 0.415f : 0.583f,
                yPosition
            );
            return button;
        }
        // Github Button
        string extraLinkName = "Github";
        string extraLinkUrl = Main.GithubRepoUrl;
        bool extraLinkEnabled = Main.ShowGithubUrl;

        // 任何一步抛异常都不会再连累后面的步骤，异常原文写进日志方便定位
        Try("extra buttons", () =>
        {
            if (WebsiteButton == null)
            {
                WebsiteButton = CreatButton(extraLinkName, () =>
                {
#if Android
                    OpenURLAndroid(extraLinkUrl);
#elif Windows
                    Application.OpenURL(extraLinkUrl);
#endif
                });
                WebsiteButton.name = "TONX Extra Link Button";
            }
            WebsiteButton.gameObject.SetActive(extraLinkEnabled);

            // Quit Button（原版 PassiveButton.buttonText 在部分按钮上是 null，改从层级取文本）
            if (QuitButton == null)
            {
                string quitButtonText = "Quit";
                var quitLabelTf = __instance.quitButton != null
                    ? __instance.quitButton.transform.FindChild("FontPlacer")
                    : null;
                var quitLabel = quitLabelTf != null && quitLabelTf.childCount > 0
                    ? quitLabelTf.GetChild(0).GetComponent<TextMeshPro>()
                    : null;
                if (quitLabel != null) quitButtonText = quitLabel.text;

                QuitButton = CreatButton(quitButtonText, () => Application.Quit());
                QuitButton.name = "TONX Extra Quit Button";
            }
            QuitButton.gameObject.SetActive(true);
        });

        Try("hide vanilla buttons", () =>
        {
            HideButtonKeepActive(__instance.quitButton);
            HideButtonKeepActive(__instance.creditsButton);
            Logger.Info("[MainMenu] vanilla quit/credits buttons hidden", "MainMenu");
        });


#if Windows
        if (UpdateButton == null)
        {
            PlayButton = __instance.playButton.gameObject;
            UpdateButton = Object.Instantiate(PlayButton, PlayButton.transform.parent);
            UpdateButton.name = "TONX Update Button";
            UpdateButton.transform.localPosition = PlayButton.transform.localPosition - new Vector3(0f, 0f, 3f);
            var passiveButton = UpdateButton.GetComponent<PassiveButton>();
            passiveButton.inactiveSprites.GetComponent<SpriteRenderer>().color = new Color(0.49f, 0.34f, 0.62f, 0.8f);
            passiveButton.activeSprites.GetComponent<SpriteRenderer>().color = new Color(0.49f, 0.34f, 0.62f, 1f);
            passiveButton.OnClick = new();
            passiveButton.OnClick.AddListener((Action)(() =>
            {
                PlayButton.SetActive(true);
                UpdateButton.SetActive(false);
                if (!DebugModeManager.AmDebugger || !Input.GetKey(KeyCode.LeftShift))
                    ModUpdater.StartUpdate();
            }));
            UpdateButton.transform.transform.FindChild("FontPlacer").GetChild(0).gameObject.DestroyTranslator();
        }
#endif

        Application.targetFrameRate = Main.UnlockFPS.Value ? 165 : 60;
    }
    // 让按钮"隐形"但不失活：activeSelf 仍为 true（activeSelf/GetComponent 之类的检查都还能过），
    // 只是缩放归零 + 关掉输入和碰撞体；顺带销毁 AspectScaledAsset，否则它会按分辨率把 localScale 还原回去。
    private static void Try(string what, Action act)
    {
        try { act(); }
        catch (Exception ex) { Logger.Error($"[MainMenu] {what} threw: {ex}", "MainMenu"); }
    }

    private static void HideButtonKeepActive(PassiveButton button)
    {
        if (button == null) return;
        var go = button.gameObject;
        if (go == null) return;

        go.transform.localScale = Vector3.zero;
        button.enabled = false;
        var box = go.GetComponent<BoxCollider2D>();
        if (box != null) box.enabled = false;
        var asa = go.GetComponent<AspectScaledAsset>();
        if (asa != null) Object.Destroy(asa);
    }

#if Android
    private static void OpenURLAndroid(string url)
    {
        Constants.OpenURL(url);
    }
#endif
}