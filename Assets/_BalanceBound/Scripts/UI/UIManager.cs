using System;
using BalanceBound.Audio;
using BalanceBound.Core;
using BalanceBound.Input;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BalanceBound.UI
{
    public sealed class UIManager : MonoBehaviour
    {
        private UIWidgets widgets;
        private Transform canvas;
        private GameContent content;
        private GameManager game;
        private AudioManager audioManager;
        private DevicePairingManager pairing;
        private InputRebindingManager rebinding;
        private string screen, settingsBack;
        private Text timer, angle, blueStatus, greenStatus, challenge, countdown, notice, debug;
        private Text blueVitals, greenVitals;
        private Text hazardAlert;
        private GameObject hazardBanner;
        private readonly Image[][] hearts = new Image[2][];
        private Button startButton;
        private Button pauseButton;
        private float nextHudRefresh;
        private bool navigating, debugVisible;
        private bool navigationSuppressed;
        private GameObject debugPanel;
        public bool IsRebinding => rebinding != null && rebinding.IsRebinding;
        public float InputSuppressedUntil { get; private set; }
        public string CurrentScreen => screen;

        public void Configure(GameContent assets, DevicePairingManager devices, AudioManager audio, InputRebindingManager remapper, GameManager round = null)
        {
            content = assets; pairing = devices; audioManager = audio; rebinding = remapper; game = round;
            var root = new GameObject("BalanceBound Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.transform;
            canvas.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            widgets = new UIWidgets(canvas);
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            pairing.DevicesChanged += DevicesChanged;
        }

        public void SetGame(GameManager round) { game = round; }

        private void Clear(string page, bool navigation = true)
        {
            screen = page;
            for (int i = canvas.childCount - 1; i >= 0; i--)
            {
                var child = canvas.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.sendNavigationEvents = navigation;
            }
            timer = angle = blueStatus = greenStatus = challenge = countdown = debug = null;
            blueVitals = greenVitals = null;
            hazardAlert = null; hazardBanner = null;
            hearts[0] = hearts[1] = null;
            pauseButton = null;
            debugPanel = null;
            debugVisible = false;
        }

        private void Frame(string title, string subtitle = "")
        {
            var plate = widgets.Art("Frame", Vector2.zero, new Vector2(920, 660), "Menu frame", true);
            plate.raycastTarget = true;
            widgets.PixelLabel(title, new Vector2(0, 250), new Vector2(850, 65), 32, new Color(1, 0.88f, 0.63f));
            if (subtitle.Length > 0) widgets.Label(subtitle, new Vector2(0, 195), new Vector2(840, 45), 19, UIWidgets.Muted);
        }

        private static void PinToTop(RectTransform rect, int side = 0)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(side < 0 ? 0 : side > 0 ? 1 : 0.5f, 1);
            rect.anchoredPosition += new Vector2(side < 0 ? 640 : side > 0 ? -640 : 0, -360);
        }

        private Button Action(string title, float y, UnityEngine.Events.UnityAction action, float x = 0, float width = 330)
        {
            var button = widgets.Button(title, new Vector2(x, y), () => { audioManager.Play(SoundEvent.Menu, 0.6f); action(); }, width);
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && EventSystem.current.sendNavigationEvents)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            return button;
        }

        public void ShowMainMenu()
        {
            Clear("MainMenu");
            widgets.Art("Logo", new Vector2(-420, 180), new Vector2(355, 184), "BalanceBound title");
            float left = -425;
            Action("Play", 30, ShowMatchOptions, left, 255);
            Action("Game modes", -22, ShowModes, left, 255);
            Action("Controls", -74, ShowControls, left, 255);
            Action("Settings", -126, () => ShowSettings("MainMenu"), left, 255);
            Action("Quit", -178, Application.Quit, left, 255);

            var beam = widgets.Art("Timber", new Vector2(195, -32), new Vector2(680, 37), "Menu timber");
            var stone = widgets.Art("StoneBall", new Vector2(195, -94), new Vector2(88, 88), "Menu stone support");
            var blue = widgets.Portrait(content.Character(0, "Idle"), new Vector2(-76, 31), UIWidgets.Blue, 102);
            var green = widgets.Portrait(content.Character(1, "Idle"), new Vector2(463, 31), UIWidgets.Green, 102);
            green.rectTransform.localScale = new Vector3(-1, 1, 1);
            beam.gameObject.AddComponent<MenuSeesawPreview>().Configure(beam.rectTransform, blue.rectTransform, green.rectTransform, stone.rectTransform);

            widgets.Art("Frame", new Vector2(175, -275), new Vector2(680, 130), "Game mode frame", true);
            widgets.PixelLabel("TWO WAYS TO BALANCE", new Vector2(175, -227), new Vector2(600, 27), 18, new Color(1, 0.88f, 0.63f));
            ModeCard(GameMode.Classic, "CLASSIC", "Survive escalating rounds together.\nChoose your run after pressing Play.", 10);
            ModeCard(GameMode.Competitive, "COMPETITIVE", "Three lives each. Win the match.\nChoose your match after pressing Play.", 340);
            widgets.Label("ARROWS / STICK: Navigate    Z / ENTER: Select\nX / ESC: Back", new Vector2(-405, -320), new Vector2(430, 44), 13);
        }

        private void ModeCard(GameMode mode, string title, string description, float x)
        {
            var plate = widgets.Art("Button", new Vector2(x, -283), new Vector2(310, 75), title, true);
            plate.raycastTarget = false;
            Color gold = new Color(1, 0.79f, 0.39f);
            widgets.PixelLabel(title, new Vector2(x, -264), new Vector2(280, 24), 16, gold);
            widgets.Label(description, new Vector2(x, -296), new Vector2(280, 42), 14, UIWidgets.Muted);
        }

        public void ShowModes()
        {
            Clear("Modes"); Frame("GAME MODES", "Explore the rules here. Start a match with PLAY on the home screen.");
            Action("Classic guide", 100, () => ShowModeGuide(GameMode.Classic), width: 620);
            widgets.Label("Cooperate, clear timed rounds, and survive an escalating storm.", new Vector2(0, 48), new Vector2(780, 42), 18, UIWidgets.Muted);
            Action("Competitive guide", -35, () => ShowModeGuide(GameMode.Competitive), width: 620);
            widgets.Label("Three lives per player. Take rounds and win the match.", new Vector2(0, -87), new Vector2(780, 42), 18, UIWidgets.Muted);
            Action("Back", -230, ShowMainMenu);
        }

        public void ShowModeGuide(GameMode mode)
        {
            bool classic = mode == GameMode.Classic;
            Clear("ModeGuide"); Frame(classic ? "CLASSIC / SURVIVE TOGETHER" : "COMPETITIVE / VERSUS",
                classic ? "One team. Shared progress. Keep both players in the run." : "Equal physics. Three lives each. First to the required round wins takes the match.");
            widgets.Label(classic ? "Round lengths: 30s, 45s, 60s, then 15s longer each round."
                : "Choose best of 1, 3, 5, 7 or 9. New rounds start automatically.", new Vector2(0, 137), new Vector2(820, 42), 18, UIWidgets.Teal);
            string[] art = { "GuideBalance", "GuideFall", "GuideJump" };
            string[] titles = classic ? new[] { "CLEAR ROUNDS", "PROTECT YOUR LIVES", "WEATHER THE STORM" }
                : new[] { "WIN THE ROUND", "THREE LIVES EACH", "TAKE THE MATCH" };
            string[] copy = classic ? new[] {
                "Keep playing when ROUND CLEAR appears. The clock moves straight to the next round.",
                "A fall costs one life. You respawn automatically. Catch + hearts to recover a life.",
                "Every round adds pressure. Work together against gusts and falling rocks." }
                : new[] {
                "Outlast your rival's three lives. Eliminate them to claim the round.",
                "Falls cost one life. Catch a + heart before your rival does. Maximum: three lives.",
                "Round wins build your score. Win the required rounds for VICTORY. Rematch to play again." };
            for (int i = 0; i < 3; i++)
            {
                float x = -278 + i * 278;
                widgets.Art("Frame", new Vector2(x, -40), new Vector2(266, 295), "Mode tutorial card", true);
                widgets.Art(art[i], new Vector2(x, 28), new Vector2(248, 155)).preserveAspect = true;
                widgets.PixelLabel(titles[i], new Vector2(x, -73), new Vector2(242, 28), 16, UIWidgets.Teal);
                var body = widgets.Label(copy[i], new Vector2(x, -134), new Vector2(220, 78), 15);
                body.resizeTextForBestFit = false; body.lineSpacing = 1.18f;
            }
            widgets.Label("Choose your mode, difficulty, and rounds from PLAY on the home screen.", new Vector2(0, -215), new Vector2(830, 35), 16, UIWidgets.Muted);
            Action("Back to modes", -260, ShowModes);
        }

        public void ShowMatchOptions()
        {
            Clear("MatchOptions"); Frame("SET UP YOUR MATCH", "Choose a mode, difficulty, and number of rounds.");
            Action("Classic", 130, () => { SessionSettings.Mode = GameMode.Classic; ShowMatchOptions(); }, -210, 360);
            Action("Competitive", 130, () => { SessionSettings.Mode = GameMode.Competitive; ShowMatchOptions(); }, 210, 360);
            widgets.Panel("Chosen mode underline", new Vector2(SessionSettings.Mode == GameMode.Classic ? -210 : 210, 102), new Vector2(340, 3), UIWidgets.Teal);
            widgets.Label(SessionSettings.Mode == GameMode.Classic ? "CLASSIC: cooperate through timed rounds. Both players must survive."
                : "COMPETITIVE: three lives each round. Win " + SessionSettings.WinsRequired + " rounds to take the match.", new Vector2(0, 77), new Vector2(830, 44), 18, UIWidgets.Teal);
            widgets.PixelLabel("DIFFICULTY / " + SessionSettings.DifficultyName, new Vector2(0, 32), new Vector2(850, 34), 19, UIWidgets.Teal);
            string[] names = { "Balanced (Easy)", "Wobbly (Medium)", "Volatile (Hard)", "Extreme" };
            for (int i = 0; i < 4; i++)
            {
                int choice = i;
                var button = Action(names[i], -15, () => { SessionSettings.Difficulty = (Difficulty)choice; ShowMatchOptions(); FocusButton(names[choice]); }, -315 + i * 210, 198);
                button.GetComponentInChildren<Text>().resizeTextMaxSize = 17;
            }
            string[] danger = { "Gentle wind, occasional rocks, and frequent recovery hearts.", "Stronger gusts, more rocks, and an increasingly unstable plank.", "Heavy wind, fast rock showers, and fewer recovery hearts.", "Super duper hard. Violent gusts, heavy rock barrages, and relentless escalation." };
            widgets.Label(danger[(int)SessionSettings.Difficulty], new Vector2(0, -74), new Vector2(820, 52), 17, UIWidgets.Muted);
            string rounds = SessionSettings.Mode == GameMode.Classic ? SessionSettings.ClassicRounds == 0 ? "ENDLESS ROUNDS" : SessionSettings.ClassicRounds + " ROUNDS"
                : "BEST OF " + SessionSettings.CompetitiveRounds;
            Action("< Rounds", -142, () => ChangeRounds(-1), -280, 180);
            widgets.PixelLabel(rounds, new Vector2(0, -142), new Vector2(350, 40), 22, UIWidgets.Teal);
            Action("Rounds >", -142, () => ChangeRounds(1), 280, 180);
            widgets.Label(SessionSettings.Mode == GameMode.Classic ? "30s / 45s / 60s / 75s ...  Round clears keep the action running."
                : "First to " + SessionSettings.WinsRequired + " round wins. Three fresh lives at the start of each round.", new Vector2(0, -202), new Vector2(830, 45), 17, UIWidgets.Muted);
            Action("Back", -270, ShowMainMenu, -190, 320);
            Action("Continue", -270, ShowMapSelection, 190, 320);
        }

        public void ShowMapSelection()
        {
            Clear("MapSelection");
            var frame = widgets.Art("Frame", Vector2.zero, new Vector2(1240, 680), "Map selection frame", true);
            frame.raycastTarget = true;
            widgets.PixelLabel("CHOOSE YOUR ARENA", new Vector2(0, 294), new Vector2(1120, 48), 30, UIWidgets.Teal);
            widgets.Label("Pick your battleground. Watch your footing.", new Vector2(0, 249), new Vector2(1160, 32), 19, UIWidgets.Muted);
            for (int i = 0; i < MapCatalog.ChoiceCount; i++)
            {
                int choice = i;
                bool random = i == MapCatalog.RandomChoice;
                string name = random ? "Random" : MapCatalog.All[i].Name;
                Vector2 position = new Vector2(-386 + i % 3 * 386, 180 - i / 3 * 101);
                var button = Action("Map: " + name, position.y, () => { SessionSettings.SelectedMap = choice; ShowMapSelection(); }, position.x, 366);
                var rect = (RectTransform)button.transform;
                rect.sizeDelta = new Vector2(366, 94);
                button.GetComponentInChildren<Text>().gameObject.SetActive(false);
                if (!random)
                {
                    var thumbnail = widgets.SpriteImage(MapCatalog.Background(i), new Vector2(-108, 7), new Vector2(132, 72), "Map thumbnail");
                    thumbnail.transform.SetParent(rect, false);
                }
                else
                {
                    var mystery = widgets.PixelLabel("?", new Vector2(-108, 7), new Vector2(132, 72), 50, UIWidgets.Teal);
                    mystery.transform.SetParent(rect, false);
                }
                var title = widgets.PixelLabel(name, new Vector2(62, 25), new Vector2(195, 27), 17, UIWidgets.Teal);
                title.transform.SetParent(rect, false);
                var description = widgets.Label(random ? "Leave it to chance" : MapCatalog.All[i].Hazards, new Vector2(62, -6), new Vector2(195, 34), 14, UIWidgets.Ink);
                description.transform.SetParent(rect, false);
                var captions = new System.Collections.Generic.List<Text> { title, description };
                if (SessionSettings.SelectedMap == i)
                {
                    var selected = widgets.PixelLabel("SELECTED", new Vector2(62, -34), new Vector2(195, 18), 12, UIWidgets.Teal);
                    selected.transform.SetParent(rect, false);
                    captions.Add(selected);
                    var line = widgets.Panel("Selected map underline", new Vector2(0, -44), new Vector2(350, 2), UIWidgets.Teal);
                    line.transform.SetParent(rect, false);
                }
                button.GetComponent<MedievalButtonVisual>().ConfigureCaptions(captions.ToArray());
            }
            string detail = SessionSettings.SelectedMap == MapCatalog.RandomChoice ? "A surprise arena for the whole match. Rematch rolls again."
                : MapCatalog.All[SessionSettings.SelectedMap].Name;
            widgets.Label(detail, new Vector2(0, -204), new Vector2(1160, 42), 16, UIWidgets.Teal);
            Action("Back", -280, ShowMatchOptions, -190, 320);
            Action("Continue", -280, () => { SessionSettings.Ready[0] = SessionSettings.Ready[1] = false; Navigate(SceneCatalog.PlayerSetup); }, 190, 320);
            FocusButton("Map: " + (SessionSettings.SelectedMap == MapCatalog.RandomChoice ? "Random" : MapCatalog.All[SessionSettings.SelectedMap].Name));
        }

        private void ChangeRounds(int direction)
        {
            int[] options = SessionSettings.Mode == GameMode.Classic ? new[] { 1, 3, 5, 7, 10, 0 } : new[] { 1, 3, 5, 7, 9 };
            int index = Array.IndexOf(options, SessionSettings.RoundCount);
            int value = options[(Mathf.Max(0, index) + direction + options.Length) % options.Length];
            if (SessionSettings.Mode == GameMode.Classic) SessionSettings.ClassicRounds = value; else SessionSettings.CompetitiveRounds = value;
            ShowMatchOptions(); FocusButton(direction < 0 ? "< Rounds" : "Rounds >");
        }
        private static void FocusButton(string name)
        {
            foreach (var button in FindObjectsByType<Button>())
                if (button.name == name && button.isActiveAndEnabled && EventSystem.current != null) { EventSystem.current.SetSelectedGameObject(button.gameObject); break; }
        }

        public void ShowControls()
        {
            Clear("Controls");
            var plate = widgets.Art("Frame", Vector2.zero, new Vector2(1240, 655), "Controls frame", true);
            plate.raycastTarget = true;
            widgets.PixelLabel("HOW TO BALANCE", new Vector2(0, 267), new Vector2(1100, 56), 32, new Color(1, 0.87f, 0.6f));
            widgets.Label("BLUE: A / D to move  /  W or SPACE to jump", new Vector2(-290, 211), new Vector2(560, 34), 18, UIWidgets.Blue);
            widgets.Label("GREEN: LEFT / RIGHT  /  UP or RIGHT CTRL to jump", new Vector2(290, 211), new Vector2(560, 34), 18, UIWidgets.Green);
            widgets.Label("GAMEPAD: STICK / D-PAD + SOUTH BUTTON     ESC / START: PAUSE", new Vector2(0, 175), new Vector2(1150, 32), 17, UIWidgets.Muted);
            string[] artwork = { "GuideMove", "GuideJump", "GuideLand", "GuideBalance", "GuideFall" };
            string[] titles = { "MOVEMENT", "JUMPING", "LANDING", "BALANCING", "LIVES / RECOVERY" };
            string[] descriptions = {
                "Move left and right. Your position and weight tilt the plank.",
                "Jump to shift the contact forces. Hold for a higher jump.",
                "Hard landings damage your bubble. A broken bubble costs one life.",
                "Coordinate your positions to keep the plank level and stay aboard.",
                "A fall costs one life. Respawn and keep going. Catch + hearts to recover."
            };
            for (int i = 0; i < 5; i++)
            {
                float x = -480 + i * 240;
                widgets.Art("Frame", new Vector2(x, -36), new Vector2(232, 310), "Tutorial card", true);
                widgets.Art(artwork[i], new Vector2(x, 29), new Vector2(222, 175), "Instruction illustration");
                widgets.PixelLabel(titles[i], new Vector2(x, -77), new Vector2(208, 26), 15, new Color(1, 0.9f, 0.73f));
                var text = widgets.Label(descriptions[i], new Vector2(x, -141), new Vector2(200, 88), 15);
                text.resizeTextForBestFit = false; text.lineSpacing = 1.18f;
                text.alignment = TextAnchor.MiddleLeft;
            }
            widgets.Label("Choose devices in setup. Remap keyboard keys in Settings. Z / Enter selects; X / Esc goes back.", new Vector2(0, -223), new Vector2(1150, 36), 15, UIWidgets.Muted);
            Action("Back", -280, ShowMainMenu);
        }

        public void ShowSetup()
        {
            Clear("Setup"); Frame("PLAYER SETUP", SessionSettings.Mode.ToString().ToUpperInvariant() + " / " + SessionSettings.Difficulty.ToString().ToUpperInvariant()
                + " / " + (SessionSettings.Mode == GameMode.Classic ? SessionSettings.ClassicRounds == 0 ? "ENDLESS" : SessionSettings.ClassicRounds + " ROUNDS" : "BEST OF " + SessionSettings.CompetitiveRounds));
            widgets.Label("ARENA: " + MapCatalog.SelectedName, new Vector2(0, 147), new Vector2(810, 32), 18, UIWidgets.Teal);
            for (int i = 0; i < 2; i++)
            {
                int player = i;
                float x = i == 0 ? -220 : 220;
                widgets.Portrait(content.Character(i, "Idle"), new Vector2(x, 82), i == 0 ? UIWidgets.Blue : UIWidgets.Green);
                widgets.Label(i == 0 ? "PLAYER 1 / BLUE" : "PLAYER 2 / GREEN", new Vector2(x, -2), new Vector2(390, 35), 23, i == 0 ? UIWidgets.Blue : UIWidgets.Green);
                widgets.Label(pairing.DeviceName(i), new Vector2(x, -44), new Vector2(390, 35), 18);
                Action("<", -87, () => pairing.Cycle(player, -1), x - 140, 54);
                Action("CHANGE DEVICE", -87, () => pairing.Cycle(player, 1), x, 205);
                Action(">", -87, () => pairing.Cycle(player, 1), x + 140, 54);
                Action(SessionSettings.Ready[i] ? "READY" : "Ready up", -150,
                    () => { SessionSettings.Ready[player] = !SessionSettings.Ready[player]; if (SessionSettings.Ready[player]) audioManager.Play(SoundEvent.Ready, 0.55f, player == 0 ? 1.06f : 0.95f, player); ShowSetup(); }, x, 300);
            }
            notice = widgets.Label("Gamepads connected: " + Gamepad.all.Count + "   •   " + pairing.LastNotice, new Vector2(0, -202), new Vector2(830, 36), 17, UIWidgets.Muted);
            startButton = Action("Start game", -266, () => Navigate(SceneCatalog.Gameplay), 170, 300);
            startButton.interactable = SessionSettings.Ready[0] && SessionSettings.Ready[1] && pairing.Resolve(0) != null && pairing.Resolve(1) != null
                && SessionSettings.CanShareDevices(SessionSettings.Devices[0], SessionSettings.Devices[1]);
            Action("Change arena", -266, ShowMapSelection, -170, 300);
        }

        public void ShowHUD()
        {
            Clear("HUD", false);
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                Color tint = i == 0 ? UIWidgets.Blue : UIWidgets.Green;
                // Dark backing keeps vitals readable on bright snow, sky and desert art.
                PinToTop(widgets.Panel(i == 0 ? "Blue status card" : "Green status card", new Vector2(side * 445, 295), new Vector2(370, 126), new Color(0.025f, 0.035f, 0.07f, 0.82f)).rectTransform, side);
                PinToTop(widgets.Portrait(content.Character(i, "Idle"), new Vector2(side * 585, 307), tint, 84).rectTransform, side);
                PinToTop(widgets.PixelLabel(i == 0 ? "PLAYER 1 / BLUE" : "PLAYER 2 / GREEN", new Vector2(side * 432, 340), new Vector2(244, 23), 16, tint).rectTransform, side);
                hearts[i] = new Image[3];
                for (int heart = 0; heart < 3; heart++)
                {
                    Vector2 position = new Vector2(side * (523 - heart * 34), 306);
                    string asset = i == 0 ? "BlueHeart" : "GreenHeart";
                    var empty = widgets.Art(asset, position, new Vector2(29, 29), "Empty heart");
                    empty.color = new Color(0.19f, 0.22f, 0.32f);
                    PinToTop(empty.rectTransform, side);
                    var fill = widgets.Art(asset, position, new Vector2(29, 29), "Life heart");
                    fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillOrigin = i == 0 ? 0 : 1;
                    PinToTop(fill.rectTransform, side); hearts[i][heart] = fill;
                }
            }
            widgets.Art("TimerFrame", new Vector2(0, 320), new Vector2(140, 69), "Timer card", true);
            var timeHeader = widgets.PixelLabel("TIME", new Vector2(0, 340), new Vector2(110, 20), 13, UIWidgets.Muted);
            timer = widgets.PixelLabel("00:00", new Vector2(0, 315), new Vector2(125, 34), 24);
            PinToTop(widgets.Panel("Tilt backing", new Vector2(0, 274), new Vector2(140, 24), new Color(0.025f,0.035f,0.07f,0.82f)).rectTransform);
            angle = widgets.Label("0.0°", new Vector2(0, 274), new Vector2(230, 24), 14, new Color(1, 0.86f, 0.57f));
            PinToTop(((RectTransform)timeHeader.transform)); PinToTop(timer.rectTransform); PinToTop(angle.rectTransform);
            // The timer plate also stays at the top center on non-16:9 screens.
            for (int i = 0; i < canvas.childCount; i++) if (canvas.GetChild(i).name == "Timer card") PinToTop((RectTransform)canvas.GetChild(i));
            blueVitals = widgets.Label("LIVES 3 / 3   BUBBLE 100%", new Vector2(-425, 274), new Vector2(310, 23), 15);
            greenVitals = widgets.Label("LIVES 3 / 3   BUBBLE 100%", new Vector2(425, 274), new Vector2(310, 23), 15);
            blueStatus = widgets.Label("BLUE", new Vector2(-425, 251), new Vector2(310, 22), 13, UIWidgets.Muted);
            greenStatus = widgets.Label("GREEN", new Vector2(425, 251), new Vector2(310, 22), 13, UIWidgets.Muted);
            PinToTop(blueVitals.rectTransform, -1); PinToTop(greenVitals.rectTransform, 1);
            PinToTop(blueStatus.rectTransform, -1); PinToTop(greenStatus.rectTransform, 1);
            PinToTop(widgets.Panel("Round status backing", new Vector2(0, 218), new Vector2(610, 58), new Color(0.025f,0.035f,0.07f,0.82f)).rectTransform);
            challenge = widgets.Label("ROUND 1", new Vector2(0, 218), new Vector2(590, 46), 17, new Color(1, 0.88f, 0.63f));
            PinToTop(challenge.rectTransform);
            var hazardPlate = widgets.Panel("Hazard alert backing", new Vector2(0, 163), new Vector2(760, 36), new Color(0.12f, 0.045f, 0.025f, 0.96f));
            PinToTop(hazardPlate.rectTransform);
            hazardBanner = hazardPlate.gameObject;
            hazardAlert = widgets.PixelLabel("", Vector2.zero, new Vector2(736, 32), 18, new Color(1, 0.85f, 0.3f));
            hazardAlert.transform.SetParent(hazardPlate.transform, false);
            hazardBanner.SetActive(false);
            countdown = widgets.PixelLabel("", new Vector2(0, 115), new Vector2(1000, 95), 32, new Color(1, 0.9f, 0.7f));
            var outline = countdown.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.025f,0.02f,0.035f,0.95f); outline.effectDistance = new Vector2(2,-2);
            widgets.Panel("Arena footer backing", new Vector2(0, -333), new Vector2(1280, 54), new Color(0.025f,0.035f,0.07f,0.8f));
            widgets.PixelLabel(SessionSettings.Mode.ToString().ToUpperInvariant() + " / " + SessionSettings.Difficulty.ToString().ToUpperInvariant(), new Vector2(-380, -318), new Vector2(470, 35), 16, new Color(1, 0.86f, 0.6f));
            widgets.Label(MapCatalog.Active.Name, new Vector2(0, -347), new Vector2(850, 25), 14, UIWidgets.Ink);
            pauseButton = Action("Pause", -318, () => game?.Pause(), 475, 165);
            nextHudRefresh = 0;
        }

        public void ShowPause()
        {
            Clear("Pause"); Frame("TAKE A BREATH", "PAUSED  /  " + game.Timer.Display);
            Action("Resume", 80, game.Resume);
            Action("Restart", 10, game.Restart);
            Action("Settings", -60, () => ShowSettings("Pause"));
            Action("Main menu", -130, game.MainMenu);
            widgets.Label(pairing.LastNotice, new Vector2(0, -240), new Vector2(820, 60), 18, UIWidgets.Muted);
        }

        public void ShowGameOver(bool won)
        {
            Clear("GameOver");
            if (SessionSettings.Mode == GameMode.Competitive)
            {
                Frame("PLAYER " + (game.Winner + 1) + " WINS!", "VICTORY / MATCH COMPLETE");
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? -210 : 210;
                    widgets.Portrait(content.Character(i, "Idle"), new Vector2(x, 80), i == 0 ? UIWidgets.Blue : UIWidgets.Green, 130);
                    widgets.PixelLabel((i == 0 ? "BLUE" : "GREEN") + (game.Winner == i ? " / VICTORY" : " / DEFEAT"), new Vector2(x, -15), new Vector2(370, 40), 24, game.Winner == i ? UIWidgets.Teal : UIWidgets.Muted);
                }
                widgets.PixelLabel(game.RoundWins[0] + "  -  " + game.RoundWins[1], new Vector2(0, -75), new Vector2(500, 55), 38, UIWidgets.Teal);
                widgets.Label("FINAL SCORE  /  BEST OF " + SessionSettings.CompetitiveRounds, new Vector2(0, -122), new Vector2(760, 35), 18, UIWidgets.Muted);
                Action("Rematch", -190, game.Restart);
                Action("Main menu", -255, game.MainMenu);
                return;
            }
            Frame(won ? "ALL ROUNDS CLEAR!" : "RUN ENDED", won ? "TEAM VICTORY / YOU WEATHERED THE STORM"
                : (game.FallenPlayer == 0 ? "BLUE" : "GREEN") + " IS OUT OF LIVES");
            widgets.PixelLabel("ROUNDS CLEARED  " + game.CompletedRounds + (SessionSettings.ClassicRounds == 0 ? "" : " / " + SessionSettings.ClassicRounds), new Vector2(0, 113), new Vector2(780, 45), 26, UIWidgets.Teal);
            widgets.Label("SURVIVAL\n" + game.Timer.Display, new Vector2(-190, 18), new Vector2(340, 110), 30);
            widgets.Label("BEST\n" + SessionSettings.FormatTime(SessionSettings.Best), new Vector2(190, 18), new Vector2(340, 110), 30, UIWidgets.Teal);
            Action("Retry", -100, game.Restart);
            Action("Main menu", -170, game.MainMenu);
            widgets.Label(won ? "TOGETHER, YOU HELD THE LINE." : "THREE LIVES. ONE TEAM. TRY AGAIN.", new Vector2(0, -252), new Vector2(830, 36), 18, UIWidgets.Muted);
        }

        public void ShowRoundResult()
        {
            Clear("RoundResult");
            Frame(game.RoundWinner < 0 ? "DOUBLE K.O.!" : "K.O.!", game.RoundWinner < 0 ? "DRAW / REPLAYING THE ROUND"
                : "PLAYER " + (game.RoundWinner + 1) + (game.RoundWinner == 0 ? " / BLUE" : " / GREEN") + " WINS ROUND " + game.CurrentRound);
            widgets.Portrait(content.Character(0, "Idle"), new Vector2(-190, 70), UIWidgets.Blue, 125);
            widgets.Portrait(content.Character(1, "Idle"), new Vector2(190, 70), UIWidgets.Green, 125);
            widgets.PixelLabel(game.RoundWins[0] + "  -  " + game.RoundWins[1], new Vector2(0, -40), new Vector2(600, 70), 44, UIWidgets.Teal);
            widgets.Label("FIRST TO " + SessionSettings.WinsRequired + " ROUND WINS", new Vector2(0, -110), new Vector2(800, 45), 24);
            widgets.Label("Next round starts automatically. Get ready!", new Vector2(0, -220), new Vector2(800, 45), 20, UIWidgets.Muted);
        }

        public void ShowSettings(string returnTo)
        {
            settingsBack = returnTo;
            Clear("Settings"); Frame("SETTINGS", "Volumes save automatically. Keyboard changes are player-specific.");
            var master = widgets.VolumeSlider("MASTER", audioManager.MasterVolume, 135);
            var music = widgets.VolumeSlider("MUSIC", audioManager.MusicVolume, 86);
            var sfx = widgets.VolumeSlider("SOUND EFFECTS", audioManager.SfxVolume, 37);
            UnityEngine.Events.UnityAction<float> volume = ignored => audioManager.ApplyVolumes(master.value, music.value, sfx.value);
            master.onValueChanged.AddListener(volume); music.onValueChanged.AddListener(volume); sfx.onValueChanged.AddListener(volume);
            widgets.Label("KEYBOARD REMAPPING", new Vector2(0, -21), new Vector2(700, 30), 19, UIWidgets.Teal);
            for (int i = 0; i < 2; i++)
            {
                int player = i;
                float y = -70 - i * 58;
                widgets.Label("PLAYER " + (i + 1), new Vector2(-320, y), new Vector2(170, 35), 19, i == 0 ? UIWidgets.Blue : UIWidgets.Green);
                Action("Left: " + BindingLabel(i, "Move", "negative"), y, () => Rebind(player, "Move", "negative"), -135, 172);
                Action("Right: " + BindingLabel(i, "Move", "positive"), y, () => Rebind(player, "Move", "positive"), 55, 172);
                Action("Jump: " + BindingLabel(i, "Jump", ""), y, () => Rebind(player, "Jump", ""), 245, 172);
            }
            notice = widgets.Label("Escape cancels a rebind. Existing keys cannot be assigned twice.", new Vector2(0, -190), new Vector2(850, 42), 17, UIWidgets.Muted);
            Action("Reset keys", -265, () => { rebinding.ResetBindings(); game?.ReloadBindings(); ShowSettings(settingsBack); }, -250, 210);
            Action("Fullscreen", -265, ToggleFullscreen, 0, 210);
            Action("Back", -265, BackFromSettings, 250, 210);
        }

        private static void ToggleFullscreen()
        {
            if (Screen.fullScreen)
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight,
                    FullScreenMode.FullScreenWindow);
        }

        private string BindingLabel(int player, string name, string part)
        {
            var copy = Instantiate(content.Input);
            string json = PlayerPrefs.GetString(InputRebindingManager.PreferenceKey(player), "");
            if (json.Length > 0) copy.LoadBindingOverridesFromJson(json);
            var action = copy.FindAction("Player" + (player + 1) + "/" + name);
            string result = "?";
            for (int i = 0; i < action.bindings.Count; i++)
                if (action.bindings[i].groups.Contains("KeyboardP" + (player + 1)) && !action.bindings[i].isComposite && (part.Length == 0 || action.bindings[i].name == part))
                { result = action.GetBindingDisplayString(i); break; }
            Destroy(copy);
            return result;
        }

        private void Rebind(int player, string action, string part)
        {
            if (IsRebinding) return;
            navigationSuppressed = true;
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            notice.text = "PLAYER " + (player + 1) + ": press a key… Escape cancels.";
            rebinding.Begin(content.Input, player, action, part, message =>
            {
                InputSuppressedUntil = Time.unscaledTime + 0.3f;
                game?.ReloadBindings();
                ShowSettings(settingsBack);
                notice.text = message;
                if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            });
        }

        private void BackFromSettings()
        {
            if (IsRebinding) { rebinding.Cancel(); return; }
            PlayerPrefs.Save();
            if (settingsBack == "Pause") ShowPause(); else ShowMainMenu();
        }

        private void DevicesChanged() { if (screen == "Setup") ShowSetup(); }
        private void Navigate(string scene)
        {
            if (navigating || IsRebinding) return;
            navigating = true;
            Time.timeScale = 1;
            SceneManager.LoadSceneAsync(scene);
        }

        private void Update()
        {
            if (IsRebinding || Time.unscaledTime < InputSuppressedUntil) return;
            if (navigationSuppressed)
            {
                navigationSuppressed = false;
                if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = screen != "HUD";
            }
            if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame && screen != "HUD" && EventSystem.current != null && EventSystem.current.sendNavigationEvents)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null && selected.TryGetComponent<Button>(out var button) && button.interactable) button.onClick.Invoke();
            }
            if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.xKey.wasPressedThisFrame) && game == null)
            {
                if (screen == "Settings") BackFromSettings();
                else if (screen == "MapSelection") ShowMatchOptions();
                else if (screen == "ModeGuide") ShowModes();
                else if (screen == "Setup") Navigate(SceneCatalog.MainMenu);
                else if (screen != "MainMenu") ShowMainMenu();
            }
            if (game == null || screen != "HUD") return;
            if ((Application.isEditor || Debug.isDebugBuild) && Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
            {
                debugVisible = !debugVisible;
                if (debug == null)
                {
                    debugPanel = widgets.Panel("Debug panel", new Vector2(-390, -170), new Vector2(430, 200), new Color(0, 0, 0, 0.8f)).gameObject;
                    debug = widgets.Label("", new Vector2(-390, -170), new Vector2(420, 190), 16, UIWidgets.Teal);
                }
                debugPanel.SetActive(debugVisible);
                debug.gameObject.SetActive(debugVisible);
            }
            if (Time.unscaledTime < nextHudRefresh) return;
            nextHudRefresh = Time.unscaledTime + 0.1f;
            timer.text = game.Timer.Display;
            pauseButton.interactable = game.States.State == RoundState.Playing;
            angle.text = "TILT  " + game.Plank.Angle.ToString("+0.0;-0.0;0.0") + "°";
            blueStatus.text = Status(0);
            greenStatus.text = Status(1);
            UpdateVitals(0, blueVitals);
            UpdateVitals(1, greenVitals);
            string hazard = game.Dynamic.HazardNotice;
            var mapHazard = game.Dynamic.MapHazards;
            bool danger = game.States.State == RoundState.Playing && (game.Dynamic.DropWarning || game.Dynamic.GustWarning || game.Dynamic.GustActive || mapHazard.Warning || mapHazard.PulseActive);
            hazardBanner.SetActive(danger);
            if (danger)
            {
                hazardAlert.text = game.Dynamic.DropWarning ? "WATCH ABOVE! / FALLING HAZARD" : game.Dynamic.GustActive ? "STRONG GUST / HOLD YOUR GROUND" : hazard;
                hazardAlert.color = mapHazard.PulseActive ? new Color(1, 0.68f, 0.4f) : new Color(1, 0.87f, 0.38f);
            }
            challenge.text = SessionSettings.Mode == GameMode.Classic ? "ROUND " + game.CurrentRound + (SessionSettings.ClassicRounds == 0 ? " / ENDLESS" : " / " + SessionSettings.ClassicRounds)
                + "  /  CLEAR IN " + SessionSettings.FormatTime(Mathf.Ceil(game.RoundRemaining)) + "\n" + hazard
                : "ROUND " + game.CurrentRound + "  /  BLUE " + game.RoundWins[0] + " - " + game.RoundWins[1] + " GREEN  /  FIRST TO " + SessionSettings.WinsRequired + "\n" + hazard;
            countdown.text = game.States.State == RoundState.Countdown ? "ROUND " + game.CurrentRound + " / GET READY " + game.Countdown : game.AnnouncementVisible ? game.Announcement : "";
            if (debug != null)
            {
                debug.text = !debugVisible ? "" : "PLANK " + game.Plank.Angle.ToString("F2") + "°  ω " + game.Plank.Body.angularVelocity.ToString("F1") + "\nJOINT " + game.Plank.JointIntact + "  DRIFT " + game.Plank.Body.position.magnitude.ToString("F4")
                    + "\nP1 " + game.Players[0].Body.linearVelocity.ToString("F1") + "  " + game.Players[0].State.State + " G:" + game.Players[0].Ground.IsGrounded
                    + "\nP2 " + game.Players[1].Body.linearVelocity.ToString("F1") + "  " + game.Players[1].State.State + " G:" + game.Players[1].Ground.IsGrounded
                    + "\nDEVICES " + game.Players[0].Input.PairedDeviceId + " / " + game.Players[1].Input.PairedDeviceId;
            }
        }

        private string Status(int player)
        {
            var rig = game.Players[player];
            return rig.State.IsHurt ? "HURT" : !rig.Ground.IsGrounded ? "AIRBORNE" : (rig.Ground.OnPlank ? "ON PLANK" : "ON SURFACE") + "   JUMP: " + rig.Input.JumpDisplay;
        }
        private void UpdateVitals(int index, Text label)
        {
            var player = game.Players[index];
            label.text = "LIVES " + player.Health.Lives + " / 3   BUBBLE " + Mathf.RoundToInt(player.Health.Fraction * 100) + "%";
            for (int i = 0; i < 3; i++) hearts[index][i].fillAmount = player.Health.Lives > i ? 1 : 0;
        }
        private void OnDestroy() { if (pairing != null) pairing.DevicesChanged -= DevicesChanged; }
    }
}
