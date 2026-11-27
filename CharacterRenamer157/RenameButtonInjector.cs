using System;
using System.Reflection;
using SandBox.GauntletUI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace CharacterRenamer157
{
    /// <summary>
    /// Injects a clickable "Rename" button into the Character Developer screen
    /// (the "Character [C]" menu). The button opens the exact vanilla text inquiry
    /// the vanilla clan screen uses ("Change Name"), so the new name is validated
    /// and applied by the game's own code - this mod never writes the name itself.
    ///
    /// The button acts on the character currently selected in the Character
    /// Developer screen. That screen lists the main hero, all clan members and all
    /// player companions (alive, not disabled, not children), so every character
    /// shown there is renamable.
    ///
    /// The button is injected at runtime because the vanilla screen has no rename
    /// affordance. Injection is defensive: if the generated layout changes (e.g. a
    /// game update restructures the title panel), the button is simply not added
    /// and the log records why - the screen itself is never modified or broken.
    /// </summary>
    internal static class RenameButtonInjector
    {
        internal const string ButtonId = "RenameButton";
        internal const string MovieName = "CharacterDeveloper";

        private const string TitlePanelField = "_widget_3";
        private const float ButtonWidth = 120f;
        private const float ButtonHeight = 41f;
        private const float ButtonMarginTop = 11f;
        private const float ButtonOffsetX = 350f;

        private static readonly object Sync = new object();
        private static ButtonWidget _button;

        // Harmony postfix targets (called by the game).
        public static void PostfixOnActivate(GauntletLayer __instance) => Inject(__instance);
        public static void PostfixOnDeactivate(GauntletLayer __instance) => Detach(__instance);
        public static void PostfixOnResourceRefreshEnd(GauntletLayer __instance) => Inject(__instance);

        public static void Inject(GauntletLayer layer)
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

                    GauntletMovieIdentifier identifier = layer.GetMovieIdentifier(MovieName);
                    if (identifier == null || identifier.Movie == null)
                    {
                        Log.Write("no CharacterDeveloper movie in layer; Rename button not injected.");
                        return;
                    }

                    Widget root = identifier.Movie.RootWidget;
                    if (root == null)
                    {
                        Log.Write("CharacterDeveloper movie has no RootWidget; Rename button not injected.");
                        return;
                    }

                    var rootType = root.GetType();
                    var titlePanelField = rootType.GetField(TitlePanelField, BindingFlags.Instance | BindingFlags.NonPublic);
                    if (titlePanelField == null)
                    {
                        Log.Write("title panel field '" + TitlePanelField + "' not found (layout changed?); Rename button not injected.");
                        return;
                    }

                    var titlePanel = titlePanelField.GetValue(root) as Widget;
                    if (titlePanel == null)
                    {
                        Log.Write("title panel is null; Rename button not injected.");
                        return;
                    }

                    var context = root.Context;
                    if (context == null)
                    {
                        Log.Write("screen context is null; Rename button not injected.");
                        return;
                    }

                    var button = new ButtonWidget(context);
                    button.Id = ButtonId;
                    button.WidthSizePolicy = SizePolicy.Fixed;
                    button.HeightSizePolicy = SizePolicy.Fixed;
                    button.SuggestedWidth = ButtonWidth;
                    button.SuggestedHeight = ButtonHeight;
                    button.HorizontalAlignment = HorizontalAlignment.Center;
                    button.VerticalAlignment = VerticalAlignment.Top;
                    button.MarginTop = ButtonMarginTop;
                    button.PositionXOffset = ButtonOffsetX;
                    button.DoNotPassEventsToChildren = true;
                    button.Brush = context.GetBrush("Character.Selection.Button");

                    var label = new TextWidget(context);
                    label.WidthSizePolicy = SizePolicy.StretchToParent;
                    label.HeightSizePolicy = SizePolicy.StretchToParent;
                    label.HorizontalAlignment = HorizontalAlignment.Center;
                    label.VerticalAlignment = VerticalAlignment.Center;
                    label.Brush = context.GetBrush("CharacterDeveloper.Title.Text");
                    label.Text = "Rename";
                    button.AddChild(label);

                    button.ClickEventHandlers.Add(OnRenameClicked);

                    titlePanel.AddChild(button);
                    _button = button;

                    Log.Write("injected Rename button into the Character Developer title bar.");
                }
            }
            catch (Exception ex)
            {
                Log.Write("Rename button injection failed: " + ex);
            }
        }

        public static void Detach(GauntletLayer layer)
        {
            try
            {
                if (layer == null || layer.Name != MovieName)
                {
                    // Only the Character Developer layer owns the button.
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
                var button = _button;
                if (button != null)
                {
                    var parent = button.ParentWidget;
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

        private static void OnRenameClicked(Widget _)
        {
            try
            {
                var screen = ScreenManager.TopScreen as GauntletCharacterDeveloperScreen;
                if (screen == null)
                {
                    Log.Write("no Character Developer screen; Rename not started.");
                    return;
                }

                var dataSource = GetDataSource(screen);
                if (dataSource == null || dataSource.CurrentCharacter == null)
                {
                    Log.Write("no current character in the Character Developer screen; Rename not started.");
                    return;
                }

                Hero hero = dataSource.CurrentCharacter.Hero;
                if (hero == null)
                {
                    Log.Write("current character has no hero; Rename not started.");
                    return;
                }

                if (InformationManager.IsAnyInquiryActive())
                {
                    return;
                }

                // The same title, buttons and validation as the vanilla Change Name
                // flow (ClanLordItemVM.ExecuteRename), with the current name as the
                // default input text so the player edits rather than retypes it.
                TextInquiryData inquiry = new TextInquiryData(
                    new TextObject("{=2lFwF07j}Change Name").ToString(),
                    string.Empty,
                    isAffirmativeOptionShown: true,
                    isNegativeOptionShown: true,
                    GameTexts.FindText("str_done").ToString(),
                    GameTexts.FindText("str_cancel").ToString(),
                    newName => ApplyRename(screen, dataSource, hero, newName),
                    null,
                    shouldInputBeObfuscated: false,
                    CampaignUIHelper.IsStringApplicableForHeroName,
                    string.Empty,
                    hero.Name?.ToString() ?? string.Empty);

                InformationManager.ShowTextInquiry(inquiry);
            }
            catch (Exception ex)
            {
                Log.Write("Rename failed: " + ex);
                try
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[CharacterRenamer157] Rename failed: " + ex.Message, Colors.Red));
                }
                catch
                {
                    // Never let an error message break the screen.
                }
            }
        }

        private static void ApplyRename(
            GauntletCharacterDeveloperScreen capturedScreen,
            CharacterDeveloperVM capturedDataSource,
            Hero hero,
            string newName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(newName))
                {
                    return;
                }

                if (!CampaignUIHelper.IsStringApplicableForHeroName(newName).Item1)
                {
                    return;
                }

                // The inquiry may have been left open while the user navigated away;
                // refuse to rename into a screen that is no longer showing this hero.
                var currentScreen = ScreenManager.TopScreen as GauntletCharacterDeveloperScreen;
                if (currentScreen == null || currentScreen != capturedScreen)
                {
                    return;
                }

                var currentDataSource = GetDataSource(currentScreen);
                if (currentDataSource == null || currentDataSource.CurrentCharacter?.Hero != hero)
                {
                    return;
                }

                // Same TextObject pattern as the vanilla flow.
                TextObject firstNameText = GameTexts.FindText("str_generic_character_firstname");
                firstNameText.SetTextVariable("CHARACTER_FIRSTNAME", new TextObject(newName));
                firstNameText.SetTextVariable("CHARACTER_GENDER", hero.IsFemale ? 1 : 0);

                TextObject fullNameText = GameTexts.FindText("str_generic_character_name");
                fullNameText.SetTextVariable("CHARACTER_NAME", new TextObject(newName));
                fullNameText.SetTextVariable("CHARACTER_GENDER", hero.IsFemale ? 1 : 0);

                hero.SetName(fullNameText, firstNameText);

                if (hero.PartyBelongedTo?.Army != null && hero.PartyBelongedTo.Army.LeaderParty.Owner == hero)
                {
                    hero.PartyBelongedTo.Army.UpdateName();
                }

                RefreshScreen(currentDataSource, hero);

                InformationManager.DisplayMessage(new InformationMessage(
                    string.Format("[CharacterRenamer157] {0} is now '{1}'.", hero.Name?.ToString() ?? newName, newName), Colors.Green));

                Log.Write("renamed hero to '" + newName + "'.");
            }
            catch (Exception ex)
            {
                Log.Write("Rename failed during apply: " + ex);
                try
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        "[CharacterRenamer157] Rename failed: " + ex.Message, Colors.Red));
                }
                catch
                {
                    // Never let an error message break the screen.
                }
            }
        }

        private static void RefreshScreen(CharacterDeveloperVM dataSource, Hero hero)
        {
            try
            {
                // Rebuild the current character's texts (including HeroNameText and the
                // HERO GameText variable that tooltips/info blocks render from).
                dataSource.RefreshValues();

                // The title-bar name text widget reads CurrentCharacterNameText, which the
                // vanilla code only sets when the selection changes. Refresh it explicitly.
                var currentItem = dataSource.CurrentCharacter;
                dataSource.CurrentCharacterNameText = (currentItem != null && !string.IsNullOrEmpty(currentItem.HeroNameText))
                    ? currentItem.HeroNameText
                    : hero.Name?.ToString() ?? string.Empty;

                // Refresh the character selector list (private in the vanilla VM; invoked
                // via reflection, the same approach CompanionRespec157 uses for privates).
                var refreshSelector = typeof(CharacterDeveloperVM).GetMethod(
                    "RefreshCharacterSelector",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                refreshSelector?.Invoke(dataSource, null);
            }
            catch
            {
                // A stale name on screen is the worst case; never break the flow.
            }
        }

        private static CharacterDeveloperVM GetDataSource(GauntletCharacterDeveloperScreen screen)
        {
            try
            {
                var field = typeof(GauntletCharacterDeveloperScreen).GetField(
                    "_dataSource",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                return field?.GetValue(screen) as CharacterDeveloperVM;
            }
            catch
            {
                return null;
            }
        }
    }
}
