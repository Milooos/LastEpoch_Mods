using Il2Cpp;
using LastEpoch_Hud.Scripts.ModUI.Shell.Host;
using MelonLoader;
using UnityEngine;

namespace LastEpoch_Hud.Scripts;

[RegisterTypeInIl2Cpp]
public class Hud_Manager : MonoBehaviour
{
    public Hud_Manager(System.IntPtr ptr)
        : base(ptr) { }

    public static AssetBundle asset_bundle;
    public static GameObject hud_object = null;
    public static bool mod_menu_open = false;

    private bool _hudInitializing;

    private float _nextHudInitAttempt;

    private bool ShouldInitHud()
    {
        bool hasInGameRef = !Refs_Manager.player_actor.IsNullOrDestroyed()
            || !Refs_Manager.game_uibase.IsNullOrDestroyed();

        return hasInGameRef
            && !asset_bundle.IsNullOrDestroyed()
            && hud_object.IsNullOrDestroyed()
            && !_hudInitializing
            && Time.unscaledTime >= _nextHudInitAttempt;
    }

    public static bool IsPauseOpen() => GamePauseMenu.IsOpen();

    void Awake()
    {
        Main.logger_instance?.Msg("[HUD-DEBUG] Hud_Manager Awake ENTER");

        bool loaded = HudBundleLoader.TryLoad(out asset_bundle);

        Main.logger_instance?.Msg(
            $"[HUD-DEBUG] Bundle loaded={loaded}, null={asset_bundle.IsNullOrDestroyed()}"
        );

        Main.logger_instance?.Msg("[HUD-DEBUG] Hud_Manager Awake EXIT");
    }

private float _debugNextLog;

void Update()
    {
        if (Time.unscaledTime >= _debugNextLog)
        {
            _debugNextLog = Time.unscaledTime + 3f;

            Main.logger_instance?.Msg(
                $"[HUD-DEBUG] Update | " +
                $"Scene={Scenes.SceneName} | " +
                $"IsGameScene={Scenes.IsGameScene()} | " +
                $"PlayerNull={Refs_Manager.player_actor.IsNullOrDestroyed()} | " +
                $"BundleNull={asset_bundle.IsNullOrDestroyed()} | " +
                $"HudNull={hud_object.IsNullOrDestroyed()} | " +
                $"Initializing={_hudInitializing}"
            );
        }

        if (asset_bundle.IsNullOrDestroyed())
        {
            return;
        }

        bool f3Pressed = Input.GetKeyDown(KeyCode.F3);
        mod_menu_open = HudMenuToggle.Next(mod_menu_open, !hud_object.IsNullOrDestroyed());

        if (f3Pressed)
        {
            Main.logger_instance?.Msg(
                $"[F3-DEBUG] Pressed | " +
                $"mod_menu_open={mod_menu_open} | " +
                $"HudNull={hud_object.IsNullOrDestroyed()} | " +
                $"ActiveSelf={(!hud_object.IsNullOrDestroyed() ? hud_object.activeSelf.ToString() : "N/A")} | " +
                $"ActiveInHierarchy={(!hud_object.IsNullOrDestroyed() ? hud_object.activeInHierarchy.ToString() : "N/A")} | " +
                $"IsPauseOpen={IsPauseOpen()}"
            );
        }

        HudScale.Apply();
        HudScale.FindCanvases(hud_object);
        GamePauseMenu.Probe(Time.unscaledTime);
        GamePauseMenu.HideDefaultButtons();
        if (ShouldInitHud())
        {
            InitHud();
        }
        UpdateLocale();

        if (hud_object.IsNullOrDestroyed())
        {
            return;
        }
        UpdateMenu(IsPauseOpen() || mod_menu_open);
    }

    private void UpdateMenu(bool menuOpen)
    {
        try
        {
            HudInputLock.Apply(menuOpen);
            if (!menuOpen)
            {
                HideMenu();
                return;
            }
            ShowMenu();
        }
        catch (System.Exception ex)
        {
            ErrorLog.Report(ex, "Hud_Manager.Update");
        }
    }

    private void RefreshHudContent()
    {
        try
        {
            UpdateHudContent();
        }
        catch (System.Exception ex)
        {
            ErrorLog.Report(ex, "Hud_Manager.Update_Hud_Content");
        }
    }

    private void ShowMenu()
        {
            if (hud_object.IsNullOrDestroyed())
                return;
            RefreshHudContent();
            hud_object.SetActive(true);
            ModUI.Settings.NumericSliderInputs.Tick(hud_object);
            ModUI.Shell.HudSidebar.PollSelection();
            ModUI.Shell.HudLayout.PollHeaderActions();
            HudEscapeResume.Tick();
        }

    private void HideMenu()
    {
        if (!hud_object.IsNullOrDestroyed() && hud_object.activeSelf)
        {
            hud_object.SetActive(false);
        }
    }

    private void InitHud()
    {
        _nextHudInitAttempt = Time.unscaledTime + 5f;
        _hudInitializing = true;
                
        try
        {
            Main.logger_instance?.Msg(
                "[Startup] HUD prefab initialization started."
            );

            if (HudPrefab.TryInstantiate(asset_bundle, out GameObject hud))
            {
                Main.logger_instance?.Msg(
                    "[HUD-DEBUG] HudPrefab.TryInstantiate SUCCESS"
                );

                hud_object = hud;

                Main.logger_instance?.Msg(
                    "[HUD-DEBUG] Calling HudPrefab.Bind"
                );

                HudPrefab.Bind(hud_object);

                Main.logger_instance?.Msg(
                    "[HUD-DEBUG] HudPrefab.Bind SUCCESS"
                );
            }
            else
            {
                Main.logger_instance?.Error(
                    "[HUD-DEBUG] HudPrefab.TryInstantiate FAILED"
                );
            }
        }
        catch (System.Exception ex)
        {
            Main.logger_instance?.Error(
                "[HUD-DEBUG] InitHud FAILED: " + ex
            );

            hud_object = null;
        }
        finally
        {
            _hudInitializing = false;
        }

        Main.logger_instance?.Msg(
            "[Startup] HUD prefab initialization finished."
        );
    }

    // The UI is an in-game overlay. Building Unity UI while the client
    // transitions through splash/login can race native scene initialization.
    // The player reference is populated independently by Refs_Manager.


    private void UpdateLocale()
    {
        if (!Locales.update || hud_object.IsNullOrDestroyed())
            return;
        ModUI.Settings.LocaleRegistry.RefreshTree(hud_object);
        Locales.update = false;
    }

    private void UpdateHudContent()
    {
        ModUI.Shell.HudLayout.RefreshActivePage();
        if (!ModUI.ForceDrop.ForceDropModel.Enabled || !ModUI.ForceDrop.ForceDropModel.Initialized)
        {
            return;
        }
        if (!ModUI.ForceDrop.ForceDropModel.TypeInitialized)
        {
            ModUI.ForceDrop.ForceDropModel.InitForceDrop();
            return;
        }
        ModUI.ForceDrop.ForceDropBuilder.Tick();
    }
}
