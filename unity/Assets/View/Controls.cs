using System;
using System.Globalization;
using Earthflow.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Earthflow.View
{
    /// <summary>The buttons, the time slider and the text on the screen. Everything also works from the keyboard.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Controls : MonoBehaviour
    {
        const float KeyHours = 3, TextSeconds = 0.5f;

        public GlobeView Globe;
        public GlobeRig Rig;
        public WindView Wind;
        public SunView Sun;
        public SpeedCheck Speed;
        public WindCheck WindCheck;
        public AirCheck AirCheck;
        public ProbeCheck ProbeCheck;
        public Tour Tour;

        /// <summary>True while a button, switch or slider is selected. Arrow keys and space then belong to it.</summary>
        public bool HasFocus => screen?.focusController?.focusedElement != null;
        public Camera Camera { get; private set; }

        PanelSettings settings;
        VisualElement screen;
        Label status, credit, date, legend, report;
        Button pause;
        Slider time;
        RadioButtonGroup heights;
        Toggle wind, sunlight, glow;
        VisualElement scale, bar, about, nowhere;
        Probe probe;
        TourCard tourCard;
        VisualElement help;
        float smoothedFrame = 1 / 60f, nextText;
        bool announced;

        void Start()
        {
            var document = GetComponent<UIDocument>();
            settings = document.panelSettings;
            Camera = Rig.GetComponent<Camera>();
            document.rootVisualElement.pickingMode = PickingMode.Ignore;
            document.rootVisualElement.styleSheets.Add(Resources.Load<StyleSheet>("Controls"));
            screen = Box(document.rootVisualElement, "screen", false);

            VisualElement top = Box(screen, "top", false);
            nowhere = Box(top, "nowhere", false);
            nowhere.focusable = true;
            nowhere.tabIndex = -1;
            about = Box(top, "card");
            about.AddToClassList("about");
            Text(about, "Earthflow", "title");
            help = Box(about, "help", false);
            Text(help, "Drag to turn, scroll to zoom, and click the globe to read the wind there.", "quiet");
            Text(help, "Keys: arrows turn, + and - zoom, comma and period change the time, P reads the wind in the middle.", "quiet");
            status = Text(help, "", "quiet");
            help.Add(new Button(() => Tour.Go(0)) { text = "Start the jet stream tour (T)" });
            tourCard = new TourCard(about, Tour);
            credit = Text(about, "Pictures: NASA GIBS, Blue Marble. Wind: NOAA Global Forecast System, simplified.", "quiet");
            report = Text(about, "", "report");
            probe = new Probe(top, screen, this);
            Tour.Arrived += place => probe.Show(place);

            bar = Box(screen, "card");
            bar.AddToClassList("bar");
            VisualElement first = Box(bar, "row");
            pause = new Button(() => Wind.Paused = !Wind.Paused) { text = "Pause" };
            pause.AddToClassList("pause");
            first.Add(pause);
            date = Text(first, "Loading the wind", "date");
            time = new Slider(0, 1) { pageSize = 0 }; // 0 jumps to where the mouse clicks.
            time.AddToClassList("time");
            time.RegisterValueChangedCallback(change => Wind.GoTo(change.newValue));
            time.RegisterCallback<PointerDownEvent>(_ => Wind.Scrubbing = true, TrickleDown.TrickleDown);
            time.RegisterCallback<PointerUpEvent>(_ => EndScrub(), TrickleDown.TrickleDown);
            time.RegisterCallback<PointerCaptureOutEvent>(_ => EndScrub(), TrickleDown.TrickleDown);
            time.SetEnabled(false);
            first.Add(time);

            VisualElement second = Box(bar, "row");
            VisualElement height = Box(second, "group");
            Text(height, "Height", "heading");
            heights = new RadioButtonGroup();
            heights.RegisterValueChangedCallback(change => Wind.Show(change.newValue));
            height.Add(heights);
            VisualElement layers = Box(second, "group");
            Text(layers, "Show", "heading");
            wind = Switch(layers, "Wind (H)", on => Wind.Hidden = !on);
            sunlight = Switch(layers, "Sunlight (L)", on => Sun.Sunlight = on);
            glow = Switch(layers, "Air (G)", on => Sun.Glow = on);
            VisualElement colors = Box(second, "legend");
            legend = Text(colors, "", "quiet");
            scale = Box(colors, "scale");

            // After a click the arrow keys should turn the globe again. Only Tab selects a control for the keyboard.
            screen.RegisterCallback<PointerUpEvent>(_ => screen.schedule.Execute(LetGo), TrickleDown.TrickleDown);
            screen.panel.visualTree.RegisterCallback<NavigationMoveEvent>(KeepArrows, TrickleDown.TrickleDown);
            Rig.Clicked += probe.Place;
        }

        /// <summary>Whether a card or button is at this place on the screen.</summary>
        public bool Covers(Vector3 mouse) =>
            screen?.panel != null && screen.panel.Pick(RuntimePanelUtils.ScreenToPanel(screen.panel,
                new Vector2(mouse.x, Screen.height - mouse.y))) != null;

        /// <summary>The place on the globe at a point on the screen, or null.</summary>
        public Vec3? Under(Vector3 mouse)
        {
            Vector3 look = Camera.ScreenPointToRay(mouse).direction;
            return Sphere.Hit(Rig.Orbit.Eye, new Vec3(look.x, look.y, look.z));
        }

        void EndScrub()
        {
            Wind.Scrubbing = false;
            screen.schedule.Execute(LetGo);
        }

        // The height buttons share their focus with their group, which ignores Blur. Moving the focus first always works.
        void LetGo()
        {
            if (!HasFocus)
                return;
            nowhere.Focus();
            nowhere.Blur();
        }

        // Without this, the first arrow key would select a button instead of turning the globe.
        void KeepArrows(NavigationMoveEvent move)
        {
            if (HasFocus || !(move.direction is NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Right
                or NavigationMoveEvent.Direction.Up or NavigationMoveEvent.Direction.Down))
                return;
            move.StopPropagation();
            screen.focusController.IgnoreEvent(move);
        }

        void Update()
        {
            // The browser reports 96 dots per inch times its zoom, so the text is as large as on any other page.
            settings.scale = Screen.dpi > 0 ? Mathf.Max(1, Screen.dpi / 96) : 1;
            smoothedFrame = Mathf.Lerp(smoothedFrame, Time.unscaledDeltaTime, 0.05f);
            if (Wind.Maps.Manifest != null && !time.enabledSelf && Wind.Clock != null)
                FillIn();
            if (time.enabledSelf)
                ReadKeys();
            Show();
            // The browser check waits for this line.
            if (!announced && Globe.Remaining == 0 && Globe.Drawn > 0 && Wind.Running)
            {
                announced = true;
                Debug.Log($"Earthflow ready: {Globe.Drawn} tiles");
            }
        }

        void LateUpdate() => probe.Follow();

        void FillIn()
        {
            time.highValue = (float)((Wind.Clock.Maps - 1) * Wind.Clock.HoursPerMap);
            time.SetEnabled(true);
            WindManifest.Level[] levels = Wind.Maps.Manifest.levels;
            var names = new string[levels.Length];
            for (int i = 0; i < names.Length; i++)
                names[i] = $"{levels[i].height} ({i + 1})";
            heights.choices = names;
        }

        void ReadKeys()
        {
            for (int i = 0; i < Wind.Maps.Manifest.levels.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    Wind.Show(i);
            if (Input.GetKeyDown(KeyCode.Space) && !HasFocus)
                Wind.Paused = !Wind.Paused;
            if (Input.GetKeyDown(KeyCode.Comma))
                Wind.GoTo(Wind.Clock.Hours - KeyHours);
            if (Input.GetKeyDown(KeyCode.Period))
                Wind.GoTo(Wind.Clock.Hours + KeyHours);
            if (Input.GetKeyDown(KeyCode.H))
                Wind.Hidden = !Wind.Hidden;
            if (Input.GetKeyDown(KeyCode.L))
                Sun.Sunlight = !Sun.Sunlight;
            if (Input.GetKeyDown(KeyCode.G))
                Sun.Glow = !Sun.Glow;
            if (Input.GetKeyDown(KeyCode.P))
                probe.Place(new Vector3(Screen.width / 2f, Screen.height / 2f));
            if (Input.GetKeyDown(KeyCode.T))
                Tour.Go(0);
            if (Input.GetKeyDown(KeyCode.N) && Tour.Running)
                Tour.Next();
            if (Input.GetKeyDown(KeyCode.B) && Tour.Running)
                Tour.Back();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (HasFocus)
                    LetGo();
                else if (Tour.Running)
                    Tour.Leave();
                else
                    probe.Close();
            }
        }

        // The controls always show the real state, whether a key or a button changed it.
        void Show()
        {
            string check = Speed.Report ?? WindCheck.Report ?? AirCheck.Report ?? ProbeCheck.Report;
            Display(report, check != null);
            Display(help, check == null && !Tour.Running);
            tourCard.Show(check == null);
            Display(credit, check == null);
            Display(bar, check == null || Speed.WithButtons);
            about.EnableInClassList("about", check == null);
            if (check != null)
            {
                Set(report, check);
                if (!Speed.WithButtons)
                    return;
            }
            Set(pause, Wind.Paused ? "Play" : "Pause");
            wind.SetValueWithoutNotify(!Wind.Hidden);
            sunlight.SetValueWithoutNotify(Sun.Sunlight);
            glow.SetValueWithoutNotify(Sun.Glow);
            glow.SetEnabled(Sun.Sunlight);
            if (time.enabledSelf)
            {
                time.SetValueWithoutNotify((float)Wind.Clock.Hours);
                heights.SetValueWithoutNotify(Wind.Level);
                // In steps of ten minutes, because a new text every frame costs time and cannot be read.
                DateTime now = Wind.Clock.Now;
                Set(date, now.AddMinutes(-now.Minute % 10).ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture) + " UTC");
                float range = Wind.Maps.Manifest.levels[Wind.Level].range;
                Set(legend, $"0 to {range:0} m/s ({range * 2.23694f:0} mph) or more");
                if (Wind.ColorScale != null && scale.style.backgroundImage.value.texture == null)
                    scale.style.backgroundImage = Wind.ColorScale;
            }
            if (Time.unscaledTime < nextText)
                return;
            nextText = Time.unscaledTime + TextSeconds;
            Set(status, Status());
            probe.Read();
        }

        string Status()
        {
            Orbit orbit = Rig.Orbit;
            string text = $"{orbit.Altitude * Sphere.RadiusKm:N0} km up. {1 / smoothedFrame:0} fps";
            if (Globe.ServiceDown)
                text += "\nNASA's picture service is not answering. Showing the built-in picture.";
            else if (Globe.Remaining > 0)
                text += $"\nLoading {Globe.Remaining} pictures";
            if (Wind.Maps.Trouble)
                text += "\nThe wind maps are not loading. Trying again.";
            else if (!Wind.Ready)
                text += "\nLoading the wind";
            return text;
        }

        // Laying out text is slow, so only do it when the text is new.
        internal static void Set(TextElement label, string text)
        {
            if (label.text != text)
                label.text = text;
        }

        internal static void Display(VisualElement element, bool shown) =>
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        internal static VisualElement Box(VisualElement parent, string style, bool blocksClicks = true)
        {
            var box = new VisualElement { pickingMode = blocksClicks ? PickingMode.Position : PickingMode.Ignore };
            box.AddToClassList(style);
            parent.Add(box);
            return box;
        }

        internal static Label Text(VisualElement parent, string text, string style)
        {
            var label = new Label(text);
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }

        static Toggle Switch(VisualElement parent, string text, System.Action<bool> change)
        {
            var toggle = new Toggle { text = text, value = true };
            toggle.RegisterValueChangedCallback(e => change(e.newValue));
            parent.Add(toggle);
            return toggle;
        }
    }
}
