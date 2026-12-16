using System;
using System.Reflection;
using Helpers;
using SandBox.GauntletUI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace ReleaseAllPrisoners157
{
    /// <summary>
    /// Adds a "Release all" button to the main party prisoner header in the
    /// normal party screen. The button is injected at runtime because the
    /// vanilla screen has no release-all affordance. Injection is defensive:
    /// if the layout changes, the button is simply not added and the log says
    /// why; the screen itself is never modified or broken.
    /// </summary>
    internal static class PartyScreenButtonInjector
    {
        internal const string MovieName = "PartyScreen";
        internal const string ButtonId = "ReleaseAllPrisoners157Button";

        private const string AnchorWidgetId = "MainPartyPrisonersToggleWidget";
        private const float ButtonWidth = 210f;
        private const float ButtonHeight = 47f;
        private const float ButtonMarginRight = 16f;
        private const float ButtonTextYOffset = 2f;

        private static readonly object Sync = new object();
        private static ButtonWidget _button;

        // Harmony postfix targets (called by the game).
        public static void PostfixOnActivate(GauntletLayer __instance) => Inject(__instance);

        public static void PostfixOnDeactivate(GauntletLayer __instance) => Detach(__instance);

        public static void PostfixOnResourceRefreshEnd(GauntletLayer __instance) => Inject(__instance);

        internal static void Inject(GauntletLayer layer)
        {
            try
            {
                if (layer == null || layer.Name != MovieName)
                {
                    return;
                }

                lock (Sync)
                {
                    if (!IsEligibleScreen())
                    {
                        DetachLocked();
                        return;
                    }

                    if (_button != null && _button.ParentWidget != null)
                    {
                        UpdateButtonStateLocked();
                        return;
                    }

                    DetachLocked();

                    GauntletMovieIdentifier identifier = layer.GetMovieIdentifier(MovieName);
                    if (identifier == null || identifier.Movie == null)
                    {
                        Log.Write("no PartyScreen movie in layer; Release All button not injected.");
                        return;
                    }

                    Widget root = identifier.Movie.RootWidget;
                    if (root == null)
                    {
                        Log.Write("PartyScreen movie has no RootWidget; Release All button not injected.");
                        return;
                    }

                    Widget anchor = root.FindChild(AnchorWidgetId, true);
                    if (anchor == null)
                    {
                        Log.Write("widget '" + AnchorWidgetId + "' not found (layout changed?); Release All button not injected.");
                        return;
                    }

                    var context = root.Context;
                    if (context == null)
                    {
                        Log.Write("screen context is null; Release All button not injected.");
                        return;
                    }

                    var button = new ButtonWidget(context);
                    button.Id = ButtonId;
                    button.WidthSizePolicy = SizePolicy.Fixed;
                    button.HeightSizePolicy = SizePolicy.Fixed;
                    button.SuggestedWidth = ButtonWidth;
                    button.SuggestedHeight = ButtonHeight;
                    button.HorizontalAlignment = HorizontalAlignment.Right;
                    button.VerticalAlignment = VerticalAlignment.Center;
                    button.MarginRight = ButtonMarginRight;
                    button.DoNotPassEventsToChildren = true;
                    button.UpdateChildrenStates = true;
                    button.Brush = context.GetBrush("Standard.DialogCloseButtons.CancelButton");

                    var label = new TextWidget(context);
                    label.DoNotAcceptEvents = true;
                    label.WidthSizePolicy = SizePolicy.StretchToParent;
                    label.HeightSizePolicy = SizePolicy.StretchToParent;
                    label.HorizontalAlignment = HorizontalAlignment.Center;
                    label.VerticalAlignment = VerticalAlignment.Center;
                    label.PositionYOffset = ButtonTextYOffset;
                    label.Brush = context.GetBrush("Standard.TripleDialogCloseButtons.ButtonText");
                    label.Text = new TextObject("{=releaseall157Button}Release all").ToString();
                    button.AddChild(label);

                    button.ClickEventHandlers.Add(OnReleaseAllClicked);

                    anchor.AddChild(button);
                    _button = button;
                    UpdateButtonStateLocked();

                    Log.Write("injected the Release All button into the party screen prisoner header.");
                }
            }
            catch (Exception ex)
            {
                Log.Write("Release All button injection failed: " + ex);
            }
        }

        internal static void Detach(GauntletLayer layer)
        {
            try
            {
                if (layer == null || layer.Name != MovieName)
                {
                    return;
                }

                lock (Sync)
                {
                    DetachLocked();
                }
            }
            catch
            {
                // Detach must never throw.
            }
        }

        private static void DetachLocked()
        {
            try
            {
                ButtonWidget button = _button;
                if (button != null)
                {
                    Widget parent = button.ParentWidget;
                    if (parent != null)
                    {
                        parent.RemoveChild(button);
                    }
                }
            }
            catch
            {
                // The widget tree may already be released; nothing to clean.
            }
            finally
            {
                _button = null;
            }
        }

        private static bool IsEligibleScreen()
        {
            PartyState state = GameStateManager.Current?.ActiveState as PartyState;
            bool isActive = state != null;
            PartyScreenLogic logic = isActive ? state.PartyScreenLogic : null;
            bool isNormal = isActive
                && logic != null
                && state.PartyScreenMode == PartyScreenHelper.PartyScreenMode.Normal;

            PartyBase mainParty = PartyBase.MainParty;
            bool isMainPartyOnly = isNormal
                && mainParty != null
                && logic.LeftOwnerParty == null
                && logic.RightOwnerParty == mainParty;

            bool rosterMatches = false;
            if (isMainPartyOnly)
            {
                PartyScreenData data = logic.CurrentData;
                TroopRoster rightPrisonerRoster = data?.RightPrisonerRoster;
                rosterMatches = rightPrisonerRoster != null
                    && rightPrisonerRoster == mainParty.PrisonRoster;
            }

            return PrisonerReleaseGate.IsEligibleScreen(
                isActive,
                isNormal,
                isMainPartyOnly,
                rosterMatches);
        }

        private static void UpdateButtonStateLocked()
        {
            if (_button == null)
            {
                return;
            }

            PartyBase mainParty = PartyBase.MainParty;
            TroopRoster roster = mainParty?.PrisonRoster;
            _button.IsDisabled = PrisonerReleaseService.CountHeroPrisoners(roster) <= 0;
        }

        private static void OnReleaseAllClicked(Widget _)
        {
            try
            {
                if (!IsEligibleScreen())
                {
                    ShowMessage(
                        new TextObject("{=releaseall157WrongScreen}Release All is only available in the main party screen."),
                        Colors.Red);
                    return;
                }

                PartyBase mainParty = PartyBase.MainParty;
                TroopRoster roster = mainParty?.PrisonRoster;
                if (PrisonerReleaseService.CountHeroPrisoners(roster) <= 0)
                {
                    ShowMessage(
                        new TextObject("{=releaseall157None}There are no named prisoners in your party."),
                        Colors.Yellow);
                    lock (Sync)
                    {
                        UpdateButtonStateLocked();
                    }

                    return;
                }

                PrisonerReleaseSummary summary;
                try
                {
                    summary = PrisonerReleaseService.ReleaseAll(mainParty);
                }
                finally
                {
                    // Even a partial release has to be committed to the screen
                    // snapshot and reflected in the lists/button.
                    SyncScreenAfterRelease();
                    lock (Sync)
                    {
                        UpdateButtonStateLocked();
                    }
                }

                if (summary.AnyReleased)
                {
                    var message = new TextObject("{=releaseall157Done}Named prisoners released: {COUNT}.");
                    message.SetTextVariable("COUNT", summary.HeroCount.ToString());
                    InformationManager.DisplayMessage(new InformationMessage(
                        message.ToString(),
                        Colors.Green));

                    Log.Write(
                        "released " + summary.HeroCount + " named (hero) prisoner(s); regular troops left untouched.");
                }
                else
                {
                    ShowMessage(
                        new TextObject("{=releaseall157None}There are no named prisoners in your party."),
                        Colors.Yellow);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Release all failed: " + ex);
                ShowErrorMessage(ex);
            }
        }

        private static void ShowMessage(TextObject message, Color color)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                message.ToString(),
                color));
        }

        private static void ShowErrorMessage(Exception ex)
        {
            try
            {
                var error = new TextObject("{=releaseall157Error}Could not release named prisoners: {MESSAGE}");
                error.SetTextVariable("MESSAGE", ex.Message);
                InformationManager.DisplayMessage(new InformationMessage(
                    error.ToString(),
                    Colors.Red));
            }
            catch
            {
                // Never let an error message break the screen.
            }
        }

        private static void SyncScreenAfterRelease()
        {
            try
            {
                PartyState state = GameStateManager.Current?.ActiveState as PartyState;
                PartyScreenStateSync.CommitRightPrisonerRelease(state?.PartyScreenLogic);
            }
            catch (Exception ex)
            {
                Log.Write("party screen snapshot sync failed: " + ex);
            }

            try
            {
                RefreshPartyScreen();
            }
            catch (Exception ex)
            {
                Log.Write("party screen refresh failed: " + ex);
            }
        }

        private static void RefreshPartyScreen()
        {
            var screen = ScreenManager.TopScreen as GauntletPartyScreen;
            if (screen == null)
            {
                Log.Write("party screen is not the top screen; prisoner lists not refreshed.");
                return;
            }

            FieldInfo dataSourceField = typeof(GauntletPartyScreen).GetField(
                "_dataSource",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var dataSource = dataSourceField?.GetValue(screen) as PartyVM;
            if (dataSource == null)
            {
                Log.Write("party screen data source not found; prisoner lists not refreshed.");
                return;
            }

            dataSource.ExecuteRemoveZeroCounts();

            MethodInfo initialize = typeof(PartyVM).GetMethod(
                "InitializeTroopLists",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo refreshInformation = typeof(PartyVM).GetMethod(
                "RefreshPartyInformation",
                BindingFlags.Instance | BindingFlags.NonPublic);

            if (initialize == null || refreshInformation == null)
            {
                Log.Write("party screen refresh methods not found; prisoner lists not refreshed.");
                return;
            }

            initialize.Invoke(dataSource, null);
            refreshInformation.Invoke(dataSource, null);
        }
    }
}
