// SKDock - a light glass dock and notch for Windows 10/11.
// One file, no dependencies. Build with Build.bat (uses the C# compiler included in Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("SKDock")]
[assembly: AssemblyDescription("Glass dock and notch for Windows")]
[assembly: AssemblyVersion("8.9.0.0")]

namespace SKDock
{
    // ---------------------------------------------------------------- Program
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--restore")
            {
                Settings.Load();
                if (Settings.NightOn) NightLight.Reset();
                if (args.Length > 1) try { Agents.Leave(); } catch { }
                if (args.Length > 1) try { StartLook.Undo(); } catch { }      // only when SKDock is being removed
                Taskbar.Show();
                return;
            }
            if (args.Length > 1 && args[0] == "--agent") { try { Agents.Tell(args); } catch { } return; }        // started for a moment by Claude Code and others
            bool first;
            using (Mutex m = new Mutex(true, "SKDock.SingleInstance", out first))
            {
                if (!first) return;
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Log(e.ExceptionObject as Exception);
                    Taskbar.Show();
                };
                AppDomain.CurrentDomain.ProcessExit += delegate { Taskbar.Show(); };
                Settings.Load();
                try { Native.RegisterApplicationRestart(null, 0); } catch { }   // Windows starts the dock again if it ever crashes
                Application.Run(new App());
                Taskbar.Show();
                GC.KeepAlive(m);
            }
        }

        public static void Note(string t)
        {
            try { File.AppendAllText(Path.Combine(Settings.Dir, "errors.txt"), DateTime.Now + "  " + t + "\r\n\r\n"); } catch { }
        }

        public static void Log(Exception e)
        {
            try
            {
                string f = Path.Combine(Settings.Dir, "errors.txt");
                if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now + "  " + e + "\r\n\r\n");
            }
            catch { }
        }
    }

    // ---------------------------------------------------------------- Settings
    static class Settings
    {
        public static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SKDock");
        static string FileName { get { return Path.Combine(Dir, "settings.txt"); } }

        public static string Theme = "Midnight";
        public static int IconSize = 46;
        public static int Spacing = 20, Zoom = 55, Corners = 40, Margin = 8, Blur = 14, Align = 1, HideMode = 1, Marker = 0;
        public static int Tint = -1, Accent = -1, Glass = -1;   // -1 means "as the theme has it"
        public static int NotchWidth = 214, FocusMinutes = 25, ClockStyle = 0;
        public static int Edge = 0, HoverStyle = 0, TileLayout = 0, TileGap = 8, WallMinutes = 0, SearchWith = 0;
        public static bool Previews = true, Sparks = true, Wheel = true, Popups = true, Shortcuts = true, AutoTile = false, WindowEdge = false;
        public static int DockPos = 500, Speed = 100, SetupVersion = 0;   // DockPos: thousandths along the edge
        public static int Spread = 24, Spring = 45;            // tenths of an icon; bounciness
        public static int DeskStyle = 4, DeskSide = 1, WidgetStyle = 1, WidgetSide = 0, DockWidth = 0;
        public static bool Badges = true, DeskLock = false, GlassBehind = true;
        public static string DeskWidgets = "clock,music", DeskLayout = "";
        public static int DeskInk = 0, DeskInkOwn = 0xFFFFFF, DeskSolid = 0, GraphStyle = 0;
        public static int DeskSeconds = 1, DeskDateStyle = 0, DeskDatePlace = 0;   // seconds: off, small, full; place: by style, above, below
        public static string DeskFont = ""; public static bool DeskFontAll = true;
        public static string WeatherCity = "", WeatherSpot = ""; public static bool WeatherF = false, DockLyrics = true, LyricsOn = true, NotchHello = true, ScreenTimeOn = true, NotchSlim = true, NeonState = true, NeonBlink = true; public static int NeonNews = 0xFFBE28;
        public static int WaterDay = 0, WaterMl = 0, WaterGoal = 2000, WaterCup = 250, LyricsShift = 0, NotchMusic = 1, StartStyle = 2, StartTab = 2;
        public static string Picked = "";
        public static string HelloAll = "", HelloMorning = "", HelloAfternoon = "", HelloEvening = "", HelloNight = "";   // empty: the usual greeting
        public static bool DeskMusic = true, DeskMusicIdle = false, DeskHello = true, DeskDate = true;
        public static bool DockDrag = false, DockFloat = false;
        public static string WallFolder = "", LiveFile = ""; public static bool DockOn = true; public static bool BarGone { get { return HideTaskbar && DockOn; } }      // without the dock, Windows' taskbar is always there
        public static string NoteRules = ""; public static int NoteDefault = 0;      // per app: 0 show, 1 only the name, 2 off
        public static bool NoteTop = true, NoteText = true, NoteFull = false; public static int NoteSecs = 6; public static bool TodoShown = false; public static string NotchName = "SK"; public static bool NotchHi = true, NotchWords = true;      // lyrics on the thin strip
        public static int NotchLook = 1, NotchTab = 0; public static bool NotchPeek = true, NotchKeep = false;      // the opened notch: 0 tall, 1 wide
        public static int LiveKind = 0, LiveMuch = 50, LiveWhen = 0, LiveFrom = 18, LiveTo = 23; public static bool LiveSaves = false;      // live wallpaper: 0 off, 1 video, 2 snow, 3 rain, 4 fireflies, 5 stars
        public static int NotchX = 500, NotchY = 0;             // thousandths of the screen; 0 down = joined to the top edge
        public static bool NotchLock = false, NotchSwitches = true, NotchIcons = true;
        public static int Glow = 60, DeskPlace = 0, DeskSize = 100;
        public static bool AutoAccent = false, MusicBars = true, DeskClock = true;
        public static bool Labels = true, OpenApps = true, StartButton = true, BinButton = true, BellButton = true, TrayButton = true, Hours24 = false; public static string BellSeen = "", StartBefore = ""; public static string StartIcon = "", OldLook = "", GitName = "", IsleOrder = ""; public static bool PhoneOn = true, PhoneAuto = false, NightOn = false, SysButton = true, BellWindows = true; public static int NightWarm = 60, StartGlyph = 0; public static int StartColour = 0; public static int Black = 1;       // 0 glass, 1 black notch and panels, 2 black everywhere
        public static bool Notch = true, GlassNotch = true, NotchSong = true, NotchTuck = true, RamSaver = false, HideTaskbar = true;
        public static string Widgets = "clock,meter,net";
        public static int TaskbarState = -1;          // Windows' own setting, kept so it can be put back
        public static List<string> Pins = new List<string>();

        public static void Load()
        {
            Directory.CreateDirectory(Dir);
            string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Kaanch");   // this app's first name
            try
            {
                if (!File.Exists(FileName) && File.Exists(Path.Combine(old, "settings.txt")))
                {
                    File.Copy(Path.Combine(old, "settings.txt"), FileName);
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                        if (k.GetValue("Kaanch") != null) { k.DeleteValue("Kaanch", false); RunAtLogin = true; }
                }
            }
            catch (Exception e) { Program.Log(e); }
            if (!File.Exists(FileName)) { SetupVersion = 70; StartColour = -1; WideBar(); Islands(); DeskWidgets = "clock,music,weather"; Pins = Shell.ImportTaskbarPins(); Save(); return; }
            bool placed = false;
            foreach (string line in File.ReadAllLines(FileName))
            {
                int i = line.IndexOf('=');
                if (i < 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i + 1);
                int n;
                if (k == "dockpos") placed = true;
                if (k == "pin") { if (v.Length > 0) Pins.Add(v); continue; }
                if (k == "size") k = "iconsize";                // names used by older versions
                if (k == "smarthide") { HideMode = v == "1" ? 1 : 0; continue; }
                if (k == "magnify") { if (v == "0") Zoom = 0; continue; }
                foreach (FieldInfo f in Fields())
                {
                    if (f.Name.ToLowerInvariant() != k) continue;
                    if (f.FieldType == typeof(string)) f.SetValue(null, v);
                    else if (f.FieldType == typeof(bool)) f.SetValue(null, v == "1");
                    else if (int.TryParse(v, out n)) f.SetValue(null, n);
                }
            }
            if (!placed) DockPos = Align * 500;
            if (SetupVersion < 32) { SetupVersion = 32; HideTaskbar = true; Save(); }   // from 3.2 the dock takes the taskbar's place
            if (SetupVersion < 35) { SetupVersion = 35; WideBar(); Save(); }
            if (SetupVersion < 40)
            {
                SetupVersion = 40; GlassNotch = true;
                if (!DeskClock) DeskWidgets = "music"; if (!DeskMusic) DeskWidgets = DeskClock ? "clock" : "";
                Save();
            }
            if (SetupVersion < 50)
            {
                SetupVersion = 50; if (DeskStyle == 4) DeskStyle = 5; if (NotchWidth == 190) NotchWidth = 214;
                if (Widgets == "clock,battery,colors,meter") Widgets = "clock,battery,music,water,colors";
                if (!("," + DeskWidgets + ",").Contains(",weather,")) DeskWidgets = (DeskWidgets + ",weather").Trim(',');
                Save();
            }
            if (SetupVersion < 55) { bool from54 = SetupVersion == 54; SetupVersion = from54 ? 55 : SetupVersion; StartColour = -1; if (from54) Save(); }
            if (SetupVersion < 54) { SetupVersion = 55; StartStyle = 2; Black = 1; Save(); }
            if (SetupVersion < 70) { SetupVersion = 70; Islands(); Save(); }          // from 7.0: glass pills; Settings, Dock, Layout brings the old look back
            Clamp(ref NoteSecs, 3, 20); Clamp(ref NoteDefault, 0, 2);
            if (!TodoShown) { TodoShown = true; if (!("," + DeskWidgets + ",").Contains(",todo,")) DeskWidgets = (DeskWidgets == "" ? "" : DeskWidgets + ",") + "todo"; }      // new in 8.2: shown once by itself
            Clamp(ref WaterMl, 0, 20000); Clamp(ref LyricsShift, -100, 100); Clamp(ref WaterGoal, 500, 6000); Clamp(ref WaterCup, 50, 1000); Clamp(ref NotchMusic, 0, 1); Clamp(ref StartStyle, 0, 2); Clamp(ref Black, 0, 2); Clamp(ref NightWarm, 10, 100); Clamp(ref StartTab, 0, 3);
            Clamp(ref DeskSeconds, 0, 2); Clamp(ref DeskDateStyle, 0, 8); Clamp(ref DeskDatePlace, 0, 2); Clamp(ref DeskInk, 0, 3); Clamp(ref DeskSolid, 0, 100); Clamp(ref GraphStyle, 0, 3);
            Clamp(ref DockPos, 0, 1000); Clamp(ref Speed, 30, 250); Clamp(ref Spread, 10, 45); Clamp(ref Spring, 0, 100); Clamp(ref DeskStyle, 0, 5); Clamp(ref WidgetStyle, 0, 2); Clamp(ref WidgetSide, 0, 1); Clamp(ref DockWidth, 0, 1); Clamp(ref DeskSide, 0, 2);
            Clamp(ref IconSize, 28, 72); Clamp(ref Spacing, 5, 50); Clamp(ref Zoom, 0, 100); Clamp(ref Corners, 0, 70);
            Clamp(ref Margin, 0, 40); Clamp(ref Blur, 4, 40); Clamp(ref Align, 0, 2); Clamp(ref HideMode, 0, 2); Clamp(ref Marker, 0, 2);
            Clamp(ref LiveKind, 0, 5); Clamp(ref NotchLook, 0, 1); Clamp(ref NotchTab, 0, 8); Clamp(ref LiveMuch, 10, 100); Clamp(ref LiveWhen, 0, 2); Clamp(ref LiveFrom, 0, 23); Clamp(ref LiveTo, 0, 23); Clamp(ref Glass, -1, 95); Clamp(ref NotchWidth, 160, 340); Clamp(ref FocusMinutes, 1, 600); Clamp(ref ClockStyle, 0, 1); Clamp(ref Glow, 0, 100); Clamp(ref DeskPlace, 0, 2); Clamp(ref Edge, 0, 3); Clamp(ref NotchX, 0, 1000); Clamp(ref NotchY, 0, 1000); Clamp(ref HoverStyle, 0, 7); Clamp(ref TileLayout, 0, 3); Clamp(ref TileGap, 0, 40); Clamp(ref WallMinutes, 0, 120); Clamp(ref SearchWith, 0, 2); Clamp(ref DeskSize, 50, 160);
        }

        static void Clamp(ref int v, int lo, int hi) { v = Math.Max(lo, Math.Min(hi, v)); }

        // Every plain setting above is saved under its own name.
        static List<FieldInfo> Fields()
        {
            List<FieldInfo> r = new List<FieldInfo>();
            foreach (FieldInfo f in typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (!f.IsInitOnly && !f.IsLiteral && (f.FieldType == typeof(int) || f.FieldType == typeof(bool) || f.FieldType == typeof(string))) r.Add(f);
            return r;
        }

        static readonly object saving = new object();
        public static void Save() { lock (saving) Save2(); }
        static void Save2()
        {
            List<string> o = new List<string>();
            foreach (FieldInfo f in Fields())
            {
                object v = f.GetValue(null);
                o.Add(f.Name.ToLowerInvariant() + "=" + (v is bool ? ((bool)v ? "1" : "0") : v.ToString()));
            }
            foreach (string p in Pins) o.Add("pin=" + p);
            try { File.WriteAllLines(FileName, o.ToArray()); } catch (Exception e) { Program.Log(e); }
        }

        // Separate glass pills. The look it replaces is kept, so it can come back.
        public static bool Isle { get { return WidgetStyle == 2; } }
        const string LookParts = ",theme,iconsize,spacing,corners,margin,blur,marker,tint,accent,glass,widgetstyle,widgetside,widgets,autoaccent,glow,black,glassnotch,notchy,notchmusic,dockwidth,notchwidth,sysbutton,startcolour,";
        public static void Islands()
        {
            if (!Isle)
            {
                List<string> o = new List<string>(); foreach (FieldInfo f in Fields()) if (LookParts.Contains("," + f.Name.ToLowerInvariant() + ",") && f.Name != "StartColour") { object v = f.GetValue(null); o.Add(f.Name + ":" + (v is bool ? ((bool)v ? "1" : "0") : v.ToString())); }
                OldLook = string.Join(";", o.ToArray());
            }
            bool net = Has("net") || Widgets == "", disk = Has("disk"), water = Has("water") && WaterDay > 0;
            WidgetStyle = 2; WidgetSide = 0; Widgets = "github,meter," + (net ? "net," : "") + (disk ? "disk," : "") + "weather,clock,music" + (water ? ",water" : ""); Theme = "Smoke"; Tint = Accent = Glass = -1; AutoAccent = true; SysButton = true;
            Black = 0; GlassNotch = true; if (NotchY == 0) NotchY = 8; NotchMusic = 0; NotchWidth = Math.Max(NotchWidth, 200); Marker = 1; Glow = 0; Blur = 22; IconSize = Math.Min(IconSize, 36); Spacing = 20; Margin = 8; DockWidth = 0;
        }
        public static void Before()
        {
            foreach (string t in OldLook.Split(';'))
            {
                int i = t.IndexOf(':'), n; if (i < 0) continue; string v = t.Substring(i + 1);
                foreach (FieldInfo f in Fields()) if (f.Name == t.Substring(0, i)) { if (f.FieldType == typeof(string)) f.SetValue(null, v); else if (f.FieldType == typeof(bool)) f.SetValue(null, v == "1"); else if (int.TryParse(v, out n)) f.SetValue(null, n); }
            }
            OldLook = "";
        }

        // The two ready-made layouts.
        public static void WideBar()
        {
            WidgetStyle = 1; WidgetSide = 0; Widgets = "clock,battery,music,water,colors"; Theme = "Clear"; Tint = Accent = Glass = -1; AutoAccent = false;
            Edge = 0; DockPos = 500; Corners = 42; Glow = 12; Blur = 8; Marker = 0; DeskStyle = 5; IconSize = Math.Max(IconSize, 52); BinButton = StartButton = true;
        }
        public static void Classic()
        {
            WidgetStyle = 0; WidgetSide = 1; Widgets = "clock,meter,net"; Theme = "Neon"; Tint = Accent = Glass = -1;
            Corners = 40; Glow = 60; Blur = 14; DeskStyle = 0; DockWidth = 0;
        }

        public static void ResetLook()
        {
                        Edge = HoverStyle = NotchY = 0; DockPos = 500; Speed = 100; Spread = 24; Spring = 45; DockFloat = false; DeskLayout = ""; DeskInk = DeskSolid = GraphStyle = 0; DeskStyle = 0; DeskSide = 1; DeskMusic = DeskHello = DeskDate = true; NotchX = 500; NotchSwitches = NotchIcons = true; Previews = Sparks = Wheel = Popups = true;
            AutoAccent = false; MusicBars = DeskClock = true; Glow = 60; DeskPlace = 0; DeskSize = 100; Theme = "Midnight"; Tint = Accent = Glass = -1; IconSize = 46; Spacing = 20; Zoom = 55; Corners = 40; Margin = 8; Blur = 14;
            Align = 1; HideMode = 1; Marker = 0; NotchWidth = 214; ClockStyle = 0; NotchMusic = 1; StartStyle = 2; Black = 1; DeskSeconds = 1; DeskDateStyle = DeskDatePlace = 0; DeskFont = ""; DeskFontAll = true;
            Labels = OpenApps = StartButton = BinButton = BellButton = TrayButton = Notch = GlassNotch = NotchSong = NotchTuck = true;
        }

        public static bool Has(string w) { return ("," + Widgets + ",").Contains("," + w + ","); }
        public static void Toggle(string w)
        {
            List<string> l = new List<string>(Widgets.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            if (!l.Remove(w)) l.Add(w);
            Widgets = string.Join(",", l.ToArray());
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool RunAtLogin
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("SKDock") != null;
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue("SKDock", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("SKDock", false);
                }
            }
        }
    }

    // ---------------------------------------------------------------- Themes
    class Theme
    {
        public string Name; public Color Tint, Text, Accent; public int Rim;
        Theme(string n, Color tint, Color text, Color accent, int rim) { Name = n; Tint = tint; Text = text; Accent = accent; Rim = rim; }

        public static readonly Theme[] All = new Theme[] {
            new Theme("Midnight", Color.FromArgb(165, 16, 20, 34), Color.White, Color.FromArgb(122, 162, 255), 90),
            new Theme("Frost", Color.FromArgb(140, 246, 249, 255), Color.FromArgb(24, 30, 44), Color.FromArgb(38, 104, 226), 210),
            new Theme("Monsoon", Color.FromArgb(160, 8, 52, 58), Color.White, Color.FromArgb(92, 224, 196), 90),
            new Theme("Marigold", Color.FromArgb(165, 66, 28, 12), Color.White, Color.FromArgb(255, 180, 70), 100),
            new Theme("Neon", Color.FromArgb(178, 22, 6, 44), Color.White, Color.FromArgb(255, 72, 214), 110),
            new Theme("Cherry", Color.FromArgb(135, 255, 226, 236), Color.FromArgb(70, 16, 40), Color.FromArgb(232, 58, 120), 210),
            new Theme("Volt", Color.FromArgb(190, 8, 12, 10), Color.White, Color.FromArgb(178, 255, 62), 90),
            new Theme("OLED black", Color.FromArgb(255, 0, 0, 0), Color.White, Color.FromArgb(158, 128, 255), 70),
            new Theme("Smoke", Color.FromArgb(158, 13, 14, 22), Color.White, Color.FromArgb(138, 124, 255), 62),
            new Theme("Clear", Color.FromArgb(46, 20, 24, 34), Color.White, Color.FromArgb(150, 200, 255), 130)
        };
        public static Color Mix(Color a, Color b, float k)
        {
            return Color.FromArgb((int)(a.A + (b.A - a.A) * k), (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        }
        // A partner colour a third of the way round the wheel, for gradients.
        public static Color Second(Color c) { return Hsv(c.GetHue() + 75, 0.72f, 1f); }
        public static Color Hsv(float h, float sat, float v)
        {
            h = (h % 360 + 360) % 360 / 60;
            int i = (int)h; float f = h - i, p = v * (1 - sat), q = v * (1 - sat * f), t = v * (1 - sat * (1 - f));
            float[,] m = { { v, t, p }, { q, v, p }, { p, v, t }, { p, q, v }, { t, p, v }, { v, p, q } };
            return Color.FromArgb((int)(m[i, 0] * 255), (int)(m[i, 1] * 255), (int)(m[i, 2] * 255));
        }

        static Theme now;
        public static void Changed() { now = null; }
        public static Theme Current
        {
            get
            {
                if (now != null) return now;
                Theme b = All[0];
                foreach (Theme t in All) if (t.Name == Settings.Theme) b = t;
                Color tint = b.Tint, text = b.Text, acc = b.Accent; int rim = b.Rim, a = tint.A;
                if (Settings.Tint >= 0)
                {
                    tint = Color.FromArgb(Settings.Tint | unchecked((int)0xFF000000));
                    bool light = tint.R * 0.3f + tint.G * 0.59f + tint.B * 0.11f > 150;
                    text = light ? Color.FromArgb(24, 30, 44) : Color.White; rim = light ? 210 : 90;
                }
                if (Settings.Accent >= 0) acc = Color.FromArgb(Settings.Accent | unchecked((int)0xFF000000));
                if (Settings.AutoAccent) acc = Wallpaper.Accent(acc);
                if (Settings.Glass >= 0) a = 255 - Settings.Glass * 255 / 100;
                return now = new Theme(b.Name, Color.FromArgb(a, tint), text, acc, rim);
            }
        }
    }

    // ---------------------------------------------------------------- App: owns the windows and the clock tick
    class App : ApplicationContext
    {
        public readonly DockWindow Dock;
        public readonly NotchWindow Notch;
        public readonly Launcher Launcher;
        string wall = "";
        public static bool MenuOpen;
        public static App Me;
        readonly NotifyIcon tray;
        readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();

        public App()
        {
            Me = this;
            Background("SKDock stats", ApartmentState.MTA, 1000, delegate { Stats.Update(); });
            NowPlaying.Start(); PhoneLink.Start();
            Dock = new DockWindow(this);
            ToolStripManager.Renderer = new DarkMenu();
            Notch = new NotchWindow();
            if (Settings.StartColour == -1) StartLook.Apply(1);
            if (Settings.NightOn) NightLight.Go(null);
            Launcher = new Launcher(this);
            Loudness.Start();
            tray = new NotifyIcon();
            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { tray.Icon = SystemIcons.Application; }
            tray.Text = "SKDock dock";
            tray.ContextMenuStrip = new ContextMenuStrip();
            tray.ContextMenuStrip.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                tray.ContextMenuStrip.Items.Clear();
                AddSettings(tray.ContextMenuStrip.Items);
                e.Cancel = false;
            };
            tray.DoubleClick += delegate { OpenSettings(); };
            tray.Visible = true;
            if (Settings.BarGone) Taskbar.Hide(); else Taskbar.Show();
            SystemEvents.SessionEnding += delegate { Taskbar.Show(); };
            tick.Interval = 1000;
            tick.Tick += delegate { try { OnTick(); } catch (Exception e) { Program.Log(e); } };
            tick.Start();
        }

        // Slow work runs here so it can never freeze the dock.
        public static void Background(string name, ApartmentState kind, int every, Action work)
        {
            Thread t = new Thread(delegate()
            {
                while (true)
                {
                    try { work(); } catch (Exception e) { Program.Log(e); }
                    Thread.Sleep(every);
                }
            });
            t.Name = name; t.IsBackground = true;
            t.SetApartmentState(kind);
            t.Start();
        }

        // The real Windows Start menu. was: it was already open when the button went down, so this click only closes it.
        public static bool StartOpen() { string p = Shell.PathOfWindow(Native.GetForegroundWindow()) ?? ""; return p.EndsWith("\\StartMenuExperienceHost.exe", StringComparison.OrdinalIgnoreCase) || p.EndsWith("\\SearchHost.exe", StringComparison.OrdinalIgnoreCase) || p.EndsWith("\\SearchApp.exe", StringComparison.OrdinalIgnoreCase); }
        public static void WindowsStart(bool was) { if (was && !StartOpen()) return; Native.Tap(0x5B); }

        // Runs something after the current click has finished.
        public void Later(Action a) { try { Launcher.BeginInvoke(a); } catch (InvalidOperationException) { } }

        int ticks;
        void OnTick()
        {
            if (Settings.AutoAccent && wall != Wallpaper.Stamp()) { wall = Wallpaper.Stamp(); Theme.Changed(); Desk.Sync(true); }
            Desk.Sync(false);
            Tiler.Watch(); Wallpaper.Timed(); ScreenTime.Tick(); Notices.Tick(false); NightLight.Tick();
            if (++ticks == 12 || ticks % 240 == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); }   // clear start-up leftovers, then every few minutes
            Dock.Second();
            Agents.Look(); Banner.Second();
            Notch.Second(); LiveWall.Sync();
            if (!MenuOpen && !Launcher.Visible) { Dock.KeepOnTop(); Notch.KeepOnTop(); }
        }

        public static readonly string[,] WidgetNames = { { "clock", "Clock" }, { "battery", "Battery" }, { "music", "Music" }, { "water", "Water" }, { "colors", "Colour picker" }, { "date", "Calendar" }, { "meter", "CPU and RAM" }, { "net", "Network speed" }, { "disk", "Disk space" }, { "day", "Day progress" }, { "weather", "Weather" }, { "github", "GitHub activity" } };
        SettingsWindow settings;

        public List<KeyValuePair<string, string>> QuickApps() { return Dock.Quick(); }
        public void OpenSettings()
        {
            if (settings == null)
            {
                settings = new SettingsWindow(this);
                settings.FormClosed += delegate { settings = null; Settings.Save(); Tidy(); };
            }
            settings.Show();
            Native.SetForegroundWindow(settings.Handle);
        }

        // Gives memory from closed windows back to Windows.
        public static void Tidy()
        {
            BufferedGraphicsManager.Current.Invalidate();
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        }

        public void Apply(bool final)
        {
            Theme.Changed();
            Dock.Rebuild(final); Notch.Rebuild(); Desk.Sync(true);
            if (final) { Launcher.Keys2(); Settings.Save(); }
        }

        public void Key(int id)
        {
            if (id == 1) Launcher.Toggle(true);
            else if (id >= 11 && id <= 19) Dock.Press(id - 11);
            else if (id == 21)
            {
                if (tiled && (DateTime.Now - tiledAt).TotalSeconds < 6) Settings.TileLayout = (Settings.TileLayout + 1) % 4;   // press again for the next layout
                tiled = true; tiledAt = DateTime.Now;
                Tiler.Tile(false);
                Notch.Flash(-1, Tiler.Names[Settings.TileLayout], -1);
            }
            else if (id == 23) { if (Settings.BarGone) Taskbar.Peek(); }
            else if (id == 22) { Settings.AutoTile = false; tiled = false; Tiler.Undo(); Notch.Flash(-1, "Windows put back", -1); }
            else if (id == 33) Notch.Flash(-1, LiveWall.Toggle(), -1);
            else if (id == 31 || id == 32) Notch.Flash(-1, Wallpaper.Change(id == 31 ? 1 : -1), -1);
        }
        bool tiled; DateTime tiledAt;

        // The dock on or off. Windows' taskbar comes back whenever the dock goes.
        static readonly object barLock = new object();
        // Explorer can take a moment to answer, so the taskbar is moved in the background; the last wish counts.
        static void Bar() { ThreadPool.QueueUserWorkItem(delegate { lock (barLock) { try { if (Settings.BarGone) Taskbar.Hide(); else Taskbar.Show(); } catch (Exception e) { Program.Log(e); } } }); }
        public void Turn(bool on) { Settings.DockOn = on; Bar(); if (!on) DockPanel.ShutAll(); }

        public void AddSettings(ToolStripItemCollection items)
        {
            items.Add("Settings...", null, delegate { OpenSettings(); });
            items.Add(new ToolStripSeparator());
            ToolStripMenuItem theme = new ToolStripMenuItem("Theme");
            foreach (Theme t in Theme.All)
            {
                string n = t.Name;
                Check(theme.DropDownItems, n, Settings.Theme == n, delegate { Settings.Theme = n; Settings.Tint = Settings.Accent = Settings.Glass = -1; Settings.AutoAccent = false; });
            }
            items.Add(theme);
            ToolStripMenuItem wid = new ToolStripMenuItem("Widgets");
            string[,] ws = WidgetNames;
            for (int i = 0; i < ws.GetLength(0); i++)
            {
                string id = ws[i, 0];
                Check(wid.DropDownItems, ws[i, 1], Settings.Has(id), delegate { Settings.Toggle(id); });
            }
            items.Add(wid);
            Check(items, "Hide Windows taskbar", Settings.HideTaskbar, delegate
            {
                Settings.HideTaskbar = !Settings.HideTaskbar;
                if (Settings.BarGone) Taskbar.Hide(); else Taskbar.Show();
            });
            Check(items, "Show the dock", Settings.DockOn, delegate { Turn(!Settings.DockOn); });
            items.Add(new ToolStripSeparator());
            if (Settings.BarGone) items.Add("Show Windows taskbar for 10 seconds", null, delegate { Taskbar.Peek(); });
            items.Add("Arrange windows", null, delegate { Key(21); });
            items.Add("Put windows back", null, delegate { Key(22); });
            if (Settings.WallFolder != "") items.Add("Next wallpaper", null, delegate { Key(31); });
            items.Add(new ToolStripSeparator());
            items.Add("Exit SKDock", null, delegate { Quit(); });
        }

        void Check(ToolStripItemCollection items, string text, bool on, Action act)
        {
            ToolStripMenuItem m = new ToolStripMenuItem(text);
            m.Checked = on;
            m.Click += delegate { act(); Apply(true); };
            items.Add(m);
        }

        void Quit()
        {
            tick.Stop();
            tray.Visible = false;
            Taskbar.Show();
            Launcher.Shut();
            Dock.Close();
            Banner.End(); Notch.Close();
            LiveWall.End(); NightLight.Off(); ScreenTime.Save(); Desk.CloseAll();
            ExitThread();
        }
    }

    // ---------------------------------------------------------------- Live numbers
    static class Stats
    {
        public static readonly float[] CpuPast = new float[20]; public static float RamUsed;
        public static float Cpu, Ram, Battery = -1;
        public static bool Charging;
        public static readonly float[] DownPast = new float[30], UpPast = new float[30];
        public static float Down, Up, Disk;               // bytes per second; share of C: in use
        public static long DiskFree;
        static long lastDown = -1, lastUp; static int netAt, diskAt = -1;
        static long lastIdle, lastTotal;

        public static void Update()
        {
            long idle, kernel, user;
            if (Native.GetSystemTimes(out idle, out kernel, out user))
            {
                long total = kernel + user;             // kernel time already includes idle time
                long dt = total - lastTotal, di = idle - lastIdle;
                if (lastTotal != 0 && dt > 0) Cpu = Math.Max(0f, Math.Min(1f, 1f - (float)di / dt));
                lastTotal = total; lastIdle = idle;
            }
            Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
            m.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
            if (Native.GlobalMemoryStatusEx(ref m)) { Ram = m.dwMemoryLoad / 100f; RamUsed = (m.a - m.b) / 1073741824f; }
            Array.Copy(CpuPast, 1, CpuPast, 0, CpuPast.Length - 1); CpuPast[CpuPast.Length - 1] = Cpu;
            Net();
            Switches.Poll(false);
            if (diskAt == -1 || Environment.TickCount - diskAt > 60000)
            {
                diskAt = Environment.TickCount;
                try
                {
                    DriveInfo d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                    DiskFree = d.AvailableFreeSpace; Disk = 1f - (float)d.AvailableFreeSpace / d.TotalSize;
                }
                catch { }
            }
            PowerStatus p = SystemInformation.PowerStatus;
            bool none = (p.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) != 0 || p.BatteryLifePercent > 1f;
            Battery = none ? -1 : p.BatteryLifePercent;
            Charging = p.PowerLineStatus == PowerLineStatus.Online;
        }

        public static volatile int Link = -1;                  // 0 no network, 1 cable or USB, 2 Wi-Fi
        // The name of the network in use, or the nearest thing that is known about it.
        public static string NetName { get { return Link == 0 ? "Not connected" : Link == 1 ? "Ethernet" : Switches.Network != "" ? Switches.Network : Link == 2 ? "Wi-Fi" : "Network"; } }
        static void Net()
        {
            long d = 0, u = 0; int link = 0;
            try
            {
                foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up) continue;
                    if (n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 && n.NetworkInterfaceType != NetworkInterfaceType.Ethernet) continue;
                    if (n.GetIPProperties().GatewayAddresses.Count == 0) continue;   // skip virtual adapters
                    link = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 2 : Math.Max(link, 1);
                    IPv4InterfaceStatistics s = n.GetIPv4Statistics();
                    d += s.BytesReceived; u += s.BytesSent;
                }
            }
            catch { return; }
            Link = link;
            int now = Environment.TickCount;
            float t = Math.Max(1, now - netAt) / 1000f;
            if (lastDown >= 0) { Down = Math.Max(0, (d - lastDown) / t); Up = Math.Max(0, (u - lastUp) / t); }
            Array.Copy(DownPast, 1, DownPast, 0, 29); DownPast[29] = Down; Array.Copy(UpPast, 1, UpPast, 0, 29); UpPast[29] = Up;
            lastDown = d; lastUp = u; netAt = now;
        }

        public static string Speed(float b)
        {
            if (b >= 1048576) return (b / 1048576).ToString(b >= 10485760 ? "0" : "0.0") + "M";
            return (b / 1024).ToString("0") + "K";
        }
    }

    // Windows' own volume level (0 to 1)
    static class Volume
    {
        public static Native.IAudioEndpointVolume Get()
        {
            object en = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            Native.IMMDevice d; object o;
            ((Native.IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(0, 1, out d);
            Guid g = typeof(Native.IAudioEndpointVolume).GUID;
            d.Activate(ref g, 23, IntPtr.Zero, out o);
            return (Native.IAudioEndpointVolume)o;
        }
        public static Native.IAudioEndpointVolume Mic()
        {
            object en = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            Native.IMMDevice d; object o;
            ((Native.IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(1, 2, out d);     // the microphone used for calls
            Guid g = typeof(Native.IAudioEndpointVolume).GUID;
            d.Activate(ref g, 23, IntPtr.Zero, out o);
            return (Native.IAudioEndpointVolume)o;
        }
        // Music may go to headphones or a screen while Windows calls something else the default, so ask every output how loud it is.
        public static Native.IMMDevice Loudest(out float peak, StringBuilder note)
        {
            object en = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            Native.IMMDeviceEnumerator all = (Native.IMMDeviceEnumerator)en;
            Native.IMMDevice best; peak = 0;
            all.GetDefaultAudioEndpoint(0, 1, out best);
            peak = PeakOf(best);
            if (note != null) note.Append("default output peak " + peak.ToString("0.000"));
            if (peak > 0.0005f) return best;
            Native.IMMDeviceCollection list; all.EnumAudioEndpoints(0, 1, out list);
            uint n; list.GetCount(out n);
            for (uint i = 0; i < n; i++)
            {
                Native.IMMDevice d; list.Item(i, out d);
                float v = PeakOf(d);
                if (note != null) note.Append(", output " + (i + 1) + " peak " + v.ToString("0.000"));
                if (v > peak) { peak = v; best = d; }
            }
            return best;
        }
        static float PeakOf(Native.IMMDevice d)
        {
            try
            {
                Guid g = typeof(Native.IAudioMeterInformation).GUID; object o;
                d.Activate(ref g, 23, IntPtr.Zero, out o);
                float v; ((Native.IAudioMeterInformation)o).GetPeakValue(out v);
                Marshal.ReleaseComObject(o);
                return v;
            }
            catch { return 0; }
        }

        public static Native.IAudioClient Client()
        {
            float loud; object o;
            Native.IMMDevice d = Loudest(out loud, null);
            Guid g = typeof(Native.IAudioClient).GUID;
            d.Activate(ref g, 23, IntPtr.Zero, out o);
            return (Native.IAudioClient)o;
        }
        public static Native.IAudioMeterInformation Meter()
        {
            float loud; object o;
            Native.IMMDevice d = Loudest(out loud, null);
            Guid g = typeof(Native.IAudioMeterInformation).GUID;
            d.Activate(ref g, 23, IntPtr.Zero, out o);
            return (Native.IAudioMeterInformation)o;
        }
        public static float Level
        {
            get { try { float f; Get().GetMasterVolumeLevelScalar(out f); return f; } catch { return -1; } }
            set { try { Guid g = Guid.Empty; Get().SetMasterVolumeLevelScalar(value, ref g); } catch { } }
        }
    }

    // Laptop screen brightness. The Windows call is slow, so it runs in the background.
    static class Brightness
    {
        public static volatile float Level = -1;
        static int target = -1, busy;

        public static void Refresh()
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (ManagementObjectSearcher q = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                        foreach (ManagementBaseObject o in q.Get()) { Level = Convert.ToInt32(o["CurrentBrightness"]) / 100f; break; }
                }
                catch { Level = -1; }                           // desktop monitors do not support this
                finally { busy = 0; }
                if (target >= 0) Push();
            });
        }

        public static void Set(float v)
        {
            Level = v;
            target = (int)Math.Round(Math.Max(0.02f, v) * 100);
            Push();
        }

        static void Push()
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int t;
                    while ((t = Interlocked.Exchange(ref target, -1)) >= 0)
                        using (ManagementObjectSearcher q = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
                            foreach (ManagementObject o in q.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)t });
                }
                catch { }
                finally { busy = 0; }
                if (target >= 0) Push();
            });
        }
    }

    // ---------------------------------------------------------------- What is really behind the glass
    static class Behind
    {
        // Is there a window under this part of the screen, or just the desktop?
        public static bool Windowed(Rectangle area)
        {
            bool found = false; uint me = (uint)Process.GetCurrentProcess().Id;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
                uint pid; Native.GetWindowThreadProcessId(h, out pid);
                if (pid == me) return true;
                int ex = Native.GetWindowLong(h, -20);
                if ((ex & 0x20) != 0) return true;              // see-through overlays
                Native.RECT q; Native.GetWindowRect(h, out q);
                Rectangle r = Rectangle.Intersect(area, Rectangle.FromLTRB(q.L, q.T, q.R, q.B));
                if (r.Width < 8 || r.Height < 8 || (long)r.Width * r.Height * 5 < (long)area.Width * area.Height) return true;
                int cloaked = 0; try { Native.DwmGetWindowAttribute(h, 14, out cloaked, 4); } catch { }
                if (cloaked != 0) return true;
                string c = Shell.ClassOf(h);
                if (c == "Progman" || c == "WorkerW") return false;                     // reached the desktop
                if (c.StartsWith("Shell_") || c.StartsWith("Windows.UI.") || c == "XamlExplorerHostIslandWindow") return true;
                found = true; return false;
            }, IntPtr.Zero);
            return found;
        }

        // A tiny blurred picture of that part of the screen. The part covered by our own window is filled in from beside it.
        public static Bitmap Look(Rectangle area, Rectangle own)
        {
            const int cell = 22;
            int w = Math.Max(4, area.Width / cell), h = Math.Max(4, area.Height / cell);
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppRgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                IntPtr to = g.GetHdc(), from = Native.GetDC(IntPtr.Zero);
                Native.SetStretchBltMode(to, 4);
                Native.StretchBlt(to, 0, 0, w, h, from, area.X, area.Y, area.Width, area.Height, 0x00CC0020);
                Native.ReleaseDC(IntPtr.Zero, from); g.ReleaseHdc(to);
            }
            own.Intersect(area);
            if (own.Width > 0 && own.Height > 0)
            {
                float kx = (float)w / area.Width, ky = (float)h / area.Height;
                int x0 = Math.Max(0, (int)Math.Floor((own.Left - area.Left) * kx) - 1), x1 = Math.Min(w - 1, (int)Math.Ceiling((own.Right - area.Left) * kx));
                int y0 = Math.Max(0, (int)Math.Floor((own.Top - area.Top) * ky) - 1), y1 = Math.Min(h - 1, (int)Math.Ceiling((own.Bottom - area.Top) * ky));
                int[] room = { h - 1 - y1, y0, w - 1 - x1, x0 }; int best = 0;
                for (int i = 1; i < 4; i++) if (room[i] > room[best]) best = i;
                if (room[best] > 0)
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                            b.SetPixel(x, y, best == 0 ? b.GetPixel(x, y1 + 1) : best == 1 ? b.GetPixel(x, y0 - 1) : best == 2 ? b.GetPixel(x1 + 1, y) : b.GetPixel(x0 - 1, y));
            }
            Bitmap o = new Bitmap(area.Width / Wallpaper.Shrink + 1, area.Height / Wallpaper.Shrink + 1, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(o)) using (ImageAttributes ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(b, new Rectangle(0, 0, o.Width, o.Height), 0, 0, w, h, GraphicsUnit.Pixel, ia);
            }
            b.Dispose();
            return o;
        }

        // How bright a picture is, 0 to 1.
        public static float Light(Bitmap b, Rectangle part)
        {
            if (b == null) return 0.2f;
            float s = 0; int n = 0;
            for (int i = 1; i < 8; i++) for (int j = 1; j < 8; j++)
                {
                    int x = (part.X + part.Width * i / 8) / Wallpaper.Shrink, y = (part.Y + part.Height * j / 8) / Wallpaper.Shrink;
                    if (x < 0 || y < 0 || x >= b.Width || y >= b.Height) continue;
                    Color c = b.GetPixel(x, y); s += (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255f; n++;
                }
            return n == 0 ? 0.2f : s / n;
        }
    }

    // ---------------------------------------------------------------- A window drawn with per-pixel transparency
    abstract class GlassWindow : Form
    {
        protected readonly float Dpi;
        protected Bitmap Canvas;
        protected Graphics G;
        IntPtr memDc, dib, oldBmp;
        Bitmap backdrop;
        string backdropKey;

        protected GlassWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            Dpi = Native.GetDeviceCaps(dc, 88) / 96f;
            Native.ReleaseDC(IntPtr.Zero, dc);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }     // clicks never take focus from your app
            base.WndProc(ref m);
        }

        // While something moves, frames follow the monitor's own refresh. Otherwise only a slow check runs.
        readonly ManualResetEvent running = new ManualResetEvent(false);
        readonly System.Windows.Forms.Timer idle = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double lastFrame = -1000; double cost = 3;
        int waiting;
        volatile bool closed;
        protected float Ms = 16;                               // time since the last frame

        protected abstract void Frame();

        protected void StartFrames()
        {
            IntPtr make = Handle;                              // create the window now
            GC.KeepAlive(make);
            idle.Interval = this is NotchWindow ? 25 : 45;
            idle.Tick += delegate { if (!running.WaitOne(0)) Tick(); };
            idle.Start();
            Thread t = new Thread(delegate()
            {
                Stopwatch w = Stopwatch.StartNew(); double posted = -100;
                while (!closed)
                {
                    running.WaitOne();
                    double before = w.Elapsed.TotalMilliseconds;
                    int hr = -1;
                    try { hr = Native.DwmFlush(); } catch { }
                    double took = w.Elapsed.TotalMilliseconds - before;
                    if (hr != 0 || took < 2) Thread.Sleep(7);
                    double since = w.Elapsed.TotalMilliseconds - posted;
                    if (since < Math.Max(10.5, cost * 1.8)) continue;            // about 90 a second at most, fewer if drawing is slow
                    posted = w.Elapsed.TotalMilliseconds;
                    if (closed || Interlocked.CompareExchange(ref waiting, 1, 0) != 0) continue;
                    try { BeginInvoke(new Action(delegate { try { Tick(); } finally { waiting = 0; } })); }
                    catch (InvalidOperationException) { waiting = 0; }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        void Tick()
        {
            double now = clock.Elapsed.TotalMilliseconds;
            Ms = (float)Math.Max(1, Math.Min(40, now - lastFrame));
            if (!running.WaitOne(0)) Ms = 16;
            lastFrame = now;
            Frame();
            cost = cost * 0.8 + (clock.Elapsed.TotalMilliseconds - now) * 0.2;
        }

        protected void Fast(bool on) { if (on) running.Set(); else running.Reset(); }
        protected bool Ease(ref float v, float goal, float rate) { return DockWindow.Step(ref v, goal, 1 - (float)Math.Pow(1 - rate, Ms / 16f * Settings.Speed / 100f)); }

        protected int Px(float v) { return (int)Math.Round(v * Dpi); }
        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8;   // layered, tool window, no activate, topmost
                return p;
            }
        }

        // One shared pixel buffer is reused for every frame, so animation allocates nothing big.
        protected void EnsureCanvas(int w, int h)
        {
            if (Canvas != null && Canvas.Width == w && Canvas.Height == h) return;
            FreeCanvas();
            Native.BITMAPINFOHEADER bi = new Native.BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bi.biWidth = w; bi.biHeight = -h; bi.biPlanes = 1; bi.biBitCount = 32;
            IntPtr bits;
            memDc = Native.CreateCompatibleDC(IntPtr.Zero);
            dib = Native.CreateDIBSection(memDc, ref bi, 0, out bits, IntPtr.Zero, 0);
            oldBmp = Native.SelectObject(memDc, dib);
            Canvas = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            G = Graphics.FromImage(Canvas);
            G.SmoothingMode = SmoothingMode.AntiAlias;
            G.InterpolationMode = InterpolationMode.Bilinear;
            G.PixelOffsetMode = PixelOffsetMode.HighQuality;
            G.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        // A second picture of the same size, prepared in advance and then laid over the canvas as a whole.
        IntPtr sheetDc, sheetDib, sheetOld; Bitmap sheet; Graphics sheetG;
        protected void Prepare(Action draw)
        {
            if (sheet == null || sheet.Width != Canvas.Width || sheet.Height != Canvas.Height)
            {
                FreeSheet(); Native.BITMAPINFOHEADER bi = new Native.BITMAPINFOHEADER(); bi.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER)); bi.biWidth = Canvas.Width; bi.biHeight = -Canvas.Height; bi.biPlanes = 1; bi.biBitCount = 32; IntPtr bits;
                sheetDc = Native.CreateCompatibleDC(IntPtr.Zero); sheetDib = Native.CreateDIBSection(sheetDc, ref bi, 0, out bits, IntPtr.Zero, 0); sheetOld = Native.SelectObject(sheetDc, sheetDib);
                sheet = new Bitmap(Canvas.Width, Canvas.Height, Canvas.Width * 4, PixelFormat.Format32bppPArgb, bits); sheetG = Graphics.FromImage(sheet); sheetG.SmoothingMode = SmoothingMode.AntiAlias; sheetG.InterpolationMode = InterpolationMode.Bilinear; sheetG.PixelOffsetMode = PixelOffsetMode.HighQuality; sheetG.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            }
            Graphics keep = G; G = sheetG; try { G.ResetTransform(); G.Clear(Color.Transparent); draw(); G.ResetTransform(); G.Flush(FlushIntention.Sync); } finally { G = keep; }
        }
        protected void Lay2(RectangleF part, float a)
        {
            Rectangle q = Rectangle.Intersect(Rectangle.Round(part), new Rectangle(0, 0, Canvas.Width, Canvas.Height)); if (sheet == null || q.Width <= 0 || q.Height <= 0) return;
            G.Flush(FlushIntention.Sync); Native.BLENDFUNCTION b = new Native.BLENDFUNCTION(); b.SourceConstantAlpha = (byte)Math.Max(0, Math.Min(255, (int)(a * 255))); b.AlphaFormat = 1; AlphaBlend(memDc, q.X, q.Y, q.Width, q.Height, sheetDc, q.X, q.Y, q.Width, q.Height, b);
        }
        [DllImport("msimg32.dll")] static extern bool AlphaBlend(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int fw, int fh, Native.BLENDFUNCTION b);
        void FreeSheet() { if (sheet == null) return; sheetG.Dispose(); sheet.Dispose(); sheet = null; Native.SelectObject(sheetDc, sheetOld); Native.DeleteObject(sheetDib); Native.DeleteDC(sheetDc); }

        protected void FreeCanvas()
        {
            FreeSheet();
            if (Canvas == null) return;
            G.Dispose(); Canvas.Dispose(); Canvas = null;
            Native.SelectObject(memDc, oldBmp);
            Native.DeleteObject(dib);
            Native.DeleteDC(memDc);
        }

        protected void Present(int x, int y, float opacity)
        {
            G.Flush(FlushIntention.Sync);
            Native.POINT dst = new Native.POINT(x, y), src = new Native.POINT(0, 0);
            Native.POINT size = new Native.POINT(Canvas.Width, Canvas.Height);
            Native.BLENDFUNCTION b = new Native.BLENDFUNCTION();
            b.SourceConstantAlpha = (byte)Math.Max(0, Math.Min(255, (int)(opacity * 255)));
            b.AlphaFormat = 1;
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, memDc, ref src, 0, ref b, 2);
        }

        protected void SetShown(bool on)
        {
            Native.ShowWindow(Handle, on ? 8 : 0);           // 8 = show without taking focus
            if (on) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }

        public void KeepOnTop()
        {
            if (this is NotchWindow && Banner.Up) return;
            if (Native.IsWindowVisible(Handle)) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }

        // Frosted glass: the wallpaper behind this window, shrunk and stretched back so it blurs.
        Bitmap seen2; Rectangle seenAt; volatile bool looking;
        protected int Soften;                                  // extra blur over the wallpaper
        protected float BehindLight = 0.2f;

        // Takes a fresh look at what is behind, or goes back to the wallpaper when that is only the desktop.
        protected void LookBehind(Rectangle area, Rectangle own, bool now)
        {
            if (looking) return;
            looking = true;
            Action look = delegate
            {
                Bitmap b = null;
                try { if (Settings.GlassBehind && Behind.Windowed(area)) b = Behind.Look(area, own); } catch (Exception e) { Program.Log(e); }
                Action done = delegate
                {
                    bool change = b != null || seen2 != null;
                    if (seen2 != null) seen2.Dispose();
                    seen2 = b; seenAt = area; looking = false;
                    if (change) Refreshed();
                };
                if (now) done(); else try { BeginInvoke(done); } catch (InvalidOperationException) { looking = false; if (b != null) b.Dispose(); }
            };
            if (now) look(); else ThreadPool.QueueUserWorkItem(delegate { look(); });
        }
        protected virtual void Refreshed() { }

        protected Bitmap Backdrop(Rectangle area)
        {
            if (seen2 != null && seenAt == area) return seen2;
            string key = area + "|" + Settings.Blur + Soften + "|" + Wallpaper.Stamp();
            if (key == backdropKey) return backdrop;
            backdropKey = key;
            if (backdrop != null) backdrop.Dispose();
            backdrop = Wallpaper.Frosted(area, Px(Math.Max(Settings.Blur, Soften)));
            return backdrop;
        }

        Bitmap flat, flatOf, litOf; float lit; string flatKey = "";
        protected void Plate(RectangleF r, GraphicsPath path, Rectangle area, int least = 0, int most = 255, int bright = -1)
        {
            Theme t = Theme.Current; bool black = Settings.Black == 2 && t.Text.GetBrightness() > 0.5f;
            Bitmap bg = black ? null : Backdrop(area); bool ready = false;
            if (bg != null && !(this is DockWindow || this is NotchWindow))
                using (TextureBrush tb = new TextureBrush(bg, WrapMode.TileFlipXY)) { tb.ScaleTransform(Wallpaper.Shrink, Wallpaper.Shrink); G.FillPath(tb, path); }
            int a = Math.Max(least, bg != null ? Math.Min(most, (int)t.Tint.A) : Math.Max((int)t.Tint.A, 200));
            Color tint = t.Tint;
            if (bright == 1) { tint = Color.FromArgb(240, 243, 250); a = 104; }     // light glass over a light page
            else if (bright == 0 && t.Text.GetBrightness() < 0.5f) { tint = Color.FromArgb(14, 17, 28); a = Math.Max(a, 90); }
            if (black) { a = 255; tint = Color.Black; }
            if (bg != null && (this is DockWindow || this is NotchWindow))      // these two move a lot, so their glass is stretched and tinted once and then only cut out
            {
                if (this is DockWindow && Settings.Isle) { if (litOf != bg) { litOf = bg; lit = Behind.Light(bg, new Rectangle(0, 0, area.Width, area.Height)); } a = Math.Max(a, 150 + (int)(lit * 78)); }      // darker over bright pages, so the words stay clear
                a = Math.Min(255, a / 4 * 4 + 2); string k = a + "|" + tint.ToArgb() + "|" + area.Width + "x" + area.Height;
                if (flat == null || flatOf != bg || flatKey != k)
                {
                    flatOf = bg; flatKey = k; if (flat == null || flat.Width != area.Width || flat.Height != area.Height) { if (flat != null) flat.Dispose(); flat = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppPArgb); }
                    using (Graphics g = Graphics.FromImage(flat)) { g.CompositingMode = CompositingMode.SourceCopy; g.InterpolationMode = InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(bg, new Rectangle(0, 0, bg.Width * Wallpaper.Shrink, bg.Height * Wallpaper.Shrink)); g.CompositingMode = CompositingMode.SourceOver; using (SolidBrush b = new SolidBrush(Color.FromArgb(a, tint))) g.FillRectangle(b, 0, 0, area.Width, area.Height); }
                }
                InterpolationMode im = G.InterpolationMode; PixelOffsetMode pm = G.PixelOffsetMode; G.InterpolationMode = InterpolationMode.NearestNeighbor; G.PixelOffsetMode = PixelOffsetMode.None;
                using (TextureBrush tb = new TextureBrush(flat, WrapMode.TileFlipXY)) G.FillPath(tb, path); G.InterpolationMode = im; G.PixelOffsetMode = pm; ready = true;
            }
            if (!ready) using (SolidBrush b = new SolidBrush(Color.FromArgb(a, tint))) G.FillPath(b, path);
            RectangleF rr = RectangleF.Inflate(r, 1, 1);
            using (LinearGradientBrush sheen = new LinearGradientBrush(rr, Color.FromArgb(t.Rim / 4, Color.White), Color.FromArgb(0, Color.White), 90f))
                G.FillPath(sheen, path);
            using (LinearGradientBrush rim = new LinearGradientBrush(rr, Color.FromArgb(t.Rim, Color.White), Color.FromArgb(t.Rim / 4, Color.White), 90f))
            using (Pen p = new Pen(rim, Math.Max(1f, Dpi))) G.DrawPath(p, path);
        }

        // Two-colour light running along the edge. It only turns while the window is being animated anyway.
        protected float Phase = 20;
        protected void Neon(RectangleF r, GraphicsPath path)
        {
            if (Settings.Glow == 0) return;
            Phase = (Phase + Ms * 0.09f) % 360;
            Color a = Theme.Current.Accent, b = Theme.Second(a);
            float[] wide = { 9f, 5f, 1.8f }; int[] al = { 34, 70, 235 };
            for (int i = 0; i < 3; i++)
                using (LinearGradientBrush br = new LinearGradientBrush(RectangleF.Inflate(r, 6 * Dpi, 6 * Dpi), a, b, Phase))
                {
                    int k = al[i] * Settings.Glow / 100;
                    ColorBlend cb = new ColorBlend(3);
                    cb.Colors = new Color[] { Color.FromArgb(k, a), Color.FromArgb(k, b), Color.FromArgb(k, a) };
                    cb.Positions = new float[] { 0, 0.5f, 1 };
                    br.InterpolationColors = cb;
                    using (Pen p = new Pen(br, wide[i] * Dpi)) G.DrawPath(p, path);
                }
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            float d = Math.Min(Math.Max(1, rad * 2), Math.Min(r.Width, r.Height));
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void Dispose(bool disposing)
        {
            closed = true; running.Set(); idle.Stop();
            FreeCanvas();
            if (backdrop != null) { backdrop.Dispose(); backdrop = null; }
            if (seen2 != null) { seen2.Dispose(); seen2 = null; }
            base.Dispose(disposing);
        }
    }

    // ---------------------------------------------------------------- Dock
    enum Kind { Start, App, Gap, Clock, Date, Meter, Net, Disk, Day, Bin, Battery, Cpu, Ram, Colors, Music, Water, Bell, Tray, Sys, Weather, Git }

    class Item
    {
        public Kind Kind;
        public string Target, Key, Name;
        public bool Pinned, Card; public int Unread;
        public List<IntPtr> Windows = new List<IntPtr>();
        public RectangleF Rect, Mark;
        public float Near, Speed, Turn, Sx = 1, Sy = 1;         // hover animation: how close the mouse is, and the pose
        public DateTime Bounce;
        public Item(Kind k, string name) { Kind = k; Name = name; }
    }

    class DockWindow : GlassWindow
    {
        readonly App app;
        List<Item> items = new List<Item>();
        readonly List<Item> pins = new List<Item>();
        readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>();
        readonly Item start = new Item(Kind.Start, "All apps"), clock = new Item(Kind.Clock, ""),
                      meter = new Item(Kind.Meter, ""), date = new Item(Kind.Date, ""), net = new Item(Kind.Net, ""),
                      git = new Item(Kind.Git, "GitHub"), weather = new Item(Kind.Weather, ""), disk = new Item(Kind.Disk, ""), battery = new Item(Kind.Battery, ""), cpu = new Item(Kind.Cpu, ""), ram = new Item(Kind.Ram, ""),
                      colors = new Item(Kind.Colors, ""), music = new Item(Kind.Music, ""), day = new Item(Kind.Day, ""), water = new Item(Kind.Water, ""), bin = new Item(Kind.Bin, "Recycle Bin"), bell = new Item(Kind.Bell, "Notifications"), tray = new Item(Kind.Tray, "Background apps"), sys = new Item(Kind.Sys, "Quick settings");
        Font labelFont;
        float zoom, shown = 1;
        bool visible = true, dirty = true;
        Item hover, pressed;
        Point pressAt;
        bool dragging;
        IntPtr lastForeground;
        Rectangle win, plateRest;
        string signature = "";

        public DockWindow(App a)
        {
            app = a;
            Text = "SKDock Dock";
            labelFont = new Font("Segoe UI", 9f);
            AllowDrop = true;
            foreach (string p in Settings.Pins) pins.Add(MakePin(p));
            iconSize = (int)Math.Ceiling(Settings.IconSize * Dpi * (1 + Peak));
            Compose(others);
            visible = Settings.DockOn; if (visible) SetShown(true); else shown = 0;
            StartFrames();
            App.Background("SKDock windows", ApartmentState.STA, 400, delegate { Scan(); });
        }

        float fit = 1;                                         // below 1 when there are too many icons for the screen
        float S { get { return Settings.IconSize * Dpi * fit; } }
        float Space { get { return S * Settings.Spacing / 100f; } }
        float Peak { get { return Settings.Zoom / 100f; } }

        Item MakePin(string target)
        {
            Item i = new Item(Kind.App, Shell.NameOf(target));
            i.Target = target; i.Key = Shell.KeyOf(target); i.Pinned = true;
            return i;
        }

        // Returns the icon if it is ready, otherwise asks the background thread to load it.
        readonly object gate = new object();
        readonly List<string> wanted = new List<string>();
        readonly List<string> asked = new List<string>();
        int iconSize;

        Bitmap IconFor(string target)
        {
            Bitmap b;
            if (icons.TryGetValue(target, out b)) return b;
            lock (gate) if (!asked.Contains(target)) { asked.Add(target); wanted.Add(target); }
            return null;
        }

        public void Rebuild(bool final)
        {
            signature = "";
            int size = (int)Math.Ceiling(Settings.IconSize * Dpi * (1 + Peak));
            if (final && size != iconSize)                      // old icons stay until the sharper ones are ready
                lock (gate) { iconSize = size; wanted.Clear(); asked.Clear(); foreach (string t in icons.Keys) { asked.Add(t); wanted.Add(t); } }
            Compose(others);
            dirty = true;
            Fast(true);
        }

        // ------------------------------------------------ background: which windows are open, and icons
        struct Win { public IntPtr Handle; public string Target; public int Unread; }
        static int CountIn(string t)
        {
            int a = t.IndexOf('('), b = a < 0 ? -1 : t.IndexOf(')', a), n;
            if (b < 0 || (a != 0 && t.IndexOf("Inbox (") != a - 6)) return 0;
            return int.TryParse(t.Substring(a + 1, b - a - 1).TrimEnd('+').Replace(",", ""), out n) && n < 100000 ? n : 0;
        }
        readonly Dictionary<IntPtr, int> fresh = new Dictionary<IntPtr, int>();
        readonly Dictionary<IntPtr, string> known = new Dictionary<IntPtr, string>();
        List<Item> others = new List<Item>();

        void Scan()
        {
            if (Settings.RamSaver) Thread.Sleep(600);
            List<Win> found = new List<Win>();
            List<IntPtr> hs = Shell.AppWindows();
            foreach (IntPtr h in hs)
            {
                string t;
                if (!known.TryGetValue(h, out t))
                {
                    t = Shell.TargetOfWindow(h); int tries; fresh.TryGetValue(h, out tries);
                    if (Shell.IsBrowser(t) && tries < 12) fresh[h] = tries + 1; else if (t != null) { known[h] = t; fresh.Remove(h); }
                }
                if (t == null) continue;
                Win w = new Win(); w.Handle = h; w.Target = t; if (Settings.Badges) w.Unread = CountIn(Shell.Title(h));
                found.Add(w);
            }
            foreach (IntPtr h in new List<IntPtr>(fresh.Keys)) if (!hs.Contains(h)) fresh.Remove(h);
            foreach (IntPtr h in new List<IntPtr>(known.Keys)) if (!hs.Contains(h)) known.Remove(h);
            try { BeginInvoke(new Action(delegate { Apply(found); })); } catch (InvalidOperationException) { return; }

            while (true)
            {
                string next; int size;
                lock (gate)
                {
                    if (wanted.Count == 0) break;
                    next = wanted[0]; wanted.RemoveAt(0); size = iconSize;
                }
                Bitmap b = Shell.GetIcon(next, size);
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (size != iconSize) { if (b != null) b.Dispose(); return; }
                        Bitmap was;
                        if (icons.TryGetValue(next, out was) && was != null) was.Dispose();
                        icons[next] = b; dirty = true;
                    }));
                }
                catch (InvalidOperationException) { return; }
            }
        }

        void Apply(List<Win> found)
        {
            foreach (Item p in pins) { p.Windows.Clear(); p.Unread = 0; }
            foreach (Item p in others) p.Unread = 0;
            List<Item> extra = new List<Item>();
            foreach (Win w in found)
            {
                Item owner = null;
                string key = w.Target.ToLowerInvariant();
                foreach (Item p in pins) if (Shell.Matches(p.Key, w.Target)) { owner = p; break; }
                if (owner == null) foreach (Item e in extra) if (e.Key == key) { owner = e; break; }
                if (owner == null)
                {
                    foreach (Item old in others)               // keep the same object so animation is not interrupted
                        if (old.Key == key) { owner = old; old.Windows.Clear(); break; }
                    if (owner == null)
                    {
                        owner = new Item(Kind.App, Shell.NameOf(w.Target));
                        owner.Target = w.Target; owner.Key = key;
                    }
                    extra.Add(owner);
                }
                owner.Windows.Add(w.Handle); owner.Unread += w.Unread;
            }
            others = extra;
            Compose(extra);
            dirty = true;
        }

        // Called once a second for the clock and widgets.
        public void Second() { if (Settings.Has("github")) GitHub.Tick(); if (Settings.Isle && Settings.Has("weather")) Weather.Tick(); Compose(others); dirty = true; }

        void Compose(List<Item> extra)
        {
            bool isle = Settings.Isle, cards = Settings.WidgetStyle >= 1 && Settings.Edge != 1 && Settings.Edge != 2;     // cards need width
            List<Item> wid = new List<Item>();
            if (Settings.Has("clock")) wid.Add(clock);
            if (Settings.Has("battery") && Stats.Battery >= 0) wid.Add(battery);
            if (Settings.Has("music")) wid.Add(music);
            if (Settings.Has("water")) wid.Add(water);
            if (Settings.Has("colors")) wid.Add(colors);
            if (Settings.Has("meter")) { if (cards) { wid.Add(cpu); wid.Add(ram); } else wid.Add(meter); }
            if (Settings.Has("date")) wid.Add(date);
            if (Settings.Has("github")) wid.Insert(0, git);
            if (Settings.Has("net")) wid.Add(net);
            if (Settings.Has("disk")) wid.Add(disk);
            if (Settings.Has("day")) wid.Add(day);
            foreach (Item w0 in wid) w0.Card = cards && (w0 == clock || w0 == battery || w0 == music || w0 == water || w0 == colors || w0 == cpu || w0 == ram);

            List<Item> n = new List<Item>();
            if (Settings.StartButton) n.Add(start);
            if (Settings.WidgetSide == 0 && wid.Count > 0) { n.AddRange(wid); n.Add(new Item(Kind.Gap, "")); }
            n.AddRange(pins);
            if (extra.Count > 0 && Settings.OpenApps) { n.Add(new Item(Kind.Gap, "")); n.AddRange(extra); }
            bool tail = Settings.WidgetSide == 1 && wid.Count > 0;
            if (Settings.BinButton || Settings.BellButton || Settings.TrayButton || Settings.SysButton || tail) n.Add(new Item(Kind.Gap, ""));
            if (tail) n.AddRange(wid);
            if (Settings.TrayButton) n.Add(tray);
            if (Settings.SysButton) { sys.Card = Settings.Edge == 0 || Settings.Edge == 3; n.Add(sys); }
            if (Settings.BellButton) { bell.Unread = Notices.Unread; n.Add(bell); }
            if (Settings.BinButton) n.Add(bin);
            items = n;

            if (isle)
            {
                Dictionary<string, List<Item>> have = new Dictionary<string, List<Item>>(); List<Item> apps = new List<Item>(), more = new List<Item>(wid);
                if (Settings.StartButton) apps.Add(start); apps.AddRange(pins); if (Settings.OpenApps) apps.AddRange(extra); if (apps.Count > 0) have["apps"] = apps;
                if (Settings.Has("weather") && Weather.Now != null) more.Add(weather); if (Settings.SysButton) { more.Add(sys); more.Remove(battery); } if (Settings.Has("clock")) more.Remove(date);
                if (Settings.TrayButton) more.Add(tray); if (Settings.BellButton) more.Add(bell); if (Settings.BinButton) more.Add(bin);
                foreach (Item w0 in more) { w0.Card = cards && w0 != meter && w0 != day && w0 != date && w0 != tray && w0 != bell && w0 != bin; have[IdOf(w0)] = new List<Item>(new Item[] { w0 }); }
                n = new List<Item>();
                foreach (List<string> g in Order())
                {
                    bool lead = true;
                    foreach (string id in g) { List<Item> l; if (!have.TryGetValue(id, out l)) continue; if (lead && n.Count > 0) n.Add(new Item(Kind.Gap, "")); lead = false; n.AddRange(l); }
                }
                items = n;
            }
            else { net.Card = disk.Card = weather.Card = git.Card = false; }

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            string sig = (isle ? "i" + (cards ? IsleSize(n) : 0) : "") + n.Count + "," + extra.Count + "," + wa + "," + Settings.IconSize + "," + Settings.Zoom;
            if (sig == signature) return;
            signature = sig;
            // Shrink to fit, leaving room for the icons to grow under the mouse.
            float units = 0.24f + Peak * (Settings.Spread / 10f + 0.2f);
            gapExtra = 0;
            foreach (Item i in items) units += Units(i) + Settings.Spacing / 100f;
            side = Settings.Edge; upright = side == 1 || side == 2;
            int room = upright ? wa.Height : wa.Width;
            fit = Math.Min(1f, (room - Px(16)) / (units * Settings.IconSize * Dpi));
            float pad = S * 0.22f, w = pad * 2 - Space;
            foreach (Item i in items) w += WidthOf(i) + Space;
            int gaps = 0; foreach (Item i in items) if (i.Kind == Kind.Gap) gaps++;
            wideNow = Settings.DockWidth == 1 && gaps > 0;
            if (wideNow) { gapExtra = Math.Max(0, room - Px(16) - w) / gaps; w += gapExtra * gaps; }   // full width: the dividers take up the slack
            int thick = (int)(S + pad * 2); 
            margin = Px(Settings.Margin) + (side == 3 && Settings.Notch && Settings.NotchY == 0 ? Px(34) : 0);   // a top dock sits below the notch
            int wl = Math.Min(room, (int)(w + S * 3.2f)), wt = (int)(thick + S * Peak + S * 0.35f) + Px(upright ? 210 : 38) + margin;
            int first = Px(8) + (int)(Math.Max(0, room - w - Px(16)) * Settings.DockPos / 1000);     // where the dock itself begins
            int start0 = Math.Max(0, Math.Min(room - wl, first - (int)((wl - w) / 2)));
            mainRest = first - start0;
            win = upright ? new Rectangle(side == 1 ? wa.X : wa.Right - wt, wa.Y + start0, wt, wl)
                          : new Rectangle(wa.X + start0, side == 3 ? wa.Y : wa.Bottom - wt, wl, wt);
            plateRest = Rectangle.Round(Map(mainRest, margin, w, thick)); plateRest.Offset(win.Location);
            restNow = plateRest;
            EnsureCanvas(win.Width, win.Height);
        }

        // Which things share a pill, and in which order. Things that are switched off keep their place.
        const string UsualOrder = "git|cpu ram meter|net|disk|day|water|colors|weather sys battery clock date|music|apps|tray bell bin";
        static string IdOf(Item i) { return i.Kind == Kind.Start || i.Kind == Kind.App ? "apps" : i.Kind.ToString().ToLowerInvariant(); }
        static List<List<string>> Order()
        {
            List<List<string>> r = new List<List<string>>(); List<string> seen = new List<string>();
            foreach (string g in (Settings.IsleOrder + "|" + UsualOrder).Split('|'))
            {
                List<string> l = new List<string>(); foreach (string id in g.Split(' ')) if (id != "" && !seen.Contains(id) && (" " + UsualOrder.Replace('|', ' ') + " ").Contains(" " + id + " ")) { seen.Add(id); l.Add(id); }
                if (l.Count > 0) r.Add(l);
            }
            return r;
        }
        // Where a dragged thing would land: next to another one in its pill, or as a pill of its own beside one.
        Item held; Point heldAt; string dropBy = ""; bool dropAfter, dropJoin; float dropLine;
        void Aim(Point p)
        {
            heldAt = p; float m = Along(p), best = float.MaxValue; string own = IdOf(held); dropBy = "";
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Kind == Kind.Gap) continue; int j = i; while (j + 1 < items.Count && items[j + 1].Kind != Kind.Gap) j++;
                float lo = Low(items[i]), hi = High(items[j]), pad = S * 0.22f, edge = Math.Min((hi - lo) * 0.3f, S * 1.1f); string a = IdOf(items[i]), b = IdOf(items[j]);
                bool alone = a == own && b == own, fixed0 = a == "apps" || own == "apps";
                if (!alone && !fixed0 && m > lo + edge && m < hi - edge || !fixed0 && !alone && Same(i, j, own) && m > lo && m < hi)
                {
                    for (int k = i; k <= j; k++)
                    {
                        if (IdOf(items[k]) == own) continue; float mid = (Low(items[k]) + High(items[k])) / 2, far = Math.Abs(m - mid);
                        if (far < best) { best = far; dropBy = IdOf(items[k]); dropAfter = m > mid; dropJoin = true; dropLine = dropAfter ? High(items[k]) + Space / 2 : Low(items[k]) - Space / 2; }
                    }
                    return;
                }
                for (int e = 0; e < 2; e++)
                {
                    float at = e == 0 ? lo - pad : hi + pad, far = Math.Abs(m - at); if (far >= best) continue;
                    best = far; dropJoin = false; dropAfter = e == 1; dropBy = e == 0 ? a : b; dropLine = at + (e == 0 ? -1 : 1) * S * 0.1f;
                }
                i = j;
            }
        }
        bool Same(int i, int j, string id) { for (int k = i; k <= j; k++) if (IdOf(items[k]) == id) return true; return false; }
        float Low(Item i) { return upright ? i.Rect.Top : i.Rect.Left; }
        float High(Item i) { return upright ? i.Rect.Bottom : i.Rect.Right; }
        void Land()
        {
            string id = IdOf(held); held = null; if (dropBy == "" || dropBy == id) { dirty = true; return; }
            List<List<string>> o = Order(); foreach (List<string> g in o) g.Remove(id);
            for (int i = 0; i < o.Count; i++)
            {
                int at = o[i].IndexOf(dropBy); if (at < 0) continue;
                if (dropJoin) o[i].Insert(at + (dropAfter ? 1 : 0), id); else o.Insert(i + (dropAfter ? 1 : 0), new List<string>(new string[] { id })); break;
            }
            List<string> t = new List<string>(); foreach (List<string> g in o) if (g.Count > 0) t.Add(string.Join(" ", g.ToArray()));
            Settings.IsleOrder = string.Join("|", t.ToArray()); Settings.Save(); signature = ""; Compose(others); dirty = true; Fast(true);
        }
        void DrawHeld(Theme t)
        {
            float pad = S * 0.22f, deep = S + pad * 2; Color acc = t.Accent;
            if (dropBy != "" && dropBy != IdOf(held))
            {
                RectangleF l = Map(dropLine - Dpi * 1.5f, margin + S * 0.10f, Dpi * 3, deep - S * 0.20f);
                for (int i = 2; i >= 0; i--) using (GraphicsPath p = Round(RectangleF.Inflate(l, i * Dpi * 2, i * Dpi * 2), Dpi * (1.5f + i * 2))) using (SolidBrush b = new SolidBrush(Color.FromArgb(i == 0 ? 255 : 50, acc))) G.FillPath(b, p);
            }
            RectangleF old = held.Rect; float len = upright ? old.Height : old.Width, m = Math.Max(S * 0.4f, Math.Min((upright ? win.Height : win.Width) - len - S * 0.4f, Along(heldAt) - len / 2)); held.Rect = Map(m, margin + pad + S * 0.30f, len, upright ? old.Width : old.Height);
            RectangleF q = RectangleF.Inflate(held.Rect, S * 0.18f, S * 0.10f); using (GraphicsPath p = Round(q, Math.Min(q.Width, q.Height) / 2)) { using (SolidBrush b = new SolidBrush(Color.FromArgb(236, 22, 23, 34))) G.FillPath(b, p); using (Pen n = new Pen(acc, Dpi * 1.5f)) G.DrawPath(n, p); }
            DrawItem(held, t); held.Rect = old;
            if (upright || dropBy == "" || dropBy == IdOf(held)) return;
            string say = dropJoin ? "Join this pill" : "Own pill here"; RectangleF tip = new RectangleF(q.X + q.Width / 2 - Px(52), side == 3 ? q.Bottom + Px(5) : q.Y - Px(27), Px(104), Px(22));
            using (GraphicsPath p = Round(tip, Px(11))) using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 16, 17, 26))) G.FillPath(b, p); Text2(say, tip, Px(11.5f), FontStyle.Bold, Color.White, StringAlignment.Center);
        }

        int side, margin, mainRest; bool upright;
        static Rectangle restNow;

        // Positions are worked out along the dock (m) and away from the screen edge (c), then turned to fit the edge in use.
        RectangleF Map(float m, float c, float along, float deep)
        {
            switch (side)
            {
                case 1: return new RectangleF(c, m, deep, along);
                case 2: return new RectangleF(win.Width - c - deep, m, deep, along);
                case 3: return new RectangleF(m, c, along, deep);
                default: return new RectangleF(m, win.Height - c - deep, along, deep);
            }
        }
        float Along(Point p) { return upright ? p.Y : p.X; }

        // Work area without the dock, for tiling.
        public static Rectangle WithoutDock(Rectangle a)
        {
            if (!Settings.DockOn) return Rectangle.Intersect(a, Screen.PrimaryScreen.WorkingArea);
            switch (Settings.Edge)
            {
                case 1: return Rectangle.FromLTRB(restNow.Right, a.Top, a.Right, a.Bottom);
                case 2: return Rectangle.FromLTRB(a.Left, a.Top, restNow.Left, a.Bottom);
                case 3: return Rectangle.FromLTRB(a.Left, restNow.Bottom, a.Right, a.Bottom);
                default: return Rectangle.FromLTRB(a.Left, a.Top, a.Right, restNow.Top);
            }
        }

        float gapExtra; bool wideNow; Item lastHover;
        static float Units(Item i)
        {
            if (i.Kind == Kind.Gap) return Settings.Isle ? Math.Max(0.08f, 0.62f - Settings.Spacing / 50f) : 0.12f;
            if (!i.Card) return 1;
            if (Settings.Isle)
                switch (i.Kind)
                {
                    case Kind.Git: return 4.25f; case Kind.Cpu: return 2.95f; case Kind.Ram: return 3.0f; case Kind.Net: return 2.1f; case Kind.Disk: return 3.0f; case Kind.Weather: return 1.55f; case Kind.Battery: return 1.75f; case Kind.Water: return 1.9f;
                    case Kind.Clock: return Settings.Hours24 ? 2.95f : 2.95f; case Kind.Music: return 6.0f; case Kind.Sys: return Stats.Battery < 0 ? 1.3f : 2.6f;
                }
            if (i.Kind == Kind.Sys) return Stats.Battery < 0 ? 1.4f : 2.55f;
            return i.Kind == Kind.Clock ? 2.95f : i.Kind == Kind.Music ? 3.3f : i.Kind == Kind.Water ? 2.15f : i.Kind == Kind.Colors ? 1.25f : i.Kind == Kind.Battery ? 1.08f   : 1.75f;
        }
        static int IsleSize(List<Item> l) { float u = 0; foreach (Item i in l) u += Units(i); return (int)(u * 100); }
        float WidthOf(Item i) { return S * Units(i) + (i.Kind == Kind.Gap ? gapExtra : 0); }

        // Decides visibility and runs animation. Fast only while something is moving.
        IntPtr sawFor; int sawAt;
        protected override void Refreshed() { dirty = true; }
        Point lastCursor;
        bool settling; int floated;

        // Plays the hover movement by itself, so a change in Settings can be seen straight away.
        DateTime demoStart = DateTime.MinValue;
        public void Demo() { if ((DateTime.Now - demoStart).TotalMilliseconds > 1500) demoStart = DateTime.Now; Fast(true); }

        int movedAt, drewAt;
        protected override void Frame()
        {
            Point c = Cursor.Position;
            double demo = (DateTime.Now - demoStart).TotalMilliseconds / 2600;
            bool acting = demo < 1 && !plateRest.Contains(c);
            if (acting)
            {
                double k = 0.5 - 0.42 * Math.Cos(demo * Math.PI * 2);
                c = upright ? new Point(plateRest.X + plateRest.Width / 2, plateRest.Y + (int)(plateRest.Height * k)) : new Point(plateRest.X + (int)(plateRest.Width * k), plateRest.Y + plateRest.Height / 2);
            }
            if (Settings.BarGone) Taskbar.KeepHidden();
            bool full = Shell.IsFullScreen(lastForeground = Current());
            ActiveEdge.Set(lastForeground);
            bool covered = Settings.HideMode == 2 || (Settings.HideMode == 1 && Shell.Covers(lastForeground, plateRest));
            int reach = Px(6) + (visible && zoom > 0.3f ? (int)(S * Peak) : 0), wider = Px(6) + (visible && zoom > 0.3f ? (int)(S * 0.8f) : 0), toEdge = Px(10) + margin;
            int up = side == 0 ? reach : side == 3 ? toEdge : wider, down = side == 3 ? reach : side == 0 ? toEdge : wider;
            int lf = side == 2 ? reach : side == 1 ? toEdge : wider, rt = side == 1 ? reach : side == 2 ? toEdge : wider;
            Rectangle hot = Rectangle.FromLTRB(plateRest.Left - lf, plateRest.Top - up, plateRest.Right + rt, plateRest.Bottom + down);
            bool over = visible && hot.Contains(c);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int far = side == 0 ? c.Y - wa.Bottom : side == 3 ? c.Y - wa.Top : side == 1 ? c.X - wa.Left : c.X - wa.Right;
            bool atEdge = Math.Abs(far) <= 2 && (upright ? c.Y >= plateRest.Top && c.Y <= plateRest.Bottom : c.X >= plateRest.Left && c.X <= plateRest.Right);
            if (!acting) Previews(c, over);
            if (preview != null && preview.Shown2) over = over || preview.Bounds.Contains(c);
            bool want = Settings.DockOn && !full && (!covered || over || atEdge || App.MenuOpen || dragging || carried);
            if (over && shown < 0.5f && !atEdge && covered) want = false;

            float shownGoal = want ? 1 : 0, zoomGoal = over && want && !App.MenuOpen && !carried && held == null ? 1 : 0;
            bool alive = Settings.HoverStyle >= 3;                // styles that keep moving under a still mouse
            bool moving = settling | acting | Ease(ref shown, shownGoal, 0.30f) | Ease(ref zoom, zoomGoal, 0.30f);
            if (sparks.Count > 0) moving = true;
            if (visible && Settings.Has("music"))               // the line being sung, on the music pill
            {
                Song sn = NowPlaying.Current; if (!Settings.Notch) Lyrics.Watch(sn); string li = Settings.DockLyrics && sn != null && sn.Playing ? Lyrics.Line(0) : "";
                if (li != sungNow) { sungNow = li; sungAt = Environment.TickCount; dirty = true; }
                if (Environment.TickCount - sungAt < 260) moving = true;
            }
            foreach (Item i in items) if ((DateTime.Now - i.Bounce).TotalMilliseconds < 1300) moving = true;
            if (want && !visible) { LookBehind(win, Rectangle.Empty, true); sawAt = Environment.TickCount; visible = true; SetShown(true); }
            else if (visible && shown == 1 && !moving && (lastForeground != sawFor || Environment.TickCount - sawAt > 1500))
            {
                sawFor = lastForeground; sawAt = Environment.TickCount;
                Rectangle own = plateRest; own.Inflate(Px(12) + (over ? (int)S : 0), Px(12) + (over ? (int)S : 0));
                LookBehind(win, own, false);
            }

            // Under a still mouse the glow moves at a calmer pace, and after a few seconds it rests.
            int now = Environment.TickCount;
            if (c != lastCursor || moving) movedAt = now;
            bool resting = !alive && now - movedAt > 4000, calm = now - movedAt > 600 && now - drewAt < 33;
            if (visible && (moving || dirty || (over && (c != lastCursor || ((alive || Settings.Glow > 0) && !resting && !calm))))) { Draw(c, over); dirty = false; drewAt = now; }
            lastCursor = c;
            if (!want && visible && shown <= 0.001f) { visible = false; SetShown(false); }
            Fast(moving || (over && !resting) || dragging || carried);
            // Gentle floating only moves the finished picture, so nothing has to be drawn again.
            int f = Settings.DockFloat && visible && !full ? (int)Math.Round((1 + Math.Sin(Environment.TickCount / 900.0)) * 3 * Dpi) : 0;
            if (f != floated && visible) { floated = f; if (!moving) Native.SetWindowPos(Handle, IntPtr.Zero, win.X + Out(f).X, win.Y + Out(f).Y, 0, 0, 0x415); }
        }

        IntPtr Current()
        {
            IntPtr fg = Native.GetForegroundWindow();
            return fg == Handle || App.MenuOpen ? lastForeground : fg;
        }

        public static bool Step(ref float v, float goal, float rate)
        {
            if (v == goal) return false;
            v += (goal - v) * rate;
            if (Math.Abs(goal - v) < 0.004f) v = goal;
            return true;
        }

        void Draw(Point cursor, bool over)
        {
            G.Clear(Color.Transparent);
            Theme t = Theme.Current;
            float slide = (1 - shown) * S * 0.6f, pad = S * 0.22f, thick = S + pad * 2;
            float baseM = mainRest, len = upright ? win.Height : win.Width, rest = upright ? plateRest.Height : plateRest.Width;
            float mx = Along(new Point(cursor.X - win.X, cursor.Y - win.Y));
            int style = Settings.HoverStyle;
            double clock2 = Environment.TickCount / 1000.0;
            settling = false;

            // Each icon follows the mouse through a small spring, which is what gives the movement its feel.
            int n = items.Count;
            float[] w = new float[n], lift = new float[n];
            float x = baseM + pad, grown = 0, anchor = 0, reach = S * (style == 1 ? 0.95f : Settings.Spread / 10f);
            float hard = 0.00026f * Settings.Speed / 100f * Settings.Speed / 100f, drag = 2 * (float)Math.Sqrt(hard) * (1.05f - Settings.Spring / 125f);
            for (int i = 0; i < n; i++)
            {
                Item it = items[i];
                float bw = WidthOf(it), off = mx - (x + bw / 2), d = Math.Abs(off) / reach;
                float goal = it.Kind == Kind.Gap || d >= 1 || !over ? 0 : zoom * (0.5f + 0.5f * (float)Math.Cos(Math.PI * d));
                for (float left0 = Math.Min(40, Ms); left0 > 0; left0 -= 5)      // short steps keep the spring steady
                {
                    float dt = Math.Min(5, left0);
                    it.Speed += ((goal - it.Near) * hard - it.Speed * drag) * dt;
                    it.Near += it.Speed * dt;
                }
                if (Math.Abs(goal - it.Near) < 0.003f && Math.Abs(it.Speed) < 0.0002f) { it.Near = goal; it.Speed = 0; } else settling = true;
                float e = it.Near, k = 0; it.Turn = 0; it.Sx = it.Sy = 1;
                if (it.Card) { w[i] = bw; x += bw + Space; continue; }        // cards light up instead of growing
                double beat = clock2 * Settings.Speed / 100;
                switch (style)
                {
                    case 2: lift[i] = Peak * e * S * 0.75f; break;                                                        // lift
                    case 3: k = Peak * 0.45f * e; lift[i] = (float)Math.Abs(Math.Sin(beat * 6)) * Math.Max(0, e) * e * S * 0.55f * (0.35f + Peak); break;   // hop
                    case 4: k = Peak * 0.7f * e; it.Turn = (float)Math.Sin(beat * 8) * 26 * e * (0.3f + Peak); break;      // swing
                    case 5: k = Peak * 0.5f * e; lift[i] = e * S * (0.22f + 0.10f * (float)Math.Sin(beat * 3.4 + i * 0.9)) * (0.5f + Peak); break;   // float
                    case 6: k = Peak * e; float j = (float)Math.Sin(beat * 10) * 0.16f * e * (0.4f + Peak); it.Sx = 1 + j; it.Sy = 1 - j; break;      // jelly
                    case 7: k = Peak * 0.8f * e; it.Turn = Math.Max(-1, Math.Min(1, off / S)) * 26 * e * (0.3f + Peak); break;                        // lean
                    default: k = Peak * e; break;                                                                         // wave, one icon
                }
                w[i] = bw * Math.Max(0.6f, 1 + k);
                float inside = Math.Max(0, Math.Min(1, (mx - x) / bw));
                anchor += (w[i] - bw) * inside;
                grown += w[i] - bw;
                x += bw + Space;
            }
            if (wideNow && grown > 0)                           // full width: growing icons borrow from the dividers
            {
                int g0 = 0; foreach (Item i in items) if (i.Kind == Kind.Gap) g0++;
                for (int i = 0; i < n; i++) if (items[i].Kind == Kind.Gap) w[i] = Math.Max(2, w[i] - grown / g0);
                grown = 0; anchor = 0;
            }
            float left = baseM - anchor, width = rest + grown;
            if (left < 1) left = 1;
            if (left + width > len - 1) left = len - 1 - width;

            if (Settings.Isle)                                  // one glass pill for every group
            {
                float at = left + pad, from = at;
                for (int i = 0; i <= n; i++)
                {
                    if (i == n || items[i].Kind == Kind.Gap)
                    {
                        float to = at - Space; bool song = i > 0 && items[i - 1].Kind == Kind.Music; float more = song ? Dpi * 2 : 0;
                        RectangleF q = Map(from - pad - more, margin - more, to - from + pad * 2 + more * 2, thick + more * 2); float round = Math.Min(q.Width, q.Height) / 2;
                        for (int k = 4; k >= 1; k--) { RectangleF sh = RectangleF.Inflate(q, k * Dpi * 1.3f, k * Dpi * 1.3f); sh.Y += Dpi * 2; using (GraphicsPath p = Round(sh, round + k)) using (SolidBrush b = new SolidBrush(Color.FromArgb(13, 0, 0, 0))) G.FillPath(b, p); }
                        using (GraphicsPath p = Round(q, round)) { Neon(q, p); Plate(q, p, win); }
                        if (i < n) from = at + w[i] + Space;
                    }
                    if (i < n) at += w[i] + Space;
                }
            }
            else
            {
            RectangleF plate = Map(left, margin, width, thick);
            for (int i = 3; i >= 1; i--)
            {
                RectangleF sh = RectangleF.Inflate(plate, i * Dpi * 1.4f, i * Dpi * 1.4f);
                sh.Y += Dpi * 2;
                using (GraphicsPath p = Round(sh, S * Settings.Corners / 100f + i))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(16, 0, 0, 0))) G.FillPath(b, p);
            }
            using (GraphicsPath p = Round(plate, S * Settings.Corners / 100f)) { Neon(plate, p); Plate(plate, p, win); }

            }

            x = left + pad;
            lastHover = hover; hover = null;
            for (int i = 0; i < n; i++)
            {
                Item it = items[i];
                float c = margin + pad + lift[i];
                double ms = (DateTime.Now - it.Bounce).TotalMilliseconds;
                if (ms < 1300) c += (float)(Math.Abs(Math.Sin(ms / 1300 * Math.PI * 3)) * S * 0.30 * (1 - ms / 1300));
                it.Rect = Map(x, c, w[i], it.Kind == Kind.Gap || it.Card ? S : w[i]);
                it.Mark = Map(x, margin + S * 0.06f, w[i], S * (Settings.Marker == 1 ? 0.07f : 0.09f));
                if (over && it.Kind != Kind.Gap && mx >= x - Space / 2 && mx < x + w[i] + Space / 2) hover = it;
                bool posed = it.Turn != 0 || it.Sx != 1;
                if (posed)                                      // turn and stretch around the foot of the icon
                {
                    float px = side == 1 ? it.Rect.Left : side == 2 ? it.Rect.Right : it.Rect.X + it.Rect.Width / 2, py = side == 0 ? it.Rect.Bottom : side == 3 ? it.Rect.Top : it.Rect.Y + it.Rect.Height / 2;
                    G.TranslateTransform(px, py); G.RotateTransform(it.Turn); G.ScaleTransform(it.Sx, it.Sy); G.TranslateTransform(-px, -py);
                }
                if (held == null || IdOf(it) != IdOf(held) || it.Kind == Kind.App) DrawItem(it, t);
                if (posed) G.ResetTransform();
                if (it.Kind == Kind.App) { DrawMark(it, t); Badge(it); }
                if (it.Kind == Kind.Bell && held != it) Badge(it);
                x += w[i] + Space;
            }
            if (held != null) DrawHeld(t);
            DrawSparks();
            bool peek = preview != null && preview.Shown2;
            if (hover != null && Settings.Labels && !dragging && !peek && zoom > 0.5f) DrawLabel(hover, t);
            Point o = Out(floated - (int)slide);
            Present(win.X + o.X, win.Y + o.Y, shown);
        }

        // A step away from the screen edge.
        Point Out(int d) { return side == 0 ? new Point(0, -d) : side == 3 ? new Point(0, d) : side == 1 ? new Point(d, 0) : new Point(-d, 0); }

        // ------------------------------------------------ window previews
        PreviewWindow preview;
        Item previewFor; DateTime previewAt = DateTime.MaxValue, previewLeft = DateTime.MaxValue;

        void Previews(Point c, bool over)
        {
            if (!Settings.Previews || App.MenuOpen || dragging || carried || pressed != null) { if (preview != null) preview.Shut(); previewFor = null; return; }
            DateTime now = DateTime.Now;
            Item h = over && zoom > 0.5f && hover != null && hover.Kind == Kind.App && hover.Windows.Count > 0 ? hover : null;
            bool peek = preview != null && preview.Shown2;
            if (peek && preview.Bounds.Contains(c)) { previewLeft = DateTime.MaxValue; previewFor = null; return; }
            if (peek && h != preview.Owner2)
            {
                if (previewLeft == DateTime.MaxValue) previewLeft = now;
                if ((now - previewLeft).TotalMilliseconds > (h != null ? 90 : 260)) preview.Shut();
            }
            else previewLeft = DateTime.MaxValue;
            if (h == null) { previewFor = null; return; }
            if (h != previewFor) { previewFor = h; previewAt = now; }
            if ((peek && h == preview.Owner2) || (now - previewAt).TotalMilliseconds < 380) return;
            if (preview == null) preview = new PreviewWindow();
            Rectangle r = Rectangle.Round(h.Rect); r.Offset(win.Location);
            preview.Open(h, h.Windows, r, side);
            previewAt = now; dirty = true;
        }

        // ------------------------------------------------ click sparks
        public static readonly string[] Styles = { "Wave", "One icon", "Lift", "Hop", "Swing", "Float", "Jelly", "Lean" };

        class Spark { public float X, Y, Vx, Vy, Life; public Color C; }
        readonly List<Spark> sparks = new List<Spark>();
        readonly Random dice = new Random();

        void Burst(RectangleF r)
        {
            if (!Settings.Sparks) return;
            Color a = Theme.Current.Accent, b = Theme.Second(a);
            for (int i = 0; i < 16; i++)
            {
                double an = dice.NextDouble() * Math.PI * 2, v = (0.09 + dice.NextDouble() * 0.17) * Dpi;
                Spark k = new Spark();
                k.X = r.X + r.Width / 2; k.Y = r.Y + r.Height / 2;
                k.Vx = (float)(Math.Cos(an) * v); k.Vy = (float)(Math.Sin(an) * v); k.Life = 1;
                k.C = Theme.Mix(a, b, (float)dice.NextDouble());
                sparks.Add(k);
            }
        }

        void DrawSparks()
        {
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark k = sparks[i];
                k.X += k.Vx * Ms; k.Y += k.Vy * Ms; k.Vx *= 0.97f; k.Vy = k.Vy * 0.97f + 0.004f * Dpi; k.Life -= Ms / 620f;
                if (k.Life <= 0) { sparks.RemoveAt(i); continue; }
                float d = S * 0.13f * k.Life;
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * k.Life), k.C))) G.FillEllipse(b, k.X - d / 2, k.Y - d / 2, d, d);
            }
        }

        // ------------------------------------------------ wide cards
        static readonly byte[] Led = {
            14,17,19,21,25,17,14,  4,12,4,4,4,4,14,  14,17,1,2,4,8,31,  31,2,4,2,1,17,14,  2,6,10,18,31,2,2,
            31,16,30,1,1,17,14,  6,8,16,30,17,17,14,  31,1,2,4,8,8,8,  14,17,17,14,17,17,14,  14,17,17,15,1,2,12 };

        // Card backgrounds: a darker pane on dark glass, a lighter one on light glass.
        void Pane(Item it, RectangleF r, Theme t)
        {
            if (Settings.Isle)                                  // no boxes in the pill, only a light touch under the mouse
            {
                if (hover != it && lastHover != it) return; RectangleF q = RectangleF.Inflate(r, r.Height * 0.10f, r.Height * 0.06f);
                using (GraphicsPath p = Round(q, q.Height / 2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(26, t.Text))) G.FillPath(b, p); return;
            }
            bool light = t.Text.GetBrightness() < 0.5f;
            int a = (light ? 120 : 84) + (hover == it || lastHover == it ? 40 : 0);
            using (GraphicsPath p = Round(RectangleF.Inflate(r, 0, -r.Height * 0.02f), r.Height * 0.26f))
            using (SolidBrush b = new SolidBrush(light ? Color.FromArgb(a, 255, 255, 255) : Color.FromArgb(a, 6, 8, 16))) G.FillPath(b, p);
        }

        string sungNow = ""; int sungAt;
        // One or two lines, as large as they fit; each new one comes in softly.
        void Verse(RectangleF r, float u, Color ink)
        {
            float k = Math.Max(0, Math.Min(1, (Environment.TickCount - sungAt) / 240f)); r.Y += (1 - k) * u * 0.10f;
            using (StringFormat sf = new StringFormat()) using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(ink.A * (0.25f + 0.75f * k)), ink)))
            {
                sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisWord; sf.FormatFlags = StringFormatFlags.LineLimit;
                foreach (float z in new float[] { 0.38f, 0.33f, 0.285f })
                    using (Font f = new Font("Segoe UI", u * z, FontStyle.Bold, GraphicsUnit.Pixel))
                    {
                        int chars, lines; G.MeasureString(sungNow, f, new SizeF(r.Width, u * 1.06f), sf, out chars, out lines);
                        if (z > 0.29f && (chars < sungNow.Length || lines > (z > 0.35f ? 1 : 2))) continue;
                        G.DrawString(sungNow, f, b, new RectangleF(r.X, r.Y - u * 0.03f, r.Width, u * 1.06f), sf); return;
                    }
            }
        }

        // Previous, play or pause, next: they come up while the mouse is on the song. Gives back where they begin.
        readonly RectangleF[] songKeys = new RectangleF[3];
        float SongKeys(RectangleF r, Song s, Color ink, Color acc)
        {
            float u = r.Height, k = u * 0.62f, g = u * 0.06f, x = r.Right - k * 3 - g * 2 - u * 0.02f, cy = r.Y + u / 2; Point c = PointToClient(Cursor.Position);
            for (int i = 0; i < 3; i++)
            {
                RectangleF q = songKeys[i] = new RectangleF(x + i * (k + g), cy - k / 2, k, k); bool on = q.Contains(c), main = i == 1; float mx = q.X + k / 2, a = k * 0.19f;
                using (SolidBrush b = new SolidBrush(main ? (on ? Theme.Mix(acc, Color.White, 0.25f) : acc) : Color.FromArgb(on ? 80 : 30, ink))) G.FillEllipse(b, q);
                using (SolidBrush b = new SolidBrush(main ? (acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White) : ink))
                    if (main && s != null && s.Playing) { G.FillRectangle(b, mx - a * 0.95f, cy - a, a * 0.66f, a * 2); G.FillRectangle(b, mx + a * 0.29f, cy - a, a * 0.66f, a * 2); }
                    else
                    {
                        float d = i == 0 ? -1 : 1, z = main ? a * 1.1f : a * 0.9f; G.FillPolygon(b, new PointF[] { new PointF(mx - d * z * 0.75f, cy - z), new PointF(mx + d * z, cy), new PointF(mx - d * z * 0.75f, cy + z) });
                        if (!main) G.FillRectangle(b, d > 0 ? mx + z : mx - z * 1.35f, cy - z, z * 0.35f, z * 2);
                    }
            }
            return x;
        }

        // Everything on one calm line: a small picture, a number, a few quiet words.
        bool IsleCard(Item it, RectangleF r, Theme t, Color ink, Color soft)
        {
            float u = r.Height, big = u * 0.38f, small = u * 0.36f, x = r.X + u * 0.08f, cy = r.Y + u / 2; Color acc = t.Accent;
            switch (it.Kind)
            {
                case Kind.Git:
                    Pane(it, r, t);
                    Text2("{ }", new RectangleF(x - u * 0.04f, r.Y - u * 0.03f, u * 0.7f, u), u * 0.38f, FontStyle.Regular, soft, StringAlignment.Near);
                    if (Settings.GitName == "" || GitHub.Days == null) { Clipped(Settings.GitName == "" ? "Add GitHub username" : GitHub.Problem == "" ? "Loading..." : GitHub.Problem, new RectangleF(x + u * 0.60f, r.Y, r.Right - x - u * 0.60f, u), u * 0.32f, FontStyle.Regular, soft); return true; }
                    int[][] g7 = GitHub.Days; int done = g7[6][0]; string num = done > 99 ? "99+" : done.ToString(); float nw = u * (0.10f + 0.23f * num.Length), sq = u * 0.225f, sx = r.Right - u * 0.06f - sq * 7 - u * 0.055f * 6;
                    Text2(num, new RectangleF(x + u * 0.58f, r.Y, u * 1.2f, u), big, FontStyle.Bold, ink, StringAlignment.Near); if (num.Length < 3) Text2("today", new RectangleF(x + u * 0.58f + nw, r.Y, u * 1.4f, u), u * 0.34f, FontStyle.Regular, soft, StringAlignment.Near);
                    for (int i = 0; i < 7; i++)
                    {
                        int lv = Math.Max(0, Math.Min(4, g7[i][1])); RectangleF q = new RectangleF(sx + i * (sq + u * 0.055f), cy - sq / 2, sq, sq);
                        using (GraphicsPath c = Round(q, sq * 0.26f)) using (SolidBrush b = new SolidBrush(lv == 0 ? Color.FromArgb(38, ink) : Color.FromArgb(new int[] { 0, 110, 160, 210, 255 }[lv], acc))) G.FillPath(b, c);
                    }
                    return true;
                case Kind.Cpu:
                    Pane(it, r, t);
                    using (Pen p = new Pen(soft, Math.Max(1, u * 0.045f)))      // a chip
                    {
                        RectangleF c = new RectangleF(x + u * 0.07f, cy - u * 0.17f, u * 0.34f, u * 0.34f); using (GraphicsPath g = Round(c, u * 0.07f)) G.DrawPath(p, g); G.DrawRectangle(p, c.X + u * 0.11f, c.Y + u * 0.11f, u * 0.12f, u * 0.12f);
                        for (int i = 0; i < 3; i++) { float k = c.X + u * (0.07f + i * 0.10f), l = c.Y + u * (0.07f + i * 0.10f); G.DrawLine(p, k, c.Y - u * 0.07f, k, c.Y); G.DrawLine(p, k, c.Bottom, k, c.Bottom + u * 0.07f); G.DrawLine(p, c.X - u * 0.07f, l, c.X, l); G.DrawLine(p, c.Right, l, c.Right + u * 0.07f, l); }
                    }
                    Text2((int)Math.Round(Stats.Cpu * 100) + "%", new RectangleF(x + u * 0.54f, r.Y, u * 1.2f, u), big, FontStyle.Bold, ink, StringAlignment.Near);
                    float[] past = Stats.CpuPast; PointF[] line = new PointF[past.Length]; float x0 = x + u * 1.58f, wl = r.Right - u * 0.10f - x0, top = 0.12f; foreach (float f in past) top = Math.Max(top, f);
                    for (int i = 0; i < line.Length; i++) line[i] = new PointF(x0 + wl * i / (line.Length - 1), cy + u * 0.19f - u * 0.40f * past[i] / top);
                    using (Pen p = new Pen(acc, Math.Max(1.2f, u * 0.05f))) { p.LineJoin = LineJoin.Round; p.StartCap = p.EndCap = LineCap.Round; G.DrawCurve(p, line, 0.35f); }
                    return true;
                case Kind.Ram:
                case Kind.Disk:
                case Kind.Battery:
                    Pane(it, r, t);
                    bool ram = it.Kind == Kind.Ram, bat = it.Kind == Kind.Battery; float v = ram ? Stats.Ram : bat ? Math.Max(0, Stats.Battery) : Stats.Disk;
                    Color ring = bat ? (Stats.Charging ? Color.FromArgb(48, 224, 122) : v < 0.205f ? Color.FromArgb(255, 90, 84) : Color.FromArgb(48, 224, 122)) : v > 0.88f ? Color.FromArgb(255, 92, 84) : v > 0.72f ? Color.FromArgb(255, 190, 60) : acc;
                    Ring(new RectangleF(x, cy - u * 0.36f, u * 0.72f, u * 0.72f), u * 0.27f, v, ring);
                    Text2(!ram && !bat ? Math.Round(Stats.DiskFree / 1073741824.0) + " GB" : (int)Math.Round(v * 100) + "%", new RectangleF(x + u * 0.76f, r.Y, u * 1.7f, u), big, FontStyle.Bold, ink, StringAlignment.Near);
                    if (!bat) Text2(ram ? Stats.RamUsed.ToString("0.0", CultureInfo.InvariantCulture) + " GB" : "free", new RectangleF(r.X, r.Y, r.Width - u * 0.04f, u), small, FontStyle.Regular, soft, StringAlignment.Far);
                    return true;
                case Kind.Net:
                    Pane(it, r, t);
                    for (int i = 0; i < 2; i++)
                    {
                        float ly = r.Y + u * (i == 0 ? 0.27f : 0.73f), a = u * 0.085f, ax = x + u * 0.12f; int d = i == 0 ? 1 : -1;
                        using (Pen p = new Pen(i == 0 ? acc : soft, Math.Max(1.2f, u * 0.055f))) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; G.DrawLine(p, ax, ly - a * 1.5f, ax, ly + a * 1.5f); G.DrawLines(p, new PointF[] { new PointF(ax - a, ly + a * 0.5f * d), new PointF(ax, ly + a * 1.5f * d), new PointF(ax + a, ly + a * 0.5f * d) }); }
                        Text2(Stats.Speed(i == 0 ? Stats.Down : Stats.Up) + "B/s", new RectangleF(x + u * 0.28f, ly - u * 0.25f, r.Width, u * 0.5f), u * 0.32f, i == 0 ? FontStyle.Bold : FontStyle.Regular, i == 0 ? ink : soft, StringAlignment.Near);
                    }
                    return true;
                case Kind.Weather:
                    Pane(it, r, t); Weather.Report w = Weather.Now; if (w == null) return true;
                    Weather.Icon(G, w.Code, w.Day, new RectangleF(x, cy - u * 0.36f, u * 0.72f, u * 0.72f)); Text2(w.Temp + "\u00B0", new RectangleF(x + u * 0.72f, r.Y, u, u), big, FontStyle.Bold, ink, StringAlignment.Near); return true;
                case Kind.Sys: Pane(it, r, t); Cluster(r, u, ink); return true;
                case Kind.Clock:
                    Pane(it, r, t); DateTime n = DateTime.Now; string at = n.ToString(Settings.Hours24 ? "HH:mm" : "h:mm");
                    Text2(at, new RectangleF(r.X, r.Y, r.Width - u * 0.02f, u), u * 0.41f, FontStyle.Bold, ink, StringAlignment.Far); Text2(n.ToString("ddd d"), new RectangleF(x, r.Y, r.Width, u), small, FontStyle.Regular, soft, StringAlignment.Near); return true;
                case Kind.Water:
                    Pane(it, r, t); float dx = x + u * 0.26f, dr = u * 0.17f;
                    using (GraphicsPath g = new GraphicsPath()) using (SolidBrush b = new SolidBrush(Color.FromArgb(74, 164, 255))) { g.AddArc(dx - dr, cy - dr * 0.55f, dr * 2, dr * 2, -20, 220); g.AddLine(dx - dr * 0.94f, cy + dr * 0.1f, dx, cy - dr * 1.75f); g.CloseFigure(); G.FillPath(b, g); }
                    Text2(Water.L(Water.Ml), new RectangleF(x + u * 0.5f, r.Y, r.Width, u), big, FontStyle.Bold, ink, StringAlignment.Near); return true;
                case Kind.Music:
                    Pane(it, r, t); Song s = NowPlaying.Current; bool on = s != null && s.Playing; float art = u * 0.84f, tx = x + art + u * 0.16f, tw = r.Right - tx - (on ? u * 0.82f : u * 0.1f);
                    if (hover == it) { on = false; tw = SongKeys(r, s, ink, acc) - tx - u * 0.06f; } else songKeys[0] = songKeys[1] = songKeys[2] = RectangleF.Empty;
                    NowPlaying.DrawArt(G, s ?? new Song(), new RectangleF(x - u * 0.04f, cy - art / 2, art, art), art * 0.30f, 1, acc);
                    if (s == null) { Clipped("Nothing playing", new RectangleF(tx, r.Y, tw, u), small, FontStyle.Regular, soft); return true; }
                    if (sungNow != "" && hover != it) Verse(new RectangleF(tx, r.Y, tw, u), u, ink); else {
                    Clipped(s.Title, new RectangleF(tx, r.Y + u * 0.03f, tw, u * 0.50f), u * 0.335f, FontStyle.Bold, ink); Clipped((s.Playing ? "" : "Paused  ") + s.Artist, new RectangleF(tx, r.Y + u * 0.47f, tw, u * 0.46f), u * 0.30f, FontStyle.Regular, soft); }
                    if (on) Loudness.Bars(G, new RectangleF(r.Right - u * 0.68f, cy - u * 0.22f, u * 0.60f, u * 0.44f), 5, acc, Theme.Mix(acc, Color.White, 0.35f)); return true;
            }
            return false;
        }

        bool DrawCard(Item it, RectangleF r, Theme t)
        {
            float u = r.Height;
            Color ink = t.Text, soft = Color.FromArgb(180, t.Text);
            if (Settings.Isle && IsleCard(it, r, t, ink, soft)) return true;
            if (it.Kind == Kind.Clock)
            {
                Pane(it, r, t);
                DateTime n = DateTime.Now;
                string s = n.ToString(Settings.Hours24 ? "HHmm" : "hhmm");
                if (!Settings.Hours24 && s[0] == '0') s = " " + s.Substring(1);
                float pitch = u * 0.107f, d = pitch * 0.84f, x = r.X + (r.Width - 25 * pitch) / 2, y = r.Y + (u - 7 * pitch) / 2;
                using (SolidBrush lit = new SolidBrush(ink)) using (SolidBrush dim = new SolidBrush(Color.FromArgb(34, ink)))
                    for (int c = 0; c < 4; c++)
                    {
                        float cx = x + (c * 6 + (c > 1 ? 2 : 0)) * pitch;
                        for (int row = 0; row < 7; row++)
                            for (int col = 0; col < 5; col++)
                            {
                                bool on = s[c] != ' ' && (Led[(s[c] - '0') * 7 + row] >> (4 - col) & 1) == 1;
                                G.FillEllipse(on ? lit : dim, cx + col * pitch, y + row * pitch, d, d);
                            }
                        if (c == 1)
                            for (int k = 2; k <= 4; k += 2) G.FillEllipse(n.Second % 2 == 0 ? lit : dim, x + 12 * pitch, y + k * pitch, d, d);
                    }
                return true;
            }
            if (it.Kind == Kind.Battery)
            {
                Pane(it, r, t);
                float v = Math.Max(0, Stats.Battery);
                Color c = v <= 0.2f && !Stats.Charging ? Color.FromArgb(255, 96, 84) : Color.FromArgb(48, 224, 122);
                Ring(new RectangleF(r.X + (r.Width - u) / 2, r.Y, u, u), u * 0.33f, v, c);
                Text2(((int)Math.Round(v * 100)).ToString(), r, u * 0.28f, FontStyle.Bold, ink, StringAlignment.Center);
                return true;
            }
            if (it.Kind == Kind.Cpu || it.Kind == Kind.Ram)
            {
                Pane(it, r, t);
                bool cpu = it.Kind == Kind.Cpu; float v = cpu ? Stats.Cpu : Stats.Ram, m = u * 0.16f, w = r.Width - m * 2;
                Color c = cpu ? Color.FromArgb(70, 214, 236) : Color.FromArgb(158, 140, 255);
                using (SolidBrush b = new SolidBrush(c)) G.FillEllipse(b, r.X + m, r.Y + u * 0.15f, u * 0.09f, u * 0.09f);
                Text2(cpu ? "CPU" : "RAM", new RectangleF(r.X + m + u * 0.12f, r.Y + u * 0.08f, w, u * 0.24f), u * 0.17f, FontStyle.Bold, soft, StringAlignment.Near);
                Text2((int)Math.Round(v * 100) + "%", new RectangleF(r.X + m - u * 0.03f, r.Y + u * 0.29f, w, u * 0.34f), u * 0.30f, FontStyle.Bold, ink, StringAlignment.Near);
                Text2(v < 0.35f ? "Calm" : v < 0.75f ? "Busy" : "High", new RectangleF(r.X + m, r.Y + u * 0.36f, w, u * 0.24f), u * 0.18f, FontStyle.Bold, c, StringAlignment.Far);
                float step = w / 10, d = step * 0.62f;
                for (int i = 0; i < 10; i++) using (SolidBrush b = new SolidBrush(i < Math.Ceiling(v * 10) ? c : Color.FromArgb(44, ink))) G.FillEllipse(b, r.X + m + i * step, r.Y + u * 0.74f, d, d);
                return true;
            }
            if (it.Kind == Kind.Colors)
            {
                Pane(it, r, t);
                float g = u * 0.09f, h = (u - g * 3) / 2, x = r.X + g;
                RectangleF p = new RectangleF(x, r.Y + g, h, u - g * 2);
                using (GraphicsPath q = Round(p, h * 0.3f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(46, ink))) G.FillPath(b, q);
                float cx = p.X + p.Width / 2, cy = p.Y + p.Height / 2, k = h * 0.34f;       // a pipette
                using (Pen pen = new Pen(ink, h * 0.17f)) { pen.StartCap = pen.EndCap = LineCap.Round; G.DrawLine(pen, cx - k * 0.7f, cy + k * 0.9f, cx + k * 0.25f, cy - k * 0.2f); pen.Width = h * 0.3f; G.DrawLine(pen, cx + k * 0.45f, cy - k * 0.45f, cx + k * 0.75f, cy - k * 0.8f); }
                int[] picked = Picker.Recent();
                for (int i = 0; i < 2; i++)
                {
                    RectangleF q = new RectangleF(p.Right + g, r.Y + g + i * (h + g), r.Right - g - p.Right - g, h);
                    using (GraphicsPath s = Round(q, h * 0.3f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(255, picked[i] >> 16 & 255, picked[i] >> 8 & 255, picked[i] & 255))) G.FillPath(b, s);
                }
                return true;
            }
            if (it.Kind == Kind.Sys) { Pane(it, r, t); Cluster(r, u, ink); return true; }
            if (it.Kind == Kind.Water)
            {
                Pane(it, r, t);
                using (GraphicsPath p = Round(r, u * 0.24f)) Water.Fill(G, p, r, Water.Part * 0.96f, Color.FromArgb(38, 132, 255));
                Text2(Water.L(Water.Ml), new RectangleF(r.X + u * 0.14f, r.Y + u * 0.14f, r.Width, u * 0.42f), u * 0.33f, FontStyle.Bold, ink, StringAlignment.Near);
                Text2("of " + Water.L(Settings.WaterGoal), new RectangleF(r.X + u * 0.16f, r.Y + u * 0.55f, r.Width, u * 0.28f), u * 0.19f, FontStyle.Regular, ink, StringAlignment.Near);
                float cx = r.Right - u * 0.34f, cy = r.Y + u / 2, k = u * 0.11f; using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) G.FillEllipse(b, cx - k * 2, cy - k * 2, k * 4, k * 4);
                using (Pen n = new Pen(ink, u * 0.05f)) { n.StartCap = n.EndCap = LineCap.Round; G.DrawLine(n, cx - k, cy, cx + k, cy); G.DrawLine(n, cx, cy - k, cx, cy + k); }
                return true;
            }
            if (it.Kind == Kind.Music)
            {
                Pane(it, r, t);
                Song s = NowPlaying.Current;
                float a = u * 0.74f, m = u * 0.13f, tx = r.X + m + a + u * 0.14f, w = r.Right - tx - m;
                if (hover == it) w = SongKeys(r, s, ink, t.Accent) - tx - u * 0.05f; else songKeys[0] = songKeys[1] = songKeys[2] = RectangleF.Empty;
                NowPlaying.DrawArt(G, s ?? new Song(), new RectangleF(r.X + m, r.Y + m, a, a), u * 0.17f, 1, t.Accent);
                if (sungNow != "" && hover != it) { Verse(new RectangleF(tx, r.Y, w, u), u * 0.72f, ink); return true; }
                Clipped(s == null ? "No music" : s.Title, new RectangleF(tx, r.Y + u * 0.17f, w, u * 0.32f), u * 0.215f, FontStyle.Bold, ink);
                Clipped(s == null ? "Play something" : (s.Playing ? "" : "Paused  ") + s.Artist, new RectangleF(tx, r.Y + u * 0.49f, w, u * 0.28f), u * 0.175f, FontStyle.Regular, soft);
                return true;
            }
            return false;
        }

        void Clipped(string s, RectangleF r, float px, FontStyle st, Color c)
        {
            using (Font f = new Font("Segoe UI", px, st, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap)) { sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; G.DrawString(s, f, b, r, sf); }
        }

        // Wi-Fi, sound and battery side by side, like at the end of Windows' taskbar.
        void Cluster(RectangleF r, float u, Color ink)
        {
            float k = u * 0.36f, x = r.X + u * 0.17f, cy = r.Y + u / 2; Color dim = Color.FromArgb(ink.A * 90 / 255, ink);
            Switches.Icon(G, 0, new RectangleF(x, cy - k / 2, k, k), Switches.Wifi == 0 ? dim : ink, 1, Dpi); x += k + u * 0.17f;
            float s = k * 0.5f, sx = x + s * 0.55f; bool mute = Switches.Muted;
            using (SolidBrush b = new SolidBrush(ink)) G.FillPolygon(b, new PointF[] { new PointF(x, cy - s * .32f), new PointF(x + s * .38f, cy - s * .32f), new PointF(x + s * .86f, cy - s * .78f), new PointF(x + s * .86f, cy + s * .78f), new PointF(x + s * .38f, cy + s * .32f), new PointF(x, cy + s * .32f) });
            using (Pen p = new Pen(ink, u * 0.042f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                if (mute) { float q = x + s * 1.55f, e = s * .33f; G.DrawLine(p, q - e, cy - e, q + e, cy + e); G.DrawLine(p, q - e, cy + e, q + e, cy - e); }
                else { G.DrawArc(p, sx - s * .1f, cy - s * .5f, s, s, -48, 96); G.DrawArc(p, sx - s * .45f, cy - s * .95f, s * 1.9f, s * 1.9f, -48, 96); }
                x += k + u * 0.19f; if (Stats.Battery < 0) return;
                bool plug = Stats.Charging; Color c = plug ? Color.FromArgb(70, 226, 124) : Stats.Battery < 0.205f ? Color.FromArgb(255, 90, 84) : ink;
                RectangleF o = new RectangleF(x, cy - u * 0.12f, u * 0.44f, u * 0.24f);
                using (GraphicsPath g = Round(o, u * 0.07f)) G.DrawPath(p, g); using (SolidBrush b = new SolidBrush(ink)) G.FillRectangle(b, o.Right + u * 0.035f, cy - u * 0.045f, u * 0.035f, u * 0.09f);
                RectangleF f = RectangleF.Inflate(o, -u * 0.05f, -u * 0.05f); f.Width = Math.Max(u * 0.04f, f.Width * Stats.Battery); using (GraphicsPath g = Round(f, Math.Min(f.Width / 2, u * 0.03f))) using (SolidBrush b = new SolidBrush(c)) G.FillPath(b, g);
                Text2((plug ? "+" : "") + (int)Math.Round(Stats.Battery * 100) + "%", new RectangleF(o.Right + u * 0.10f, r.Y, r.Right - o.Right - u * 0.10f, u), u * 0.25f, FontStyle.Bold, plug || Stats.Battery < 0.205f ? c : ink, StringAlignment.Near);
            }
        }

        void Badge(Item it)
        {
            if (it.Unread <= 0 || !Settings.Badges && it.Kind != Kind.Bell) return;
            string s = it.Unread > 99 ? "99+" : it.Unread.ToString();
            float h = it.Rect.Height * 0.36f, w = Math.Max(h, h * (0.55f + s.Length * 0.38f));
            RectangleF q = new RectangleF(it.Rect.Right - w * 0.82f, it.Rect.Y - h * 0.16f, w, h);
            using (GraphicsPath p = Round(q, h / 2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(232, 38, 72))) G.FillPath(b, p);
            Text2(s, q, h * 0.62f, FontStyle.Bold, Color.White, StringAlignment.Center);
        }

        // The colour card has three parts: the pipette and two recent colours.
        void ColourClick(Item i, Point at)
        {
            float u = i.Rect.Height, split = i.Rect.X + u * 0.09f + (u - u * 0.27f) / 2 + u * 0.045f;
            if (!i.Card || at.X < split) { Picker.Start(delegate(string hex) { app.Notch.Flash(-1, "Copied " + hex, -1); dirty = true; Fast(true); }); return; }
            string c = "#" + Picker.Recent()[at.Y < i.Rect.Y + u / 2 ? 0 : 1].ToString("X6");
            try { Clipboard.SetText(c); } catch { }
            app.Notch.Flash(-1, "Copied " + c, -1);
        }

        void DrawItem(Item it, Theme t)
        {
            RectangleF r = it.Rect;
            if (it.Kind == Kind.Gap)
            {
                if (Settings.Isle) return;
                using (Pen p = new Pen(Color.FromArgb(70, t.Text), Math.Max(1, Dpi)))
                    if (upright) G.DrawLine(p, r.X + r.Width * 0.12f, r.Y + r.Height / 2, r.Right - r.Width * 0.12f, r.Y + r.Height / 2);
                    else G.DrawLine(p, r.X + r.Width / 2, r.Y + r.Height * 0.12f, r.X + r.Width / 2, r.Bottom - r.Height * 0.12f);
                return;
            }
            if (it.Kind == Kind.Start) { DrawStart(r, t); return; }
            if (it.Card && DrawCard(it, r, t)) return;
            if (it.Kind == Kind.Battery || it.Kind == Kind.Colors || it.Kind == Kind.Music)
            {
                Tile(r, Color.FromArgb(225, 24, 27, 40));
                float u = r.Width; RectangleF q = RectangleF.Inflate(r, -u * 0.06f, -u * 0.06f);
                if (it.Kind == Kind.Battery) { Ring(r, u * 0.31f, Math.Max(0, Stats.Battery), Color.FromArgb(48, 224, 122)); Text2(((int)Math.Round(Math.Max(0, Stats.Battery) * 100)).ToString(), r, u * 0.24f, FontStyle.Bold, Color.White, StringAlignment.Center); }
                else if (it.Kind == Kind.Music) NowPlaying.DrawArt(G, NowPlaying.Current ?? new Song(), q, u * 0.22f, 1, t.Accent);
                else { int[] c = Picker.Recent(); for (int i = 0; i < 2; i++) using (SolidBrush b = new SolidBrush(Color.FromArgb(255, c[i] >> 16 & 255, c[i] >> 8 & 255, c[i] & 255))) G.FillEllipse(b, r.X + u * (i == 0 ? 0.2f : 0.42f), r.Y + u * (i == 0 ? 0.2f : 0.42f), u * 0.38f, u * 0.38f); }
                return;
            }
            if (it.Kind == Kind.Water) { Tile(r, Color.FromArgb(225, 24, 27, 40)); using (GraphicsPath p = Round(r, r.Width * 0.24f)) Water.Fill(G, p, r, Water.Part * 0.96f, Color.FromArgb(38, 132, 255)); Text2(Water.L(Water.Ml), r, r.Width * 0.25f, FontStyle.Bold, Color.White, StringAlignment.Center); return; }
            if (it.Kind == Kind.Clock) { DrawClock(r, t); return; }
            if (it.Kind == Kind.Meter) { DrawMeter(r, t); return; }
            if (it.Kind == Kind.Date)
            {
                Tile(r, Color.FromArgb(245, 250, 250, 252));
                float u = r.Width;
                Text2(DateTime.Now.ToString("ddd").ToUpper(), new RectangleF(r.X, r.Y + u * 0.13f, u, u * 0.22f), u * 0.17f, FontStyle.Bold, Color.FromArgb(214, 62, 40), StringAlignment.Center);
                Text2(DateTime.Now.Day.ToString(), new RectangleF(r.X, r.Y + u * 0.33f, u, u * 0.54f), u * 0.44f, FontStyle.Regular, Color.FromArgb(28, 32, 46), StringAlignment.Center);
                return;
            }
            if (it.Kind == Kind.Net)
            {
                Tile(r, Color.FromArgb(225, 24, 27, 40));
                float u = r.Width;
                NetLine(r, u * 0.20f, Stats.Down, 1, Color.FromArgb(94, 206, 255));
                NetLine(r, u * 0.51f, Stats.Up, -1, Color.FromArgb(255, 176, 84));
                return;
            }
            if (it.Kind == Kind.Disk || it.Kind == Kind.Day)
            {
                bool dk = it.Kind == Kind.Disk;
                float v = dk ? Stats.Disk : (float)DateTime.Now.TimeOfDay.TotalDays, u = r.Width;
                Tile(r, Color.FromArgb(225, 24, 27, 40));
                Ring(r, u * 0.31f, v, dk ? Color.FromArgb(120, 226, 150) : Color.FromArgb(255, 200, 88));
                Text2((int)(v * 100) + "", r, u * 0.24f, FontStyle.Bold, Color.White, StringAlignment.Center);
                return;
            }
            if (it.Kind == Kind.Git) { Tile(r, Color.FromArgb(225, 24, 27, 40)); int[][] q = GitHub.Days; Text2(q == null ? "{ }" : q[6][0].ToString(), new RectangleF(r.X, r.Y + r.Width * .12f, r.Width, r.Width * .46f), r.Width * 0.36f, FontStyle.Bold, Color.White, StringAlignment.Center); Text2("commits", new RectangleF(r.X, r.Y + r.Width * .55f, r.Width, r.Width * .28f), r.Width * 0.17f, FontStyle.Regular, Color.FromArgb(190, 255, 255, 255), StringAlignment.Center); return; }
            if (it.Kind == Kind.Weather) { Weather.Report w = Weather.Now; if (w != null) { Weather.Icon(G, w.Code, w.Day, new RectangleF(r.X + r.Width * .2f, r.Y, r.Width * .6f, r.Width * .6f)); Text2(w.Temp + "\u00B0", new RectangleF(r.X, r.Y + r.Width * .56f, r.Width, r.Width * .4f), r.Width * 0.3f, FontStyle.Bold, t.Text, StringAlignment.Center); } return; }
            if (it.Kind == Kind.Sys) { Tile(r, Color.FromArgb(225, 24, 27, 40)); Switches.Icon(G, 0, new RectangleF(r.X + r.Width * .3f, r.Y + r.Width * .16f, r.Width * .4f, r.Width * .4f), Color.White, 1, Dpi); Text2(Stats.Battery < 0 ? "" : (int)Math.Round(Stats.Battery * 100) + "%", new RectangleF(r.X, r.Y + r.Width * .56f, r.Width, r.Width * .3f), r.Width * 0.24f, FontStyle.Bold, Color.White, StringAlignment.Center); return; }
            if (it.Kind == Kind.Tray)
            {
                Tile(r, Color.FromArgb(225, 24, 27, 40)); float u = r.Width, cx = r.X + u / 2, cy = r.Y + u / 2, k = u * 0.17f;
                using (Pen n = new Pen(Color.White, u * 0.075f)) { n.StartCap = n.EndCap = LineCap.Round; n.LineJoin = LineJoin.Round; G.DrawLines(n, new PointF[] { new PointF(cx - k, cy - k * 0.1f), new PointF(cx, cy - k * 1.05f), new PointF(cx + k, cy - k * 0.1f) }); }
                using (SolidBrush b = new SolidBrush(t.Accent)) for (int i = -1; i <= 1; i++) G.FillEllipse(b, cx + i * k * 1.05f - u * 0.045f, cy + k * 0.75f, u * 0.09f, u * 0.09f);
                return;
            }
            if (it.Kind == Kind.Bell)
            {
                Tile(r, Color.FromArgb(225, 24, 27, 40)); float u = r.Width, cx = r.X + u / 2, cy = r.Y + u * 0.47f, k = u * 0.19f;
                using (GraphicsPath q = new GraphicsPath()) using (SolidBrush b = new SolidBrush(it.Unread > 0 ? Theme.Mix(t.Accent, Color.White, 0.25f) : Color.White))
                {
                    q.AddArc(cx - k, cy - k * 1.35f, k * 2, k * 2, 180, 180); q.AddBezier(cx + k, cy - k * 0.35f, cx + k, cy + k * 0.6f, cx + k * 1.15f, cy + k * 0.8f, cx + k * 1.45f, cy + k * 1.1f); q.AddLine(cx + k * 1.45f, cy + k * 1.1f, cx - k * 1.45f, cy + k * 1.1f); q.AddBezier(cx - k * 1.45f, cy + k * 1.1f, cx - k * 1.15f, cy + k * 0.8f, cx - k, cy + k * 0.6f, cx - k, cy - k * 0.35f); q.CloseFigure(); G.FillPath(b, q);
                    G.FillEllipse(b, cx - k * 0.22f, cy - k * 1.7f, k * 0.44f, k * 0.6f); G.FillPie(b, cx - k * 0.5f, cy + k * 0.85f, k, k, 0, 180);
                }
                return;
            }
            Bitmap ic;
            if (it.Kind == Kind.Bin)
            {
                ic = IconFor("shell:RecycleBinFolder");
            }
            else ic = IconFor(it.Target);
            if (ic != null) G.DrawImage(ic, r);
            else if (icons.ContainsKey(it.Kind == Kind.Bin ? "shell:RecycleBinFolder" : it.Target)) DrawLetter(r, it.Name, t);
            else Tile(r, Color.FromArgb(40, t.Text));          // still loading
        }

        void DrawMark(Item it, Theme t)
        {
            RectangleF r = it.Rect;
            if (it.Windows.Count > 0 && Settings.Marker < 2)
            {
                bool active = it.Windows.Contains(lastForeground), line = Settings.Marker == 1;
                float d = S * (line ? 0.07f : 0.09f), dw = line ? r.Width * (active ? 0.8f : 0.45f) : active ? d * 3.2f : d;
                RectangleF q = it.Mark, dot = upright ? new RectangleF(q.X, q.Y + (q.Height - dw) / 2, q.Width, dw) : new RectangleF(q.X + (q.Width - dw) / 2, q.Y, dw, q.Height);
                using (GraphicsPath p = Round(dot, d / 2))
                using (SolidBrush b = new SolidBrush(active ? t.Accent : Color.FromArgb(190, t.Text))) G.FillPath(b, p);
            }
        }

        void Tile(RectangleF r, Color c)
        {
            if (Settings.Isle && c.R < 60 && c.A > 200) return;      // the pill itself is the background
            using (GraphicsPath p = Round(RectangleF.Inflate(r, -r.Width * 0.06f, -r.Width * 0.06f), r.Width * 0.24f))
            using (SolidBrush b = new SolidBrush(c)) G.FillPath(b, p);
        }

        void NetLine(RectangleF r, float dy, float v, int dir, Color c)
        {
            float u = r.Width, cx = r.X + u * 0.21f, cy = r.Y + dy + u * 0.15f, a = u * 0.07f;
            using (SolidBrush b = new SolidBrush(c))
                G.FillPolygon(b, new PointF[] { new PointF(cx - a, cy - a * dir * 0.8f), new PointF(cx + a, cy - a * dir * 0.8f), new PointF(cx, cy + a * dir) });
            Text2(Stats.Speed(v), new RectangleF(r.X + u * 0.26f, r.Y + dy, u * 0.66f, u * 0.3f), u * 0.215f, FontStyle.Bold, Color.White, StringAlignment.Far);
        }

        void DrawLetter(RectangleF r, string name, Theme t)
        {
            RectangleF q = RectangleF.Inflate(r, -r.Width * 0.06f, -r.Width * 0.06f);
            using (GraphicsPath p = Round(q, r.Width * 0.24f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(200, t.Accent))) G.FillPath(b, p);
            Text2(string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpper(), r, r.Width * 0.42f, FontStyle.Bold, Color.White, StringAlignment.Center);
        }

        void Text2(string s, RectangleF r, float px, FontStyle st, Color c, StringAlignment al)
        {
            using (Font f = new Font("Segoe UI", px, st, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = al; sf.LineAlignment = StringAlignment.Center;
                G.DrawString(s, f, b, r, sf);
            }
        }

        void DrawStart(RectangleF r, Theme t)
        {
            float u = r.Width;
            if (!Settings.Isle) using (GraphicsPath p = Round(RectangleF.Inflate(r, -u * 0.06f, -u * 0.06f), u * 0.24f))
            using (LinearGradientBrush b = new LinearGradientBrush(r, ControlPaint.Light(t.Accent, 0.4f), ControlPaint.Dark(t.Accent, 0.05f), 60f)) G.FillPath(b, p);
            Bitmap sign = StartSign.Pic; if (sign != null) { float k = u * (Settings.Isle ? 0.62f : 0.48f); InterpolationMode im = G.InterpolationMode; G.InterpolationMode = InterpolationMode.HighQualityBicubic; G.DrawImage(sign, new RectangleF(r.X + (u - k) / 2, r.Y + (u - k) / 2, k, k)); G.InterpolationMode = im; return; }
            if (StartSign.Font != "")
            {
                using (GraphicsPath p = new GraphicsPath()) using (FontFamily ff = new FontFamily(StartSign.Font)) using (SolidBrush b = new SolidBrush(Color.White))
                {
                    p.AddString(((char)StartSign.Code).ToString(), ff, 0, 100, new PointF(0, 0), StringFormat.GenericTypographic); RectangleF q = p.GetBounds();
                    if (q.Width > 1) { float k = u * (Settings.Isle ? 0.62f : 0.46f) / Math.Max(q.Width, q.Height); using (Matrix m = new Matrix(k, 0, 0, k, r.X + u / 2 - (q.X + q.Width / 2) * k, r.Y + u / 2 - (q.Y + q.Height / 2) * k)) p.Transform(m); G.FillPath(b, p); return; }
                }
            }
            else StartSign.Find(delegate { dirty = true; });
            float d = u * 0.13f, g = u * 0.21f;                  // a 3 x 3 grid of dots
            using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 255, 255, 255)))
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        G.FillEllipse(b, r.X + u / 2 + i * g - d / 2, r.Y + u / 2 + j * g - d / 2, d, d);
        }

        void DrawClock(RectangleF r, Theme t)
        {
            DateTime now = DateTime.Now;
            if (Settings.ClockStyle == 1)
            {
                Tile(r, Color.FromArgb(225, 24, 27, 40));
                float k = r.Width;
                Text2(now.ToString(Settings.Hours24 ? "HH" : "hh"), new RectangleF(r.X, r.Y + k * 0.12f, k, k * 0.40f), k * 0.36f, FontStyle.Bold, Color.White, StringAlignment.Center);
                Text2(now.ToString("mm"), new RectangleF(r.X, r.Y + k * 0.47f, k, k * 0.40f), k * 0.36f, FontStyle.Bold, t.Accent, StringAlignment.Center);
                return;
            }
            float u = r.Width, cx = r.X + u / 2, cy = r.Y + u / 2;
            RectangleF f = RectangleF.Inflate(r, -u * 0.06f, -u * 0.06f);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(245, 250, 250, 252))) G.FillEllipse(b, f);
            for (int i = 0; i < 12; i++) Hand(cx, cy, i * 30, u * (i % 3 == 0 ? 0.31f : 0.35f), u * 0.385f, u * 0.028f, Color.FromArgb(150, 40, 44, 60));
            Hand(cx, cy, (now.Hour % 12 + now.Minute / 60f) * 30, 0, u * 0.21f, u * 0.062f, Color.FromArgb(28, 32, 46));
            Hand(cx, cy, now.Minute * 6 + now.Second / 10f, 0, u * 0.31f, u * 0.046f, Color.FromArgb(28, 32, 46));
            Hand(cx, cy, now.Second * 6, -u * 0.06f, u * 0.33f, u * 0.02f, Color.FromArgb(232, 84, 48));
        }

        void Hand(float cx, float cy, float deg, float from, float to, float th, Color c)
        {
            double a = (deg - 90) * Math.PI / 180;
            float dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
            using (Pen p = new Pen(c, th))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                G.DrawLine(p, cx + dx * from, cy + dy * from, cx + dx * to, cy + dy * to);
            }
        }

        void DrawMeter(RectangleF r, Theme t)
        {
            float u = r.Width;
            using (GraphicsPath p = Round(RectangleF.Inflate(r, -u * 0.06f, -u * 0.06f), u * 0.24f))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(225, 24, 27, 40))) G.FillPath(b, p);
            Ring(r, u * 0.31f, Stats.Cpu, Color.FromArgb(255, 122, 92));
            Ring(r, u * 0.18f, Stats.Ram, Color.FromArgb(94, 206, 255));
        }

        void Ring(RectangleF r, float rad, float v, Color c)
        {
            float th = r.Width * 0.085f;
            RectangleF q = new RectangleF(r.X + r.Width / 2 - rad, r.Y + r.Height / 2 - rad, rad * 2, rad * 2);
            using (Pen p = new Pen(Color.FromArgb(60, c), th)) G.DrawEllipse(p, q);
            using (Pen p = new Pen(c, th))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                G.DrawArc(p, q, -90, Math.Max(1, 360 * v));
            }
        }

        string LabelOf(Item i)
        {
            if (i.Kind == Kind.Clock) return DateTime.Now.ToString((Settings.Hours24 ? "HH:mm" : "h:mm tt") + ", ddd d MMM");
            if (i.Kind == Kind.Meter) return "CPU " + (int)(Stats.Cpu * 100) + "%   RAM " + (int)(Stats.Ram * 100) + "%";
            if (i.Kind == Kind.Battery) return (Stats.Charging ? "Charging, " : "Battery ") + (int)Math.Round(Stats.Battery * 100) + "%";
            if (i.Kind == Kind.Cpu) return "CPU " + (int)(Stats.Cpu * 100) + "%: open Task Manager";
            if (i.Kind == Kind.Ram) return "RAM " + (int)(Stats.Ram * 100) + "%: open Task Manager";
            if (i.Kind == Kind.Water) return "Click to add " + Settings.WaterCup + " ml";
            if (i.Kind == Kind.Sys) return (Switches.Network != "" ? Switches.Network + "   " : "") + "Quick settings";
            if (i.Kind == Kind.Bell) return Notices.Access != 1 ? "Notifications" : i.Unread > 0 ? i.Unread + (i.Unread == 1 ? " new notification" : " new notifications") : Notices.All.Count > 0 ? "Notifications" : "No notifications";
            if (i.Kind == Kind.Colors) return "Pick a colour from the screen";
            if (i.Kind == Kind.Music) { Song q = NowPlaying.Current; return q == null ? "Nothing playing" : q.Title + (q.Artist == "" ? "" : "  \u00B7  " + q.Artist); }
            if (i.Kind == Kind.Date) return DateTime.Now.ToString("dddd, d MMMM yyyy");
            if (i.Kind == Kind.Net) return "Down " + Stats.Speed(Stats.Down) + "B/s   Up " + Stats.Speed(Stats.Up) + "B/s";
            if (i.Kind == Kind.Git) { int[][] q = GitHub.Days; if (Settings.GitName == "") return "Click to add your GitHub name"; if (q == null) return "GitHub: " + (GitHub.Problem == "" ? "loading" : GitHub.Problem); int all = 0; foreach (int[] d in q) all += d[0]; return Settings.GitName + ": " + q[6][0] + " today, " + all + " in 7 days"; }
            if (i.Kind == Kind.Weather) { Weather.Report w = Weather.Now; return w == null ? "Weather" : w.Place + ", " + Weather.Words(w.Code).ToLower() + ", high " + w.Hi + "\u00B0, low " + w.Lo + "\u00B0"; }
            if (i.Kind == Kind.Disk) return "Disk " + (int)(Stats.Disk * 100) + "% used, " + Stats.DiskFree / 1073741824 + " GB free";
            if (i.Kind == Kind.Day) return (int)(DateTime.Now.TimeOfDay.TotalDays * 100) + "% of today is over";
            return i.Name;
        }

        void DrawLabel(Item i, Theme t)
        {
            if (DockPanel.Up) return;
            string s = LabelOf(i);
            SizeF m = G.MeasureString(s, labelFont);
            float w = m.Width + Px(16), h = m.Height + Px(8);
            float x = i.Rect.X + (i.Rect.Width - w) / 2, y = i.Rect.Y + (i.Rect.Height - h) / 2;
            if (side == 0) y = i.Rect.Y - h - Px(7); else if (side == 3) y = i.Rect.Bottom + Px(7); else if (side == 1) x = i.Rect.Right + Px(10); else x = i.Rect.X - w - Px(10);
            RectangleF r = new RectangleF(Math.Max(2, Math.Min(win.Width - w - 2, x)), Math.Max(1, Math.Min(win.Height - h - 1, y)), w, h);
            using (GraphicsPath p = Round(r, Px(8)))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(235, 22, 25, 36))) G.FillPath(b, p);
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = sf.LineAlignment = StringAlignment.Center;
                G.DrawString(s, labelFont, Brushes.White, r, sf);
            }
        }

        // ------------------------------------------------ mouse
        Item At(Point p)
        {
            foreach (Item i in items)
            {
                RectangleF q = i.Rect; float a = Space / 2, d = S * 0.24f;
                if (upright) q.Inflate(d, a); else q.Inflate(a, d);
                if (i.Kind != Kind.Gap && q.Contains(p)) return i;
            }
            return null;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            pressed = At(e.Location); pressAt = e.Location; dragging = false; startWas = App.StartOpen();
            // Pinned apps change places when dragged; anything else moves the whole dock.
            carry = e.Button == MouseButtons.Left && Settings.DockDrag && (pressed == null || !pressed.Pinned && !Settings.Isle);
            carried = false; carryAt = Cursor.Position;
        }

        bool carry, carried; Point carryAt;

        void CarryTo(Point c)
        {
            Rectangle b = Screen.PrimaryScreen.WorkingArea;
            // the nearest edge wins, with a little stickiness so it does not flip back and forth
            float[] d = { b.Bottom - c.Y, c.X - b.Left, b.Right - c.X, c.Y - b.Top };
            d[Settings.Edge] -= Px(60);
            int best = 0;
            for (int i = 1; i < 4; i++) if (d[i] < d[best]) best = i;
            bool up = best == 1 || best == 2;
            float len = upright ? plateRest.Height : plateRest.Width, room = up ? b.Height : b.Width, at = up ? c.Y - b.Top : c.X - b.Left;
            float free = Math.Max(1, room - len - Px(16));
            int pos = (int)Math.Max(0, Math.Min(1000, (at - len / 2 - Px(8)) * 1000 / free));
            if (Math.Abs(at - room / 2) < Px(24)) pos = 500;     // snaps to the middle
            if (best == Settings.Edge && pos == Settings.DockPos) return;
            Settings.Edge = best; Settings.DockPos = pos;
            signature = ""; Compose(others); dirty = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Fast(true);                                        // react at once instead of at the next slow check
            if (carry && e.Button == MouseButtons.Left)
            {
                Point p = Cursor.Position;
                if (!carried && Math.Abs(p.X - carryAt.X) + Math.Abs(p.Y - carryAt.Y) > Px(12)) carried = true;
                if (carried) CarryTo(p);
                return;
            }
            if (Settings.Isle && e.Button == MouseButtons.Left && pressed != null && pressed.Kind != Kind.App && pressed.Kind != Kind.Gap)
            {
                if (held == null && Math.Abs(e.X - pressAt.X) + Math.Abs(e.Y - pressAt.Y) < Px(9)) return;
                dragging = true; held = pressed; Aim(e.Location); dirty = true; return;
            }
            if (e.Button != MouseButtons.Left || pressed == null || !pressed.Pinned) return;
            if (!dragging && Math.Abs(Along(e.Location) - Along(pressAt)) < S * 0.45f) return;
            dragging = true;
            Item o = At(e.Location);
            if (o == null || o == pressed || !o.Pinned) return;
            int to = pins.IndexOf(o);
            // swap only once the cursor is past the middle, so the two icons don't flicker
            bool right = to > pins.IndexOf(pressed);
            float mid = upright ? o.Rect.Y + o.Rect.Height / 2 : o.Rect.X + o.Rect.Width / 2, at = Along(e.Location);
            if (right ? at < mid : at > mid) return;
            pins.Remove(pressed); pins.Insert(to, pressed);
            SavePins();
            Second();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = dragging || carried; dragging = false; if (held != null) { Land(); pressed = null; carry = carried = false; return; }
            if (carried) Settings.Save();
            carry = carried = false;
            Item i = At(e.Location);
            // The icon may have grown or shifted under a still mouse, so trust the one that was pressed.
            if (pressed != null && Math.Abs(e.X - pressAt.X) < S * 0.45f && Math.Abs(e.Y - pressAt.Y) < S * 0.6f) i = pressed;
            Item down = pressed; pressed = null;
            if (was) return;
            if (i != null && i.Kind == Kind.Gap) i = null; if (down != null && down.Kind == Kind.Gap) down = null;
            if (e.Button == MouseButtons.Right) { ShowMenu(i, e.Location); return; }
            if (i == null && down == null && e.Button == MouseButtons.Left && Math.Abs(e.X - pressAt.X) + Math.Abs(e.Y - pressAt.Y) < 8) { ShowMenu(null, e.Location); return; }      // an empty part of the dock
            if (i == null || i != down) return;
            Burst(i.Rect); Fast(true);
            previewFor = i; previewAt = DateTime.Now.AddMilliseconds(1200);   // no preview right after a click
            if (preview != null) preview.Shut();
            if (e.Button == MouseButtons.Middle && i.Kind == Kind.App) { Launch(i); return; }
            if (e.Button == MouseButtons.Left) Click2(i);
        }

        Rectangle app2; bool startWas;
        void Click2(Item i)
        {
            switch (i.Kind)
            {
                case Kind.Start: if (Settings.StartStyle == 2) App.WindowsStart(startWas); else app.Launcher.Toggle(); return;
                case Kind.Clock:
                case Kind.Date:
                case Kind.Day: Rectangle cr = Rectangle.Round(i.Rect); cr.Offset(win.Location); app2 = cr; App.Me.Later(new Action(delegate { DockPanel.Toggle(typeof(CalendarPanel), delegate { return new CalendarPanel(app2); }); })); return;
                case Kind.Weather: Rectangle wr = Rectangle.Round(i.Rect); wr.Offset(win.Location); app2 = wr; App.Me.Later(new Action(delegate { DockPanel.Toggle(typeof(WeatherPanel), delegate { return new WeatherPanel(app2); }); })); return;
                case Kind.Git: if (Settings.GitName == "" || GitHub.Problem == "Name not found") Ask.GitHub2(); else { Rectangle gr = Rectangle.Round(i.Rect); gr.Offset(win.Location); app2 = gr; App.Me.Later(new Action(delegate { DockPanel.Toggle(typeof(GitPanel), delegate { return new GitPanel(app2); }); })); } return;
                case Kind.Net: Shell.OpenSoon("ms-settings:network"); return;
                case Kind.Disk: Shell.OpenSoon("ms-settings:storagesense"); return;
                case Kind.Cpu:
                case Kind.Ram:
                case Kind.Meter: Shell.OpenSoon("taskmgr.exe"); return;
                case Kind.Battery: Shell.OpenSoon("ms-settings:powersleep"); return;
                case Kind.Music: int sk = -1; for (int k = 0; k < 3; k++) if (songKeys[k].Contains(pressAt)) sk = k; if (sk < 0) { Rectangle mr = Rectangle.Round(i.Rect); mr.Offset(win.Location); app2 = mr; App.Me.Later(new Action(delegate { DockPanel.Toggle(typeof(MusicPanel), delegate { return new MusicPanel(app2); }); })); return; } NowPlaying.Command(sk); dirty = true; return;
                case Kind.Water: Water.Add(Settings.WaterCup); Desk.Sync(false); dirty = true; return;
                case Kind.Colors: ColourClick(i, PointToClient(Cursor.Position)); return;
                case Kind.Tray: Rectangle tr = Rectangle.Round(i.Rect); tr.Offset(win.Location); app2 = tr; App.Me.Later(new Action(delegate { DockPanel.Toggle(typeof(QuietPanel), delegate { return new QuietPanel(app2); }); })); return;
                case Kind.Sys: App.Me.Later(new Action(delegate { Native.TapWith(0x5B, 0x41); })); return;          // Windows' own quick settings: Win + A
                case Kind.Bell:
                    if (Settings.BellWindows) { Notices.Seen(); bell.Unread = 0; dirty = true; }
                    if (Settings.BellWindows || Notices.Access != 1) { App.Me.Later(new Action(Notices.Windows2)); return; }      // Windows does not let us read them: show its own panel
                    Rectangle br = Rectangle.Round(i.Rect); br.Offset(win.Location); app2 = br; App.Me.Later(new Action(delegate { DockPanel.Toggle(typeof(NoticePanel), delegate { return new NoticePanel(app2); }); })); return;
                case Kind.Bin: Shell.OpenSoon("shell:RecycleBinFolder"); return;
            }
            i.Windows.RemoveAll(delegate(IntPtr h) { return !Native.IsWindow(h); });
            if (i.Windows.Count == 0) { Launch(i); return; }
            int at = i.Windows.IndexOf(lastForeground);
            if (at >= 0 && !Native.IsIconic(lastForeground))
            {
                if (i.Windows.Count == 1) { Native.ShowWindowAsync(lastForeground, 6); return; }
                // several windows: go through them in a fixed order
                List<IntPtr> order = new List<IntPtr>(i.Windows);
                order.Sort(delegate(IntPtr a, IntPtr b) { return a.ToInt64().CompareTo(b.ToInt64()); });
                Shell.Activate(order[(order.IndexOf(lastForeground) + 1) % order.Count]);
            }
            else Shell.Activate(i.Windows[0]);
        }

        void Launch(Item i)
        {
            i.Bounce = DateTime.Now;
            Shell.OpenSoon(i.Target, i.Name);
            Fast(true);
        }

        void ShowMenu(Item i, Point at)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            if (i != null && i.Kind == Kind.Start) { WinTools(m.Items); Open3(m, at); return; }
            if (i != null && i.Kind == Kind.App)
            {
                Item it = i;
                foreach (IntPtr h in it.Windows)
                {
                    IntPtr hh = h;
                    string s = Shell.Title(h).Replace("&", "&&");
                    if (s.Length > 46) s = s.Substring(0, 45) + "...";
                    m.Items.Add(s, null, delegate { Shell.Activate(hh); });
                }
                if (it.Windows.Count > 0) m.Items.Add(new ToolStripSeparator());
                m.Items.Add(it.Windows.Count > 0 ? "Open new window" : "Open", null, delegate { Launch(it); });
                if (it.Pinned) m.Items.Add("Remove from dock", null, delegate { pins.Remove(it); SavePins(); Second(); });
                else m.Items.Add("Keep in dock", null, delegate { Pin(it.Target); });
                if (it.Windows.Count > 0)
                    m.Items.Add(it.Windows.Count > 1 ? "Close all windows" : "Close window", null, delegate
                    {
                        foreach (IntPtr h in it.Windows) Native.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);
                    });
                m.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem set = new ToolStripMenuItem("Dock settings");
                app.AddSettings(set.DropDownItems);
                m.Items.Add(set);
            }
            if (i != null && i.Kind == Kind.App) m.Items.Add("Task Manager", null, delegate { Shell.OpenSoon("taskmgr.exe", "Task Manager"); });
            else
            {
                m.Items.Add("Task Manager", null, delegate { Shell.OpenSoon("taskmgr.exe", "Task Manager"); });
                if (Settings.LiveKind > 0) m.Items.Add(LiveWall.Playing ? "Turn live wallpaper off" : "Turn live wallpaper on", null, delegate { app.Key(33); });
                m.Items.Add("Taskbar settings", null, delegate { Shell.OpenSoon("ms-settings:taskbar", "Taskbar settings"); });
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add("Dock settings", null, delegate { app.OpenSettings(); });
                ToolStripMenuItem more = new ToolStripMenuItem("More dock options"); app.AddSettings(more.DropDownItems); more.DropDownItems.RemoveAt(0); more.DropDownItems.RemoveAt(0); m.Items.Add(more);
            }
            Open3(m, at);
        }

        // The same list as Windows' own right-click menu on Start. Built here, because that one hangs on the hidden taskbar.
        void WinTools(ToolStripItemCollection m)
        {
            string term = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\wt.exe"); if (!File.Exists(term)) term = "powershell.exe";
            string[,] a = { { "Installed apps", "ms-settings:appsfeatures" }, { "Mobility Center", "mblctr.exe" }, { "Power options", "ms-settings:powersleep" }, { "Event Viewer", "eventvwr.msc" }, { "Device Manager", "devmgmt.msc" }, { "Network connections", "ms-settings:network" }, { "Disk Management", "diskmgmt.msc" }, { "Computer Management", "compmgmt.msc" }, { "System", "ms-settings:about" }, { "", "" },
                            { "Terminal", term }, { "Terminal (Admin)", "*" + term }, { "", "" }, { "Task Manager", "taskmgr.exe" }, { "Settings", "ms-settings:" }, { "File Explorer", "explorer.exe" }, { "Search", "+83" }, { "Run", "+82" }, { "", "" } };
            for (int i = 0; i < a.GetLength(0); i++)
            {
                string n = a[i, 0], t = a[i, 1]; if (n == "") { m.Add(new ToolStripSeparator()); continue; }
                m.Add(n, null, delegate
                {
                    if (t[0] == '+') { byte k = byte.Parse(t.Substring(1)); App.Me.Later(new Action(delegate { Native.TapWith(0x5B, k); })); return; }
                    if (t[0] != '*') { Shell.OpenSoon(t, n); return; }
                    ThreadPool.QueueUserWorkItem(delegate { try { ProcessStartInfo p = new ProcessStartInfo(t.Substring(1)); p.UseShellExecute = true; p.Verb = "runas"; using (Process.Start(p)) { } } catch (System.ComponentModel.Win32Exception) { } });      // the person may say No
                });
            }
            ToolStripMenuItem off = new ToolStripMenuItem("Shut down or sign out");
            off.DropDownItems.Add("Sign out", null, delegate { ProcessStartInfo p = new ProcessStartInfo("shutdown.exe", "/l"); p.CreateNoWindow = true; p.UseShellExecute = false; using (Process.Start(p)) { } });
            string[] names = { "Lock", "Sleep", "Restart", "Shut down" }; for (int i = 0; i < 4; i++) { int k = i; off.DropDownItems.Add(names[i], null, delegate { Power.Do(k); }); }
            m.Add(off); m.Add("Desktop", null, delegate { App.Me.Later(new Action(delegate { Native.TapWith(0x5B, 0x44); })); }); m.Add(new ToolStripSeparator());
            m.Add("All apps in SKDock", null, delegate { App.Me.Later(new Action(delegate { app.Launcher.Toggle(true); })); });
        }

        void Open3(ContextMenuStrip m, Point at)
        {
            App.MenuOpen = true;
            m.Closed += delegate { App.MenuOpen = false; BeginInvoke(new Action(m.Dispose)); };
            Native.SetForegroundWindow(Handle);           // so a click elsewhere closes the menu
            m.Show(this, at, side == 3 || side == 1 ? ToolStripDropDownDirection.BelowRight : side == 2 ? ToolStripDropDownDirection.BelowLeft : ToolStripDropDownDirection.AboveRight);
        }

        // Scroll over an app to step through its windows, anywhere else on the dock for the volume.
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (!Settings.Wheel) return;
            Item i = At(PointToClient(Cursor.Position));
            if (i != null && i.Kind == Kind.App && i.Windows.Count > 0)
            {
                List<IntPtr> o = new List<IntPtr>(i.Windows);
                o.Sort(delegate(IntPtr a, IntPtr b) { return a.ToInt64().CompareTo(b.ToInt64()); });
                int at = o.IndexOf(lastForeground);
                Shell.Activate(o[at < 0 ? 0 : (at + (e.Delta > 0 ? -1 : 1) + o.Count) % o.Count]);
            }
            else Native.Tap(e.Delta > 0 ? (byte)0xAF : (byte)0xAE);
        }

        public List<KeyValuePair<string, string>> Quick() { List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>(); foreach (Item p in pins) l.Add(new KeyValuePair<string, string>(p.Target, p.Name)); return l; }
        // Ctrl + Alt + number
        public void Press(int number)
        {
            if (number < pins.Count) { Item i = pins[number]; Burst(i.Rect); Click2(i); Fast(true); }
        }

        void SavePins()
        {
            Settings.Pins.Clear();
            foreach (Item p in pins) Settings.Pins.Add(p.Target);
            Settings.Save();
        }

        public void Pin(string target)
        {
            string real = Shell.Resolve(target);
            foreach (Item p in pins) if (p.Key == Shell.KeyOf(real)) return;
            pins.Add(MakePin(real));
            SavePins();
            Second();
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { if (preview != null) preview.Dispose(); ActiveEdge.Clear(); base.OnFormClosed(e); }

        protected override void OnDragEnter(DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None;
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            string[] f = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (f != null) foreach (string s in f) Pin(s);
        }
    }

    // Windows notes which apps use the microphone and the camera; an app without an end time is using it now.
    static class Peek
    {
        public static volatile bool Mic, Cam; static int at = -100000, busy;
        public static void Tick()
        {
            if (!Settings.NotchPeek) { Mic = Cam = false; return; }
            if (Environment.TickCount - at < 2500 || Interlocked.CompareExchange(ref busy, 1, 0) != 0) return; at = Environment.TickCount;
            ThreadPool.QueueUserWorkItem(delegate { try { Mic = Used("microphone"); Cam = Used("webcam"); } catch { } finally { busy = 0; } });
        }
        static bool Used(string what)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\" + what)) return k != null && Any(k, 0);
        }
        static bool Any(RegistryKey k, int deep)
        {
            foreach (string n in k.GetSubKeyNames())
                using (RegistryKey q = k.OpenSubKey(n))
                {
                    if (q == null || n.IndexOf("skdock", StringComparison.OrdinalIgnoreCase) >= 0) continue; object a = q.GetValue("LastUsedTimeStart"), b = q.GetValue("LastUsedTimeStop");
                    if (a is long && b is long && (long)a != 0 && (long)b == 0) return true; if (deep < 1 && Any(q, deep + 1)) return true;
                }
            return false;
        }
    }

    // The little companion, drawn for the notch and for the notification banner.
    static class Pet
    {
        static Color A(float a, Color c) { return Color.FromArgb((int)(Math.Max(0, Math.Min(1, a)) * c.A), c); }
        public static void Draw(Graphics G, RectangleF r, float a, Point m, bool song, ref int hopAt)
        {
            Color acc = Theme.Current.Accent; float u = Math.Min(r.Width, r.Height) / 2, cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2; bool tired = Stats.Battery >= 0 && Stats.Battery < 0.205f && !Stats.Charging;
            int t = Environment.TickCount; float lift = song ? (float)Math.Abs(Math.Sin(t / 300.0)) * u * 0.12f : (float)Math.Sin(t / 900.0) * u * 0.04f, sq = 1; if (hopAt != 0) { float h = (t - hopAt) / 520f; if (h >= 1) hopAt = 0; else { lift += (float)Math.Sin(h * Math.PI) * u * 0.42f; sq = 1 + 0.12f * (float)Math.Sin(h * Math.PI * 3); } } cy -= lift;
            float bw = u * 0.82f / sq, bh = u * 0.80f * sq;
            using (GraphicsPath p = new GraphicsPath())         // a drop: round below, a soft tip above
            {
                p.AddBezier(cx, cy - bh * 1.18f, cx + bw * 0.34f, cy - bh * 0.78f, cx + bw, cy - bh * 0.46f, cx + bw, cy + bh * 0.16f); p.AddBezier(cx + bw, cy + bh * 0.16f, cx + bw, cy + bh * 0.72f, cx + bw * 0.55f, cy + bh, cx, cy + bh); p.AddBezier(cx, cy + bh, cx - bw * 0.55f, cy + bh, cx - bw, cy + bh * 0.72f, cx - bw, cy + bh * 0.16f); p.AddBezier(cx - bw, cy + bh * 0.16f, cx - bw, cy - bh * 0.46f, cx - bw * 0.34f, cy - bh * 0.78f, cx, cy - bh * 1.18f); p.CloseFigure();
                RectangleF bb = RectangleF.Inflate(p.GetBounds(), 2, 2); using (LinearGradientBrush b = new LinearGradientBrush(bb, A(a, Theme.Mix(acc, Color.White, 0.62f)), A(a, Theme.Mix(acc, Color.White, 0.08f)), 70f)) G.FillPath(b, p);
                using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(150, 255, 255, 255)))) G.FillEllipse(b, cx - bw * 0.52f, cy - bh * 0.42f, bw * 0.26f, bh * 0.18f);
            }
            float dx = m.X - cx, dy = m.Y - cy, dl = (float)Math.Sqrt(dx * dx + dy * dy); if (dl > 1) { dx /= dl; dy /= dl; } float look = Math.Min(1, dl / (u * 3)) * u * 0.10f; bool shut = tired || t % 4300 < 130; Color ink = Color.FromArgb(18, 20, 36);
            using (SolidBrush b = new SolidBrush(A(a, ink))) using (Pen p = new Pen(A(a, ink), Math.Max(1.2f, u * 0.09f)))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                for (int i = -1; i <= 1; i += 2) { float ex = cx + i * bw * 0.34f + dx * look, ey = cy + bh * 0.10f + dy * look; if (shut) G.DrawLine(p, ex - u * 0.10f, ey, ex + u * 0.10f, ey); else G.FillEllipse(b, ex - u * 0.085f, ey - u * 0.13f, u * 0.17f, u * 0.26f); }
                float mw = u * (song || hopAt != 0 ? 0.30f : 0.20f); G.DrawArc(p, cx - mw / 2 + dx * look, cy + bh * 0.26f + dy * look * 0.6f, mw, mw * 0.72f, 20, 140);
                if (song) { using (Pen q = new Pen(A(a, Color.White), u * 0.11f)) G.DrawArc(q, cx - bw * 1.02f, cy - bh * 0.98f, bw * 2.04f, bh * 1.9f, 200, 140); using (SolidBrush w = new SolidBrush(A(a, Color.White))) for (int i = -1; i <= 1; i += 2) using (GraphicsPath q = GlassWindow.Round(new RectangleF(cx + i * bw * 1.0f - u * 0.11f, cy - bh * 0.26f, u * 0.22f, u * 0.42f), u * 0.10f)) G.FillPath(w, q); }
            }
        }
    }

    // The apps that send notifications, and what the user wants from each. Windows keeps a list of them; apps seen here are remembered too.
    static class NoteApps
    {
        public class One { public string Id, Name; }
        static readonly Dictionary<string, string> seen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); static bool read; static int busy;
        public static volatile List<One> All = new List<One>(); public static volatile bool Ready;
        static string File2 { get { return Path.Combine(Settings.Dir, "noteapps.txt"); } }
        static string Key(string id, string name) { return (string.IsNullOrEmpty(id) ? name : id).Replace("|", "").Replace("=", ""); }
        static void Load() { if (read) return; read = true; try { if (File.Exists(File2)) foreach (string l in File.ReadAllLines(File2, Encoding.UTF8)) { int t = l.IndexOf('\t'); if (t > 0) seen[l.Substring(0, t)] = l.Substring(t + 1); } } catch { } }
        public static void Saw(List<Notice> l)
        {
            bool fresh = false; lock (seen) { Load(); foreach (Notice n in l) { string k = Key(n.Target, n.App); if (k != "" && !seen.ContainsKey(k)) { seen[k] = n.App; fresh = true; } }
                if (fresh) try { StringBuilder b = new StringBuilder(); foreach (KeyValuePair<string, string> x in seen) b.Append(x.Key).Append('\t').Append(x.Value).Append("\r\n"); File.WriteAllText(File2, b.ToString(), Encoding.UTF8); } catch { } }
        }
        public static int Rule(string id, string name)
        {
            string k = Key(id, name); foreach (string x in Settings.NoteRules.Split('|')) { int e = x.LastIndexOf('='); if (e > 0 && x.Substring(0, e).Equals(k, StringComparison.OrdinalIgnoreCase)) return x[x.Length - 1] - '0'; } return Settings.NoteDefault;
        }
        public static void Set(string id, int rule)
        {
            List<string> l = new List<string>(); foreach (string x in Settings.NoteRules.Split('|')) { int e = x.LastIndexOf('='); if (e > 0 && !x.Substring(0, e).Equals(id, StringComparison.OrdinalIgnoreCase)) l.Add(x); } if (rule != Settings.NoteDefault) l.Add(id + "=" + rule); Settings.NoteRules = string.Join("|", l.ToArray());
        }
        // Names come from Windows' own list of apps, so this needs a thread of its own.
        public static void Find(Action done)
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            Thread t = new Thread(delegate()
            {
                try
                {
                    Dictionary<string, string> have = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); lock (seen) { Load(); foreach (KeyValuePair<string, string> x in seen) have[x.Key] = x.Value; }
                    List<string> ids = new List<string>(); using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings")) if (k != null) ids.AddRange(k.GetSubKeyNames());
                    foreach (string id in ids) { string q = Key(id, ""); if (q == "" || have.ContainsKey(q)) continue; string n = Shell.AppName(id); if (!string.IsNullOrEmpty(n)) have[q] = n; }
                    List<One> l = new List<One>(); foreach (KeyValuePair<string, string> x in have) { One o = new One(); o.Id = x.Key; o.Name = x.Value; l.Add(o); } l.Sort(delegate(One a, One b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); }); All = l;
                }
                catch (Exception e) { Program.Log(e); }
                Ready = true; busy = 0; done();
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
    }

    // ---------------------------------------------------------------- A notification that grows out of the notch
    class BannerCard { public string App = "", Note = "", Title = "", Text = "", Target = ""; public IntPtr Win; public Notice From; public bool Agent, Hide; public Bitmap Pic; }
    class Banner : GlassWindow
    {
        static Banner me; static readonly List<BannerCard> wait = new List<BannerCard>();
        static void Put(BannerCard c) { lock (wait) { wait.Add(c); if (wait.Count > 12) wait.RemoveAt(0); } try { App.Me.Later(new Action(Next)); } catch { } }
        public static void Add(Notice n, int rule) { if (!Settings.NoteTop) return; BannerCard c = new BannerCard(); c.Hide = rule == 1; c.App = n.App; c.Title = n.Title; c.Text = n.Text; c.Target = n.Target; c.From = n; Put(c); }
        public static void Agent(string app, string project, string what, string text, IntPtr win) { BannerCard c = new BannerCard(); c.Agent = true; c.App = project == "" ? app : project; c.Note = project == "" ? what : app + " " + what; c.Title = text; c.Win = win; Put(c); }
        public static void Say(string who, string text) { BannerCard c = new BannerCard(); c.App = "SKDock"; c.Note = who; int cut = text.IndexOf(". "); c.Title = cut > 0 ? text.Substring(0, cut + 1) : text; c.Text = cut > 0 ? text.Substring(cut + 2) : ""; c.Agent = true; lock (wait) wait.Clear(); if (me != null && me.now != null) me.going = true; Put(c); }
        public static void Sample() { BannerCard c = new BannerCard(); c.App = "SKDock"; c.Note = "example"; c.Title = "This is how a notification looks"; c.Text = "It opens from the notch, waits while your mouse is on it, and then closes by itself."; Put(c); }
        public static void Second() { Next(); if (me != null && me.now != null) me.KeepOnTop(); }
        public static bool Up { get { return me != null && me.now != null; } }
        public static void End() { if (me != null) { me.Close(); me.Dispose(); me = null; } }
        static void Next()
        {
            lock (wait) if (wait.Count == 0) return; if (me != null && me.now != null) return; if (App.Me.Notch.InUse) return;      // not on top of a notch that is being used
            BannerCard c; lock (wait) { c = wait[0]; wait.RemoveAt(0); }
            IntPtr f = Native.GetForegroundWindow(); if (!Settings.NoteFull && Shell.IsFullScreen(f)) return;                     // a game or a film; the bell still keeps it
            if (me == null) { me = new Banner(); me.StartFrames(); } me.Start(c);
        }

        BannerCard now; float open, hold; bool going, over; int born, hop, kept; Rectangle win; RectangleF ok, go; int hot; bool three;
        Banner() { Text = "SKDock notification"; }
        static Color A(float a, Color c) { return Color.FromArgb((int)(Math.Max(0, Math.Min(1, a)) * c.A), c); }
        bool Floats { get { return Settings.Isle && Settings.NotchY > 0 || Settings.NotchY > 0; } }
        void Start(BannerCard c)
        {
            now = c; open = 0; hold = Settings.NoteSecs * (c.Agent ? 1.6f : 1) * 1000; going = false; hop = Environment.TickCount | 1; hot = 0; if ((!Settings.NoteText || c.Hide) && !c.Agent) { c.Title = "New notification"; c.Text = ""; }
            int w = Px(452), x = App.Me.Notch.MidX; Rectangle b = Screen.PrimaryScreen.Bounds; EnsureCanvas(w, Px(190)); three = c.Text != "" && Wide(c.Text, 12.5f, FontStyle.Regular) > Px(452 - 118); bool long2 = c.Text == "" && Wide(c.Title, 15.5f, FontStyle.Bold) > Px(452 - 118);
            tall = Px(c.Text == "" ? (long2 ? 124 : 104) : three ? 142 : 126); two = long2; win = new Rectangle(Math.Max(b.X, Math.Min(b.Right - w, x - w / 2)), b.Y, w, Px(190));
            string t = c.Target; if (t != "") { Thread q = new Thread(delegate() { Bitmap pic = null; try { pic = Shell.GetIcon(t.IndexOf(":\\") == 1 ? t : @"shell:AppsFolder\" + t, Px(24)); } catch { } if (pic != null) try { BeginInvoke(new Action(delegate { if (now == c) c.Pic = pic; else pic.Dispose(); })); } catch (InvalidOperationException) { pic.Dispose(); } }); q.IsBackground = true; q.SetApartmentState(ApartmentState.STA); q.Start(); }
            Paint3(); SetShown(true); Fast(true);
        }
        int tall; bool two;
        float Wide(string t, float px, FontStyle st) { using (Font f = new Font("Segoe UI", px * Dpi, st, GraphicsUnit.Pixel)) return G.MeasureString(t, f).Width; }
        protected override void Frame()
        {
            if (now == null) { Fast(false); return; }
            Point c = Cursor.Position; RectangleF s = Shape(); s.Offset(win.Location); over = s.Contains(c) && open > 0.5f; Point p = new Point(c.X - win.X, c.Y - win.Y); hot = !over ? 0 : ok.Contains(p) ? 1 : go.Contains(p) ? 2 : 0;
            if (!over && !going) { hold -= Ms; if (hold <= 0) going = true; } if (over && hold < 1500) hold = 1500;
            float to = going ? 0 : 1; open += (to - open) * (1 - (float)Math.Pow(going ? 0.80 : 0.84, Ms / 16f)); if (Math.Abs(open - to) < 0.004f) open = to;
            if (going && open < 0.03f) { Gone(); return; }
            if (Environment.TickCount - kept > 400) { kept = Environment.TickCount; KeepOnTop(); }
            bool moving = open != to || hop != 0; if (moving || Environment.TickCount - born > 55) { born = Environment.TickCount; Paint3(); } Fast(true);
        }
        void Gone() { Fast(false); SetShown(false); if (now.Pic != null) now.Pic.Dispose(); now = null; FreeCanvas(); App.Me.Later(new Action(Next)); }
        RectangleF Shape() { float e = open, w = Px(190) + (win.Width - Px(190)) * e, h = Px(26) + (tall - Px(26)) * e; return new RectangleF((win.Width - w) / 2, Floats ? Px(8) : 0, w - 1, h); }
        void Str(string t, float x, float y, float w, float h, float px, FontStyle st, Color c, StringAlignment al, bool lines)
        {
            using (Font f = new Font("Segoe UI", px * Dpi, st, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat(lines ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap))
            { sf.Alignment = al; sf.LineAlignment = lines ? StringAlignment.Near : StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; G.DrawString(t, f, b, new RectangleF(x, y, w, h), sf); }
        }
        void Key(RectangleF r, string t, bool hv, bool main, float a)
        {
            Color acc = Theme.Current.Accent; using (GraphicsPath p = Round(r, r.Height / 2)) using (SolidBrush b = new SolidBrush(A(a, main ? (hv ? Theme.Mix(acc, Color.White, 0.25f) : acc) : Color.FromArgb(hv ? 84 : 40, 255, 255, 255)))) G.FillPath(b, p);
            Str(t, r.X, r.Y, r.Width, r.Height, 12, FontStyle.Bold, A(a, main && acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White), StringAlignment.Center, false);
        }
        void Paint3()
        {
            G.Clear(Color.Transparent); RectangleF s = Shape(); Color acc = Theme.Current.Accent; float rad = Px(13) + Px(13) * open, k = Floats ? 0 : rad + 2;
            RectangleF full = new RectangleF(s.X, s.Y - k, s.Width, s.Height + k); Region keep = G.Clip; G.SetClip(new RectangleF(0, s.Y, win.Width, win.Height));
            using (GraphicsPath p = Round(full, rad))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(252, 9, 9, 13))) G.FillPath(b, p);
                using (GraphicsPath e = new GraphicsPath()) { RectangleF gl = new RectangleF(s.X + s.Width * 0.25f, s.Bottom - s.Height * 0.55f, s.Width * 0.95f, s.Height * 1.25f); e.AddEllipse(gl); using (PathGradientBrush b = new PathGradientBrush(e)) { b.CenterColor = Color.FromArgb((int)(74 * open), acc); b.SurroundColors = new Color[] { Color.FromArgb(0, acc) }; Region o = G.Clip; G.SetClip(p, CombineMode.Intersect); G.FillPath(b, e); G.Clip = o; o.Dispose(); } }
                using (Pen n = new Pen(Color.FromArgb(52, 255, 255, 255), Math.Max(1, Dpi))) G.DrawPath(n, p);
            }
            float a = Math.Max(0, Math.Min(1, (open - 0.55f) / 0.4f)); ok = go = RectangleF.Empty;
            if (a > 0)
            {
                float x = s.X + Px(96), w = s.Right - Px(20) - x, y = s.Y + Px(14); Point m = Cursor.Position; m.Offset(-win.X, -win.Y); RectangleF pet = new RectangleF(s.X + Px(22), s.Y + (s.Height - Px(60)) / 2, Px(60), Px(60)); Pet.Draw(G, pet, a, m, false, ref hop);
                if (now.Pic != null) { RectangleF ic = new RectangleF(pet.Right - Px(21), pet.Bottom - Px(20), Px(22), Px(22)); using (GraphicsPath p = Round(RectangleF.Inflate(ic, Px(2.5f), Px(2.5f)), Px(7))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(24, 25, 33)))) G.FillPath(b, p); if (a > 0.6f) G.DrawImage(now.Pic, ic); }
                else if (now.Agent) using (SolidBrush b = new SolidBrush(A(a, now.Note.EndsWith("finished") || now.App == "SKDock" ? Color.FromArgb(54, 220, 110) : Color.FromArgb(255, 172, 64)))) G.FillEllipse(b, pet.Right - Px(14), pet.Y + Px(3), Px(11), Px(11));
                int more; lock (wait) more = wait.Count; string tail = more > 0 ? "+" + more + " more" : ""; float aw = Math.Min(w * 0.6f, Wide(now.App, 12, FontStyle.Bold)); Str(now.App, x, y, aw + 2, Px(18), 12, FontStyle.Bold, A(a, Color.FromArgb(226, 255, 255, 255)), StringAlignment.Near, false);
                Str("\u00B7  " + (now.Note != "" ? now.Note : "now"), x + aw, y, w - aw - Px(60), Px(18), 12, FontStyle.Regular, A(a, Color.FromArgb(150, 255, 255, 255)), StringAlignment.Near, false); if (tail != "") Str(tail, x + w - Px(70), y, Px(70), Px(18), 11.5f, FontStyle.Regular, A(a, Color.FromArgb(150, 255, 255, 255)), StringAlignment.Far, false); y += Px(20);
                Str(now.Title, x, y, w, Px(two ? 44 : 24), two ? 14 : 15.5f, FontStyle.Bold, A(a, Color.White), StringAlignment.Near, two); y += Px(two ? 44 : 24); if (now.Text != "") { Str(now.Text, x, y, w, Px(three ? 36 : 20), 12.5f, FontStyle.Regular, A(a, Color.FromArgb(200, 255, 255, 255)), StringAlignment.Near, three); }
                float by = s.Bottom - Px(39), bx = x + Px(1); if (now.Target != "" || now.Win != IntPtr.Zero) { go = new RectangleF(bx, by, Px(66), Px(27)); Key(go, "Open", hot == 2, true, a); bx = go.Right + Px(8); } ok = new RectangleF(bx, by, Px(50), Px(27)); Key(ok, "OK", hot == 1, false, a);
            }
            G.Clip = keep; keep.Dispose(); Present(win.X, win.Y, Math.Min(1, open * 4 + 0.1f));
        }
        protected override void OnMouseMove(MouseEventArgs e) { Cursor = ok.Contains(e.Location) || go.Contains(e.Location) ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (now == null || going || e.Button != MouseButtons.Left) return; if (ok.Contains(e.Location)) { going = true; return; } if (!go.Contains(e.Location) && go.Width == 0) return;
            going = true; if (now.From != null) Notices.Remove(now.From); if (now.Win != IntPtr.Zero) { if (Native.IsIconic(now.Win)) Native.ShowWindow(now.Win, 9); Native.SetForegroundWindow(now.Win); } else if (now.Target != "") Shell.OpenSoon(now.Target.IndexOf(":\\") == 1 ? now.Target : @"shell:AppsFolder\" + now.Target, now.App);
        }
    }

    // ---------------------------------------------------------------- Coding agents: they start SKDock for a moment with a few words, and that is passed on through a small file
    static class Agents
    {
        public static readonly string[] Names = { "Claude Code", "Codex", "Cursor", "Antigravity", "Gemini CLI" }; static readonly string[] keys = { "claude", "codex", "cursor", "antigravity", "gemini" }, homes = { ".claude", ".codex", ".cursor", ".gemini", ".gemini" }, files = { "settings.json", "config.toml", "hooks.json", "config\\hooks.json", "settings.json" };
        const string Mine = "skdock-notify";
        static string Home(int i) { string e = i == 0 ? Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") : i == 1 ? Environment.GetEnvironmentVariable("CODEX_HOME") : null; return !string.IsNullOrEmpty(e) ? e : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), homes[i]); }
        static string Box { get { return Path.Combine(Settings.Dir, "agents"); } }
        static string Me { get { return Application.ExecutablePath.Replace('\\', '/'); } }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetShortPathName(string l, StringBuilder b, int n);
        // For programs that pass the command to a shell: the same file without spaces in its name.
        static string Plain { get { string p = Application.ExecutablePath; if (p.IndexOf(' ') >= 0) try { StringBuilder b = new StringBuilder(600); if (GetShortPathName(p, b, 600) > 0) p = b.ToString(); } catch { } return p; } }
        // Looking is enough here; whether the program itself is there only matters when a switch is used.
        public static bool There(int i) { if (i < 3) return Here(i); string l = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); return Here(i) || i == 3 && Directory.Exists(Path.Combine(l, "Programs\\Antigravity")); }
        public static bool Here(int i) { return Directory.Exists(Home(i)); }
        static string ReadAll(int i) { string f = Path.Combine(Home(i), files[i]); return File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8) : ""; }
        static readonly int[] known = { -1, -1, -1, -1, -1 };
        public static bool On(int i) { if (known[i] < 0) try { known[i] = ReadAll(i).IndexOf("SKDock.exe", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0; } catch { known[i] = 0; } return known[i] == 1; }

        // Adds or removes only SKDock's own lines. A copy of the file is kept beside it the first time.
        public static string Set(int i, bool on)
        {
            known[i] = -1; string f = Path.Combine(Home(i), files[i]); if (on && !There(i)) return Names[i] + " was not found on this PC. Install it and open it once, then try again.";
            try
            {
                string old = ReadAll(i), t = old, plain = Plain; if (on && i >= 2 && plain.IndexOf(' ') >= 0) return Names[i] + " cannot start programs from a folder with a space in its name.";
                if (i == 1)
                {
                    List<string> l = new List<string>(t.Replace("\r\n", "\n").Split('\n')); l.RemoveAll(delegate(string x) { return x.TrimStart().StartsWith("notify") && x.IndexOf("SKDock.exe", StringComparison.OrdinalIgnoreCase) >= 0; });
                    if (on) { foreach (string x in l) { if (x.TrimStart().StartsWith("[")) break; if (Regex.IsMatch(x, @"^\s*notify\s*=")) return "Codex is already in use. It can signal only one program, and another one has that place. Nothing was changed."; } l.Insert(0, "notify = [\"" + Me + "\", \"--agent\", \"codex\"]"); } t = string.Join("\n", l.ToArray());
                }
                else if (i == 3)        // Antigravity: a named entry of our own
                {
                    if (t.Trim() == "") t = "{\n}\n"; t = Json2.WithoutTop(t, Mine);
                    if (on && t != null) t = Json2.WithTop(t, Mine, "{\n    \"Stop\": [\n      { \"type\": \"command\", \"command\": \"" + plain.Replace("\\", "\\\\") + " --agent antigravity\", \"timeout\": 10 }\n    ]\n  }"); if (t == null) return "Could not read " + files[i] + ", so nothing was changed.";
                }
                else
                {
                    if (t.Trim() == "") t = i == 2 ? "{\n  \"version\": 1\n}\n" : "{\n}\n"; t = Json2.Without(t); if (t == null) return "Could not read " + files[i] + ", so nothing was changed.";
                    if (on)
                    {
                        string run = i == 0 ? "{ \"type\": \"command\", \"command\": \"" + Me + "\", \"args\": [\"--agent\", \"claude\"], \"timeout\": 10 }" : "{ \"command\": \"" + plain.Replace('\\', '/') + " --agent cursor\" }";
                        if (i == 4)
                        {
                            run = "{ \"name\": \"skdock\", \"type\": \"command\", \"command\": \"" + plain.Replace('\\', '/') + " --agent gemini\", \"timeout\": 10000 }"; t = Json2.With(t, "Notification", "{ \"hooks\": [" + run + "] }"); if (t != null) t = Json2.With(t, "AfterAgent", "{ \"hooks\": [" + run + "] }");
                        }
                        else if (i == 0) { t = Json2.With(t, "Notification", "{ \"matcher\": \"permission_prompt|elicitation_dialog|agent_needs_input\", \"hooks\": [" + run + "] }"); if (t != null) t = Json2.With(t, "Stop", "{ \"hooks\": [" + run + "] }"); } else t = Json2.With(t, "stop", run);
                        if (t == null) return "Could not read " + files[i] + ", so nothing was changed.";
                    }
                }
                if (t != old) { Directory.CreateDirectory(Path.GetDirectoryName(f)); if (old != "" && !File.Exists(f + ".before-skdock")) File.WriteAllText(f + ".before-skdock", old, new UTF8Encoding(false)); File.WriteAllText(f, t, new UTF8Encoding(false)); }
                return on ? Names[i] + " is connected. " + (i == 3 ? "It tells you here when it finishes." : i == 0 || i == 4 ? "It tells you here when it finishes or needs you." : "It tells you here when it finishes.") : Names[i] + " is off.";
            }
            catch (Exception e) { Program.Log(e); return "Could not change " + files[i]; }
        }
        public static void Leave() { for (int i = 0; i < Names.Length; i++) if (Here(i) && On(i)) Set(i, false); }

        // The short visit: read what the agent says, leave it for the running SKDock, and go.
        public static void Tell(string[] args)
        {
            if (args[1] != "claude" && args[1] != "codex") try { byte[] yes = Encoding.ASCII.GetBytes(args[1] == "antigravity" ? "{\"decision\":\"stop\"}" : "{}"); using (Stream o = Console.OpenStandardOutput()) { o.Write(yes, 0, yes.Length); o.Flush(); } } catch { }      // the answer they expect: carry on as usual
            bool awake = false; try { using (Mutex m = Mutex.OpenExisting("SKDock.SingleInstance")) awake = true; } catch { }
            string j = args.Length > 2 ? args[args.Length - 1] : ""; int who = Array.IndexOf(keys, args[1]); if (who < 0) return;
            if (j == "") { Thread t = new Thread(delegate() { try { using (StreamReader r = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8)) j = r.ReadToEnd(); } catch { } }); t.IsBackground = true; t.Start(); t.Join(3000); } j = (j ?? "").TrimStart('\uFEFF', ' ', '\r', '\n'); if (!awake || j == "" || j[0] != '{') return;
            string ev = Json2.Get(j, "hook_event_name"), text = Json2.Get(j, who == 1 ? "last-assistant-message" : "last_assistant_message"), dir = Json2.Get(j, "cwd"), what = "finished"; if (who == 1 && Json2.Get(j, "type") != "agent-turn-complete") return;
            if (ev == "Notification") { what = "needs you"; text = Json2.Get(j, "message"); } if (who == 3)
            {
                string end = Json2.Get(j, "terminationReason"); if (end == "USER_CANCELED" || Json2.Raw(j, "fullyIdle") == "false") return; string root = Json2.First(j, "workspacePaths"); if (root != "") dir = root; string asked = Short(Json2.Get(j, "lastUserInput"));
                if (end == "ERROR") { what = "stopped with an error"; text = Json2.Get(j, "error"); } else text = asked == "" ? "" : "Finished: " + asked;
            }
            if (who == 4) { if (ev == "Notification") { if (text == "") text = "It is waiting for your answer."; } else text = Json2.Get(j, "prompt_response"); }
            if (who == 2) { if (dir == "") dir = Json2.First(j, "workspace_roots"); string st = Json2.Get(j, "status"); if (st == "aborted") return; if (st == "error") what = "stopped with an error"; }
            text = Short(text); if (text == "") text = what == "finished" ? "Your changes are ready to review." : what == "needs you" ? "It is waiting for your answer." : "Have a look at it."; dir = dir.Replace('\\', '/').TrimEnd('/'); string project = dir.Substring(dir.LastIndexOf('/') + 1);
            Directory.CreateDirectory(Box); string name = Path.Combine(Box, DateTime.Now.Ticks + "-" + Process.GetCurrentProcess().Id); File.WriteAllText(name + ".tmp", Names[who] + "\n" + project.Replace("\n", " ") + "\n" + what + "\n" + text + "\n" + Above(), Encoding.UTF8); File.Move(name + ".tmp", name + ".txt");
        }
        static string Short(string t)
        {
            string best = ""; foreach (string l in (t ?? "").Split('\n'))      // the first real sentence; a heading or a single word only when there is nothing else
            { string x = Regex.Replace(Regex.Replace(l, @"\[([^\]]*)\]\([^)]*\)", "$1"), @"^[#>\-\s]+|\*\*|`", "").Trim(); if (x == "") continue; if (best == "") best = x; if (!l.TrimStart().StartsWith("#") && x.Length > 14) { best = x; break; } } return best.Length > 180 ? best.Substring(0, 178).TrimEnd() + "..." : best;
        }
        // The window the agent runs in: the first of the programs that started it which has one.
        static long Above()
        {
            try
            {
                Dictionary<uint, uint> up = new Dictionary<uint, uint>(); IntPtr s = CreateToolhelp32Snapshot(2, 0); ENTRY e = new ENTRY(); e.size = Marshal.SizeOf(typeof(ENTRY)); if (Process32First(s, ref e)) do up[e.id] = e.parent; while (Process32Next(s, ref e)); Native.CloseHandle(s);
                uint at = (uint)Process.GetCurrentProcess().Id; for (int i = 0; i < 14; i++) { if (!up.TryGetValue(at, out at) || at == 0) break; try { using (Process p = Process.GetProcessById((int)at)) { if (p.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase)) break; if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle.ToInt64(); } } catch { } }
            }
            catch { }
            return 0;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct ENTRY { public int size, use; public uint id; public IntPtr heap; public uint module, threads, parent; public int pri; public uint flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string exe; }
        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint what, uint id); [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)] static extern bool Process32First(IntPtr s, ref ENTRY e); [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)] static extern bool Process32Next(IntPtr s, ref ENTRY e);

        public static void Look()
        {
            try
            {
                if (!Directory.Exists(Box)) return;
                foreach (string f in Directory.GetFiles(Box, "*.txt"))
                {
                    bool old = (DateTime.Now - File.GetLastWriteTime(f)).TotalSeconds > 90; string[] l = File.ReadAllLines(f, Encoding.UTF8); File.Delete(f); if (old || l.Length < 5 || Array.IndexOf(Names, l[0]) < 0) continue;
                    long w; long.TryParse(l[4], out w); Banner.Agent(l[0], l[1], l[2], l[3], new IntPtr(w));
                }
            }
            catch (Exception e) { Program.Log(e); }
        }
    }

    // Just enough JSON to read a few words, and to add or take out one entry without touching the rest of somebody's settings.
    static class Json2
    {
        static int Ws(string s, int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; return i; }
        static int Skip(string s, int i)       // the place after the value that starts here; -1 when it is not proper JSON
        {
            i = Ws(s, i); if (i >= s.Length) return -1; char c = s[i];
            if (c == '"') { for (i++; i < s.Length; i++) { if (s[i] == '\\') i++; else if (s[i] == '"') return i + 1; } return -1; }
            if (c == '{' || c == '[')
            {
                char end = c == '{' ? '}' : ']'; i = Ws(s, i + 1); if (i < s.Length && s[i] == end) return i + 1;
                while (true) { if (c == '{') { if (i >= s.Length || s[i] != '"') return -1; i = Skip(s, i); if (i < 0) return -1; i = Ws(s, i); if (i >= s.Length || s[i] != ':') return -1; i++; } i = Skip(s, i); if (i < 0) return -1; i = Ws(s, i); if (i >= s.Length) return -1; if (s[i] == end) return i + 1; if (s[i] != ',') return -1; i = Ws(s, i + 1); }
            }
            int a = i; while (i < s.Length && (char.IsLetterOrDigit(s[i]) || "+-.".IndexOf(s[i]) >= 0)) i++; return i > a ? i : -1;
        }
        static bool Whole(string s) { int i = Ws(s, 0); if (i >= s.Length || s[i] != '{') return false; i = Skip(s, i); return i > 0 && Ws(s, i) == s.Length; }
        static int Find(string s, int o, string key)
        {
            int i = Ws(s, o + 1); while (i < s.Length && s[i] == '"') { int e = Skip(s, i); if (e < 0) return -1; string k = Text(s, i); int v = Ws(s, Ws(s, e) + 1); if (k == key) return v; i = Skip(s, v); if (i < 0) return -1; i = Ws(s, i); if (i >= s.Length || s[i] != ',') return -1; i = Ws(s, i + 1); } return -1;
        }
        static string Text(string s, int i)
        {
            if (i < 0 || i >= s.Length || s[i] != '"') return ""; StringBuilder b = new StringBuilder();
            for (i++; i < s.Length && s[i] != '"'; i++) { if (s[i] != '\\') { b.Append(s[i]); continue; } if (++i >= s.Length) break; char c = s[i]; if (c == 'u' && i + 4 < s.Length) { int v; if (int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) b.Append((char)v); i += 4; } else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' || c == 'b' || c == 'f' ? ' ' : c); } return b.ToString();
        }
        public static string Get(string s, string key) { int o = Ws(s, 0); return Text(s, Find(s, o, key)); }
        public static string First(string s, string key) { int a = Find(s, Ws(s, 0), key); return a >= 0 && a < s.Length && s[a] == '[' ? Text(s, Ws(s, a + 1)) : ""; }
        static string Into(string s, int at, string what, string pad) { char end = s[at] == '{' ? '}' : ']'; bool empty = s[Ws(s, at + 1)] == end; return s.Substring(0, at + 1) + "\n" + pad + what + (empty ? "\n" + pad.Substring(2) : ",") + s.Substring(at + 1); }
        public static string With(string s, string ev, string entry)
        {
            if (!Whole(s)) return null; int o = Ws(s, 0), h = Find(s, o, "hooks"); if (h < 0) { s = Into(s, o, "\"hooks\": {}", "  "); h = Find(s, Ws(s, 0), "hooks"); } if (s[h] != '{') return null;
            int a = Find(s, h, ev); if (a < 0) { s = Into(s, h, "\"" + ev + "\": []", "    "); a = Find(s, h, ev); } if (s[a] != '[') return null; s = Into(s, a, entry, "      "); return Whole(s) ? s : null;
        }
        public static string Raw(string s, string key) { int i = Find(s, Ws(s, 0), key); if (i < 0) return ""; int e = Skip(s, i); return e < 0 ? "" : s.Substring(i, e - i); }
        public static string WithTop(string s, string key, string entry) { if (!Whole(s)) return null; s = Into(s, Ws(s, 0), "\"" + key + "\": " + entry, "  "); return Whole(s) ? s : null; }
        public static string WithoutTop(string s, string key)
        {
            if (!Whole(s)) return null; int i = Ws(s, Ws(s, 0) + 1), before = -1;
            while (i < s.Length && s[i] == '"') { int v = Ws(s, Ws(s, Skip(s, i)) + 1), e = Skip(s, v), n = Ws(s, e); if (Text(s, i) == key) { s = before >= 0 ? s.Substring(0, before) + s.Substring(e) : s.Substring(0, i) + s.Substring(Ws(s, s[n] == ',' ? n + 1 : n)); return Whole(s) ? s : null; } if (s[n] != ',') break; before = n; i = Ws(s, n + 1); } return s;
        }
        // Takes out the entries that only start SKDock.
        public static string Without(string s)
        {
            if (!Whole(s)) return null;
            while (true)
            {
                int h = Find(s, Ws(s, 0), "hooks"), cut = -1, to = 0; if (h < 0 || s[h] != '{') return s; int i = Ws(s, h + 1);
                while (cut < 0 && i < s.Length && s[i] == '"')
                {
                    int v = Ws(s, Ws(s, Skip(s, i)) + 1), end = Skip(s, v);
                    if (s[v] == '[') { int q = Ws(s, v + 1), before = -1; while (s[q] != ']') { int e = Skip(s, q); string one = s.Substring(q, e - q); int next = Ws(s, e); if (one.IndexOf("SKDock.exe", StringComparison.OrdinalIgnoreCase) >= 0 && one.IndexOf("--agent") >= 0 && Regex.Matches(one, "\"command\"\\s*:").Count == 1) { cut = before >= 0 ? before : v + 1; to = before >= 0 ? e : s[next] == ',' ? next + 1 : next; break; } if (s[next] != ',') break; before = next; q = Ws(s, next + 1); } }
                    i = Ws(s, end); if (i < s.Length && s[i] == ',') i = Ws(s, i + 1); else break;
                }
                if (cut < 0) return s; s = s.Substring(0, cut) + s.Substring(to); if (!Whole(s)) return null;
            }
        }
    }

    // ---------------------------------------------------------------- Notch
    class NotchWindow : GlassWindow
    {
        public bool InUse { get { return open > 0.25f || wasBig; } } public int MidX { get { return side == 0 ? win.X + (int)centre : Screen.PrimaryScreen.Bounds.X + Screen.PrimaryScreen.Bounds.Width / 2; } }
        readonly RectangleF[] buttons = new RectangleF[13];
        static readonly string[] Tips = { "Previous track", "Play or pause", "Next track", "Mute", "Take a screenshot", "Clipboard history", "Timer and stopwatch", "Quick settings", "", "", "SKDock settings", "Power", "Screen time" };
        float open, tuck, shown = 1;
        bool visible, dirty = true;
        DateTime hoverSince = DateTime.MaxValue, focusEnd = DateTime.MinValue, celebrate = DateTime.MinValue;
        bool focusing, wasBig;
        string flashText; float flashValue; int flashIcon; DateTime flashEnd = DateTime.MinValue;
        // A short message in the small notch. value < 0 shows text only.
        public void Flash(int icon, string text, float value)
        {
            if (!Settings.Popups) return;
            flashIcon = icon; flashText = text; flashValue = value; flashEnd = DateTime.Now.AddMilliseconds(value >= 0 ? 1500 : 2600);
            dirty = true; Fast(true);
        }
        float heard = -2; int plug = -1, btSeen = -1; string joined;
        void Listen(Song song)
        {
            float v = Loudness.Volume;
            if (v >= 0 && heard >= 0 && Math.Abs(v - heard) > 0.004f && drag != 1) { Flash(9, null, v); volume = v; }
            if (v >= 0) heard = v;
            int p = Stats.Battery < 0 ? -1 : Stats.Charging ? 1 : 0;
            if (plug >= 0 && p >= 0 && p != plug) Flash(-1, (p == 1 ? "Charging, " : "On battery, ") + (int)Math.Round(Stats.Battery * 100) + "%", -1);
            plug = p;
            string bt = Switches.BtName; if (joined != null && bt != joined) { if (bt != "") Flash(-1, bt + (Switches.BtBattery >= 0 ? "  " + Switches.BtBattery + "%" : " connected"), -1); else if (Switches.Bluetooth != 0) Flash(-1, joined + " disconnected", -1); dirty = true; }
            if (phoneRev != PhoneLink.Rev) { phoneRev = PhoneLink.Rev; dirty = true; }
            joined = bt; if (btSeen != Switches.BtBattery) { btSeen = Switches.BtBattery; dirty = true; }
            if (song != null && song.Playing && seen != null && song.Title != seen.Title && !(Slim && small0)) Flash(-2, song.Title, -1);
        }

        float wide;                                            // 1 when the small notch makes room for a song
        Song seen;
        int hot = -1, drag = -1;
        readonly RectangleF[] sliders = new RectangleF[2];     // brightness, volume
        float volume = -1;
        Rectangle win;
        readonly int ch;
        int W, H, side;                                        // side: 0 wide, 1 on the left edge, 2 on the right edge
        bool graphOn, lineOn, wordsOn; string sung = "", said = ""; int hello; float longer; RectangleF progress; float say;                               // say: a side notch opens sideways to show a message
        bool Floating { get { return Settings.NotchY > 0 && side == 0; } }
        float centre, top0, top1;                              // small notch: middle and top inside this window; big notch: top
        readonly RectangleF[] tiles = new RectangleF[8];
        int hotTile = -1, beatAt;
        bool grabbed, moving2; Point grabAt;

        int cw { get { return Px(Settings.NotchWidth); } }

        public NotchWindow()
        {
            Text = "SKDock Notch";
            ch = Px(30); Soften = 20;
            Second();
            StartFrames();
        }

        public void Rebuild() { Place(); dirty = true; Fast(true); }

        void Place()
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            side = Settings.NotchX <= 0 ? 1 : Settings.NotchX >= 1000 ? 2 : 0;
            W = side != 0 ? Px(284) : Settings.NotchLook == 1 ? Math.Min(Px(636), b.Width - Px(16)) : Px(416);
            graphOn = Settings.MusicBars && NowPlaying.Current != null && NowPlaying.Current.Playing;
            lineOn = NowPlaying.Current != null && NowPlaying.Current.Len > 0; wordsOn = NowPlaying.Current != null && NowPlaying.Current.Playing && (Lyrics.Has || Lyrics.State != "");
            top1 = side != 0 || Floating ? Px(8) : 0;
            if (Settings.Isle && side == 0) { if (graphOn && Lay(false, 0) + top1 + Px(20) > b.Height) graphOn = false; if (wordsOn && Lay(false, 0) + top1 + Px(20) > b.Height) wordsOn = false; }      // small screens
            H = Math.Min(b.Height, (int)(Lay(false, 0) + top1 + Px(8)));
            int x = b.X + Settings.NotchX * b.Width / 1000, y = b.Y + Settings.NotchY * b.Height / 1000;
            if (side != 0)
            {
                win = new Rectangle(side == 1 ? b.X : b.Right - W, Math.Max(b.Y, Math.Min(b.Bottom - H, y - H / 2)), W, H);
                centre = Math.Max(Px(110), Math.Min(H - Px(110), y - win.Y));      // the middle of the closed bar, measured down
                EnsureCanvas(W, H);
                return;
            }
            y = Math.Min(y, b.Bottom - ch - Px(8));
            // The window holds the big notch, so keep all of it on screen and let the small one sit where it was put.
            win = new Rectangle(Math.Max(b.X, Math.Min(b.Right - W, x - W / 2)), Math.Max(b.Y, Math.Min(b.Bottom - H, y - (Floating ? Px(8) : 0))), W, H);
            centre = x - win.X; top0 = y - win.Y;
            EnsureCanvas(W, H);
        }

        IntPtr lookedAt; int lookTime;
        // Only while closed: then nothing of ours hides the part that the open notch will cover.
        void Look2()
        {
            if (!Settings.GlassNotch || Settings.Black > 0) return;
            RectangleF s = Shape(); s.Offset(win.X, win.Y); s.Inflate(Px(8), Px(8));
            lookTime = Environment.TickCount;
            LookBehind(win, Rectangle.Round(s), false);
        }
        protected override void Refreshed() { dirty = true; }

        void DragTo(Point c)
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            // Against the left or right edge, away from the corners, it stands up.
            bool middle = c.Y > b.Y + Px(80) && c.Y < b.Bottom - Px(80);
            if (middle && (c.X < b.X + Px(40) || c.X > b.Right - Px(40)))
            {
                Settings.NotchX = c.X < b.X + b.Width / 2 ? 0 : 1000;
                Settings.NotchY = Math.Max(1, Math.Min(999, (c.Y - b.Y) * 1000 / b.Height));
                Place(); dirty = true; return;
            }
            int half = cw / 2 + Px(6);
            int x = Math.Max(b.X + half, Math.Min(b.Right - half, c.X)), y = c.Y - ch / 2 - b.Y;
            if (Math.Abs(x - (b.X + b.Width / 2)) < Px(22)) x = b.X + b.Width / 2;      // snaps to the middle
            Settings.NotchX = Math.Max(1, Math.Min(999, (x - b.X) * 1000 / b.Width));
            if (x == b.X + b.Width / 2) Settings.NotchX = 500;
            Settings.NotchY = y < Px(22) ? 0 : Math.Max(1, Math.Min(1000, y * 1000 / b.Height));   // and to the top edge
            Place(); dirty = true;
        }

        public void Second()
        {
            Peek.Tick();
            Place();
            if (DateTime.Now < celebrate && (rings++ & 1) == 1) Chime.Play();
            if (focusing && !paused && DateTime.Now >= focusEnd)
            {
                focusing = false; page = 0; rings = 0;
                celebrate = DateTime.Now.AddSeconds(12);
                Chime.Play();
            }
            dirty = true;
        }

        protected override void Frame()
        {
            IntPtr fg = Native.GetForegroundWindow();
            bool want = Settings.Notch && !Shell.IsFullScreen(fg);
            Point c = Cursor.Position;
            RectangleF s = Shape();
            s.Offset(win.X, win.Y);
            s.Height = Math.Max(s.Height, 3);
            if (side != 0) { s.X -= side == 1 ? 2 : 0; s.Width += 2; }
            else
            {
                float edge0 = Screen.PrimaryScreen.Bounds.Top; if (s.Y - edge0 < Px(24)) { s.Height += s.Y - edge0; s.Y = edge0; }      // the gap above a floating pill counts too: just push the mouse to the top
                s.X -= Px(4); s.Width += Px(8); s.Height += Px(tuck > 0.5f ? 0 : 4);
            }
            bool over = want && visible && s.Contains(c);
            if (!over) hoverSince = DateTime.MaxValue;
            // The mouse is on its way: get the panel ready before it arrives.
            if (visible && open == 0 && !over && RectangleF.Inflate(s, Px(150), Px(170)).Contains(c)) { if (sheetAt == 0 || Environment.TickCount - sheetAt > 1500) Ahead(); }
            else if (sheetAt != 0 && open == 0 && !over && Environment.TickCount - sheetAt > 1500) sheetAt = 0;
            if (!over) { }
            else if (hoverSince == DateTime.MaxValue) { hoverSince = DateTime.Now; if (open < 0.02f) Look2(); }
            if (visible && open == 0 && !grabbed && (fg != lookedAt || Environment.TickCount - lookTime > 1500)) { lookedAt = fg; Look2(); }
            if (grabbed && (Control.MouseButtons & MouseButtons.Left) == 0)      // the button was let go somewhere else
            {
                if (moving2) { Settings.Save(); hoverSince = DateTime.MaxValue; }
                grabbed = moving2 = false; Capture = false;
            }
            if (grabbed && moving2) DragTo(c);
            bool big = !moving2 && (drag >= 0 || pinned && want || (over && (open > 0.5f || (DateTime.Now - hoverSince).TotalMilliseconds > (tuck > 0.5f ? 110 : 15))) || DateTime.Now < celebrate);
            // A maximised window has tabs or a title up here, so shrink out of its way.
            bool small = Settings.NotchTuck && (!Floating || Settings.NotchY < 20) && !moving2 && !big && (!Counting || Slim) && Crowded();

            int h = -1;
            if (over && open > 0.9f)
                for (int i = 0; i < buttons.Length; i++) if (buttons[i].Contains(c.X - win.X, c.Y - win.Y - top1)) h = i;
            int hp = -1;
            if (over && open > 0.9f && powerOpen) for (int i = 0; i < 5; i++) if (powers[i].Contains(c.X - win.X, c.Y - win.Y - top1)) hp = i;
            if (hp != hotPower) { hotPower = hp; dirty = true; }
            if (armed >= 0 && (DateTime.Now - armedAt).TotalSeconds > 4) { armed = -1; dirty = true; }
            if (!big && powerOpen) { powerOpen = false; armed = -1; }
            if (page > 0)
            {
                int pg = over && open > 0.9f ? PageHit(new Point(c.X - win.X, (int)(c.Y - win.Y - top1))) : -1;
                if (pg != hotPage) { hotPage = pg; dirty = true; }
                if (page < 3 && Environment.TickCount - pageTime > (page == 1 ? 4000 : 8000)) Reload(false);
                if (!big && open < 0.05f && !(Broad && Settings.NotchKeep)) { page = 0; dirty = true; }
            }
            if (page != 3 && small2.Count > 0) DropPictures();
            int ht = -1;
            if (over && open > 0.9f && Settings.NotchSwitches)
                for (int i = 0; i < 8; i++) if (tiles[i].Contains(c.X - win.X, c.Y - win.Y - top1)) ht = i;
            if (ht != hotTile) { hotTile = ht; dirty = true; }
            int hq = over && open > 0.9f && page == 0 ? PhoneHit(new Point(c.X - win.X, (int)(c.Y - win.Y - top1))) : -1; if (hq != hotPhone) { hotPhone = hq; dirty = true; }
            if (h != hot) { hot = h; dirty = true; }
            int wh = over && open > 0.9f && Broad ? WideHit(new Point(c.X - win.X, (int)(c.Y - win.Y - top1))) : -1; if (wh != hotWide) { hotWide = wh; dirty = true; }
            if (peekMic != Peek.Mic || peekCam != Peek.Cam) { peekMic = Peek.Mic; peekCam = Peek.Cam; dirty = true; }
            if (Banner.Up && !wasBig && drag < 0) big = false;      // a notification is in front of it
            if (!big && wasBig) { quote += 1 + Environment.TickCount % 7; } if (big && !wasBig && Broad) { Glance(); if (page == 0 && Settings.NotchKeep && Settings.NotchTab > 0) Tab(Settings.NotchTab); }

            Song song = NowPlaying.Current;
            Lyrics.Watch(song);
            bool line2 = song != null && song.Len > 0;
            if (graphOn != (Settings.MusicBars && song != null && song.Playing) || lineOn != line2 || wordsOn != (song != null && song.Playing && (Lyrics.Has || Lyrics.State != ""))) { Place(); dirty = true; }
            if (small0 && Slim && DateTime.Now.Second != sec0) { sec0 = DateTime.Now.Second; dirty = true; }      // no second is skipped
            string sing = wordsOn ? Lyrics.Line(0) : ""; if (sing != sung || said != Lyrics.State) { sung = sing; said = Lyrics.State; dirty = true; }
            if (want && hello == 0) hello = Environment.TickCount | 1;
            greeting = Settings.NotchHello && side == 0 && Environment.TickCount - hello < 4200;
            Listen(song);
            bool flash = DateTime.Now < flashEnd;
            if (greeting) small = false;
            if (flash) small = false;
            else if (flashText != null || flashIcon != 0) { flashText = null; flashIcon = 0; dirty = true; }
            if (song != seen) { if (seen == null || song == null || song.Title != seen.Title || song.Playing != seen.Playing || song.Art != seen.Art) dirty = true; seen = song; }
            int md = Mood(); if (md != mood) { mood = md; dirty = true; } Moody();
            bool moving = changing | Ease(ref moodOn, mood > 0 ? 1 : 0, 0.12f) | Ease(ref say, flash && side != 0 && !big ? 1 : 0, 0.24f) | Ease(ref open, big ? 1 : 0, big ? 0.40f : 0.32f) | Ease(ref longer, sung != "" && !flash ? 1 : 0, 0.2f) | Ease(ref wide, flash || greeting || (Settings.NotchSong && song != null && song.Playing) ? 1 : 0, 0.2f) | Ease(ref tuck, small ? 1 : 0, 0.24f)
                        | Ease(ref shown, want ? 1 : 0, 0.3f);
            if (want && !visible) { visible = true; dirty = true; SetShown(true); }
            if (big && !wasBig)
            {
                Brightness.Refresh();
                if (Settings.NotchSwitches) ThreadPool.QueueUserWorkItem(delegate { Switches.Poll(true); dirty = true; });
                ThreadPool.QueueUserWorkItem(delegate { volume = Volume.Level; dirty = true; });
            }
            wasBig = big;
            bool music = Settings.MusicBars && visible && song != null && song.Playing && (big || (small ? Slim : Settings.NotchSong)); small0 = small;
            Loudness.Wanted = music;
            bool turning = visible && big && song != null && song.Playing && page == 0 && Environment.TickCount - beatAt > 30;
            bool beat = greeting || turning || visible && big && Broad && page == 0 && Environment.TickCount - beatAt > 70 || mood == 3 && visible && open < 0.3f && Environment.TickCount - beatAt > 30 || mood == 2 && Settings.NeonBlink && visible && open < 0.3f && Environment.TickCount - beatAt > 70 || big && page == 4 && swTab && watch.IsRunning && Environment.TickCount - beatAt > 60 || music && Environment.TickCount - beatAt > (big ? 33 : small ? 60 : 85);
            if (beat) beatAt = Environment.TickCount;
            if (visible && (moving || dirty || beat || (over && Settings.Glow > 0 && Environment.TickCount - beatAt > 33))) { Draw(); dirty = false; }
            if (!want && visible && shown == 0) { visible = false; SetShown(false); }
            Fast(moving || over || grabbed || greeting || mood == 3);
        }
        bool greeting, small0; int rings, sec0;
        // Is any window under the closed notch: one that fills the screen, two side by side, or one that was moved there?
        bool crowded; int crowdAt; IntPtr crowdFor;
        bool Crowded()
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (Environment.TickCount - crowdAt < 300 && fg == crowdFor) return crowded;
            crowdAt = Environment.TickCount; crowdFor = fg; int w = Math.Min(W - Px(16), cw + Px(150));
            return crowded = Behind.Windowed(new Rectangle(win.X + (int)centre - w / 2, win.Y + (int)top0, w, ch));
        }
        bool Slim { get { return Settings.NotchSlim && side == 0; } }      // the thin strip over a full-size window has something in it

        RectangleF Shape()
        {
            if (side != 0)
            {
                float thin = Px(42), tall0 = Px(152) + Px(58) * wide * (1 - say), tw = thin + (W - Px(8) - thin) * open, th = tall0 + (H - Px(16) - tall0) * open;
                tw += (Px(236) - thin) * say * (1 - open); th += (Px(40) - tall0) * say * (1 - open);
                tw -= tuck * (1 - open) * (tw - Px(5));
                return new RectangleF(side == 1 ? 0 : W - tw, centre - th / 2 + (Px(8) + (H - Px(16)) / 2f - centre) * open, tw, th);
            }
            float c0 = Math.Min(W - Px(16), cw + Px(150) * wide + Px(70) * longer * wide), w = c0 + (W - Px(16) - c0) * open, h = ch + (H - Px(8) - top1 - ch) * open;
            float hidden = tuck * (1 - open);
            w -= hidden * (Px(70) + Px(70) * longer * wide);
            h -= hidden * (ch - Px(Slim ? 15 : 5)); float raise = Floating && Settings.NotchY < 20 ? hidden * top0 : 0;      // tucked away it sits on the very edge
            float x = Math.Max(Px(8), Math.Min(W - Px(8) - w, centre - w / 2));
            if (!Floating && Settings.NotchX == 500) x = (W - w) / 2f;
            return new RectangleF(x, top0 + (top1 - top0) * open - raise, w, h);
        }

        int sheetAt;                                            // when the big panel was last drawn in advance; 0 = not yet
        void Ahead() { Prepare(delegate { G.TranslateTransform(0, top1); DrawLarge(1); }); sheetAt = Environment.TickCount | 1; }
        void Draw()
        {
            G.Clear(Color.Transparent);
            RectangleF s = Shape();
            float rad = Math.Min(Px(13) + Px(13) * open, s.Height * 0.8f); if (Settings.Isle && Floating) rad = Math.Min(s.Height / 2, Px(15) + Px(9) * open);
            using (GraphicsPath p = new GraphicsPath())
            {
                float d = Math.Max(1, Math.Min(rad * 2, s.Height));
                RectangleF full0 = side == 1 ? new RectangleF(s.X - Px(40), s.Y, s.Width + Px(40), s.Height) : side == 2 ? new RectangleF(s.X, s.Y, s.Width + Px(40), s.Height) : Floating ? s : new RectangleF(s.X, -2, s.Width, s.Height + 2);
                if (Floating || side != 0) { using (GraphicsPath q = Round(full0, side != 0 ? Math.Min(Px(16) + Px(12) * open, s.Width * 0.9f) : rad)) p.AddPath(q, false); }
                else
                {
                    p.AddLine(s.X, -2, s.Right, -2);
                    p.AddArc(s.Right - d, s.Bottom - d, d, d, 0, 90);
                    p.AddArc(s.X, s.Bottom - d, d, d, 90, 90);
                    p.CloseFigure();
                }
                if (tuck < 0.5f) Neon(full0, p);
                float slim = Slim ? tuck * (1 - Math.Min(1, open * 3)) : 0;
                if (Settings.GlassNotch && Settings.Black == 0)
                {
                    Rectangle part = Rectangle.Round(s); part.Intersect(new Rectangle(0, 0, win.Width, win.Height));
                    if (open == 0 || Environment.TickCount - lightAt > 400) { lightAt = Environment.TickCount; light0 = Behind.Light(Backdrop(win), part); } float li = light0;      // measuring it for every frame would slow the opening
                    pale = pale ? li > 0.52f : li > 0.62f;      // the gap keeps it from flickering between the two
                    if (Settings.Isle) { pale = false; Plate(full0, p, win, 172 + (int)(Math.Min(0.8f, li) * 40), 215, 0); }
                    else Plate(full0, p, win, 66 + (int)(Math.Min(0.62f, li) * 150), 175, pale ? 1 : 0);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(Settings.Black > 0 ? Color.Black : Color.FromArgb(246, 10, 11, 16))) G.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(46, 255, 255, 255), Math.Max(1, Dpi))) G.DrawPath(pen, p);
                }
                if (Broad && open > 0.02f) using (SolidBrush b = new SolidBrush(A(open * 0.80f, Color.FromArgb(6, 6, 11)))) G.FillPath(b, p);
                if (slim > 0.02f) using (SolidBrush b = new SolidBrush(A(slim * 0.86f, Color.FromArgb(8, 8, 14)))) G.FillPath(b, p);      // dark, so the neon stands out on any page
                Region old = G.Clip;
                G.SetClip(p);
                if (slim > 0.02f) DrawSlim(s, slim);
                float little = (1 - Math.Min(1, open * 3)) * (1 - tuck);
                if (little > 0.02f) 
                {
                    if (side != 0 && say > 0.4f) { G.TranslateTransform(0, s.Y + (s.Height - ch) / 2); DrawSmall(s, little); }
                    else if (side != 0) { G.TranslateTransform(0, s.Y); DrawTall(s, little * (1 - say)); }
                    else { G.TranslateTransform(0, s.Y); DrawSmall(s, little); }
                    G.ResetTransform();
                }
                float full = Math.Max(0, (open - 0.30f) / 0.70f);
                if (open < 0.999f && full > 0.02f || open < 0.999f && sheetAt == 0)      // on the way: the prepared picture slides in
                {
                    if (sheetAt == 0) Ahead(); if (full > 0.02f) Lay2(s, full);
                }
                else if (full > 0.02f) { G.TranslateTransform(0, top1); DrawLarge(full); G.ResetTransform(); sheetAt = 0; }
                G.Clip = old;
                old.Dispose();
                if ((peekMic || peekCam) && side == 0 && open < 0.3f)      // orange: microphone, green: camera
                {
                    float px = s.Right - Px(tuck > 0.5f ? 9 : 10), py = s.Y + s.Height / 2 - Px(2.5f); for (int i = 0; i < 2; i++) if (i == 0 ? peekMic : peekCam) { using (SolidBrush b = new SolidBrush(i == 0 ? Color.FromArgb(255, 158, 44) : Color.FromArgb(64, 226, 110))) G.FillEllipse(b, px, py, Px(5), Px(5)); px -= Px(7); }
                }
                float edge = Math.Max(slim, moodOn * (1 - Math.Min(1, open * 3)));
                if (edge > 0.02f) NeonEdge(side == 0 ? s : full0, p, edge);
            }
            Present(win.X, win.Y, shown);
        }

        // Text follows the theme on glass, so it stays readable on the light one.
        float light0; int lightAt;
        static bool pale;                                      // the glass is over something bright
        static Color Ink { get { return !Settings.GlassNotch || Settings.Black > 0 ? Color.White : pale ? Color.FromArgb(22, 27, 42) : Color.White; } }
        static Color Soft { get { return Color.FromArgb(205, Ink); } }
        static bool Light { get { return Ink.GetBrightness() < 0.5f; } }

        static Color A(float a, Color c) { return Color.FromArgb((int)(Math.Max(0, Math.Min(1, a)) * c.A), c); }

        void Str(string t, float x, float y, float w, float h, float px, FontStyle st, Color c, StringAlignment al)
        {
            using (Font f = new Font("Segoe UI", px * Dpi, st, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                G.DrawString(t, f, b, new RectangleF(x, y, w, h), sf);
            }
        }

        string Remaining()
        {
            TimeSpan r = paused ? left2 : focusEnd - DateTime.Now + TimeSpan.FromMilliseconds(900);
            if (r < TimeSpan.Zero) r = TimeSpan.Zero;
            return Long2(r);
        }

        void DrawSmall(RectangleF s, float a)
        {
            float m = Px(14);
            if (greeting && DateTime.Now >= flashEnd)
            {
                float t0 = (Environment.TickCount - hello - 500) / 2100f, out0 = Math.Max(0, Math.Min(1, (4200 - (Environment.TickCount - hello)) / 500f));
                t0 = Math.Max(0, Math.Min(1, t0)); Hand.Hello(G, new RectangleF(s.X, Px(4), s.Width, ch - Px(8)), t0 * t0 * (3 - 2 * t0), A(a * out0, Ink)); return;
            }
            if (DateTime.Now < flashEnd && wide > 0.35f || side != 0)
            {
                Color ac = Theme.Current.Accent;
                if (flashValue >= 0)
                {
                    Glyph(flashIcon, new RectangleF(s.X + m, Px(3), Px(24), Px(24)), A(a, Ink));
                    RectangleF q = new RectangleF(s.X + m + Px(34), Px(11), s.Width - m * 2 - Px(82), Px(7));
                    using (GraphicsPath p = Round(q, Px(4))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(56, Ink)))) G.FillPath(b, p);
                    q.Width = Math.Max(q.Height, q.Width * flashValue);
                    using (GraphicsPath p = Round(q, Px(4))) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(q, 1, 1), ac, Theme.Second(ac), 0f)) G.FillPath(b, p);
                    Str((int)Math.Round(flashValue * 100) + "%", s.X + m, 0, s.Width - m * 2, ch - Px(1), 13, FontStyle.Bold, A(a, Ink), StringAlignment.Far);
                }
                else if (flashText != null) Str(flashText, s.X + m, 0, s.Width - m * 2, ch - Px(1), 13, FontStyle.Bold, A(a, flashIcon == -2 ? ac : Ink), StringAlignment.Center);
                return;
            }
            string l = DateTime.Now.ToString(Settings.Hours24 ? "HH:mm" : "h:mm tt");
            Str(l, s.X + m, 0, s.Width - m * 2, ch - Px(1), 13, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
            Color acc = Theme.Current.Accent;
            if (Settings.NotchSong && seen != null && seen.Playing && wide > 0.9f)
            {
                float left = s.X + Px(84), right = s.Right - Px(Counting ? (CountText().Length > 5 ? 74 : 60) : Stats.Battery >= 0 ? 70 : 60);
                if (Settings.MusicBars) { right -= Px(26); Loudness.Bars(G, new RectangleF(right + Px(3), Px(7), Px(20), Px(15)), 5, acc, Theme.Second(acc)); }
                NowPlaying.DrawArt(G, seen, new RectangleF(left, Px(5), Px(19), Px(19)), Px(5), a, acc);
                Machine(left + Px(30), ch / 2 - Px(0.5f), Px(5), seen.Phone, A(a, acc)); left += Px(16);
                Str(sung != "" ? sung : seen.Title, left + Px(23), 0, right - left - Px(23), ch - Px(1), 12.5f, FontStyle.Regular, A(a, Ink), StringAlignment.Near);
            }
            if (Settings.NotchIcons && wide < 0.05f && !Counting)
            {
                float ix = s.Right - m - Px(Stats.Battery >= 0 ? 58 : 44);
                if (Switches.Bluetooth == 1) { ix -= Px(16); Switches.Icon(G, 1, new RectangleF(ix, Px(7), Px(14), Px(14)), A(a, Switches.BtName != "" ? Theme.Current.Accent : Soft), 1, Dpi); }
                if (Switches.Wifi >= 0) { ix -= Px(19); Switches.Icon(G, 0, new RectangleF(ix, Px(6), Px(15), Px(15)), A(a * (Switches.Wifi == 1 ? 1 : 0.35f), Soft), 1, Dpi); }
            }
            if (Counting) Str(CountText(), s.X + m, 0, s.Width - m * 2, ch - Px(1), 13, FontStyle.Bold, A(a, acc), StringAlignment.Far);
            else if (Stats.Battery >= 0)
            {
                RectangleF br = new RectangleF(s.Right - m - Px(47), Px(8.5f), Px(12), Px(12)); Color bc = Stats.Battery < 0.205f && !Stats.Charging ? Color.FromArgb(255, 96, 84) : Color.FromArgb(48, 214, 112);
                if (Stats.Charging) Bolt(new RectangleF(br.X + Px(1), br.Y - Px(0.5f), Px(10), Px(13)), A(a, bc));
                else using (Pen p = new Pen(A(a, Color.FromArgb(60, Ink)), 2.4f * Dpi)) G.DrawEllipse(p, br);
                if (!Stats.Charging) using (Pen p = new Pen(A(a, bc), 2.4f * Dpi)) { p.StartCap = p.EndCap = LineCap.Round; G.DrawArc(p, br, -90, Math.Max(1, 360 * Stats.Battery)); }
                Str((int)Math.Round(Stats.Battery * 100) + "%", s.X + m, 0, s.Width - m * 2, ch - Px(1), 12.5f, FontStyle.Regular, A(a, BatteryColor()), StringAlignment.Far);
            }
            else Str(DateTime.Now.ToString("ddd d"), s.X + m, 0, s.Width - m * 2, ch - Px(1), 12.5f, FontStyle.Regular, A(a, Soft), StringAlignment.Far);
        }

        static Color BatteryColor()
        {
            if (Stats.Charging) return Light ? Color.FromArgb(18, 128, 62) : Color.FromArgb(120, 226, 150);
            return Stats.Battery < 0.205f ? (Light ? Color.FromArgb(196, 40, 24) : Color.FromArgb(255, 116, 100)) : Soft;
        }

        void Bolt(RectangleF r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) G.FillPolygon(b, new PointF[] { new PointF(r.X + r.Width * .62f, r.Y), new PointF(r.X, r.Y + r.Height * .58f), new PointF(r.X + r.Width * .44f, r.Y + r.Height * .58f), new PointF(r.X + r.Width * .34f, r.Bottom), new PointF(r.Right, r.Y + r.Height * .40f), new PointF(r.X + r.Width * .54f, r.Y + r.Height * .40f) });
        }
        string stripText = ""; int stripAt; float wordsSoft;
        void DrawSlim(RectangleF s, float a)
        {
            Color acc = Theme.Current.Accent, two = Theme.Second(acc); float m = Px(12), h = s.Height - Px(2); bool play = seen != null && seen.Playing && Settings.MusicBars, count = Counting;
            string t = DateTime.Now.ToString(Settings.Hours24 ? "HH:mm:ss" : "h:mm:ss");
            // time, then the battery: a lightning sign only while charging
            string bat = Stats.Battery < 0 ? "" : (int)Math.Round(Stats.Battery * 100) + "%"; bool plug = Stats.Charging; float tw, bw = 0, top = s.Y - Px(0.5f), right = s.Right - m;
            using (Font f = new Font("Segoe UI", 10.5f * Dpi, FontStyle.Bold, GraphicsUnit.Pixel)) { tw = G.MeasureString(t, f).Width; if (bat != "") bw = G.MeasureString(bat, f).Width + (plug ? Px(8) : 0) + Px(3); }
            if (count && tw + bw + Px(44) > s.Width - m * 2) bw = 0;            // no room beside a running timer
            float x0 = play || count ? s.X + m : s.X + (s.Width - tw - bw) / 2;
            Str(t, x0, top, tw + Px(4), h, 10.5f, FontStyle.Bold, A(a, Color.White), StringAlignment.Near);
            if (bw > 0)
            {
                Color bc = plug ? Color.FromArgb(70, 232, 128) : Stats.Battery < 0.205f ? Color.FromArgb(255, 96, 92) : Color.FromArgb(214, 220, 234); float bx = x0 + tw + Px(3);
                if (plug) { Bolt(new RectangleF(bx, s.Y + (h - Px(9)) / 2, Px(7), Px(9)), A(a, bc)); bx += Px(8); }
                Str(bat, bx, top, bw + Px(6), h, 10.5f, FontStyle.Bold, A(a, bc), StringAlignment.Near);
            }
            float left = x0 + tw + bw + Px(6);
            if (count) { string c = CountText(); Str(c, s.X + m, s.Y - Px(0.5f), s.Width - m * 2, h, 10.5f, FontStyle.Bold, A(a, Theme.Mix(acc, Color.White, 0.25f)), StringAlignment.Far); right -= Px(c.Length > 5 ? 48 : 38); }
            bool words = Settings.NotchWords && seen != null && seen.Playing && Lyrics.Has, sing2 = words && sung != "" && right - left > Px(40); wordsSoft += ((words ? 1 : 0) - wordsSoft) * 0.2f; float soft = a * (1 - 0.68f * wordsSoft);
            if (play && right - left > Px(30)) Loudness.Strip(G, new RectangleF(left, s.Y + Px(1), right - left, h - Px(3)), Dpi, A(soft, Theme.Mix(acc, Color.White, 0.15f)), A(soft, two));
            if (sing2)          // the line being sung; a long one slides along so all of it can be read
            {
                if (sung != stripText) { stripText = sung; stripAt = Environment.TickCount; }
                float lw = TextW(sung, 10.5f, FontStyle.Bold) + Px(2), room = right - left, over2 = lw - room, sec = (Environment.TickCount - stripAt) / 1000f, go = Math.Min(1, sec / 0.25f); Region o = G.Clip; G.SetClip(new RectangleF(left, s.Y, room, s.Height), CombineMode.Intersect);
                float tx = over2 <= 0 ? left + (room - lw) / 2 : left - over2 * Math.Max(0, Math.Min(1, (sec - 0.5f) / Math.Max(0.8f, Math.Min(2.6f, over2 / Px(55)))));
                Str(sung, tx + 1, top + 1, lw + Px(14), h, 10.5f, FontStyle.Bold, A(a * go * 0.8f, Color.Black), StringAlignment.Near); Str(sung, tx, top, lw + Px(14), h, 10.5f, FontStyle.Bold, A(a * go, Color.White), StringAlignment.Near); G.Clip = o; o.Dispose();
            }
        }

        // Light along the lower edge: a wide soft glow, then a thin bright line. The two colours drift slowly from side to side.
        // 0 nothing special, 1 charging, 2 nearly empty, 3 a notification has just come
        int Mood()
        {
            if (!Settings.NeonState) return 0;
            if (Notices.Arrived != 0 && Environment.TickCount - Notices.Arrived < 9000) return 3;
            return Stats.Battery < 0 ? 0 : Stats.Charging ? 1 : Stats.Battery < 0.205f ? 2 : 0;       // 20% and below
        }
        int mood; float moodOn; Color neon1 = Color.Empty, neon2;
        void Moody()
        {
            Color a = Theme.Mix(Theme.Current.Accent, Color.White, 0.1f), b = Theme.Second(Theme.Current.Accent);
            if (mood == 1) { a = Color.FromArgb(40, 224, 104); b = Color.FromArgb(168, 255, 96); }
            else if (mood == 2) { a = Color.FromArgb(255, 44, 58); b = Color.FromArgb(255, 122, 48); }
            else if (mood == 3) { a = Color.FromArgb(255, Settings.NeonNews >> 16 & 255, Settings.NeonNews >> 8 & 255, Settings.NeonNews & 255); b = Theme.Mix(a, Color.White, 0.45f); }
            if (neon1.IsEmpty) { neon1 = a; neon2 = b; return; }
            neon1 = Near(neon1, a); neon2 = Near(neon2, b); changing = neon1 != a || neon2 != b;
        }
        bool changing;
        static Color Near(Color c, Color goal) { return Math.Abs(c.R - goal.R) + Math.Abs(c.G - goal.G) + Math.Abs(c.B - goal.B) < 12 ? goal : Theme.Mix(c, goal, 0.14f); }

        void NeonEdge(RectangleF s, GraphicsPath p, float a)
        {
            Color acc = neon1, two = neon2; if (mood == 3) a *= 0.62f + 0.38f * (float)Math.Cos((Environment.TickCount - Notices.Arrived) / 230.0);
            if (mood == 2 && Settings.NeonBlink) { float w = (float)(0.5 + 0.5 * Math.Cos(Environment.TickCount % 1100 / 1100.0 * Math.PI * 2)); a *= 0.06f + 0.94f * Math.Max(0, Math.Min(1, (w - 0.3f) * 2.5f)); }      // about one blink a second, drawn slowly to spare the battery
            float shift = (float)(0.5 + 0.35 * Math.Sin(Environment.TickCount / 1800.0));
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(s.X - Px(8), -Px(10), s.Width + Px(16), s.Height + Px(24)), acc, acc, 0f))
                for (int i = 0; i < 4; i++)
                {
                    int k = new int[] { 26, 44, 90, 255 }[i]; ColorBlend c = new ColorBlend(3); c.Positions = new float[] { 0, shift, 1 }; c.Colors = new Color[] { A(a, Color.FromArgb(k, acc)), A(a, Color.FromArgb(k, two)), A(a, Color.FromArgb(k, acc)) };
                    b.InterpolationColors = c; using (Pen n = new Pen(b, Px(new float[] { 9, 6, 3.4f, 1.5f }[i]))) { n.LineJoin = LineJoin.Round; G.DrawPath(n, p); }
                }
        }

        // ------------------------------------------------ details page for Wi-Fi or Bluetooth
        int page, hotPage = -1; float pageAt, pageMax; int pageTime;       // page: 0 closed, 1 Wi-Fi, 2 Bluetooth
        RectangleF backBox, switchBox, moreBox, leaveBox, listBox;
        readonly List<RectangleF> lines = new List<RectangleF>();

        void OpenPage2(int p) { page = p; pageAt = 0; hotPage = -1; Details.Rows = new List<NetRow>(); Details.Info = ""; Details.Problem = "Loading..."; Reload(true); dirty = true; }
        void Reload(bool scan) { pageTime = Environment.TickCount; Details.Load(page, scan, delegate { dirty = true; }); }

        // 1000 back, 1001 on/off, 1002 more, 1003 disconnect, or the number of the line
        readonly List<Spot> btKeys = new List<Spot>(); string btSure = "";
        int PageHit(Point p)
        {
            if (page == 2 && listBox.Contains(p)) foreach (Spot q in btKeys) if (q.Box.Contains(p)) return q.Id;
            if (page > 2) { foreach (Spot q in spots) if (q.Box.Contains(p)) return q.Id; return -1; }
            if (backBox.Contains(p)) return 1000; if (switchBox.Contains(p)) return 1001; if (moreBox.Contains(p)) return 1002; if (leaveBox.Contains(p)) return 1003;
            if (listBox.Contains(p)) for (int i = 0; i < lines.Count; i++) if (lines[i].Contains(p)) return i;
            return -1;
        }

        void PageClick(int k)
        {
            if (page > 2) { SpotClick(k); return; }
            bool wifi = page == 1; int st = wifi ? Switches.Wifi : Switches.Bluetooth;
            Action<string> after = delegate(string t) { Say(t); Thread.Sleep(1200); Reload(false); };
            if (k == 1000) page = 0;
            else if (k == 1001) { if (st >= 0) { Details.Problem = ""; Switches.Press(page - 1, after); } else Switches.OpenPage(page - 1); }
            else if (k == 1002) { if (wifi && Details.Problem == "location") Shell.OpenSoon("ms-settings:privacy-location"); else Switches.OpenPage(page - 1); }
            else if (k == 1003) Details.Leave(after);
            else if (k >= 1100 && k < 1300)
            {
                int i = k % 100; if (i >= Details.Rows.Count) return; NetRow r = Details.Rows[i]; if (Details.Working != "") return; Action again = delegate { Details.Joined(); Reload(false); };
                if (k < 1200) { btSure = ""; Details.Work(r.Mac, r.On ? "Disconnecting..." : "Connecting..."); Details.Link(r, !r.On, Say, again); }
                else if (btSure != r.Mac) btSure = r.Mac; else { btSure = ""; Details.Work(r.Mac, "Removing..."); Details.Forget(r, Say, again); }
            }
            else if (k >= 0 && k < Details.Rows.Count) { if (wifi) { NetRow r = Details.Rows[k]; if (!r.On && r.Known) r.Note = "Connecting..."; Details.Join(r, after); } else { NetRow r = Details.Rows[k]; btSure = ""; if (Details.Working != "") { } else if (r.Kind == 4 && !r.On) PageClick(1100 + k); else if (!r.On) Say(r.Kind == 2 ? "Connect from the phone" : "Use it, and it connects by itself"); } }
            dirty = true;
        }

        void DrawPage(float x, float y, float w, float end, float a)
        {
            Color acc = Theme.Current.Accent, dim = Soft; bool wifi = page == 1; int st = wifi ? Switches.Wifi : Switches.Bluetooth; List<NetRow> rows = Details.Rows;
            backBox = new RectangleF(x, y, Px(32), Px(32));
            using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(hotPage == 1000 ? 80 : 36, Ink)))) G.FillEllipse(b, backBox);
            using (Pen p = new Pen(A(a, Ink), 2 * Dpi)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; float cx = x + Px(16), cy = y + Px(16), k = Px(5); G.DrawLines(p, new PointF[] { new PointF(cx + k * 0.6f, cy - k), new PointF(cx - k * 0.6f, cy), new PointF(cx + k * 0.6f, cy + k) }); }
            Str(wifi ? "Wi-Fi" : "Bluetooth", x + Px(42), y, w - Px(100), Px(32), 17, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
            switchBox = new RectangleF(x + w - Px(46), y + Px(4), Px(46), Px(25));
            using (GraphicsPath p = Round(switchBox, Px(13))) using (SolidBrush b = new SolidBrush(A(a, st == 1 ? acc : Color.FromArgb(70, Ink)))) G.FillPath(b, p);
            using (SolidBrush b = new SolidBrush(A(a, Color.White))) G.FillEllipse(b, st == 1 ? switchBox.Right - Px(22) : switchBox.X + Px(3), switchBox.Y + Px(3), Px(19), Px(19));
            y += Px(40);

            string info = st == 0 ? "Turned off" : st < 0 ? "Not available on this PC" : Details.Info;
            if (info != "") { Str(info, x + Px(2), y, w, Px(20), 12, FontStyle.Regular, A(a, dim), StringAlignment.Near); y += Px(24); }

            float mh = Px(32);
            moreBox = new RectangleF(x, end - mh, w, mh);
            string more = wifi && Details.Problem == "location" ? "Allow location, so Windows shows networks" : wifi ? "Wi-Fi settings" : "Add a new device";
            using (GraphicsPath p = Round(moreBox, Px(12))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(hotPage == 1002 ? 78 : 34, Ink)))) G.FillPath(b, p);
            Str(more, moreBox.X + Px(6), moreBox.Y, moreBox.Width - Px(12), mh, 12, FontStyle.Bold, A(a, Ink), StringAlignment.Center);

            listBox = new RectangleF(x, y, w, end - mh - Px(8) - y); lines.Clear(); btKeys.Clear(); leaveBox = RectangleF.Empty;
            string words = Details.Problem == "location" ? (rows.Count > 0 ? "" : "Windows needs location access to list networks") : rows.Count > 0 ? "" : st != 1 ? "" : Details.Problem != "" ? Details.Problem : wifi ? "No networks found" : "No paired devices";
            if (words != "") { Str(words, x, y, w, Math.Min(listBox.Height, Px(60)), 13, FontStyle.Regular, A(a, dim), StringAlignment.Center); return; }
            if (st == 0) return;
            float rh = Px(44); pageMax = Math.Max(0, rows.Count * rh - listBox.Height); pageAt = Math.Max(0, Math.Min(pageMax, pageAt));
            Region old = G.Clip; G.IntersectClip(listBox);
            for (int i = 0; i < rows.Count; i++)
            {
                NetRow r = rows[i]; RectangleF l = new RectangleF(x, y + i * rh - pageAt, w, rh - Px(4)); lines.Add(l);
                if (l.Bottom < listBox.Y || l.Y > listBox.Bottom) continue;
                using (GraphicsPath p = Round(l, Px(12))) using (SolidBrush b = new SolidBrush(A(a, r.On ? Color.FromArgb(70, acc) : Color.FromArgb(hotPage == i ? 58 : 20, Ink)))) G.FillPath(b, p);
                float ix = l.X + Px(10), iy = l.Y + (l.Height - Px(20)) / 2, right = l.Right - Px(10);
                if (wifi) Waves(new RectangleF(ix, iy, Px(20), Px(20)), r.Signal, A(a, Ink)); else Switches.Icon(G, 1, new RectangleF(ix + Px(1), iy + Px(1), Px(18), Px(18)), A(a, r.On ? Ink : dim), 1, Dpi);
                if (wifi && r.On)
                {
                    leaveBox = new RectangleF(right - Px(80), l.Y + Px(7), Px(80), l.Height - Px(14)); right = leaveBox.X - Px(6);
                    using (GraphicsPath p = Round(leaveBox, Px(9))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(hotPage == 1003 ? 100 : 46, Ink)))) G.FillPath(b, p);
                    Str("Disconnect", leaveBox.X, leaveBox.Y, leaveBox.Width, leaveBox.Height, 11, FontStyle.Bold, A(a, Ink), StringAlignment.Center);
                    leaveBox.Intersect(listBox);
                }
                if (!wifi && Details.Working != r.Mac && r.Mac != "" && !r.Le && i < 100)        // remove, and connect or disconnect
                {
                    bool sure = btSure == r.Mac; float bh2 = l.Height - Px(14); for (int z = 0; z < 2; z++)
                    {
                        if (z == 1 && (sure || !r.On && r.Kind != 4)) break; float bw2 = z == 0 ? (sure ? Px(78) : bh2) : Px(82); RectangleF k = new RectangleF(right - bw2, l.Y + Px(7), bw2, bh2); right = k.X - Px(6); int id = (z == 0 ? 1200 : 1100) + i; Spot q = new Spot(); q.Box = k; q.Id = id; btKeys.Add(q); bool hv = hotPage == id, blue = z == 1 && !r.On;
                        using (GraphicsPath p = Round(k, Px(9))) using (SolidBrush b = new SolidBrush(A(a, z == 0 && sure ? Color.FromArgb(hv ? 255 : 220, 226, 62, 70) : blue ? Color.FromArgb(hv ? 255 : 215, acc) : Color.FromArgb(hv ? 100 : 46, Ink)))) G.FillPath(b, p);
                        if (z == 0 && !sure) using (Pen n = new Pen(A(a, Ink), 1.5f * Dpi)) { n.StartCap = n.EndCap = LineCap.Round; float cx = k.X + k.Width / 2, cy = k.Y + k.Height / 2, u = Px(3.6f); G.DrawLine(n, cx - u, cy - u, cx + u, cy + u); G.DrawLine(n, cx - u, cy + u, cx + u, cy - u); }
                        else Str(z == 0 ? "Remove?" : r.On ? "Disconnect" : "Connect", k.X, k.Y, k.Width, k.Height, 11, FontStyle.Bold, A(a, blue && acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Ink), StringAlignment.Center);
                    }
                }
                if (!wifi && r.Battery >= 0)
                {
                    Str(r.Battery + "%", right - Px(74), l.Y, Px(44), l.Height, 12, FontStyle.Bold, A(a, Ink), StringAlignment.Far);
                    RectangleF q = new RectangleF(right - Px(26), l.Y + l.Height / 2 - Px(6), Px(22), Px(12));
                    using (GraphicsPath p = Round(q, Px(3))) using (Pen n = new Pen(A(a, dim), 1.3f * Dpi)) G.DrawPath(n, p);
                    using (SolidBrush b = new SolidBrush(A(a, r.Battery <= 20 ? Color.FromArgb(255, 110, 96) : Color.FromArgb(90, 214, 130)))) G.FillRectangle(b, q.X + Px(2), q.Y + Px(2), Math.Max(Px(2), (q.Width - Px(4)) * r.Battery / 100f), q.Height - Px(4));
                    right -= Px(80);
                }
                else if (wifi && r.Locked) { Lock(new RectangleF(right - Px(14), l.Y + (l.Height - Px(14)) / 2, Px(14), Px(14)), A(a, dim)); right -= Px(20); }
                Str(r.Name, l.X + Px(38), l.Y + Px(2), right - l.X - Px(38), l.Height / 2, 13.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
                Str((!wifi && r.Mac != "" && Details.Working == r.Mac ? Details.WorkingOn : r.Note) + (wifi && r.Signal >= 0 ? ", " + r.Signal + "%" : ""), l.X + Px(38), l.Y + l.Height / 2 - Px(1), right - l.X - Px(38), l.Height / 2 - Px(2), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near);
            }
            G.Clip = old; old.Dispose();
            if (pageMax > 0)
            {
                float bh = listBox.Height * listBox.Height / (pageMax + listBox.Height);
                using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(110, Ink)))) G.FillRectangle(b, x + w + Px(4), listBox.Y + (listBox.Height - bh) * pageAt / pageMax, Px(3), bh);
            }
        }

        void Waves(RectangleF r, int signal, Color c)
        {
            float x = r.X + r.Width / 2, y = r.Y + r.Height / 2, u = r.Width / 2; int lit = signal < 0 || signal > 75 ? 3 : signal > 45 ? 2 : signal > 20 ? 1 : 0;
            for (int k = 1; k <= 3; k++)
                using (Pen p = new Pen(k <= lit ? c : Color.FromArgb(c.A / 4, c), u * 0.17f)) { p.StartCap = p.EndCap = LineCap.Round; float q = u * 0.42f * k; G.DrawArc(p, x - q, y + u * 0.62f - q, q * 2, q * 2, 225, 90); }
            using (SolidBrush b = new SolidBrush(c)) G.FillEllipse(b, x - u * 0.13f, y + u * 0.5f, u * 0.26f, u * 0.26f);
        }
        void Lock(RectangleF r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) using (Pen p = new Pen(c, r.Width * 0.12f))
            { using (GraphicsPath q = Round(new RectangleF(r.X + r.Width * .15f, r.Y + r.Height * .45f, r.Width * .7f, r.Height * .5f), r.Width * .1f)) G.FillPath(b, q); G.DrawArc(p, r.X + r.Width * .28f, r.Y + r.Height * .08f, r.Width * .44f, r.Height * .7f, 180, 180); }
        }

        // ------------------------------------------------ pages 3 and 4: screen time, timer and stopwatch
        class Spot { public RectangleF Box; public int Id; }
        readonly List<Spot> spots = new List<Spot>();
        void Add2(RectangleF r, int id) { Spot s = new Spot(); s.Box = r; s.Id = id; spots.Add(s); }
        int dayBack; bool swTab, paused; TimeSpan left2; readonly Stopwatch watch = new Stopwatch(); readonly List<TimeSpan> laps = new List<TimeSpan>();
        readonly Dictionary<string, Bitmap> small2 = new Dictionary<string, Bitmap>();
        bool Counting { get { return focusing || watch.IsRunning; } }
        static string Long2(TimeSpan r) { return r.TotalHours >= 1 ? (int)r.TotalHours + ":" + r.Minutes.ToString("00") + ":" + r.Seconds.ToString("00") : r.Minutes.ToString("00") + ":" + r.Seconds.ToString("00"); }
        string CountText() { return focusing ? Remaining() : Long2(watch.Elapsed); }

        void OpenPage3(int p) { page = p; pageAt = pageMax = 0; hotPage = -1; dayBack = 0; if (p == 4) swTab = watch.IsRunning && !focusing; else Pictures(); dirty = true; Fast(true); }

        // App pictures are loaded when the page opens and dropped when it closes.
        void Pictures()
        {
            List<string> want = new List<string>(); foreach (Used u in ScreenTime.Apps(DateTime.Today.AddDays(-dayBack))) if (!small2.ContainsKey(u.Target) && want.Count < 12) want.Add(u.Target);
            if (want.Count == 0) return; int size = Px(26);
            Thread t = new Thread(delegate()
            {
                foreach (string s in want)
                {
                    string k = s; Bitmap b = null; try { b = Shell.GetIcon(k, size); } catch { } if (b == null) continue;
                    try { BeginInvoke(new Action(delegate { if (page != 3 || small2.ContainsKey(k)) { b.Dispose(); return; } small2[k] = b; dirty = true; })); } catch (InvalidOperationException) { b.Dispose(); }
                }
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        void DropPictures() { foreach (Bitmap b in small2.Values) b.Dispose(); small2.Clear(); }

        void Pill2(RectangleF r, string t, int id, float px, bool on, float a)
        {
            Color acc = Theme.Current.Accent; Add2(r, id);
            using (GraphicsPath p = Round(r, r.Height / 2)) using (SolidBrush b = new SolidBrush(A(a, on ? (hotPage == id ? Theme.Mix(acc, Color.White, 0.2f) : acc) : Color.FromArgb(hotPage == id ? 84 : 36, Ink)))) G.FillPath(b, p);
            Str(t, r.X, r.Y, r.Width, r.Height, px, FontStyle.Bold, A(a, on ? (acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White) : Ink), StringAlignment.Center);
        }
        void BackKey(float x, float y, float a)
        {
            RectangleF r = new RectangleF(x, y, Px(32), Px(32)); Add2(r, 1000);
            using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(hotPage == 1000 ? 80 : 36, Ink)))) G.FillEllipse(b, r);
            using (Pen p = new Pen(A(a, Ink), 2 * Dpi)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; float cx = x + Px(16), cy = y + Px(16), k = Px(5); G.DrawLines(p, new PointF[] { new PointF(cx + k * 0.6f, cy - k), new PointF(cx - k * 0.6f, cy), new PointF(cx + k * 0.6f, cy + k) }); }
        }

        void DrawUse(float x, float y, float w, float end, float a)
        {
            spots.Clear(); Color acc = Theme.Current.Accent, dim = Soft; DateTime day = DateTime.Today.AddDays(-dayBack); int total = ScreenTime.Total(day);
            BackKey(x, y, a);
            Str("Screen time", x + Px(42), y, w - Px(42), Px(32), 17, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
            y += Px(38);
            Str(ScreenTime.Say(total), x, y, w * 0.5f, Px(30), 23, FontStyle.Bold, A(a, acc), StringAlignment.Near);
            Str(dayBack == 0 ? "Today" : dayBack == 1 ? "Yesterday" : day.ToString("dddd, d MMM"), x + w * 0.4f, y + Px(4), w * 0.6f, Px(24), 12.5f, FontStyle.Regular, A(a, dim), StringAlignment.Far);
            y += Px(36);
            // the last seven days; click one to see it
            int most = 3600; for (int i = 0; i < 7; i++) most = Math.Max(most, ScreenTime.Total(DateTime.Today.AddDays(-i)));
            float bw = w / 7, bh = Px(46);
            for (int i = 0; i < 7; i++)
            {
                int back = 6 - i, t = ScreenTime.Total(DateTime.Today.AddDays(-back)); float h = t == 0 ? Px(3) : Math.Max(Px(5), bh * t / most); RectangleF r = new RectangleF(x + i * bw + bw * 0.2f, y + bh - h, bw * 0.6f, h);
                Add2(new RectangleF(x + i * bw, y - Px(4), bw, bh + Px(24)), 2000 + back); bool on = back == dayBack;
                using (GraphicsPath p = Round(r, Math.Min(Px(6), h / 2))) using (SolidBrush b = new SolidBrush(A(a, on ? acc : Color.FromArgb(hotPage == 2000 + back ? 130 : 70, Ink)))) G.FillPath(b, p);
                Str(DateTime.Today.AddDays(-back).ToString("ddd"), x + i * bw, y + bh + Px(2), bw, Px(17), 10.5f, on ? FontStyle.Bold : FontStyle.Regular, A(a, on ? Ink : dim), StringAlignment.Center);
            }
            y += bh + Px(26);
            List<Used> l = ScreenTime.Apps(day); listBox = new RectangleF(x, y, w, Math.Max(1, end - y)); float rh = Px(38);
            pageMax = Math.Max(0, l.Count * rh - listBox.Height); pageAt = Math.Max(0, Math.Min(pageMax, pageAt));
            if (l.Count == 0) { Str(!Settings.ScreenTimeOn ? "Turned off in Settings > Notch" : dayBack == 0 ? "Counting starts now" : "Nothing was counted on this day", x, y, w, Math.Min(listBox.Height, Px(50)), 13, FontStyle.Regular, A(a, dim), StringAlignment.Center); return; }
            Region old = G.Clip; G.IntersectClip(listBox);
            for (int i = 0; i < l.Count; i++)
            {
                float ry = y + i * rh - pageAt; if (ry + rh < y || ry > end) continue; Used u = l[i]; Bitmap b0; RectangleF ic = new RectangleF(x, ry + Px(5), Px(26), Px(26));
                if (small2.TryGetValue(u.Target, out b0)) G.DrawImage(b0, ic);
                else { using (GraphicsPath p = Round(ic, Px(7))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(150, acc)))) G.FillPath(b, p); Str(u.Name.Substring(0, 1).ToUpper(), ic.X, ic.Y, ic.Width, ic.Height, 13, FontStyle.Bold, A(a, Color.White), StringAlignment.Center); }
                float tx = x + Px(36), tw = w - Px(36);
                Str(u.Name, tx, ry + Px(1), tw - Px(74), Px(21), 13, FontStyle.Bold, A(a, Ink), StringAlignment.Near); Str(ScreenTime.Say(u.Sec), tx + tw - Px(76), ry + Px(1), Px(76), Px(21), 12, FontStyle.Regular, A(a, dim), StringAlignment.Far);
                RectangleF q = new RectangleF(tx + Px(2), ry + Px(25), tw - Px(4), Px(5));
                using (GraphicsPath p = Round(q, Px(2.5f))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(40, Ink)))) G.FillPath(b, p);
                q.Width = Math.Max(q.Height, q.Width * u.Sec / Math.Max(1, l[0].Sec)); using (GraphicsPath p = Round(q, Px(2.5f))) using (SolidBrush b = new SolidBrush(A(a, acc))) G.FillPath(b, p);
            }
            G.Clip = old; old.Dispose();
            if (pageMax > 0) { float sh = listBox.Height * listBox.Height / (pageMax + listBox.Height); using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(110, Ink)))) G.FillRectangle(b, x + w + Px(5), listBox.Y + (listBox.Height - sh) * pageAt / pageMax, Px(3), sh); }
        }

        static readonly int[] Presets = { 1, 5, 10, 15, 25, 45, 60 };
        void DrawCount(float x, float y, float w, float end, float a)
        {
            spots.Clear(); listBox = RectangleF.Empty; bool v = side != 0; Color acc = Theme.Current.Accent, dim = Soft; float g = Px(6);
            BackKey(x, y, a); float sw = (w - Px(40) - g) / 2;
            Pill2(new RectangleF(x + Px(40), y, sw, Px(32)), "Timer", 3001, 13, !swTab, a); Pill2(new RectangleF(x + Px(40) + sw + g, y, sw, Px(32)), "Stopwatch", 3002, 13, swTab, a);
            y += Px(44); float bh = Px(38);
            if (!swTab)
            {
                string t = focusing ? Remaining() : Long2(TimeSpan.FromMinutes(Settings.FocusMinutes));
                Str(t, x + Px(40), y, w - Px(80), Px(64), t.Length > 5 ? (v ? 34 : 46) : (v ? 44 : 56), FontStyle.Bold, A(a, focusing ? (paused ? dim : acc) : Ink), StringAlignment.Center);
                if (!focusing) { Pill2(new RectangleF(x, y + Px(14), Px(36), Px(36)), "\u2212", 3003, 20, false, a); Pill2(new RectangleF(x + w - Px(36), y + Px(14), Px(36), Px(36)), "+", 3004, 20, false, a); }
                y += Px(68);
                if (focusing)
                {
                    float f = (float)Math.Max(0, Math.Min(1, (paused ? left2 : focusEnd - DateTime.Now).TotalSeconds / Math.Max(1, span)));
                    RectangleF q = new RectangleF(x, y + Px(12), w, Px(8)); using (GraphicsPath p = Round(q, Px(4))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(50, Ink)))) G.FillPath(b, p);
                    q.Width = Math.Max(q.Height, w * f); using (GraphicsPath p = Round(q, Px(4))) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(new RectangleF(x, q.Y, w, q.Height), 1, 1), A(a, acc), A(a, Theme.Second(acc)), 0f)) G.FillPath(b, p);
                }
                else
                {
                    float pw = (w - g * 6) / 7;
                    for (int i = 0; i < 7; i++) Pill2(new RectangleF(x + i * (pw + g), y, pw, Px(32)), Presets[i].ToString(), 3010 + i, 12.5f, Settings.FocusMinutes == Presets[i], a);
                    if (y + Px(110) < end) Str("minutes", x, y + Px(33), w, Px(16), 10.5f, FontStyle.Regular, A(a, dim), StringAlignment.Center);
                }
                y += Px(54); 
                if (!focusing) Pill2(new RectangleF(x, y, w, bh), "Start", 3005, 14, true, a);
                else { float hw = (w - g) / 2; Pill2(new RectangleF(x, y, hw, bh), paused ? "Continue" : "Pause", 3006, 14, true, a); Pill2(new RectangleF(x + hw + g, y, hw, bh), "Stop", 3007, 14, false, a); }
                return;
            }
            TimeSpan e = watch.Elapsed; string big = Long2(e) + "." + (e.Milliseconds / 100);
            Str(big, x, y, w, Px(64), v ? 38 : 52, FontStyle.Bold, A(a, watch.IsRunning ? acc : Ink), StringAlignment.Center);
            y += Px(70); float half = (w - g) / 2; bool some = e.Ticks > 0;
            Pill2(new RectangleF(x, y, some ? half : w, bh), watch.IsRunning ? "Stop" : some ? "Continue" : "Start", 3008, 14, true, a);
            if (some) Pill2(new RectangleF(x + half + g, y, half, bh), watch.IsRunning ? "Lap" : "Reset", 3009, 14, false, a);
            y += bh + Px(10); listBox = new RectangleF(x, y, w, Math.Max(1, end - y)); float rh = Px(26); pageMax = Math.Max(0, laps.Count * rh - listBox.Height); pageAt = Math.Max(0, Math.Min(pageMax, pageAt));
            Region old = G.Clip; G.IntersectClip(listBox);
            for (int i = 0; i < laps.Count; i++)                    // newest first
            {
                int n = laps.Count - 1 - i; float ry = y + i * rh - pageAt; if (ry + rh < y || ry > end) continue; TimeSpan one = n > 0 ? laps[n] - laps[n - 1] : laps[n];
                Str("Lap " + (n + 1), x + Px(6), ry, w * 0.3f, rh, 12.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Near); Str("+" + Long2(one) + "." + one.Milliseconds / 100, x + w * 0.3f, ry, w * 0.34f, rh, 12.5f, FontStyle.Regular, A(a, acc), StringAlignment.Center); Str(Long2(laps[n]) + "." + laps[n].Milliseconds / 100, x + w * 0.62f, ry, w * 0.38f - Px(6), rh, 12.5f, FontStyle.Regular, A(a, dim), StringAlignment.Far);
            }
            G.Clip = old; old.Dispose();
        }
        double span = 1;

        void SpotClick(int k)
        {
            if (k == 1000) page = 0;
            else if (k >= 2000 && k < 2007) { dayBack = k - 2000; pageAt = 0; Pictures(); }
            else if (k == 3001) { swTab = false; pageAt = 0; } else if (k == 3002) { swTab = true; pageAt = 0; }
            else if (k == 3003) Minutes(-1); else if (k == 3004) Minutes(1);
            else if (k >= 3010 && k < 3017) { Settings.FocusMinutes = Presets[k - 3010]; Settings.Save(); }
            else if (k == 3005) { span = Settings.FocusMinutes * 60; focusing = true; paused = false; focusEnd = DateTime.Now.AddSeconds(span); }
            else if (k == 3006) { if (paused) { paused = false; focusEnd = DateTime.Now + left2; } else { left2 = focusEnd - DateTime.Now; paused = true; } }
            else if (k == 3007) focusing = paused = false;
            else if (k == 3008) { if (watch.IsRunning) watch.Stop(); else watch.Start(); }
            else if (k == 3009) { if (watch.IsRunning) laps.Add(watch.Elapsed); else { watch.Reset(); laps.Clear(); } pageAt = 0; }
            dirty = true;
        }
        void Minutes(int by) { int m = Settings.FocusMinutes; Settings.FocusMinutes = Math.Max(1, Math.Min(600, by > 0 && m >= 60 || by < 0 && m > 60 ? m + by * 5 : m + by)); dirty = true; }

        // ------------------------------------------------ the big notch
        // Two shapes share this: wide at the top or floating, tall and narrow on the left or right edge.
        readonly RectangleF[] powers = new RectangleF[5];
        int hotPower = -1, armed = -1; bool powerOpen; DateTime armedAt;
        static readonly int[] Row = { 3, 4, 5, 6, 12, 7, 10, 11 };

        void Card2(RectangleF r, float rad, Color c, float a) { using (GraphicsPath p = Round(r, rad)) using (SolidBrush b = new SolidBrush(A(a, c))) G.FillPath(b, p); }

        // The song on a card of its own: square cover, thin line, white play button.
        float SongCard(bool draw, float a, float x, float y, float w, Song now, Color acc, Color dim)
        {
            float h = Px(108); if (!draw) return y + h;
            Color warm = now != null && now.Art != null ? Tone(now.Art, acc) : acc; RectangleF card = new RectangleF(x, y, w, h);
            using (GraphicsPath p = Round(card, Px(16))) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(card, 2, 2), A(a, Color.FromArgb(96, warm)), A(a, Color.FromArgb(34, Theme.Mix(warm, Ink, 0.4f))), 0f)) G.FillPath(b, p);
            RectangleF art = new RectangleF(x + Px(11), y + Px(11), h - Px(22), h - Px(22)); if (Settings.NotchMusic == 1) Record.Draw(G, now, art, a, acc); else NowPlaying.DrawArt(G, now ?? new Song(), art, Px(12), a * (now == null ? 0.6f : 1), acc);
            float tx = art.Right + Px(13), right = x + w - Px(14), tw = right - tx, tagW = now == null ? 0 : Px(now.Phone ? 58 : 62);
            Str(now == null ? "Nothing playing" : now.Title, tx, y + Px(9), tw - tagW - Px(4), Px(21), 14.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
            Str(now == null ? "Press play" : (now.Playing ? "" : "Paused   ") + now.Artist, tx, y + Px(29), tw, Px(17), 12, FontStyle.Regular, A(a, dim), StringAlignment.Near);
            if (now != null) { RectangleF tag = new RectangleF(right - tagW, y + Px(11), tagW, Px(17)); Card2(tag, Px(8), Color.FromArgb(44, Ink), a); Machine(tag.X + Px(11), tag.Y + tag.Height / 2, Px(5), now.Phone, A(a, Ink)); Str(now.Phone ? "Phone" : "Laptop", tag.X + Px(18), tag.Y, tagW - Px(18), tag.Height, 10.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Near); }
            progress = RectangleF.Empty; float ky = y + Px(67), key = Px(32);
            if (now != null && now.Len > 0)
            {
                double at = NowPlaying.Where(now); float part = (float)Math.Max(0, Math.Min(1, at / now.Len)); progress = new RectangleF(tx, y + Px(48), tw, Px(16)); Color bar = Theme.Mix(warm, Color.White, 0.25f);
                Card2(new RectangleF(tx, y + Px(54), tw, Px(4)), Px(2), Color.FromArgb(56, Ink), a); Card2(new RectangleF(tx, y + Px(54), Math.Max(Px(4), tw * part), Px(4)), Px(2), bar, a); using (SolidBrush b = new SolidBrush(A(a, bar))) G.FillEllipse(b, tx + tw * part - Px(5), y + Px(51), Px(10), Px(10));
                Str(Record.Clock(at), tx - Px(1), ky, Px(44), key, 11, FontStyle.Regular, A(a, dim), StringAlignment.Near); Str(Record.Clock(now.Len), right - Px(44), ky, Px(46), key, 11, FontStyle.Regular, A(a, dim), StringAlignment.Far);
            }
            for (int i = 0; i < 3; i++)
            {
                RectangleF k = buttons[i] = new RectangleF(tx + tw / 2 - key / 2 + (i - 1) * Px(46), ky, key, key); float cx = k.X + key / 2, cy = k.Y + key / 2, q = key * 0.19f;
                if (i != 1) { if (hot == i) Card2(k, key / 2, Color.FromArgb(40, Ink), a); Glyph(i, k, A(a, Ink)); continue; }
                Card2(hot == 1 ? RectangleF.Inflate(k, Px(1.5f), Px(1.5f)) : k, key, Ink, a); Color dark = Light ? Color.White : Color.FromArgb(18, 18, 26);
                using (SolidBrush b = new SolidBrush(A(a, dark))) if (now != null && now.Playing) { G.FillRectangle(b, cx - q * 0.95f, cy - q, q * 0.65f, q * 2); G.FillRectangle(b, cx + q * 0.30f, cy - q, q * 0.65f, q * 2); } else Tri(b, cx, cy, key * 0.24f, 1);
            }
            return y + h;
        }
        // The main colour of a cover, worked out once for each.
        Bitmap toneOf; Color tone;
        Color Tone(Bitmap art, Color other)
        {
            if (art == toneOf) return tone; toneOf = art;
            try { lock (art) using (Bitmap one = new Bitmap(art, 6, 6)) { float best = -1; for (int i = 0; i < 36; i++) { Color c = one.GetPixel(i % 6, i / 6); float k = c.GetSaturation() * (1 - Math.Abs(c.GetBrightness() - 0.5f)); if (k > best) { best = k; tone = c; } } } } catch { tone = other; }
            return tone;
        }

        static readonly int[] Wide4 = { 0, 1, 5, 7 }, Small4 = { 2, 3, 4, 6 };
        float QuickCards(bool draw, float a, float x, float y, float w, Color acc)
        {
            float g = Px(8), half = (w - g) / 2, th = Px(52); bool darkInk = acc.GetBrightness() > 0.55f; Color onAcc = darkInk ? Color.FromArgb(14, 16, 26) : Color.White;
            if (Settings.NotchSwitches)
            {
                for (int k = 0; draw && k < 4; k++)             // wide ones: a round picture, a name and how it is
                {
                    int i = Wide4[k], st = Switches.State(i); bool lit = st == 1; RectangleF t = tiles[i] = new RectangleF(x + k % 2 * (half + g), y + k / 2 * (th + g), half, th);
                    Card2(t, Px(15), lit ? Color.FromArgb(hotTile == i ? 128 : 96, acc) : Color.FromArgb(hotTile == i ? 54 : 26, Ink), a);
                    RectangleF o = new RectangleF(t.X + Px(9), t.Y + (th - Px(34)) / 2, Px(34), Px(34)); Card2(o, Px(17), lit ? acc : Color.FromArgb(40, Ink), a);
                    Switches.Icon(G, i, RectangleF.Inflate(o, -Px(8), -Px(8)), A(a * (st < 0 ? 0.45f : 1), lit ? onAcc : Ink), st, Dpi);
                    string name = Switches.Names[i], say = Switches.Label(i); if (say == name) say = st < 0 ? "Not here" : lit ? "On" : "Off"; if (i == 1 && lit && Switches.BtName != "" && Switches.BtBattery >= 0) name += "  " + Switches.BtBattery + "%";
                    float tx = o.Right + Px(9), tw = t.Right - tx - Px(i < 2 ? 22 : 8); Str(name, tx, t.Y + Px(9), tw, Px(17), 12.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Near); Str(say, tx, t.Y + Px(26), tw, Px(16), 11, FontStyle.Regular, A(a, Soft), StringAlignment.Near);
                    if (i < 2) using (Pen n = new Pen(A(a, Soft), Px(1.5f))) { n.StartCap = n.EndCap = LineCap.Round; n.LineJoin = LineJoin.Round; float cx = t.Right - Px(16), cy = t.Y + th / 2; G.DrawLines(n, new PointF[] { new PointF(cx, cy - Px(4)), new PointF(cx + Px(4), cy), new PointF(cx, cy + Px(4)) }); }
                }
                y += (th + g) * 2 + Px(2);
            }
            float sh = Px(36);
            for (int i = 0; i < 2; i++)                         // two thick sliders
            {
                float val = i == 0 ? Brightness.Level : volume; RectangleF t = new RectangleF(x, y + i * (sh + g), w, sh); if (!draw) continue; sliders[i] = t;
                Card2(t, sh / 2, Color.FromArgb(34, Ink), a); RectangleF gl = new RectangleF(t.X + Px(8), t.Y + (sh - Px(24)) / 2, Px(24), Px(24));
                if (val >= 0) { RectangleF f = t; f.Width = Math.Max(sh, t.Width * val); Card2(f, sh / 2, acc, a); }
                Glyph(i == 0 ? 8 : 9, gl, A(a * (val < 0 ? 0.4f : 1), val < 0 ? Ink : onAcc)); if (val >= 0) Str((int)Math.Round(val * 100) + "%", t.X, t.Y, t.Width - Px(14), sh, 11.5f, FontStyle.Bold, A(a, val > 0.93f ? onAcc : Ink), StringAlignment.Far);
            }
            y += (sh + g) * 2 + Px(2);
            if (Settings.NotchSwitches)
            {
                float tw = (w - g * 3) / 4, h = Px(56);
                for (int k = 0; draw && k < 4; k++)
                {
                    int i = Small4[k], st = Switches.State(i); bool lit = st == 1; RectangleF t = tiles[i] = new RectangleF(x + k * (tw + g), y, tw, h); Color ink = lit ? onAcc : st < 0 ? Color.FromArgb(110, Ink) : Ink;
                    Card2(t, Px(15), lit ? (hotTile == i ? Theme.Mix(acc, Color.White, 0.18f) : acc) : Color.FromArgb(hotTile == i ? 54 : 26, Ink), a); Switches.Icon(G, i, new RectangleF(t.X + (tw - Px(20)) / 2, t.Y + Px(9), Px(20), Px(20)), A(a, ink), st, Dpi);
                    Str(Switches.Label(i), t.X + Px(3), t.Y + Px(33), tw - Px(6), Px(17), 11, FontStyle.Regular, A(a, ink), StringAlignment.Center);
                }
                y += h + g + Px(4);
            }
            return y;
        }

        // ------------------------------------------------ the wide panel: tabs, a big song card, small cards, shortcuts
        bool Broad { get { return side == 0 && Settings.NotchLook == 1; } }
        bool pinned, peekMic, peekCam; int hotWide = -1, hopAt; readonly List<Spot> wideSpots = new List<Spot>();
        static readonly int[] TabPages = { 0, 5, 6, 7, 1, 2, 4, 3 };
        static readonly string[] TabNames = { "Home", "System", "Music and lyrics", "Controls", "Wi-Fi", "Bluetooth", "Timer", "Screen time" };
        int quote = new Random().Next(1000);
        static readonly string[] Quotes = { "Small steps still move you forward.", "Start before you feel ready.", "One clean hour beats a busy day.", "You only have to win the next ten minutes.", "Done today is better than perfect someday.", "Build the thing you wish existed.", "Slow progress is still progress.", "Your future self is watching. Make them smile.", "Be curious first, and confident will follow.", "Teach what you learn, and you learn it twice.", "Hard now, easy later.", "Nobody sees the practice. Everybody sees the result.", "A tired plan that runs beats a great plan that waits.", "Close one tab. Finish one thing.", "Consistency is a quiet superpower.", "Mistakes are just notes for the next try.", "Make it work, then make it beautiful.", "Dream big, start tiny.", "The best time to begin is the next five minutes.", "Energy follows action.", "You have solved harder things than this.", "Less noise, more signal.", "Keep the promise you made to yourself.", "Every expert once had a messy first version.", "Rest is part of the work.", "Ask the simple question. It is usually the right one.", "What you repeat, you become.", "Do it for the story you will tell later.", "Good work speaks softly and carries far.", "Today counts, even the small parts.", "Learn a little. Ship a little. Repeat.", "If it scares you a bit, it is probably worth it.", "Discipline gets you there when motivation is asleep.", "Help one person today.", "Drink some water, then change the world.", "Focus is saying no to good ideas for a while." };
        void Spot2(RectangleF r, int id) { Spot q = new Spot(); q.Box = r; q.Id = id; wideSpots.Add(q); }
        int WideHit(Point p) { foreach (Spot q in wideSpots) if (q.Box.Contains(p)) return q.Id; return -1; }
        void Tab(int p) { Settings.NotchTab = p; powerOpen = false; if (p == 1 || p == 2) OpenPage2(p); else if (p == 3 || p == 4) OpenPage3(p); else { page = p; hotPage = -1; dirty = true; } }

        bool likedOpen; int likedFit = 5, likedTop, hintAt; string hint = ""; void Hint(string t) { hint = t; hintAt = Environment.TickCount | 1; }
        void SideKey(int id, float cx, float cy, float size, float a, Song now)      // 153 shuffle, 154 like
        {
            RectangleF k = new RectangleF(cx - size / 2, cy - size / 2, size, size); Spot2(k, id); bool hover = hotWide == id; if (hover) Card2(k, size / 2, Color.FromArgb(44, 255, 255, 255), a); float q = Px(7.5f); RectangleF o = new RectangleF(cx - q, cy - q, q * 2, q * 2);
            if (id == 154) { bool has = Liked.Has(now); Liked.Heart(G, o, A(a, has ? Liked.Red : Color.FromArgb(now == null ? 90 : hover ? 255 : 210, 255, 255, 255)), has, Dpi); }
            else { bool can = NowPlaying.CanShuffle, on = can && NowPlaying.Shuffle == 1; Liked.Cross(G, o, A(a, on ? Theme.Mix(Theme.Current.Accent, Color.White, 0.25f) : Color.FromArgb(!can ? 84 : hover ? 255 : 210, 255, 255, 255)), on, Dpi); }
        }
        void WideClick(int k)
        {
            if (k >= 100 && k < 108) { Tab(TabPages[k - 100]); return; }
            if (k >= 160 && k < 180) { int i = likedTop + k % 10; if (i < Liked.All.Count) { if (k < 170) { Liked.Open(Liked.All[i]); pinned = false; } else Liked.Remove(Liked.All[i]); } return; }
            if (k >= 130 && k < 140) { int i = k - 130; if (i < quick.Count) { Shell.OpenSoon(quick[i].Key); pinned = false; } return; }
            switch (k)
            {
                case 124: Tab(3); return;
                case 110: hopAt = Environment.TickCount | 1; return;
                case 111: pinned = !pinned; return;
                case 112: pinned = false; App.Me.OpenSettings(); return;
                case 113: if (page != 0) Tab(0); powerOpen = !powerOpen; armed = -1; return;
                case 114: Tab(6); return;
                case 115: pinned = false; App.Me.Later(new Action(Ask.Name2)); return;
                case 120: Tab(2); return;
                case 121: Tab(5); return;
                case 122: Tab(1); return;
                case 123: if (PhoneLink.State < 2) PhoneLink.Quietly(Say); else PhoneLink.Open(); return;
                case 140: Native.TapWith(0x5B, 0x53, 0xA0); return;
                case 141: Native.TapWith(0x5B, 0x56); return;
                case 142: Switches.Press(6, Say); return;
                case 143: Tab(7); return;
                case 150: case 151: case 152: NowPlaying.Command(k - 150); return;
                case 153: Hint(NowPlaying.Mix()); return;
                case 154: Hint(Liked.Toggle(seen)); return;
                case 155: likedOpen = !likedOpen; likedTop = 0; return;
            }
        }

        // The apps pinned on the dock, with small pictures; loaded once.
        List<KeyValuePair<string, string>> quick = new List<KeyValuePair<string, string>>(); readonly Dictionary<string, Bitmap> quickPics = new Dictionary<string, Bitmap>();
        void Glance()
        {
            List<KeyValuePair<string, string>> l = App.Me.QuickApps(); l.Insert(0, new KeyValuePair<string, string>("explorer.exe", "Explorer")); for (int i = l.Count - 1; i > 0; i--) if (l[i].Key.ToLowerInvariant().EndsWith("explorer.exe")) l.RemoveAt(i);
            if (l.Count > 7) l.RemoveRange(7, l.Count - 7); quick = l; List<string> want = new List<string>(); foreach (KeyValuePair<string, string> q in l) if (!quickPics.ContainsKey(q.Key)) want.Add(q.Key); if (want.Count == 0) return; int size = Px(18);
            Thread t = new Thread(delegate() { foreach (string w in want) { string k = w; Bitmap b = null; try { b = Shell.GetIcon(Shell.Resolve(k), size); } catch { } if (b == null) continue; try { BeginInvoke(new Action(delegate { if (quickPics.ContainsKey(k)) b.Dispose(); else { quickPics[k] = b; dirty = true; } })); } catch (InvalidOperationException) { b.Dispose(); } } });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }

        void TabIcon(int i, RectangleF r, Color c)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, u = Px(6.2f);
            using (Pen p = new Pen(c, Px(1.5f))) using (SolidBrush b = new SolidBrush(c))
            {
                p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (i)
                {
                    case 0: for (int k = 0; k < 4; k++) using (GraphicsPath q = Round(new RectangleF(cx - u + k % 2 * u * 1.12f, cy - u + k / 2 * u * 1.12f, u * 0.88f, u * 0.88f), u * 0.24f)) G.DrawPath(p, q); break;
                    case 1: G.DrawArc(p, cx - u, cy - u * 0.8f, u * 2, u * 2, 160, 220); G.DrawLine(p, cx, cy + u * 0.2f, cx + u * 0.5f, cy - u * 0.35f); break;
                    case 2: G.DrawLines(p, new PointF[] { new PointF(cx - u * 0.45f, cy + u * 0.6f), new PointF(cx - u * 0.45f, cy - u * 0.75f), new PointF(cx + u * 0.75f, cy - u * 0.95f), new PointF(cx + u * 0.75f, cy + u * 0.4f) }); G.FillEllipse(b, cx - u, cy + u * 0.3f, u * 0.7f, u * 0.6f); G.FillEllipse(b, cx + u * 0.2f, cy + u * 0.1f, u * 0.7f, u * 0.6f); break;
                    case 3: for (int k = -1; k <= 1; k++) { float y = cy + k * u * 0.72f, kx = cx + (k == 0 ? -0.35f : 0.4f) * u; G.DrawLine(p, cx - u, y, cx + u, y); G.FillEllipse(b, kx - u * 0.28f, y - u * 0.28f, u * 0.56f, u * 0.56f); } break;
                    case 4: Switches.Icon(G, 0, new RectangleF(cx - u * 1.15f, cy - u * 1.15f, u * 2.3f, u * 2.3f), c, 1, Dpi); break;
                    case 5: Switches.Icon(G, 1, new RectangleF(cx - u * 1.1f, cy - u * 1.1f, u * 2.2f, u * 2.2f), c, 1, Dpi); break;
                    case 6: Glyph(6, r, c); break;
                    case 7: Glyph(12, r, c); break;
                }
            }
        }
        void Ring2(RectangleF r, float v, Color c, float th, float a)
        {
            using (Pen p = new Pen(A(a, Color.FromArgb(46, 255, 255, 255)), th)) G.DrawEllipse(p, r); if (v <= 0) return;
            using (Pen p = new Pen(A(a, c), th)) { p.StartCap = p.EndCap = LineCap.Round; G.DrawArc(p, r, -90, 360 * Math.Min(0.9999f, v)); }
        }
        float TextW(string t, float px, FontStyle st) { using (Font f = new Font("Segoe UI", px * Dpi, st, GraphicsUnit.Pixel)) return G.MeasureString(t, f).Width + 1; }
        static Color Level(float v) { return v <= 0.2f ? Color.FromArgb(255, 84, 80) : Color.FromArgb(54, 220, 110); }
        void Line2(float[] v, RectangleF r, float top, Color c, float a, bool fill)
        {
            PointF[] l = new PointF[v.Length]; for (int i = 0; i < l.Length; i++) l[i] = new PointF(r.X + r.Width * i / (l.Length - 1), r.Bottom - r.Height * Math.Min(1, v[i] / Math.Max(0.0001f, top)));
            if (fill) { List<PointF> q = new List<PointF>(l); q.Add(new PointF(r.Right, r.Bottom)); q.Add(new PointF(r.X, r.Bottom)); using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 2), A(a, Color.FromArgb(90, c)), A(a, Color.FromArgb(6, c)), 90f)) G.FillPolygon(b, q.ToArray()); }
            using (Pen p = new Pen(A(a, c), Px(1.6f))) { p.LineJoin = LineJoin.Round; G.DrawLines(p, l); }
        }
        // SKDock's own little companion: a drop of glass that looks at the mouse, listens to music and gets sleepy.
        void Buddy(RectangleF r, float a) { Point m = PointToClient(Cursor.Position); m.Y -= (int)top1; Pet.Draw(G, r, a, m, seen != null && seen.Playing, ref hopAt); }

        float LayWide(bool draw, float a)
        {
            float x = Px(20), w = W - Px(40), y = Px(10), g = Px(8), song = Px(104), card = Px(98), low = Px(40), hi = Settings.NotchHi ? Px(28) : 0, all = y + Px(34) + Px(10) + hi + song + g + card + g + low + Px(18); if (!draw) return all;
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(176, 255, 255, 255), line = Color.FromArgb(20, 255, 255, 255); wideSpots.Clear();
            for (int i = 0; i < buttons.Length; i++) buttons[i] = RectangleF.Empty; for (int i = 0; i < 8; i++) tiles[i] = RectangleF.Empty; for (int i = 0; i < 5; i++) powers[i] = RectangleF.Empty; for (int i = 0; i < 3; i++) phoneKeys[i] = RectangleF.Empty;
            sliders[0] = sliders[1] = progress = nightBar = phoneRow = phoneVol = phoneMode = RectangleF.Empty;

            // tabs
            float th = Px(34), iw = Px(32); RectangleF bar = new RectangleF(x, y, iw * 8 + Px(6), th); Card2(bar, th / 2, Color.FromArgb(16, 255, 255, 255), a); using (GraphicsPath p = Round(bar, th / 2)) using (Pen n = new Pen(A(a, line), Dpi)) G.DrawPath(n, p);
            for (int i = 0; i < 8; i++)
            {
                RectangleF k = new RectangleF(x + Px(3) + i * iw, y + Px(1), iw, th - Px(2)), o = new RectangleF(k.X + (iw - Px(28)) / 2, y + Px(3), Px(28), Px(28)); bool on = page == TabPages[i]; Spot2(k, 100 + i);
                if (on || hotWide == 100 + i) using (SolidBrush b = new SolidBrush(A(a, on ? Color.White : Color.FromArgb(34, 255, 255, 255)))) G.FillEllipse(b, o);
                TabIcon(i, o, A(a, on ? Color.FromArgb(12, 12, 18) : hotWide == 100 + i ? Color.White : dim));
            }
            // right end: companion, battery, pin, settings, power
            float rx = x + w; for (int i = 0; i < 3; i++)
            {
                int id = 113 - i; RectangleF k = new RectangleF(rx - Px(30), y + Px(2), Px(30), Px(30)); Spot2(k, id); bool on = id == 111 && pinned || id == 113 && powerOpen; if (on || hotWide == id) using (SolidBrush b = new SolidBrush(A(a, on ? Color.White : Color.FromArgb(34, 255, 255, 255)))) G.FillEllipse(b, k); Color c = A(a, on ? Color.FromArgb(12, 12, 18) : hotWide == id ? Color.White : dim);
                if (id == 111) using (Pen n = new Pen(c, Px(1.5f))) { n.StartCap = n.EndCap = LineCap.Round; n.LineJoin = LineJoin.Round; float cx = k.X + k.Width / 2, cy = k.Y + k.Height / 2, u = Px(6); G.DrawLines(n, new PointF[] { new PointF(cx - u * 0.5f, cy - u), new PointF(cx + u * 0.5f, cy - u), new PointF(cx + u * 0.4f, cy - u * 0.1f), new PointF(cx + u * 0.85f, cy + u * 0.35f), new PointF(cx - u * 0.85f, cy + u * 0.35f), new PointF(cx - u * 0.4f, cy - u * 0.1f), new PointF(cx - u * 0.5f, cy - u) }); G.DrawLine(n, cx, cy + u * 0.4f, cx, cy + u * 1.1f); } else Glyph(id == 113 ? 11 : 10, k, c);
                rx -= Px(32);
            }
            if (Stats.Battery >= 0) { RectangleF q = new RectangleF(rx - Px(22), y + Px(9), Px(16), Px(16)); Ring2(q, Stats.Battery, Level(Stats.Charging ? 1 : Stats.Battery), Px(2.4f), a); if (Stats.Charging) using (SolidBrush b = new SolidBrush(A(a, Color.White))) Bolt(new RectangleF(q.X + Px(4), q.Y + Px(3), Px(8), Px(10)), A(a, Color.White)); Str((int)Math.Round(Stats.Battery * 100) + "%", rx - Px(74), y, Px(48), th, 12.5f, FontStyle.Bold, A(a, Color.White), StringAlignment.Far); rx -= Px(76); }
            RectangleF bd = new RectangleF(rx - Px(32), y + Px(3), Px(28), Px(28)); Buddy(bd, a); Spot2(bd, 110);
            bool done = DateTime.Now < celebrate; string mid = done ? "Time's up" : hintAt != 0 && Environment.TickCount - hintAt < 2200 ? hint : hotWide == 153 ? (!NowPlaying.CanShuffle ? "No shuffle here" : NowPlaying.Shuffle == 1 ? "Shuffle is on" : "Shuffle") : hotWide == 154 ? (Liked.Has(seen) ? "Liked" : "Like this song") : hotWide >= 100 && hotWide < 108 ? TabNames[hotWide - 100] : hotWide == 111 ? (pinned ? "Let it close" : "Keep it open") : hotWide == 112 ? "Settings" : hotWide == 113 ? "Power" : hotWide == 122 ? Stats.NetName : Counting && page != 4 ? CountText() : DateTime.Now.ToString(Settings.Hours24 ? "HH:mm" : "h:mm tt");
            Str(mid, bar.Right + Px(4), y, bd.X - bar.Right - Px(8), th, 13, FontStyle.Bold, A(a, done || Counting && page != 4 ? acc : Color.White), StringAlignment.Center);
            y += th + Px(10); float end = all - Px(18);

            if (page == 1 || page == 2) { DrawPage(x + Px(4), y, w - Px(8), end, a); return all; }
            if (page == 3) { DrawUse(x + Px(4), y, w - Px(8), end, a); return all; }
            if (page == 4) { DrawCount(x + Px(4), y, w - Px(8), end, a); return all; }
            if (page == 5) { WideSystem(x, y, w, end, a); return all; }
            if (page == 6) { WideMusic(x, y, w, end, a); return all; }
            if (page == 7) { WideControls(x, y, w, end, a); return all; }

            if (hi > 0)     // your name, and a line that changes every time the notch opens
            {
                string me = Settings.NotchName == "" ? "Hi there" : "Hi " + Settings.NotchName; float nw = Math.Min(Px(220), TextW(me, 15, FontStyle.Bold) + Px(4)); RectangleF nb = new RectangleF(x, y - Px(5), nw + Px(30), Px(28)); Spot2(nb, 115); Str(me, x + Px(5), nb.Y, nw, nb.Height, 15, FontStyle.Bold, A(a, Theme.Mix(acc, Color.White, 0.35f)), StringAlignment.Near);
                using (Pen n = new Pen(A(a, hotWide == 115 ? Color.White : Color.FromArgb(120, 255, 255, 255)), Px(1.4f))) { n.LineJoin = LineJoin.Round; n.StartCap = n.EndCap = LineCap.Round; float px = x + nw + Px(10), py = nb.Y + Px(19), u = Px(9); G.DrawPolygon(n, new PointF[] { new PointF(px, py), new PointF(px + u * 0.10f, py - u * 0.38f), new PointF(px + u * 0.72f, py - u), new PointF(px + u, py - u * 0.72f), new PointF(px + u * 0.38f, py - u * 0.10f) }); }
                Str(hotWide == 115 ? "Change your name" : Quotes[quote % Quotes.Length], nb.Right + Px(4), nb.Y, x + w - nb.Right - Px(10), nb.Height, 12.5f, FontStyle.Italic, A(a, Color.FromArgb(200, 255, 255, 255)), StringAlignment.Far); y += hi;
            }

            // the song
            Song now = seen; Color warm = now != null && now.Art != null ? Tone(now.Art, acc) : acc; RectangleF sc = new RectangleF(x, y, w, song);
            Card2(sc, Px(18), Color.FromArgb(13, 255, 255, 255), a);
            using (GraphicsPath p = Round(sc, Px(18)))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(sc, 2, 2), A(a, Color.FromArgb(150, warm)), A(a, Color.FromArgb(10, warm)), 8f)) G.FillPath(b, p);
                if (now != null && now.Playing && Settings.MusicBars) { Region o = G.Clip; G.SetClip(p, CombineMode.Intersect); Loudness.Graph(G, new RectangleF(x + Px(10), sc.Bottom - Px(40), w - Px(20), Px(40)), 46, A(a * 0.20f, Color.White), A(a * 0.20f, Theme.Mix(warm, Color.White, 0.5f))); G.Clip = o; o.Dispose(); }
                using (Pen n = new Pen(A(a, line), Dpi)) G.DrawPath(n, p);
            }
            RectangleF art = new RectangleF(x + Px(14), y + (song - Px(74)) / 2, Px(74), Px(74)); if (Settings.NotchMusic == 1) Record.Draw(G, now, art, a, acc); else NowPlaying.DrawArt(G, now ?? new Song(), art, Px(15), a * (now == null ? 0.6f : 1), acc);
            float keys = Px(252), tx = art.Right + Px(14), tw = x + w - keys - tx - Px(8); string lyric = sung; bool any = now != null;
            Str(any ? now.Title : "Nothing playing", tx, y + Px(13), tw, Px(23), 15.5f, FontStyle.Bold, A(a, Color.White), StringAlignment.Near);
            if (any) { if (lyric != "" && now.Playing) Mic(tx + Px(8), y + Px(46), A(a, Color.White)); else Machine(tx + Px(9), y + Px(46), Px(5.5f), now.Phone, A(a, Color.White)); }
            Str(any ? (lyric != "" && now.Playing ? lyric : (now.Playing ? "" : "Paused   ") + now.Artist + (now.Phone ? "  \u00B7  Phone" : "")) : "Play something and it shows up here", tx + (any ? Px(18) : 0), y + Px(36), tw - (any ? Px(18) : 0), Px(20), 12.5f, FontStyle.Regular, A(a, Color.FromArgb(226, 255, 255, 255)), StringAlignment.Near);
            if (any && now.Len > 0)
            {
                double at = NowPlaying.Where(now); float part = (float)Math.Max(0, Math.Min(1, at / now.Len)), px = tx + Px(36), pw = tw - Px(76), py = y + Px(74); progress = new RectangleF(px, py - Px(6), pw, Px(16)); Card2(new RectangleF(px, py, pw, Px(4)), Px(2), Color.FromArgb(60, 255, 255, 255), a); Card2(new RectangleF(px, py, Math.Max(Px(4), pw * part), Px(4)), Px(2), Color.White, a);
                Str(Record.Clock(at), tx - Px(1), py - Px(8), Px(36), Px(20), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near); Str(Record.Clock(now.Len), px + pw + Px(4), py - Px(8), Px(40), Px(20), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near);
            }
            float kc = x + w - Px(152), ky = y + song / 2; for (int i = 0; i < 3; i++) SongKey(i, kc + (i - 1) * Px(42), ky, i == 1 ? Px(44) : Px(32), a, now); SideKey(153, kc - Px(78), ky, Px(32), a, now); SideKey(154, kc + Px(78), ky, Px(32), a, now);
            RectangleF ly = new RectangleF(x + w - Px(50), ky - Px(18), Px(36), Px(36)); Spot2(ly, 114); Card2(ly, Px(18), Color.FromArgb(hotWide == 114 ? 70 : 30, 255, 255, 255), a); Mic(ly.X + Px(18), ly.Y + Px(18), A(a, Color.White));
            y += song + g;

            // small cards
            float cw2 = (w - g * 4) / 5; for (int i = 0; i < 5; i++) { RectangleF k = new RectangleF(x + i * (cw2 + g), y, cw2, card); Spot2(k, 120 + i); SmallCard(i, k, a, acc, dim, line); }
            y += card + g;

            // the lowest row: apps and tools, or the power choices
            if (powerOpen)
            {
                float pw = (w - Px(6) * 4) / 5; for (int i = 0; i < 5; i++) { RectangleF k = powers[i] = new RectangleF(x + i * (pw + Px(6)), y, pw, low); bool sure = armed == i; Card2(k, low / 2, sure ? Color.FromArgb(226, 62, 70) : Color.FromArgb(hotPower == i ? 76 : 26, 255, 255, 255), a); Str(i == 4 ? "Back" : sure ? "Sure?" : Power.Names[i], k.X, k.Y, k.Width, k.Height, 12.5f, FontStyle.Bold, A(a, Color.White), StringAlignment.Center); }
                return all;
            }
            float toolW = Px(168), appsW = w - toolW - g; RectangleF ab = new RectangleF(x, y, appsW, low), tb = new RectangleF(x + appsW + g, y, toolW, low); foreach (RectangleF q in new RectangleF[] { ab, tb }) { Card2(q, low / 2, Color.FromArgb(13, 255, 255, 255), a); using (GraphicsPath p = Round(q, low / 2)) using (Pen n = new Pen(A(a, line), Dpi)) G.DrawPath(n, p); }
            float ax = x + Px(8); for (int i = 0; i < quick.Count; i++)
            {
                string nm = quick[i].Value.Length > 13 ? quick[i].Value.Substring(0, 12).TrimEnd() + "." : quick[i].Value; float nw = TextW(nm, 12, FontStyle.Bold) + Px(34); if (ax + nw > ab.Right - Px(6)) break; RectangleF k = new RectangleF(ax, y + Px(4), nw, low - Px(8)); Spot2(k, 130 + i); if (hotWide == 130 + i) Card2(k, k.Height / 2, Color.FromArgb(40, 255, 255, 255), a);
                Bitmap b0; RectangleF ic = new RectangleF(ax + Px(8), y + (low - Px(18)) / 2, Px(18), Px(18)); if (quickPics.TryGetValue(quick[i].Key, out b0)) G.DrawImage(b0, ic); else Card2(ic, Px(5), Color.FromArgb(120, acc), a); Str(nm, ax + Px(29), y, nw, low, 12, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); ax += nw + Px(2);
            }
            for (int i = 0; i < 4; i++)
            {
                RectangleF k = new RectangleF(tb.X + Px(6) + i * Px(40), y + Px(3), Px(34), Px(34)); int id = 140 + i; Spot2(k, id); bool on = id == 143; if (on || hotWide == id) using (SolidBrush b = new SolidBrush(A(a, on ? (hotWide == id ? Theme.Mix(acc, Color.White, 0.6f) : Color.White) : Color.FromArgb(40, 255, 255, 255)))) G.FillEllipse(b, k); Color c = A(a, on ? Color.FromArgb(12, 12, 18) : hotWide == id ? Color.White : dim);
                if (i == 0) Glyph(4, k, c); else if (i == 1) Glyph(5, k, c); else if (i == 2) Switches.Icon(G, 6, RectangleF.Inflate(k, -Px(9), -Px(9)), Switches.State(6) == 0 ? A(a, Color.FromArgb(255, 110, 100)) : c, Switches.State(6), Dpi); else TabIcon(3, k, c);
            }
            return all;
        }
        void Mic(float x, float y, Color c)
        {
            using (Pen n = new Pen(c, Px(1.5f))) { n.StartCap = n.EndCap = LineCap.Round; float u = Px(5); GraphicsState st = G.Save(); G.TranslateTransform(x, y); G.RotateTransform(40); using (GraphicsPath p = Round(new RectangleF(-u * 0.55f, -u * 1.3f, u * 1.1f, u * 1.15f), u * 0.5f)) G.DrawPath(n, p); G.DrawLine(n, -u * 0.35f, -u * 0.05f, -u * 0.12f, u * 1.2f); G.DrawLine(n, u * 0.35f, -u * 0.05f, u * 0.12f, u * 1.2f); G.DrawLine(n, -u * 0.12f, u * 1.2f, u * 0.12f, u * 1.2f); G.Restore(st); }
        }
        void SongKey(int i, float cx, float cy, float size, float a, Song now)
        {
            RectangleF k = new RectangleF(cx - size / 2, cy - size / 2, size, size); Spot2(k, 150 + i); bool hover = hotWide == 150 + i; if (i != 1) { if (hover) Card2(k, size / 2, Color.FromArgb(44, 255, 255, 255), a); Glyph(i == 0 ? 0 : 2, k, A(a, Color.White)); return; }
            if (hover) k.Inflate(Px(1.5f), Px(1.5f)); using (SolidBrush b = new SolidBrush(A(a, Color.White))) G.FillEllipse(b, k); float q = size * 0.17f; using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(14, 14, 20)))) if (now != null && now.Playing) { G.FillRectangle(b, cx - q * 0.95f, cy - q, q * 0.65f, q * 2); G.FillRectangle(b, cx + q * 0.30f, cy - q, q * 0.65f, q * 2); } else Tri(b, cx, cy, size * 0.22f, 1);
        }
        void Plain(RectangleF r, int id, float a, Color line) { Card2(r, Px(16), Color.FromArgb(id >= 0 && hotWide == id ? 30 : 12, 255, 255, 255), a); using (GraphicsPath p = Round(r, Px(16))) using (Pen n = new Pen(A(a, line), Dpi)) G.DrawPath(n, p); }
        void Meter2(string n, float v, float x, float y, float w, Color c, float a)
        {
            Str(n, x, y, w / 2, Px(16), 11, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); Str((int)Math.Round(v * 100) + "%", x + w / 2, y, w / 2 + Px(2), Px(16), 11, FontStyle.Bold, A(a, Color.White), StringAlignment.Far);
            RectangleF q = new RectangleF(x + Px(2), y + Px(18), w - Px(3), Px(4)); Card2(q, Px(2), Color.FromArgb(40, 255, 255, 255), a); q.Width = Math.Max(q.Height, q.Width * Math.Min(1, v)); Card2(q, Px(2), c, a);
        }
        static string Rate(float b) { string t = Stats.Speed(b) + "B/s"; int n = 0; while (n < t.Length && (char.IsDigit(t[n]) || t[n] == '.' || t[n] == ',')) n++; return n < t.Length && t[n] != ' ' ? t.Insert(n, " ") : t; }
        static readonly Color Sky = Color.FromArgb(76, 196, 255), Pink = Color.FromArgb(196, 92, 255), Amber = Color.FromArgb(255, 172, 64);
        void SmallCard(int i, RectangleF r, float a, Color acc, Color dim, Color line)
        {
            Plain(r, 120 + i, a, line); float x = r.X + Px(11), w = r.Width - Px(22), y = r.Y + Px(9);
            if (i == 4)        // today's screen time, and the last seven days under it
            {
                Str("Screen time", x, y, w, Px(17), 11.5f, FontStyle.Regular, A(a, dim), StringAlignment.Near); int today = ScreenTime.Total(DateTime.Today), most = 3600; for (int d = 0; d < 7; d++) most = Math.Max(most, ScreenTime.Total(DateTime.Today.AddDays(-d)));
                Str(Settings.ScreenTimeOn ? ScreenTime.Say(today) : "Off", x - Px(1), y + Px(18), w + Px(4), Px(26), today > 0 && today < 60 ? 14 : 18, FontStyle.Bold, A(a, Settings.ScreenTimeOn ? Color.White : dim), StringAlignment.Near); float bw = w / 7, full = Px(28), foot = r.Bottom - Px(12);
                for (int d = 0; d < 7; d++) { int t = ScreenTime.Total(DateTime.Today.AddDays(d - 6)); float h = t == 0 ? Px(3) : Math.Max(Px(4), full * t / most); RectangleF q = new RectangleF(x + d * bw + bw * 0.16f, foot - h, bw * 0.68f, h); Card2(q, Math.Min(Px(3), h / 2), d == 6 ? acc : Color.FromArgb(70, 255, 255, 255), a); } return;
            }
            if (i == 1) { Str("System", x, y, w, Px(17), 11.5f, FontStyle.Regular, A(a, dim), StringAlignment.Near); Meter2("CPU", Stats.Cpu, x, y + Px(23), w, Sky, a); Meter2("RAM", Stats.Ram, x, y + Px(51), w, Pink, a); return; }
            if (i == 2)
            {
                bool up2 = Stats.Link != 0, air = Stats.Link == 2 || Stats.Link < 0; if (air) Switches.Icon(G, 0, new RectangleF(x - Px(1), y + Px(1), Px(15), Px(15)), A(a, Color.White), 1, Dpi);
                Str(Stats.NetName, x + (air ? Px(15) : 0), y, w - (air ? Px(13) : 0) + Px(4), Px(17), 11.5f, up2 ? FontStyle.Bold : FontStyle.Regular, A(a, up2 ? Color.White : dim), StringAlignment.Near); float top = 20000; foreach (float f in Stats.DownPast) top = Math.Max(top, f); foreach (float f in Stats.UpPast) top = Math.Max(top, f); RectangleF q = new RectangleF(x, y + Px(21), w, Px(20)); Line2(Stats.DownPast, q, top, Sky, a, true); Line2(Stats.UpPast, q, top, Amber, a, false);
                for (int k = 0; k < 2; k++) { float ly = y + Px(47) + k * Px(17); using (Pen n = new Pen(A(a, k == 0 ? Sky : Amber), Px(1.6f))) { n.StartCap = n.EndCap = LineCap.Round; float ax = x + Px(4), ay = ly + Px(8), u = Px(3), d = k == 0 ? 1 : -1; G.DrawLine(n, ax, ay - u * 1.3f, ax, ay + u * 1.3f); G.DrawLines(n, new PointF[] { new PointF(ax - u, ay + d * u * 0.3f), new PointF(ax, ay + d * u * 1.3f), new PointF(ax + u, ay + d * u * 0.3f) }); } Str(Rate(k == 0 ? Stats.Down : Stats.Up), x + Px(13), ly, w - Px(10), Px(16), 11.5f, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); }
                return;
            }
            bool phone = i == 3; int lv = phone ? PhoneLink.Battery : Switches.BtBattery; bool on = phone ? PhoneLink.State >= 2 && PhoneLink.Linked != 0 : Switches.Bluetooth == 1 && Switches.BtName != "";
            Str(phone ? "Phone" : "Headphones", x, y, w - Px(14), Px(17), phone ? 11.5f : 11, FontStyle.Regular, A(a, dim), StringAlignment.Near); if (!on) lv = -1;
            RectangleF o = new RectangleF(r.Right - Px(26), y + Px(1), Px(16), Px(16)); if (lv >= 0) Ring2(o, lv / 100f, Level(lv / 100f), Px(2.6f), a); else if (phone) Machine(o.X + Px(9), o.Y + Px(8), Px(7), true, A(a, dim)); else Switches.Icon(G, 1, o, A(a, dim), 1, Dpi);
            Str(lv >= 0 ? lv + "%" : on ? "On" : "Off", x - Px(1), y + Px(38), w, Px(26), 18, FontStyle.Bold, A(a, on ? Color.White : dim), StringAlignment.Near);
            Str(phone ? (on ? "Connected" : PhoneLink.State < 2 ? "Tap to start" : "Not connected") : on ? Switches.BtName : Switches.Bluetooth == 1 ? "Nothing connected" : "Bluetooth is off", x, y + Px(62), w, Px(17), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near);
        }
        void WideSystem(float x, float y, float w, float end, float a)
        {
            Color line = Color.FromArgb(20, 255, 255, 255), dim = Color.FromArgb(176, 255, 255, 255); float g = Px(8), cw2 = (w - g * 2) / 3, ch2 = (end - y - g) / 2;
            string[] names = { "CPU", "Memory", "Network", "Storage C:", "Battery", "On since" };
            for (int i = 0; i < 6; i++)
            {
                RectangleF r = new RectangleF(x + i % 3 * (cw2 + g), y + i / 3 * (ch2 + g), cw2, ch2); Plain(r, -1, a, line); float ix = r.X + Px(13), iw = r.Width - Px(26); Str(i == 2 ? Stats.NetName : names[i], ix, r.Y + Px(10), iw, Px(17), 11.5f, FontStyle.Regular, A(a, dim), StringAlignment.Near);
                float v = i == 0 ? Stats.Cpu : i == 1 ? Stats.Ram : i == 3 ? Stats.Disk : Math.Max(0, Stats.Battery); TimeSpan up = TimeSpan.FromMilliseconds(Ticks64());
                string bigT = i == 2 ? Rate(Stats.Down) : i == 5 ? (up.Days > 0 ? up.Days + "d " : "") + up.Hours + "h " + up.Minutes + "m" : i == 4 && Stats.Battery < 0 ? "None" : (int)Math.Round(v * 100) + "%", sub = i == 0 ? "in use now" : i == 1 ? Stats.RamUsed.ToString("0.0", CultureInfo.InvariantCulture) + " GB in use" : i == 2 ? "up " + Rate(Stats.Up) : i == 3 ? Math.Round(Stats.DiskFree / 1073741824.0) + " GB free" : i == 4 ? (Stats.Battery < 0 ? "Plugged in" : Stats.Charging ? "Charging" : "On battery") : "since the last restart";
                Str(bigT, ix - Px(1), r.Y + Px(28), iw, Px(30), 21, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); Str(sub, ix, r.Y + Px(58), iw, Px(17), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near); RectangleF q = new RectangleF(ix, r.Bottom - Px(44), iw, Px(32));
                if (i == 0) { float top = 0.2f; foreach (float f in Stats.CpuPast) top = Math.Max(top, f); Line2(Stats.CpuPast, q, top, Sky, a, true); }
                else if (i == 2) { float top = 20000; foreach (float f in Stats.DownPast) top = Math.Max(top, f); foreach (float f in Stats.UpPast) top = Math.Max(top, f); Line2(Stats.DownPast, q, top, Sky, a, true); Line2(Stats.UpPast, q, top, Amber, a, false); }
                else if (i < 5) { RectangleF m = new RectangleF(ix + Px(1), r.Bottom - Px(22), iw - Px(2), Px(6)); Card2(m, Px(3), Color.FromArgb(40, 255, 255, 255), a); m.Width = Math.Max(m.Height, m.Width * Math.Min(1, v)); Card2(m, Px(3), i == 1 ? Pink : i == 3 ? Amber : Level(Stats.Charging ? 1 : v), a); }
            }
        }
        [DllImport("kernel32.dll", EntryPoint = "GetTickCount64")] static extern ulong Ticks64x();
        static double Ticks64() { try { return Ticks64x(); } catch { return Environment.TickCount & int.MaxValue; } }
        void WideMusic(float x, float y, float w, float end, float a)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(176, 255, 255, 255), line = Color.FromArgb(20, 255, 255, 255); Song now = seen; float h = end - y, lw = Px(206); Color warm = now != null && now.Art != null ? Tone(now.Art, acc) : acc; RectangleF l = new RectangleF(x, y, lw, h), rr = new RectangleF(x + lw + Px(8), y, w - lw - Px(8), h); Plain(l, -1, a, line); Plain(rr, -1, a, line);
            using (GraphicsPath p = Round(l, Px(16))) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(l, 2, 2), A(a, Color.FromArgb(130, warm)), A(a, Color.FromArgb(8, warm)), 90f)) G.FillPath(b, p);
            float art = Math.Min(Px(122), h - Px(128)); RectangleF q = new RectangleF(x + (lw - art) / 2, y + Px(14), art, art); if (Settings.NotchMusic == 1) Record.Draw(G, now, q, a, acc); else NowPlaying.DrawArt(G, now ?? new Song(), q, Px(18), a * (now == null ? 0.6f : 1), acc); float ty = q.Bottom + Px(8);
            Str(now == null ? "Nothing playing" : now.Title, x + Px(12), ty, lw - Px(24), Px(21), 14, FontStyle.Bold, A(a, Color.White), StringAlignment.Center); Str(now == null ? "" : now.Artist, x + Px(12), ty + Px(20), lw - Px(24), Px(17), 11.5f, FontStyle.Regular, A(a, dim), StringAlignment.Center); for (int i = 0; i < 3; i++) SongKey(i, x + lw / 2 + (i - 1) * Px(40), l.Bottom - Px(32), i == 1 ? Px(42) : Px(30), a, now); SideKey(153, x + lw / 2 - Px(76), l.Bottom - Px(32), Px(30), a, now); SideKey(154, x + lw / 2 + Px(76), l.Bottom - Px(32), Px(30), a, now);
            List<Liked.One> mine = Liked.All; string lt = likedOpen ? "Lyrics" : "Liked  " + mine.Count; float pw2 = TextW(lt, 11.5f, FontStyle.Bold) + Px(likedOpen ? 20 : 36); RectangleF lp = new RectangleF(rr.Right - pw2 - Px(10), y + Px(9), pw2, Px(24)); Spot2(lp, 155); Card2(lp, Px(12), Color.FromArgb(hotWide == 155 ? 74 : 34, 255, 255, 255), a);
            if (!likedOpen) Liked.Heart(G, new RectangleF(lp.X + Px(9), lp.Y + Px(6), Px(12), Px(12)), A(a, Liked.Red), true, Dpi); Str(lt, lp.X + Px(likedOpen ? 0 : 24), lp.Y, lp.Width - Px(likedOpen ? 0 : 24), lp.Height, 11.5f, FontStyle.Bold, A(a, Color.White), likedOpen ? StringAlignment.Center : StringAlignment.Near);
            if (likedOpen)
            {
                Str("Liked songs", rr.X + Px(16), y + Px(9), rr.Width * 0.6f, Px(24), 14, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); float ry = y + Px(40), rh2 = Px(40); int fit = Math.Max(1, Math.Min(9, (int)((rr.Bottom - Px(6) - ry) / rh2))); likedFit = fit; likedTop = Math.Max(0, Math.Min(Math.Max(0, mine.Count - fit), likedTop));
                if (mine.Count == 0) Str("Press the heart on a song to keep it here", rr.X + Px(16), ry, rr.Width - Px(32), rr.Bottom - ry - Px(20), 13, FontStyle.Regular, A(a, dim), StringAlignment.Center);
                for (int i = 0; i < fit && likedTop + i < mine.Count; i++)
                {
                    Liked.One o = mine[likedTop + i]; RectangleF k = new RectangleF(rr.X + Px(8), ry + i * rh2, rr.Width - Px(18), rh2 - Px(2)), cr = new RectangleF(k.Right - Px(32), k.Y, Px(32), k.Height); Spot2(cr, 170 + i); Spot2(k, 160 + i); bool hv = hotWide == 160 + i || hotWide == 170 + i; if (hv) Card2(k, Px(11), Color.FromArgb(26, 255, 255, 255), a);
                    Str(o.Title, k.X + Px(9), k.Y + Px(2), k.Width - Px(44), Px(19), 13, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); Str(o.Artist == "" ? "Unknown artist" : o.Artist, k.X + Px(9), k.Y + Px(19), k.Width - Px(44), Px(16), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near);
                    if (hv) using (Pen n = new Pen(A(a, hotWide == 170 + i ? Liked.Red : dim), Px(1.6f))) { n.StartCap = n.EndCap = LineCap.Round; float cx = cr.X + cr.Width / 2, cy = cr.Y + cr.Height / 2, u = Px(3.6f); G.DrawLine(n, cx - u, cy - u, cx + u, cy + u); G.DrawLine(n, cx - u, cy + u, cx + u, cy - u); }
                }
                if (mine.Count > fit) { float all2 = rh2 * fit, bh2 = all2 * fit / mine.Count; Card2(new RectangleF(rr.Right - Px(7), ry + (all2 - bh2) * likedTop / (mine.Count - fit), Px(3), bh2), Px(1.5f), Color.FromArgb(90, 255, 255, 255), a); }
                return;
            }
            bool words = now != null && Lyrics.Has && !now.Phone; float gh = Settings.MusicBars ? Px(46) : 0, top = y + Px(28), room = h - gh - Px(36), step = room / 5;
            if (words) for (int i = -2; i <= 2; i++) { string t = Lyrics.Line(i); if (t == "" && i != 0) continue; if (t == "") t = "\u266A"; float fs = i == 0 ? 17 : 13; while (fs > 11 && TextW(t, fs, i == 0 ? FontStyle.Bold : FontStyle.Regular) > rr.Width - Px(32)) fs -= 0.5f; Str(t, rr.X + Px(16), top + (i + 2) * step, rr.Width - Px(32), step, fs, i == 0 ? FontStyle.Bold : FontStyle.Regular, A(a, i == 0 ? Color.White : Color.FromArgb(Math.Abs(i) == 1 ? 130 : 70, 255, 255, 255)), StringAlignment.Near); }
            else Str(now == null ? "Lyrics show up here while a song plays" : now.Phone ? "No lyrics for songs on the phone" : Lyrics.State != "" ? Lyrics.State : "No lyrics for this song", rr.X + Px(16), top, rr.Width - Px(32), room, 14, FontStyle.Regular, A(a, dim), StringAlignment.Center);
            if (gh > 0) Loudness.Graph(G, new RectangleF(rr.X + Px(16), rr.Bottom - gh - Px(4), rr.Width - Px(32), gh - Px(6)), 36, A(a, acc), A(a, Theme.Second(acc)));
        }
        void WideControls(float x, float y, float w, float end, float a)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(176, 255, 255, 255); float g = Px(8), cw2 = (w - g * 3) / 4, th = Px(54); Color onAcc = acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White;
            for (int i = 0; i < 8; i++)
            {
                int st = Switches.State(i); bool lit = st == 1; RectangleF t = tiles[i] = new RectangleF(x + i % 4 * (cw2 + g), y + i / 4 * (th + g), cw2, th); Card2(t, Px(16), lit ? Color.FromArgb(hotTile == i ? 128 : 92, acc) : Color.FromArgb(hotTile == i ? 42 : 14, 255, 255, 255), a); RectangleF o = new RectangleF(t.X + Px(9), t.Y + (th - Px(34)) / 2, Px(34), Px(34)); Card2(o, Px(17), lit ? acc : Color.FromArgb(34, 255, 255, 255), a);
                Switches.Icon(G, i, RectangleF.Inflate(o, -Px(8), -Px(8)), A(a * (st < 0 ? 0.45f : 1), lit ? onAcc : Color.White), st, Dpi); string say = i == 6 ? (st == 0 ? "Muted" : st < 0 ? "Not here" : "On") : Switches.Label(i); if (say == Switches.Names[i]) say = st < 0 ? "Not here" : lit ? "On" : "Off"; Str(Switches.Names[i], o.Right + Px(7), t.Y + Px(10), t.Right - o.Right - Px(10), Px(17), 12, FontStyle.Bold, A(a, Color.White), StringAlignment.Near); Str(say, o.Right + Px(7), t.Y + Px(27), t.Right - o.Right - Px(10), Px(16), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near);
            }
            y += (th + g) * 2 + Px(4); int n = Settings.NightOn ? 3 : 2; float sh = Math.Min(Px(38), (end - y - g * (n - 1)) / n); string[] what = { "Brightness", "Volume", "Night light" };
            for (int i = 0; i < n; i++)
            {
                float val = i == 0 ? Brightness.Level : i == 1 ? volume : Math.Max(0, Math.Min(1, (Settings.NightWarm - 10) / 90f)); RectangleF t = new RectangleF(x, y + i * (sh + g), w, sh); if (i < 2) sliders[i] = t; else nightBar = t; Card2(t, sh / 2, Color.FromArgb(22, 255, 255, 255), a); Color fill = i == 2 ? Color.FromArgb(255, 170, 84) : acc, ink = i == 2 ? Color.FromArgb(14, 16, 26) : onAcc;
                if (val >= 0) { RectangleF f = t; f.Width = Math.Max(sh, t.Width * val); Card2(f, sh / 2, fill, a); } RectangleF gl = new RectangleF(t.X + Px(7), t.Y + (sh - Px(24)) / 2, Px(24), Px(24)); Color ic = A(a * (val < 0 ? 0.4f : 1), val < 0 ? Color.White : ink); if (i == 2) Switches.Icon(G, 7, RectangleF.Inflate(gl, -Px(4), -Px(4)), ic, 1, Dpi); else Glyph(i == 0 ? 8 : 9, gl, ic);
                Str(what[i] + (val < 0 ? ": not available" : "   " + (i == 2 ? Settings.NightWarm : (int)Math.Round(val * 100)) + "%"), t.X, t.Y, t.Width - Px(16), sh, 12, FontStyle.Bold, A(a, val > 0.80f ? ink : Color.White), StringAlignment.Far);
            }
        }

        // Draws everything, or with draw = false only measures how tall it is.
        float Lay(bool draw, float a)
        {
            if (Broad) return LayWide(draw, a);
            bool v = side != 0;
            Color acc = Theme.Current.Accent, second = Theme.Second(acc), dim = Soft;
            bool isle = Settings.Isle && !v;
            float x = v ? (side == 1 ? Px(20) : Px(28)) : Px(32), w = W - (v ? Px(48) : Px(64)), y = v ? Px(16) : Px(12); if (isle) { x = Px(24); w = W - Px(48); y = Px(14); }

            if (draw)
            {
                bool done = DateTime.Now < celebrate;
                string big = done ? "Time's up" : Counting && page != 4 ? CountText() : DateTime.Now.ToString(Settings.Hours24 ? "HH:mm" : "h:mm");
                int spent = Settings.ScreenTimeOn ? ScreenTime.Total(DateTime.Today) : 0;
                string sub = done ? "Click to stop the sound" : Counting && page != 4 ? (!focusing ? "Stopwatch" : paused ? "Timer paused" : "Timer") : spent < 60 || page == 3 ? DateTime.Now.ToString(v ? "ddd, d MMMM" : "dddd, d MMMM") : DateTime.Now.ToString("ddd d MMM") + "  \u00B7  " + ScreenTime.Say(spent) + " on screen";
                string tip = hotPower >= 0 ? (hotPower == 4 ? "Back" : armed == hotPower ? "Press again to " + Power.Names[hotPower].ToLower() : Power.Names[hotPower]) : hot >= 0 ? Tips[hot] : hotTile >= 0 ? Switches.Names[hotTile] + (hotTile < 2 ? ": show details" : "") : sub;
                float tw = v ? w : w * 0.6f;
                if (isle)                                       // a greeting on the left, the time on the right
                {
                    Str(Greeting.Now(DateTime.Now.Hour), x - Px(2), y, w * 0.64f, Px(26), 17.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Near); Str(tip, x - Px(2), y + Px(26), w * 0.70f, Px(18), 12, FontStyle.Regular, A(a, dim), StringAlignment.Near);
                    Str(big, x + w * 0.45f, y + Px(2), w * 0.55f + Px(3), Px(40), done ? 20 : 29, FontStyle.Bold, A(a, Counting && page != 4 || done ? acc : Ink), StringAlignment.Far);
                }
                else
                {
                Str(big, x - Px(4), y, tw + Px(8), Px(48), done ? 30 : 40, FontStyle.Bold, A(a, Counting && page != 4 || done ? acc : Ink), StringAlignment.Near);
                Str(tip, x - Px(2), y + Px(50), tw + Px(4), Px(22), 13, FontStyle.Regular, A(a, dim), StringAlignment.Near);
                float bx = v ? x : W - Px(32) - Px(138), by = v ? y + Px(82) : y + Px(4), len = v ? w - Px(78) : Px(60);
                Bar("CPU", Stats.Cpu, bx, by, a, Color.FromArgb(255, 122, 92), len);
                Bar("RAM", Stats.Ram, bx, by + Px(24), a, Color.FromArgb(94, 206, 255), len);
                if (Stats.Battery >= 0) Bar(Stats.Charging ? "CHG" : "BAT", Stats.Battery, bx, by + Px(48), a, BatteryColor(), len);
                }
            }
            y += v ? Px(82) + (Stats.Battery >= 0 ? Px(78) : Px(54)) : isle ? Px(56) : Px(86);

            if (draw && page > 0)
            {
                float end = Lay(false, 0) - Px(14);
                for (int i = 0; i < buttons.Length; i++) buttons[i] = RectangleF.Empty;
                for (int i = 0; i < 8; i++) tiles[i] = RectangleF.Empty;
                sliders[0] = sliders[1] = progress = RectangleF.Empty;
                if (page == 3) DrawUse(x, y, w, end, a); else if (page == 4) DrawCount(x, y, w, end, a); else DrawPage(x, y, w, end, a);
                return end;
            }

            // song, with the three controls right beside its name
            Song now = seen;
            if (isle) y = SongCard(draw, a, x, y, w, now, acc, dim); else {
            float key = Px(34), kg = Px(5), keysW = key * 3 + kg * 2, aw = Settings.NotchMusic == 1 ? Px(66) : Px(50), up = (aw - Px(50)) / 2;
            if (draw)
            {
                RectangleF art = new RectangleF(x, y, aw, aw);
                float tx = x + aw + Px(10), tw = v ? w - aw - Px(10) : w - aw - Px(10) - keysW - Px(8);
                if (Settings.NotchMusic == 1) Record.Draw(G, now, art, a, acc);
                else NowPlaying.DrawArt(G, now ?? new Song(), art, Px(11), a * (now == null ? 0.6f : 1), acc);
                Str(now == null ? "Nothing playing" : now.Title, tx, y + up + Px(3), tw, Px(24), 15, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
                if (now != null)
                {
                    float tagW = Px(now.Phone ? 58 : 62); RectangleF tag = new RectangleF(tx + Px(1), y + up + Px(28), tagW, Px(17));      // where it is playing
                    using (GraphicsPath p = Round(tag, Px(8))) using (SolidBrush b = new SolidBrush(A(a * 0.24f, acc))) G.FillPath(b, p);
                    Machine(tag.X + Px(11), tag.Y + tag.Height / 2, Px(5), now.Phone, A(a, acc)); Str(now.Phone ? "Phone" : "Laptop", tag.X + Px(18), tag.Y, tagW - Px(18), tag.Height, 10.5f, FontStyle.Bold, A(a, acc), StringAlignment.Near); tx += tagW + Px(5); tw -= tagW + Px(5);
                }
                Str(now == null ? "Press play" : (now.Playing ? "" : "Paused   ") + now.Artist, tx, y + up + Px(26), tw, Px(20), 12.5f, FontStyle.Regular, A(a, dim), StringAlignment.Near);
                float kx = v ? x + (w - keysW) / 2 : x + w - keysW, ky = v ? y + aw + Px(8) : y + (aw - key) / 2;
                for (int i = 0; i < 3; i++)
                {
                    RectangleF r = new RectangleF(kx + i * (key + kg), ky, key, key);
                    buttons[i] = r;
                    bool main = i == 1; Color ink = main ? (acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White) : Ink;
                    using (SolidBrush b = new SolidBrush(A(a, main ? (hot == 1 ? Theme.Mix(acc, Color.White, 0.25f) : acc) : Color.FromArgb(hot == i ? 80 : 36, Ink)))) G.FillEllipse(b, r);
                    if (main && now != null && now.Playing)
                        using (SolidBrush b = new SolidBrush(A(a, ink))) { float cx = r.X + key / 2, cy = r.Y + key / 2, k = key * 0.2f; G.FillRectangle(b, cx - k * 0.85f, cy - k, k * 0.6f, k * 2); G.FillRectangle(b, cx + k * 0.25f, cy - k, k * 0.6f, k * 2); }
                    else if (main) using (SolidBrush b = new SolidBrush(A(a, ink))) Tri(b, r.X + key / 2, r.Y + key / 2, key * 0.26f, 1);
                    else Glyph(i, r, A(a, ink));
                }
            }
            y += aw + (v ? key + Px(8) : 0);
            if (draw) progress = RectangleF.Empty;
            if (lineOn)
            {
                if (draw && now != null && now.Len > 0)
                {
                    double at = NowPlaying.Where(now); progress = new RectangleF(x + Px(40), y + Px(8), w - Px(86), Px(18));
                    Str(Record.Clock(at), x, y + Px(8), Px(40), Px(18), 11, FontStyle.Regular, A(a, dim), StringAlignment.Near);
                    Str("-" + Record.Clock(now.Len - at), x + w - Px(44), y + Px(8), Px(44), Px(18), 11, FontStyle.Regular, A(a, dim), StringAlignment.Far);
                    Record.Progress(G, progress, (float)(at / now.Len), now.Playing, A(a, acc), A(a, Color.FromArgb(70, Ink)), Dpi);
                }
                y += Px(28);
            }
            }
            if (wordsOn) { if (draw) { if (Lyrics.Has) Str(sung == "" ? "\u266A" : sung, x, y + Px(2), w, Px(22), 13.5f, FontStyle.Bold, A(a, Ink), StringAlignment.Center); else Str(Lyrics.State, x, y + Px(2), w, Px(22), 12, FontStyle.Regular, A(a, dim), StringAlignment.Center); } y += Px(24); }
            if (graphOn)
            {
                if (draw) Loudness.Graph(G, new RectangleF(x, y + Px(10), w, Px(36)), v ? 24 : 36, A(a, acc), A(a, second));
                y += Px(46);
            }
            y += Px(14);

            if (isle) y = QuickCards(draw, a, x, y, w, acc);
            else
            {
            float half = v ? w : (w - Px(20)) / 2;
            for (int i = 0; i < 2; i++)
            {
                float sx = v ? x : x + i * (half + Px(20)), sy = v ? y + i * Px(28) : y, val = i == 0 ? Brightness.Level : volume;
                if (!draw) continue;
                sliders[i] = new RectangleF(sx + Px(30), sy + Px(8), half - Px(30), Px(8));
                Glyph(i == 0 ? 8 : 9, new RectangleF(sx - Px(4), sy, Px(24), Px(24)), A(a * (val < 0 ? 0.4f : 1), Ink));
                using (GraphicsPath p = Round(sliders[i], Px(4))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(56, Ink)))) G.FillPath(b, p);
                if (val < 0) continue;
                RectangleF f = sliders[i]; f.Width = Math.Max(f.Height, f.Width * val);
                using (GraphicsPath p = Round(f, Px(4))) using (SolidBrush b = new SolidBrush(A(a, acc))) G.FillPath(b, p);
                using (SolidBrush b = new SolidBrush(A(a, Color.White))) G.FillEllipse(b, Math.Max(f.X, f.Right - Px(12)), f.Y - Px(4), Px(16), Px(16));
                if (Light) using (Pen n = new Pen(A(a, Color.FromArgb(90, Ink)), Dpi)) G.DrawEllipse(n, Math.Max(f.X, f.Right - Px(12)), f.Y - Px(4), Px(16), Px(16));
            }
            y += (v ? Px(52) : Px(24)) + Px(12);

            if (Settings.NotchSwitches)
            {
                int per = v ? 2 : 4; float tg = Px(8), tw2 = (w - tg * (per - 1)) / per, th2 = v ? Px(42) : Px(54);
                for (int i = 0; draw && i < 8; i++)
                {
                    RectangleF t = new RectangleF(x + (i % per) * (tw2 + tg), y + (i / per) * (th2 + tg), tw2, th2);
                    tiles[i] = t;
                    int st = Switches.State(i); bool lit = st == 1, dark = lit && acc.GetBrightness() > 0.55f;
                    Color fill = lit ? (hotTile == i ? Theme.Mix(acc, Color.White, 0.18f) : acc) : Color.FromArgb(hotTile == i ? 70 : 32, Ink);
                    Color ink = lit ? (dark ? Color.FromArgb(14, 16, 26) : Color.White) : st < 0 ? Color.FromArgb(110, Ink) : Ink;
                    using (GraphicsPath tp = Round(t, Px(13))) using (SolidBrush b = new SolidBrush(A(a, fill))) G.FillPath(b, tp);
                    if (v)                                      // icon beside the name
                    {
                        Switches.Icon(G, i, new RectangleF(t.X + Px(9), t.Y + (th2 - Px(18)) / 2, Px(18), Px(18)), A(a, ink), st, Dpi);
                        Str(Switches.Label(i), t.X + Px(32), t.Y, tw2 - Px(35), th2, 11.5f, FontStyle.Regular, A(a, ink), StringAlignment.Near);
                        continue;
                    }
                    bool full2 = i == 1 && st != 0 && Switches.BtName != "" && Switches.BtBattery >= 0;     // battery of the connected device beside the logo
                    Switches.Icon(G, i, new RectangleF(t.X + tw2 / 2 - Px(full2 ? 27 : 10), t.Y + Px(8), Px(20), Px(20)), A(a, ink), st, Dpi);
                    if (full2) Str(Switches.BtBattery + "%", t.X + tw2 / 2 - Px(6), t.Y + Px(8), Px(40), Px(20), 12, FontStyle.Bold, A(a, ink), StringAlignment.Near);
                    Str(Switches.Label(i), t.X + Px(4), t.Y + Px(31), tw2 - Px(8), Px(18), 11, FontStyle.Regular, A(a, ink), StringAlignment.Center);
                }
                y += (8 / per) * (th2 + tg) + Px(6);
            }
            }

            if (draw) nightBar = RectangleF.Empty;
            if (Settings.NotchSwitches && Settings.NightOn)      // how warm the night light is
            {
                if (draw)
                {
                    Color warm = Color.FromArgb(255, 176, 84); Switches.Icon(G, 7, new RectangleF(x + Px(1), y + Px(1), Px(16), Px(16)), A(a, warm), 1, Dpi);
                    nightBar = new RectangleF(x + Px(30), y + Px(5), w - Px(74), Px(8)); float f0 = Math.Max(0, Math.Min(1, (Settings.NightWarm - 10) / 90f));
                    using (GraphicsPath p = Round(nightBar, Px(4))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(56, Ink)))) G.FillPath(b, p);
                    RectangleF f = nightBar; f.Width = Math.Max(f.Height, f.Width * f0); using (GraphicsPath p = Round(f, Px(4))) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(nightBar, 2, 2), A(a, Color.FromArgb(255, 224, 170)), A(a, Color.FromArgb(255, 122, 40)), 0f)) G.FillPath(b, p);
                    using (SolidBrush b = new SolidBrush(A(a, Color.White))) G.FillEllipse(b, Math.Max(f.X, f.Right - Px(12)), f.Y - Px(4), Px(16), Px(16));
                    Str(Settings.NightWarm + "%", x + w - Px(42), y, Px(42), Px(18), 11, FontStyle.Bold, A(a, Ink), StringAlignment.Far);
                }
                y += Px(30);
            }

            if (draw) { phoneRow = RectangleF.Empty; phoneKeys[0] = phoneKeys[1] = phoneKeys[2] = RectangleF.Empty; }
            if (Settings.PhoneOn)
            {
                Song ph = PhoneLink.Now; bool above = now != null && now.Phone, keys = ph != null && !above, ready = PhoneLink.State >= 2, info = ready && (PhoneLink.Linked >= 0 || PhoneLink.Battery >= 0), snd = ready && PhoneLink.Mode >= 0, bar = ready && PhoneLink.Vol >= 0;
                int count = (keys ? 3 : 0) + (snd ? 1 : 0); float ph0 = Px(info ? 66 : 46), low = v && count > 0 ? Px(38) : 0, volH = bar ? Px(28) : 0, ph1 = ph0 + low + volH;
                if (draw)
                {
                    RectangleF pr = new RectangleF(x, y, w, ph1); phoneRow = pr; phoneVol = phoneMode = RectangleF.Empty; int bat = PhoneLink.Battery;
                    using (GraphicsPath p = Round(pr, Px(13))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(hotPhone == 3 ? 56 : 32, Ink)))) G.FillPath(b, p);
                    bool on = ready && PhoneLink.Linked != 0; Color green = Color.FromArgb(48, 224, 122), red = Color.FromArgb(255, 74, 74), power = bat >= 0 && bat <= 20 && !PhoneLink.Charging ? red : green;
                    float bh = Px(info ? 34 : 24), bw = Px(info ? 19 : 14); RectangleF body = new RectangleF(x + Px(14), y + (ph0 - bh) / 2, bw, bh);      // a phone that fills up like its battery
                    if (on && bat >= 0)
                    {
                        RectangleF fill = RectangleF.Inflate(body, -Px(3), -Px(3)); float fh = Math.Max(Px(2), fill.Height * bat / 100f); fill = new RectangleF(fill.X, fill.Bottom - fh, fill.Width, fh);
                        using (GraphicsPath p = Round(fill, Math.Min(Px(2), fh / 2))) using (SolidBrush b = new SolidBrush(A(a, power))) G.FillPath(b, p);
                    }
                    else using (SolidBrush b = new SolidBrush(A(a, on ? acc : Soft))) G.FillRectangle(b, body.X + bw / 2 - Px(2.5f), body.Bottom - Px(5), Px(5), Px(1.6f));
                    using (GraphicsPath p = Round(body, Px(info ? 4.5f : 3.5f))) using (Pen n = new Pen(A(a, on ? Ink : Soft), Px(1.8f))) G.DrawPath(n, p);
                    float ks = Px(30), kw = v ? 0 : count * (ks + Px(4)) + (count > 0 ? Px(4) : 0), tx = x + Px(info ? 44 : 42), tw = w - (tx - x) - Px(8) - kw;
                    Str(ph != null ? (above ? "Phone Link" : ph.Title) : "Phone Link", tx, y + Px(6), tw, Px(18), 12, FontStyle.Bold, A(a, Ink), StringAlignment.Near);
                    Str(ph != null ? (above ? (ph.Playing ? "Playing from your phone" : "Paused on your phone") : ph.Artist) : PhoneLink.Say, tx, y + Px(23), tw, Px(16), 11, FontStyle.Regular, A(a, Soft), StringAlignment.Near);
                    if (info)
                    {
                        float sy = y + Px(42), cx = tx;
                        if (PhoneLink.Linked >= 0)
                        {
                            string t = PhoneLink.Linked == 1 ? "Connected" : "Not connected"; Color dot = PhoneLink.Linked == 1 ? green : red;
                            using (SolidBrush b = new SolidBrush(A(a * 0.28f, dot))) G.FillEllipse(b, cx - Px(1), sy + Px(3), Px(11), Px(11)); using (SolidBrush b = new SolidBrush(A(a, dot))) G.FillEllipse(b, cx + Px(1.5f), sy + Px(5.5f), Px(6), Px(6));
                            Str(t, cx + Px(14), sy, Px(90), Px(17), 11, FontStyle.Regular, A(a, Ink), StringAlignment.Near); cx += Px(PhoneLink.Linked == 1 ? 78 : 100);
                        }
                        if (bat >= 0) Str((PhoneLink.Charging ? "\u26A1" : "") + bat + "%", cx, sy, Px(60), Px(17), 11, FontStyle.Bold, A(a, PhoneLink.Linked == 0 ? Soft : power), StringAlignment.Near);
                    }
                    float row = v ? count * ks + (count - 1) * Px(8) : 0, step = ks + Px(v ? 8 : 4), kx0 = v ? x + (w - row) / 2 : x + w - Px(8) - count * step + Px(4), ky = v ? y + ph0 : y + (ph0 - ks) / 2;
                    for (int i = 0; keys && i < 3; i++)
                    {
                        RectangleF k = phoneKeys[i] = new RectangleF(kx0 + i * step, ky, ks, ks);
                        using (SolidBrush b = new SolidBrush(A(a, i == 1 ? acc : Color.FromArgb(hotPhone == i ? 84 : 38, Ink)))) G.FillEllipse(b, k);
                        float mx = k.X + ks / 2, my = k.Y + ks / 2, q = Px(5); Color kc = i == 1 && acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : i == 1 ? Color.White : Ink;
                        using (SolidBrush b = new SolidBrush(A(a, kc)))
                            if (i == 1 && ph.Playing) { G.FillRectangle(b, mx - q, my - q, q * 0.7f, q * 2); G.FillRectangle(b, mx + q * 0.3f, my - q, q * 0.7f, q * 2); }
                            else
                            {
                                float d = i == 0 ? -1 : 1; G.FillPolygon(b, new PointF[] { new PointF(mx - d * q * 0.8f, my - q), new PointF(mx + d * q, my), new PointF(mx - d * q * 0.8f, my + q) });
                                if (i != 1) G.FillRectangle(b, mx + d * q - (d < 0 ? q * 0.35f : 0), my - q, q * 0.35f, q * 2);
                            }
                    }
                    if (snd)
                    {
                        RectangleF k = phoneMode = new RectangleF(kx0 + (count - 1) * step, ky, ks, ks); using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(hotPhone == 4 ? 84 : 38, Ink)))) G.FillEllipse(b, k);
                        Speaker(k.X + ks / 2, k.Y + ks / 2, Px(6), PhoneLink.Mode, A(a, PhoneLink.Mode == 0 ? Ink : acc));
                    }
                    if (bar)
                    {
                        float by = y + ph0 + low + Px(4); Speaker(x + Px(23), by + Px(7), Px(5.5f), PhoneLink.Vol < 0.005f ? 2 : 0, A(a, Ink));
                        phoneVol = new RectangleF(x + Px(44), by + Px(3), w - Px(62), Px(8)); using (GraphicsPath p = Round(phoneVol, Px(4))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(56, Ink)))) G.FillPath(b, p);
                        RectangleF f = phoneVol; f.Width = Math.Max(f.Height, f.Width * PhoneLink.Vol); using (GraphicsPath p = Round(f, Px(4))) using (SolidBrush b = new SolidBrush(A(a, acc))) G.FillPath(b, p);
                        using (SolidBrush b = new SolidBrush(A(a, Color.White))) G.FillEllipse(b, Math.Max(f.X, f.Right - Px(10)), f.Y - Px(3), Px(14), Px(14));
                    }
                }
                y += ph1 + Px(12);
            }

            // bottom row: tools, or the power choices once the power button is pressed
            float size = Px(38); int cols = v ? 4 : 8, lines = v ? 2 : 1;
            if (draw)
            {
                for (int i = 3; i < buttons.Length; i++) buttons[i] = RectangleF.Empty;
                for (int i = 0; i < 5; i++) powers[i] = RectangleF.Empty;
                if (powerOpen)
                {
                    int pc = v ? 2 : 5; float g = Px(6), ph = v ? Px(26) : size, pw = (w - g * (pc - 1)) / pc;
                    for (int i = 0; i < 5; i++)
                    {
                        RectangleF r = v ? (i == 4 ? new RectangleF(x, y + 2 * (ph + g), w, ph) : new RectangleF(x + (i % 2) * (pw + g), y + (i / 2) * (ph + g), pw, ph)) : new RectangleF(x + i * (pw + g), y, pw, ph);
                        powers[i] = r;
                        bool sure = armed == i;
                        using (GraphicsPath p = Round(r, r.Height / 2)) using (SolidBrush b = new SolidBrush(A(a, sure ? Color.FromArgb(226, 62, 70) : Color.FromArgb(hotPower == i ? 84 : 38, Ink)))) G.FillPath(b, p);
                        Str(i == 4 ? "Back" : sure ? "Sure?" : Power.Names[i], r.X, r.Y, r.Width, r.Height, 12, FontStyle.Bold, A(a, sure ? Color.White : Ink), StringAlignment.Center);
                    }
                }
                else
                    for (int i = 0; i < Row.Length; i++)
                    {
                        int id = Row[i]; float gap = (w - size * cols) / (cols - 1), off = 0;
                        RectangleF r = new RectangleF(x + off + (i % cols) * (size + gap), y + (i / cols) * (size + Px(8)), size, size);
                        buttons[id] = r;
                        bool on = id == 6 && Counting;
                        using (SolidBrush b = new SolidBrush(A(a, on ? Color.FromArgb(90, acc) : Color.FromArgb(hot == id ? 78 : 34, Ink)))) G.FillEllipse(b, r);
                        Glyph(id, r, A(a, on ? acc : id == 11 ? (Light ? Color.FromArgb(200, 36, 48) : Color.FromArgb(255, 128, 128)) : Ink));
                    }
            }
            return y + lines * size + (lines - 1) * Px(8) + Px(18);
        }

        RectangleF nightBar, phoneVol, phoneMode;
        // A small laptop or phone
        void Machine(float x, float y, float u, bool phone, Color c)
        {
            using (Pen n = new Pen(c, Math.Max(1.1f, u * 0.26f)))
            {
                if (phone) { using (GraphicsPath p = Round(new RectangleF(x - u * 0.6f, y - u, u * 1.2f, u * 2), u * 0.3f)) G.DrawPath(n, p); using (SolidBrush b = new SolidBrush(c)) G.FillRectangle(b, x - u * 0.22f, y + u * 0.5f, u * 0.44f, u * 0.22f); return; }
                using (GraphicsPath p = Round(new RectangleF(x - u * 0.85f, y - u * 0.8f, u * 1.7f, u * 1.25f), u * 0.2f)) G.DrawPath(n, p); G.DrawLine(n, x - u * 1.25f, y + u * 0.8f, x + u * 1.25f, y + u * 0.8f);
            }
        }
        // 0 sound on, 1 vibrate, 2 silent
        void Speaker(float x, float y, float u, int mode, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) using (Pen n = new Pen(c, Math.Max(1.2f, u * 0.24f)))
            {
                n.StartCap = n.EndCap = LineCap.Round;
                if (mode == 1)
                {
                    using (GraphicsPath p = Round(new RectangleF(x - u * 0.45f, y - u, u * 0.9f, u * 2), u * 0.25f)) G.DrawPath(n, p);
                    G.DrawLine(n, x - u, y - u * 0.45f, x - u, y + u * 0.45f); G.DrawLine(n, x + u, y - u * 0.45f, x + u, y + u * 0.45f); return;
                }
                G.FillPolygon(b, new PointF[] { new PointF(x - u, y - u * 0.38f), new PointF(x - u * 0.55f, y - u * 0.38f), new PointF(x, y - u * 0.9f), new PointF(x, y + u * 0.9f), new PointF(x - u * 0.55f, y + u * 0.38f), new PointF(x - u, y + u * 0.38f) });
                if (mode == 2) { G.DrawLine(n, x + u * 0.4f, y - u * 0.35f, x + u * 1.1f, y + u * 0.35f); G.DrawLine(n, x + u * 1.1f, y - u * 0.35f, x + u * 0.4f, y + u * 0.35f); }
                else { G.DrawArc(n, x - u * 0.3f, y - u * 0.45f, u * 0.9f, u * 0.9f, -50, 100); G.DrawArc(n, x - u * 0.5f, y - u * 0.85f, u * 1.7f, u * 1.7f, -50, 100); }
            }
        }
        RectangleF phoneRow; readonly RectangleF[] phoneKeys = new RectangleF[3]; int hotPhone = -1, phoneRev;
        int PhoneHit(Point p) { if (!Settings.PhoneOn) return -1; for (int i = 0; i < 3; i++) if (phoneKeys[i].Contains(p)) return i; if (PhoneLink.Mode >= 0 && PhoneLink.State >= 2 && phoneMode.Contains(p)) return 4; return phoneRow.Contains(p) ? 3 : -1; }
        void DrawLarge(float a) { Lay(true, a); }

        // The closed notch on a side edge: everything stacked.
        void DrawTall(RectangleF s, float a)
        {
            Color acc = Theme.Current.Accent; DateTime n = DateTime.Now;
            float w = s.Width, y = Px(11);
            string h = n.ToString(Settings.Hours24 ? "HH" : "hh");
            TimeSpan ct = focusing ? (paused ? left2 : focusEnd - n + TimeSpan.FromMilliseconds(900)) : watch.Elapsed; bool cn = Counting; if (ct < TimeSpan.Zero) ct = TimeSpan.Zero;
            Str(cn ? ((int)ct.TotalMinutes).ToString("00") : h, s.X, y, w, Px(20), 16.5f, FontStyle.Bold, A(a, cn ? acc : Ink), StringAlignment.Center);
            Str(cn ? ct.Seconds.ToString("00") : n.ToString("mm"), s.X, y + Px(19), w, Px(20), 16.5f, FontStyle.Bold, A(a, acc), StringAlignment.Center);
            y += Px(48);
            if (Settings.NotchSong && seen != null && seen.Playing && wide > 0.8f)
            {
                NowPlaying.DrawArt(G, seen, new RectangleF(s.X + (w - Px(26)) / 2, y, Px(26), Px(26)), Px(7), a, acc);
                Machine(s.X + w / 2 + Px(11), y + Px(26), Px(4.5f), seen.Phone, A(a, Ink));
                if (Settings.MusicBars) Loudness.Bars(G, new RectangleF(s.X + (w - Px(24)) / 2, y + Px(32), Px(24), Px(18)), 5, A(a, acc), A(a, Theme.Second(acc)));
            }
            float e = s.Height - Px(12);
            if (Stats.Battery >= 0) { e -= Px(17); Str((int)Math.Round(Stats.Battery * 100) + "%", s.X, e, w, Px(17), 11, FontStyle.Bold, A(a, BatteryColor()), StringAlignment.Center); }
            else { e -= Px(17); Str(n.ToString("ddd"), s.X, e, w, Px(17), 11, FontStyle.Bold, A(a, Soft), StringAlignment.Center); }
            if (Settings.NotchIcons)
            {
                if (Switches.Bluetooth == 1) { e -= Px(19); Switches.Icon(G, 1, new RectangleF(s.X + (w - Px(14)) / 2, e, Px(14), Px(14)), A(a, Switches.BtName != "" ? acc : Soft), 1, Dpi); }
                if (Switches.Wifi >= 0) { e -= Px(19); Switches.Icon(G, 0, new RectangleF(s.X + (w - Px(16)) / 2, e, Px(16), Px(16)), A(a * (Switches.Wifi == 1 ? 1 : 0.35f), Soft), 1, Dpi); }
            }
        }

        void Bar(string n, float v, float x, float y, float a, Color c, float len)
        {
            Str(n, x, y, Px(36), Px(18), 11, FontStyle.Bold, A(a, Soft), StringAlignment.Near);
            RectangleF r = new RectangleF(x + Px(38), y + Px(6), len, Px(6));
            using (GraphicsPath p = Round(r, Px(3))) using (SolidBrush b = new SolidBrush(A(a, Color.FromArgb(56, Ink)))) G.FillPath(b, p);
            r.Width = Math.Max(Px(6), r.Width * Math.Min(1, v));
            using (GraphicsPath p = Round(r, Px(3))) using (SolidBrush b = new SolidBrush(A(a, c))) G.FillPath(b, p);
            Str((int)Math.Round(v * 100) + "%", x + Px(36) + len, y, Px(44), Px(18), 11, FontStyle.Regular, A(a, Ink), StringAlignment.Far);
        }

        void Tri(Brush b, float cx, float cy, float u, int dir)
        {
            G.FillPolygon(b, new PointF[] { new PointF(cx - dir * u * 0.5f, cy - u * 0.62f), new PointF(cx + dir * u * 0.6f, cy), new PointF(cx - dir * u * 0.5f, cy + u * 0.62f) });
        }

        void Glyph(int i, RectangleF r, Color c)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, u = r.Width * 0.24f, th = Math.Max(1.5f, Dpi * 1.8f);
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(c, th))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                switch (i)
                {
                    case 0: Tri(b, cx + u * 0.15f, cy, u, -1); G.FillRectangle(b, cx - u * 0.75f, cy - u * 0.6f, th, u * 1.2f); break;
                    case 1: Tri(b, cx - u * 0.3f, cy, u, 1); G.FillRectangle(b, cx + u * 0.45f, cy - u * 0.6f, th, u * 1.2f); G.FillRectangle(b, cx + u * 0.9f, cy - u * 0.6f, th, u * 1.2f); break;
                    case 2: Tri(b, cx - u * 0.15f, cy, u, 1); G.FillRectangle(b, cx + u * 0.75f - th, cy - u * 0.6f, th, u * 1.2f); break;
                    case 3:
                    case 9:
                        float k = i == 9 ? 1.5f : 1f, sx = cx - u * 0.45f * k; u *= k;
                        G.FillPolygon(b, new PointF[] { new PointF(sx - u * 0.7f, cy - u * 0.28f), new PointF(sx - u * 0.35f, cy - u * 0.28f), new PointF(sx + u * 0.1f, cy - u * 0.7f), new PointF(sx + u * 0.1f, cy + u * 0.7f), new PointF(sx - u * 0.35f, cy + u * 0.28f), new PointF(sx - u * 0.7f, cy + u * 0.28f) });
                        float q = cx + u * 0.65f, e = u * 0.34f;
                        if (i == 3) { G.DrawLine(p, q - e, cy - e, q + e, cy + e); G.DrawLine(p, q - e, cy + e, q + e, cy - e); }
                        else G.DrawArc(p, cx - u * 0.75f, cy - u * 0.6f, u * 1.2f, u * 1.2f, -45, 90);
                        break;
                    case 4:                                     // crop corners
                        for (int m = -1; m <= 1; m += 2)
                            for (int n = -1; n <= 1; n += 2)
                                G.DrawLines(p, new PointF[] { new PointF(cx + m * u * 0.35f, cy + n * u * 0.85f), new PointF(cx + m * u * 0.85f, cy + n * u * 0.85f), new PointF(cx + m * u * 0.85f, cy + n * u * 0.35f) });
                        G.FillEllipse(b, cx - u * 0.25f, cy - u * 0.25f, u * 0.5f, u * 0.5f);
                        break;
                    case 5:                                     // clipboard
                        using (GraphicsPath cb = Round(new RectangleF(cx - u * 0.7f, cy - u * 0.75f, u * 1.4f, u * 1.7f), u * 0.25f)) G.DrawPath(p, cb);
                        G.FillRectangle(b, cx - u * 0.35f, cy - u * 1.0f, u * 0.7f, u * 0.45f);
                        G.DrawLine(p, cx - u * 0.3f, cy + u * 0.05f, cx + u * 0.3f, cy + u * 0.05f);
                        G.DrawLine(p, cx - u * 0.3f, cy + u * 0.5f, cx + u * 0.3f, cy + u * 0.5f);
                        break;
                    case 10:                                    // gear
                        G.DrawEllipse(p, cx - u * 0.62f, cy - u * 0.62f, u * 1.24f, u * 1.24f); G.FillEllipse(b, cx - u * 0.2f, cy - u * 0.2f, u * 0.4f, u * 0.4f);
                        for (int m = 0; m < 8; m++) { float sn = (float)Math.Sin(m * Math.PI / 4), cs = (float)Math.Cos(m * Math.PI / 4); G.DrawLine(p, cx + cs * u * 0.74f, cy + sn * u * 0.74f, cx + cs * u * 1.02f, cy + sn * u * 1.02f); }
                        break;
                    case 11:                                    // power
                        G.DrawArc(p, cx - u * 0.85f, cy - u * 0.75f, u * 1.7f, u * 1.7f, -55, 290);
                        G.DrawLine(p, cx, cy - u * 1.05f, cx, cy - u * 0.1f);
                        break;
                    case 8:                                     // sun
                        G.FillEllipse(b, cx - u * 0.6f, cy - u * 0.6f, u * 1.2f, u * 1.2f);
                        for (int m = 0; m < 8; m++)
                        {
                            float sn = (float)Math.Sin(m * Math.PI / 4), cs = (float)Math.Cos(m * Math.PI / 4);
                            G.DrawLine(p, cx + cs * u * 1.05f, cy + sn * u * 1.05f, cx + cs * u * 1.35f, cy + sn * u * 1.35f);
                        }
                        break;
                    case 6:
                        G.DrawEllipse(p, cx - u * 0.8f, cy - u * 0.7f, u * 1.6f, u * 1.6f);
                        G.DrawLine(p, cx, cy + u * 0.1f, cx, cy - u * 0.3f);
                        G.DrawLine(p, cx - u * 0.25f, cy - u * 1.05f, cx + u * 0.25f, cy - u * 1.05f);
                        break;
                    case 12:                                    // a screen with bars
                        using (GraphicsPath sc = Round(new RectangleF(cx - u, cy - u * 0.8f, u * 2, u * 1.6f), u * 0.35f)) G.DrawPath(p, sc);
                        G.DrawLine(p, cx - u * 0.45f, cy + u * 0.3f, cx - u * 0.45f, cy + u * 0.1f); G.DrawLine(p, cx, cy + u * 0.3f, cx, cy - u * 0.3f); G.DrawLine(p, cx + u * 0.45f, cy + u * 0.3f, cx + u * 0.45f, cy - u * 0.1f);
                        break;
                    case 7:
                        G.DrawLine(p, cx - u, cy - u * 0.4f, cx + u, cy - u * 0.4f);
                        G.DrawLine(p, cx - u, cy + u * 0.4f, cx + u, cy + u * 0.4f);
                        G.FillEllipse(b, cx + u * 0.1f, cy - u * 0.75f, u * 0.7f, u * 0.7f);
                        G.FillEllipse(b, cx - u * 0.8f, cy + u * 0.05f, u * 0.7f, u * 0.7f);
                        break;
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool moved = moving2; grabbed = moving2 = false;
            if (moved) { Settings.Save(); hoverSince = DateTime.MaxValue; return; }
            if (drag >= 0) { if (drag == 3) Settings.Save(); drag = -1; return; }
            if (DateTime.Now < celebrate) { celebrate = DateTime.MinValue; dirty = true; return; }
            if (open < 0.9f) return;
            Point at = new Point(e.X, e.Y - (int)top1);
            if (Broad) { int wk = WideHit(at); if (wk >= 0) { if (e.Button == MouseButtons.Left) WideClick(wk); dirty = true; return; } }
            if (page > 0 && page != 7) { if (e.Button == MouseButtons.Left) PageClick(PageHit(at)); return; }
            if (Settings.NotchSwitches)
                for (int i = 0; i < 8; i++)
                    if (tiles[i].Contains(at))
                    {
                        if (i < 2) { if (e.Button == MouseButtons.Left) OpenPage2(i + 1); else if (e.Button == MouseButtons.Right) Switches.Press(i, Say); }   // details, or straight on and off
                        else if (e.Button == MouseButtons.Right) Switches.OpenPage(i);
                        else if (e.Button == MouseButtons.Left) Switches.Press(i, Say);
                        dirty = true;
                        return;
                    }
            int pk = PhoneHit(at);
            if (pk == 4 && e.Button == MouseButtons.Left) { PhoneLink.NextMode(); dirty = true; return; }
            if (pk >= 0) { if (e.Button == MouseButtons.Right || pk == 3) { if (e.Button == MouseButtons.Left && PhoneLink.State < 2) PhoneLink.Quietly(Say); else PhoneLink.Open(); } else PhoneLink.Press(pk, Say); dirty = true; return; }
            if (e.Button != MouseButtons.Left) return;
            if (RectangleF.Inflate(progress, Px(3), Px(4)).Contains(at) && seen != null) { NowPlaying.Seek(seen.Len * Math.Max(0, Math.Min(1, (at.X - progress.X) / progress.Width))); dirty = true; return; }
            if (powerOpen)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (!powers[i].Contains(at)) continue;
                    if (i == 4) { powerOpen = false; armed = -1; }
                    else if (i < 2 || armed == i) { powerOpen = false; armed = -1; dirty = true; Settings.Save(); Power.Do(i); }
                    else { armed = i; armedAt = DateTime.Now; }     // restart and shut down need a second press
                    dirty = true; return;
                }
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                if (!buttons[i].Contains(at)) continue;
                if (i == 10) { App.Me.OpenSettings(); return; }
                if (i == 11) { powerOpen = true; armed = -1; dirty = true; return; }
                if (i < 3) NowPlaying.Command(i);
                else if (i == 3) Native.Tap(0xAD);
                else if (i == 4) Native.TapWith(0x5B, 0x53, 0xA0);   // Win + Shift + S
                else if (i == 5) Native.TapWith(0x5B, 0x56);         // Win + V
                else if (i == 6) OpenPage3(4);
                else if (i == 12) OpenPage3(3);
                else Native.TapWith(0x5B, 0x41);               // Win + A
                dirty = true;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Point at = new Point(e.X, e.Y - (int)top1);
            if (open >= 0.9f)
            {
                for (int i = 0; i < 2; i++)
                    if (RectangleF.Inflate(sliders[i], Settings.Isle && side == 0 ? 0 : Px(8), Settings.Isle && side == 0 ? Px(3) : Px(12)).Contains(at)) { drag = i; Slide(e.X); return; }
                if (Settings.NightOn && Settings.NotchSwitches && (page == 0 || page == 7) && nightBar.Width > 0 && RectangleF.Inflate(nightBar, Px(8), Px(10)).Contains(at)) { drag = 3; Slide(e.X); return; }
                if (Settings.PhoneOn && page == 0 && PhoneLink.Vol >= 0 && PhoneLink.State >= 2 && RectangleF.Inflate(phoneVol, Px(8), Px(8)).Contains(at)) { drag = 2; Slide(e.X); return; }
                if (Broad && WideHit(at) >= 0) return;
                if (RectangleF.Inflate(progress, Px(3), Px(4)).Contains(at)) return;
                foreach (RectangleF q in buttons) if (q.Contains(at)) return;
                if (page > 0 && (PageHit(at) >= 0 || listBox.Contains(at))) return;
                if (powerOpen) foreach (RectangleF q in powers) if (q.Contains(at)) return;
                if (Settings.NotchSwitches) foreach (RectangleF q in tiles) if (q.Contains(at)) return;
                if (PhoneHit(at) >= 0) return;
            }
            if (Settings.NotchLock) return;
            grabbed = true; grabAt = Cursor.Position;          // an empty part: drag it to move the notch
        }

        void Say(string t) { if (t != null) try { BeginInvoke(new Action(delegate { dirty = true; if (open < 0.3f) Flash(-1, t, -1); })); } catch (InvalidOperationException) { } }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (hot >= 0 || hotTile >= 0 || hotPower >= 0 || page > 0 || Settings.NotchLock || drag >= 0) return;
            Settings.NotchX = 500; Settings.NotchY = 0; Settings.Save(); Place(); dirty = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (drag >= 0) { Slide(e.X); return; }
            Point c = Cursor.Position;
            if (grabbed && !moving2 && Math.Abs(c.X - grabAt.X) + Math.Abs(c.Y - grabAt.Y) > Px(7)) { moving2 = true; Fast(true); }
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { drag = -1; if (!Capture && moving2) Settings.Save(); if (!Capture) grabbed = moving2 = false; }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Broad && open > 0.9f && page == 6 && likedOpen) { likedTop = Math.Max(0, Math.Min(Math.Max(0, Liked.All.Count - likedFit), likedTop + (e.Delta > 0 ? -1 : 1))); dirty = true; return; }      /* likedFit, e */
            if (page == 4 && !swTab) { if (!focusing) Minutes(e.Delta > 0 ? 1 : -1); return; }
            if (page > 0) { pageAt = Math.Max(0, Math.Min(pageMax, pageAt - e.Delta * 0.5f * Dpi)); dirty = true; Fast(true); return; }
            if (Settings.Wheel) Native.Tap(e.Delta > 0 ? (byte)0xAF : (byte)0xAE);
        }

        void Slide(int x)
        {
            if (drag == 3) { int nw = 10 + (int)Math.Round(90 * Math.Max(0, Math.Min(1, (x - nightBar.X) / nightBar.Width))); if (nw != Settings.NightWarm) { Settings.NightWarm = nw; NightLight.Go(null); } dirty = true; return; }
            if (drag == 2) { PhoneLink.SetVolume(Math.Max(0, Math.Min(1, (x - phoneVol.X) / phoneVol.Width))); dirty = true; return; }
            float v = Math.Max(0, Math.Min(1, (x - sliders[drag].X) / sliders[drag].Width));
            if (drag == 0) { if (Brightness.Level < 0) return; Brightness.Set(v); }
            else { volume = v; Volume.Level = v; }
            dirty = true;
        }
    }

    // ---------------------------------------------------------------- Screen time: seconds per app and day, kept only on this PC
    class Used { public string Name, Target; public int Sec; }
    static class ScreenTime
    {
        static readonly Dictionary<string, List<Used>> days = new Dictionary<string, List<Used>>();
        static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static bool loaded; static int last, unsaved; static IntPtr seen; static string target;
        static string FileName { get { return Path.Combine(Settings.Dir, "screentime.txt"); } }
        static string Id(DateTime d) { return d.ToString("yyyyMMdd", CultureInfo.InvariantCulture); }

        static void Load()
        {
            loaded = true; string old = Id(DateTime.Today.AddDays(-30));
            try
            {
                if (File.Exists(FileName))
                    foreach (string l in File.ReadAllLines(FileName))
                    {
                        string[] a = l.Split('\t'); int s; if (a.Length != 4 || !int.TryParse(a[1], out s) || string.CompareOrdinal(a[0], old) < 0) continue;
                        Used u = new Used(); u.Sec = s; u.Name = a[2]; u.Target = a[3]; Of(a[0]).Add(u);
                    }
            }
            catch (Exception e) { Program.Log(e); }
        }
        static List<Used> Of(string id) { List<Used> l; if (!days.TryGetValue(id, out l)) { l = new List<Used>(); days[id] = l; } return l; }

        public static void Save()
        {
            if (!loaded || unsaved == 0) return; unsaved = 0;
            List<string> o = new List<string>();
            foreach (KeyValuePair<string, List<Used>> d in days) foreach (Used u in d.Value) o.Add(d.Key + "\t" + u.Sec + "\t" + u.Name + "\t" + u.Target);
            try { File.WriteAllLines(FileName, o.ToArray()); } catch (Exception e) { Program.Log(e); }
        }
        public static void Clear() { days.Clear(); loaded = true; unsaved = 1; Save(); }

        // Once a second. Counts only while someone is there: three minutes without mouse or keys stops it, unless a film fills the screen.
        public static void Tick()
        {
            if (!loaded) Load();
            int now = Environment.TickCount, step = last == 0 ? 0 : now - last; 
            if (step < 1000 && last != 0) return;
            last = now - (step > 0 && step < 5000 ? step % 1000 : 0);
            if (!Settings.ScreenTimeOn || step < 1000 || step > 5000) return;                   // a long gap means the PC slept
            IntPtr fg = Native.GetForegroundWindow(); if (fg == IntPtr.Zero) return;
            Native.LASTINPUT i = new Native.LASTINPUT(); i.size = 8; Song s = NowPlaying.Current;
            if (Native.GetLastInputInfo(ref i) && now - i.time > 180000 && !(s != null && s.Playing && Shell.IsFullScreen(fg))) return;
            if (fg != seen || target == null) { seen = fg; target = Shell.TargetOfWindow(fg); }
            if (string.IsNullOrEmpty(target) || target.EndsWith("\\LockApp.exe", StringComparison.OrdinalIgnoreCase) || target.EndsWith("\\LogonUI.exe", StringComparison.OrdinalIgnoreCase)) return;
            string n; if (!names.TryGetValue(target, out n)) { n = (Shell.NameOf(target) ?? "").Replace('\t', ' ').Replace('\n', ' ').Trim(); if (n == "") n = "Other"; names[target] = n; }
            List<Used> l = Of(Id(DateTime.Today)); Used u = l.Find(delegate(Used x) { return x.Name == n; });
            if (u == null) { u = new Used(); u.Name = n; u.Target = target; l.Add(u); }
            u.Sec += step / 1000; unsaved += step / 1000; if (unsaved >= 60) Save();
        }

        public static int Total(DateTime d) { if (!loaded) Load(); List<Used> l; int t = 0; if (days.TryGetValue(Id(d), out l)) foreach (Used u in l) t += u.Sec; return t; }
        public static List<Used> Apps(DateTime d)
        {
            List<Used> l; List<Used> r = days.TryGetValue(Id(d), out l) ? new List<Used>(l) : new List<Used>();
            r.Sort(delegate(Used a, Used b) { return b.Sec.CompareTo(a.Sec); }); return r;
        }
        public static string Say(int s) { return s < 60 ? (s > 0 ? "under 1m" : "0m") : s < 3600 ? s / 60 + "m" : s / 3600 + "h " + s / 60 % 60 + "m"; }
    }

    // A soft two-note chime made here, so it plays even when Windows' own sounds are switched off.
    static class Chime
    {
        static System.Media.SoundPlayer player;
        public static void Play()
        {
            try
            {
                if (player == null)
                {
                    const int rate = 22050, n = rate * 9 / 10; MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m);
                    w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                    for (int i = 0; i < n; i++)
                    {
                        double t = i / (double)rate, u = t - 0.22, v = Math.Sin(t * 2 * Math.PI * 880) * Math.Exp(-t * 6) * Math.Min(1, t * 200); if (u > 0) v += Math.Sin(u * 2 * Math.PI * 1318.5) * Math.Exp(-u * 5) * Math.Min(1, u * 200);
                        w.Write((short)(v * 13000));
                    }
                    w.Flush(); m.Position = 0; player = new System.Media.SoundPlayer(m); player.Load();
                }
                player.Play();
            }
            catch (Exception e) { Program.Log(e); }
        }
    }

    // ---------------------------------------------------------------- Dark right-click menus
    class DarkMenu : ToolStripProfessionalRenderer
    {
        class Table : ProfessionalColorTable
        {
            static readonly Color Back = Color.FromArgb(10, 10, 13);
            public override Color ToolStripDropDownBackground { get { return Back; } }
            public override Color ImageMarginGradientBegin { get { return Back; } }
            public override Color ImageMarginGradientMiddle { get { return Back; } }
            public override Color ImageMarginGradientEnd { get { return Back; } }
            public override Color MenuBorder { get { return Color.FromArgb(62, 64, 76); } }
        }
        public DarkMenu() : base(new Table()) { RoundedEdges = false; }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            Graphics g = e.Graphics; SmoothingMode old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = GlassWindow.Round(new RectangleF(4, 1, e.Item.Width - 8, e.Item.Height - 2), 6)) using (SolidBrush b = new SolidBrush(Color.FromArgb(46, 48, 60))) g.FillPath(b, p);
            g.SmoothingMode = old;
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? Color.White : Color.Gray; base.OnRenderItemText(e); }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Color.White; base.OnRenderArrow(e); }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) { using (Pen p = new Pen(Color.FromArgb(48, 50, 60))) e.Graphics.DrawLine(p, 10, e.Item.Height / 2, e.Item.Width - 10, e.Item.Height / 2); }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            RectangleF r = e.ImageRectangle; float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, k = r.Height * 0.3f; Graphics g = e.Graphics; SmoothingMode old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Theme.Current.Accent, 2)) g.DrawLines(p, new PointF[] { new PointF(cx - k, cy), new PointF(cx - k * 0.2f, cy + k * 0.75f), new PointF(cx + k, cy - k * 0.7f) }); g.SmoothingMode = old;
        }
    }

    // ---------------------------------------------------------------- Night light: SKDock warms the screen's colours itself and leaves Windows' own night light alone
    static class NightLight
    {
        static float now; static int run; static bool failed;
        // The usual black-body idea, kept simple: blue goes down most, green a little, red stays.
        public static ushort[] Ramp(float k)
        {
            ushort[] r = new ushort[768]; float g = 1 - 0.20f * k, b = 1 - 0.48f * k;
            for (int i = 0; i < 256; i++) { int v = i * 257; r[i] = (ushort)v; r[256 + i] = (ushort)(v * g); r[512 + i] = (ushort)(v * b); }
            return r;
        }
        static readonly Dictionary<string, ushort[]> before = new Dictionary<string, ushort[]>();      // each screen's own colours, given back when it is off
        static bool Put(float k)
        {
            bool ok = false; ushort[] warm = Ramp(k);
            lock (before)
                foreach (Screen s in Screen.AllScreens)
                {
                    IntPtr dc = Native.CreateDC(null, s.DeviceName, null, IntPtr.Zero); if (dc == IntPtr.Zero) continue;
                    try
                    {
                        ushort[] was; if (!before.TryGetValue(s.DeviceName, out was)) { was = new ushort[768]; if (!Native.GetDeviceGammaRamp(dc, was) || was[255] < 40000 || was[767] < was[255] * 0.9f) was = Ramp(0); before[s.DeviceName] = was; }
                        ushort[] r = was; if (k > 0) { r = new ushort[768]; for (int i = 0; i < 768; i++) r[i] = (ushort)(was[i] * (warm[i / 256 * 256 + 255] / 65535f)); }
                        ok |= Native.SetDeviceGammaRamp(dc, r);
                    }
                    finally { Native.DeleteDC(dc); }
                }
            return ok;
        }
        static float Goal { get { return Settings.NightOn ? Settings.NightWarm / 100f : 0; } }
        // Slides to the new warmth in about half a second.
        public static void Go(Action<bool> done)
        {
            int me = Interlocked.Increment(ref run); float from = now, to = Goal;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = true; try { for (int i = 1; i <= 14 && me == run; i++) { now = from + (to - from) * i / 14f; ok = Put(now); if (!ok) break; Thread.Sleep(30); } } catch (Exception e) { Program.Log(e); ok = false; }
                if (!ok) { now = 0; if (!failed) Program.Note("night light: this screen does not accept colour changes"); failed = true; }
                if (done != null) done(ok);
            });
        }
        // Windows forgets the colours after sleep or when a screen is added, so they are set again now and then.
        static int ticks; public static void Tick() { if (Settings.NightOn && !failed && ++ticks % 8 == 0 && Math.Abs(now - Goal) < 0.01f) Put(now); }
        public static void Off() { run++; if (now > 0) try { Put(0); } catch { } now = 0; }
        public static void Reset() { try { Put(0); } catch { } }
    }

    // ---------------------------------------------------------------- The Windows sign for the Start button, taken from the icon font that Windows itself has installed
    static class StartSign
    {
        public static volatile string Font = ""; public static volatile int Code; static int asked;
        static readonly string[] Fonts = { "Segoe Fluent Icons", "Segoe MDL2 Assets" };
        public static void Find(Action done)
        {
            if (Interlocked.CompareExchange(ref asked, 1, 0) != 0) return;
            Thread t = new Thread(delegate()
            {
                try
                {
                    foreach (string f in Fonts)
                    {
                        bool have = false; try { using (FontFamily x = new FontFamily(f)) have = x.Name == f; } catch (ArgumentException) { } if (!have) continue;
                        using (Font small = new Font(f, 40, GraphicsUnit.Pixel)) using (Bitmap b = new Bitmap(56, 56, PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(b))
                        using (Font large = new Font(f, 200, GraphicsUnit.Pixel)) using (Bitmap b2 = new Bitmap(260, 260, PixelFormat.Format32bppPArgb)) using (Graphics g2 = Graphics.FromImage(b2))
                        {
                            g.TextRenderingHint = g2.TextRenderingHint = TextRenderingHint.AntiAlias; float best = 0; int found = 0;
                            if (Settings.StartGlyph > 0 && Panes(g2, b2, large, Settings.StartGlyph) > 0) found = Settings.StartGlyph;
                            for (int c = 0xE000; found == 0 && c < 0xF900; c++) { if (!Solid(g, b, small, c)) continue; float k = Panes(g2, b2, large, c); if (k > 0) near += " " + c.ToString("X") + ":" + k.ToString("0.00", CultureInfo.InvariantCulture); if (k > best) { best = k; Code = c; } }
                            if (found > 0) Code = found; if (Code > 0) { Font = f; break; }
                        }
                    }
                    if (Font != "" && Settings.StartGlyph != Code) { Settings.StartGlyph = Code; Settings.Save(); }
                    if (Font == "") FromIcons(); if (Pic == null) Program.Note(Font == "" ? "start sign: not found" + near : "start sign: " + Font + " " + Code.ToString("X"));
                }
                catch (ArgumentException) { } catch (Exception e) { Program.Log(e); }
                done();
            });
            t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }
        static string near = ""; public static volatile Bitmap Pic;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint PrivateExtractIcons(string file, int index, int w, int h, IntPtr[] icons, uint[] ids, uint count, uint flags);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        static byte[] Shape(string file, int index, int size, out Rectangle box, out Bitmap pic)
        {
            box = Rectangle.Empty; pic = null; IntPtr[] h = new IntPtr[1]; uint n = PrivateExtractIcons(file, index, size, size, h, new uint[1], 1, 0); if (n == 0 || n == 0xFFFFFFFF || h[0] == IntPtr.Zero) return null;
            try { pic = Cut(h[0], size); } finally { DestroyIcon(h[0]); }
            return Read(pic, out box);
        }
        // Drawn on black and on white: where both look the same it is solid, where they differ it is see-through
        static Bitmap Cut(IntPtr icon, int size)
        {
            byte[][] q = new byte[2][]; int stride = 0;
            for (int k = 0; k < 2; k++)
                using (Bitmap b = new Bitmap(size, size, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(b)) { g.Clear(k == 0 ? Color.Black : Color.White); IntPtr dc = g.GetHdc(); try { DrawIconEx(dc, 0, 0, icon, size, size, 0, IntPtr.Zero, 3); } finally { g.ReleaseHdc(dc); } }
                    BitmapData d = b.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb); stride = d.Stride; q[k] = new byte[stride * size]; Marshal.Copy(d.Scan0, q[k], 0, q[k].Length); b.UnlockBits(d);
                }
            Bitmap r = new Bitmap(size, size, PixelFormat.Format32bppPArgb); BitmapData o = r.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); byte[] w = new byte[o.Stride * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) { int i = y * stride + x * 3, n = y * o.Stride + x * 4; byte a = (byte)Math.Max(0, Math.Min(255, 255 - (q[1][i + 1] - q[0][i + 1]))); w[n] = w[n + 1] = w[n + 2] = w[n + 3] = a; }
            Marshal.Copy(w, 0, o.Scan0, w.Length); r.UnlockBits(o); return r;
        }
        [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, uint step, IntPtr brush, uint flags);
        // Not in the font: look through the pictures inside Windows' own files, once
        static void FromIcons()
        {
            string sys = Environment.SystemDirectory, win = Path.GetDirectoryName(sys); string[] files = { sys + "\\winver.exe", sys + "\\imageres.dll", sys + "\\shell32.dll", win + "\\explorer.exe", sys + "\\twinui.pcshell.dll", sys + "\\twinui.dll" };
            string[] kept = Settings.StartIcon.Split('|'); if (kept.Length == 2) { Rectangle o; Bitmap b; int k; if (int.TryParse(kept[1], out k) && Shape(kept[0], k, 256, out o, out b) != null) { Pic = White(b, o); b.Dispose(); return; } }
            foreach (string f in files)
            {
                if (!File.Exists(f)) continue; uint all = PrivateExtractIcons(f, 0, 0, 0, null, null, 0, 0); if (all == 0xFFFFFFFF) continue;
                for (int i = 0; i < all && i < 700; i++)
                {
                    Rectangle o; Bitmap b; byte[] q = Shape(f, i, 48, out o, out b); if (q == null) continue; b.Dispose();
                    if (o.Width < 20 || Math.Abs(o.Width - o.Height) > 6) continue; long sum = 0; for (int y = o.Top; y < o.Bottom; y++) for (int x = o.Left; x < o.Right; x++) sum += q[y * 48 + x]; if (sum < o.Width * o.Height * 255L * 0.66) continue;
                    q = Shape(f, i, 256, out o, out b); if (q == null) continue;
                    if (Four(q, 256, o) > 0) { Pic = White(b, o); b.Dispose(); Settings.StartIcon = f + "|" + i; Settings.Save(); Program.Note("start sign: " + Path.GetFileName(f) + " " + i); return; }
                    b.Dispose();
                }
            }
        }
        // The same shape in white, cut to its edges
        static Bitmap White(Bitmap b, Rectangle o)
        {
            if (o.Width < 8 || o.Height < 8) return null; Bitmap r = new Bitmap(o.Width, o.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(r)) g.DrawImage(b, new Rectangle(0, 0, o.Width, o.Height), o.X, o.Y, o.Width, o.Height, GraphicsUnit.Pixel);
            return r;
        }
        static byte[] Paint(Graphics g, Bitmap b, Font f, int code, out Rectangle box)
        {
            int size = b.Width; g.Clear(Color.Transparent); g.DrawString(((char)code).ToString(), f, Brushes.White, size / 10f, size / 10f, StringFormat.GenericTypographic); return Read(b, out box);
        }
        static byte[] Read(Bitmap b, out Rectangle box)
        {
            int size = b.Width; BitmapData d = b.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb); byte[] q = new byte[d.Stride * size], r = new byte[size * size]; Marshal.Copy(d.Scan0, q, 0, q.Length); b.UnlockBits(d);
            int le = size, ri = -1, to = size, bo = -1; for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) { byte v = r[y * size + x] = q[y * d.Stride + x * 4 + 3]; if (v > 110) { if (x < le) le = x; if (x > ri) ri = x; if (y < to) to = y; if (y > bo) bo = y; } }
            box = new Rectangle(le, to, Math.Max(0, ri - le + 1), Math.Max(0, bo - to + 1)); return r;
        }
        // A quick look: nearly square and mostly filled
        static bool Solid(Graphics g, Bitmap b, Font f, int code)
        {
            Rectangle o; byte[] q = Paint(g, b, f, code, out o); if (o.Width < 22 || o.Height < 22 || Math.Abs(o.Width - o.Height) > 4) return false;
            long sum = 0; for (int y = o.Top; y < o.Bottom; y++) for (int x = o.Left; x < o.Right; x++) sum += q[y * b.Width + x]; return sum > o.Width * o.Height * 255L * 0.70;
        }
        // A close look: a thin empty cross right through the middle, and four filled panes. 0 if it is something else.
        static float Panes(Graphics g, Bitmap b, Font f, int code)
        {
            Rectangle o; byte[] q = Paint(g, b, f, code, out o); return Four(q, b.Width, o);
        }
        static float Four(byte[] q, int n, Rectangle o)
        {
            int w = o.Width, h = o.Height; if (w < 100 || h < 100 || Math.Abs(w - h) > w * 0.1f) return 0;
            int gx = 0, gy = 0, x0 = 0, y0 = 0;
            for (int x = o.Left + w * 2 / 5; x < o.Right - w * 2 / 5; x++) { bool clear = true; for (int y = o.Top; y < o.Bottom && clear; y++) clear = q[y * n + x] < 110; if (clear) { if (gx == 0) x0 = x; gx++; } }
            for (int y = o.Top + h * 2 / 5; y < o.Bottom - h * 2 / 5; y++) { bool clear = true; for (int x = o.Left; x < o.Right && clear; x++) clear = q[y * n + x] < 110; if (clear) { if (gy == 0) y0 = y; gy++; } }
            if (gx == 0 || gy == 0 || gx > w * 0.1f || gy > h * 0.1f) return 0;
            float worst = 1;
            for (int k = 0; k < 4; k++)
            {
                int xa = k % 2 == 0 ? o.Left : x0 + gx, xb = k % 2 == 0 ? x0 : o.Right, ya = k < 2 ? o.Top : y0 + gy, yb = k < 2 ? y0 : o.Bottom, on = 0; for (int y = ya; y < yb; y++) for (int x = xa; x < xb; x++) if (q[y * n + x] >= 110) on++;
                worst = Math.Min(worst, on / (float)Math.Max(1, (xb - xa) * (yb - ya)));
            }
            return worst > 0.74f ? worst : 0;
        }
    }

    // ---------------------------------------------------------------- The colours of Windows' own Start menu. Windows draws it; these are the settings it reads.
    static class StartLook
    {
        public static readonly string[] Names = { "Windows' own", "Glass AMOLED", "Solid black", "My accent" };
        const string P = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", A = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", D = @"Control Panel\Desktop";
        static readonly string[,] Used = { { P, "SystemUsesLightTheme" }, { P, "EnableTransparency" }, { P, "ColorPrevalence" }, { A, "AccentPalette" }, { A, "StartColorMenu" }, { A, "AccentColorMenu" }, { D, "AutoColorization" } };

        static object Get(int i) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Used[i, 0])) return k == null ? null : k.GetValue(Used[i, 1]); }
        static void Set(int i, object v)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Used[i, 0]))
                if (v == null) k.DeleteValue(Used[i, 1], false); else k.SetValue(Used[i, 1], v, v is byte[] ? RegistryValueKind.Binary : RegistryValueKind.DWord);
        }

        // Remembers what was there the first time, so "Windows' own" brings back exactly that.
        static void Keep()
        {
            if (Settings.StartBefore != "") return;
            string[] s = new string[Used.GetLength(0)];
            for (int i = 0; i < s.Length; i++) { object v = Get(i); byte[] b = v as byte[]; s[i] = b != null ? "b" + Convert.ToBase64String(b) : v is int ? "n" + ((int)v).ToString(CultureInfo.InvariantCulture) : "-"; }
            Settings.StartBefore = string.Join(";", s); Settings.Save();
        }
        public static void Undo()
        {
            if (Settings.StartBefore == "") return; string[] s = Settings.StartBefore.Split(';');
            for (int i = 0; i < s.Length && i < Used.GetLength(0); i++) Set(i, s[i].StartsWith("b") ? (object)Convert.FromBase64String(s[i].Substring(1)) : s[i].StartsWith("n") ? (object)int.Parse(s[i].Substring(1), CultureInfo.InvariantCulture) : null);
            Settings.StartBefore = ""; Settings.Save();
        }

        public static void Apply(int look)
        {
            Settings.StartColour = look;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (look == 0) { if (Settings.StartBefore == "") return; Undo(); }
                    else
                    {
                        Keep(); Color a = Theme.Current.Accent; byte[] p = new byte[32];
                        // Eight shades from light to dark. Switches and links use the light ones; Start, the taskbar and the panels use the dark ones.
                        Color[] c = { Theme.Mix(a, Color.White, 0.55f), Theme.Mix(a, Color.White, 0.35f), Theme.Mix(a, Color.White, 0.18f), a, Dark(a, look, 0.42f), Dark(a, look, 0.30f), Dark(a, look, 0.18f), a };
                        for (int i = 0; i < 8; i++) { p[i * 4] = c[i].R; p[i * 4 + 1] = c[i].G; p[i * 4 + 2] = c[i].B; }
                        Set(6, 0); Set(3, p); Set(4, Abgr(c[4])); Set(5, Abgr(a)); Set(0, 0); Set(1, look == 2 ? 0 : 1); Set(2, 1);
                    }
                    IntPtr r; Native.SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 300, out r);
                    foreach (Process q in Process.GetProcessesByName("StartMenuExperienceHost")) using (q) try { q.Kill(); } catch { }     // Windows starts it again by itself, with the new colours
                    Program.Note("start menu look " + look);
                }
                catch (Exception e) { Program.Log(e); }
            });
        }
        static Color Dark(Color a, int look, float k) { return look == 3 ? Theme.Mix(Color.Black, a, k) : Color.Black; }
        static int Abgr(Color c) { return unchecked((int)0xFF000000) | c.B << 16 | c.G << 8 | c.R; }
    }

    // ---------------------------------------------------------------- Notifications: the bell in the dock and its panel
    class Notice { public uint Id; public string App = "", Target = "", Title = "", Text = ""; public DateTime When; public RectangleF Rect, Cross; }

    static class Notices
    {
        const string Ui = "Windows.UI.Notifications.";
        public static volatile List<Notice> All = new List<Notice>();
        public static volatile int Access = -1;                // -1 not known yet, 0 not asked or closed, 1 allowed, 2 refused, 3 not possible here
        static object listener; static Type tL, tU, tA; static int busy, at; static bool asked, noted; static int bad;

        static Type Find(string name)
        {
            string ns = name.Substring(0, name.LastIndexOf('.'));
            try { return NowPlaying.Rt(name, ns); } catch { return NowPlaying.Rt(name, "Windows.UI"); }
        }
        public static volatile int Arrived;                    // when the last new one came; 0 = none yet
        static long newest = -1;
        static List<Notice> Fresh(List<Notice> l)
        {
            long top = 0; foreach (Notice n in l) top = Math.Max(top, n.When.Ticks);
            if (newest >= 0 && top > newest) foreach (Notice n in l) if (n.When.Ticks > newest) { int rule = NoteApps.Rule(n.Target, n.App); if (rule == 2) continue; Arrived = Environment.TickCount | 1; Banner.Add(n, rule); }
            NoteApps.Saw(l);
            newest = Math.Max(newest, top); return l;
        }
        public static int Unread { get { long seen; long.TryParse(Settings.BellSeen, out seen); int n = 0; foreach (Notice x in All) if (x.When.Ticks > seen) n++; return n; } }
        public static void Seen() { Settings.BellSeen = DateTime.Now.Ticks.ToString(); Settings.Save(); }

        // From the main thread, about once a second. Asking for permission has to start here; everything slow runs elsewhere.
        public static void Tick(bool now)
        {
            if (!Settings.BellButton && !Settings.NeonState && !Settings.NoteTop || Access == 3 || !now && Environment.TickCount - at < 2500 || Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            at = Environment.TickCount; object ask = null;
            try
            {
                if (tL == null) { tL = Find(Ui + "Management.UserNotificationListener"); tU = Find(Ui + "UserNotification"); tA = Find(Ui + "Management.UserNotificationListenerAccessStatus"); }
                if (!asked) { asked = true; try { ask = tL.GetMethod("RequestAccessAsync").Invoke(tL.GetProperty("Current").GetValue(null, null), null); } catch (Exception e) { Program.Note("notifications, asking: " + (e.InnerException ?? e).Message); } }
            }
            catch (Exception e) { Access = 3; busy = 0; Program.Log(e); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (ask != null) try { NowPlaying.Wait(ask, tA); } catch (Exception e) { Program.Note("notifications, asking: " + (e.InnerException ?? e).Message); }
                    if (listener == null) listener = tL.GetProperty("Current").GetValue(null, null);     // it only works on the kind of thread it was made on
                    Access = Convert.ToInt32(tL.GetMethod("GetAccessStatus").Invoke(listener, null));
                    if (!noted) { noted = true; Program.Note("notifications: access " + Access); }
                    if (Access == 1) All = Fresh(Read()); else All = new List<Notice>();
                }
                catch (Exception e) { listener = null; if (++bad >= 3) { Access = 3; All = new List<Notice>(); } if (bad < 4) Program.Log(e); }
                finally { busy = 0; }
            });
        }

        static List<Notice> Read()
        {
            List<Notice> r = new List<Notice>(); MethodInfo get = tL.GetMethod("GetNotificationsAsync"); Type tN = Find(Ui + "Notification"), tV = Find(Ui + "NotificationVisual"), tB = Find(Ui + "NotificationBinding"), tT = Find(Ui + "AdaptiveNotificationText"), tI = NowPlaying.Rt("Windows.ApplicationModel.AppInfo", "Windows.ApplicationModel"), tD = NowPlaying.Rt("Windows.ApplicationModel.AppDisplayInfo", "Windows.ApplicationModel");
            object list = NowPlaying.Wait(get.Invoke(listener, new object[] { Enum.ToObject(get.GetParameters()[0].ParameterType, 1) }), typeof(IReadOnlyList<>).MakeGenericType(tU));
            foreach (object o in (System.Collections.IEnumerable)list)
                try
                {
                    Notice n = new Notice(); n.Id = Convert.ToUInt32(tU.GetProperty("Id").GetValue(o, null)); n.When = ((DateTimeOffset)tU.GetProperty("CreationTime").GetValue(o, null)).LocalDateTime;
                    try { object i = tU.GetProperty("AppInfo").GetValue(o, null); n.Target = tI.GetProperty("AppUserModelId").GetValue(i, null) as string ?? ""; n.App = tD.GetProperty("DisplayName").GetValue(tI.GetProperty("DisplayInfo").GetValue(i, null), null) as string ?? ""; } catch { }
                    object b = tV.GetMethod("GetBinding").Invoke(tN.GetProperty("Visual").GetValue(tU.GetProperty("Notification").GetValue(o, null), null), new object[] { "ToastGeneric" });
                    if (b != null) foreach (object t in (System.Collections.IEnumerable)tB.GetMethod("GetTextElements").Invoke(b, null)) { string s = (tT.GetProperty("Text").GetValue(t, null) as string ?? "").Trim(); if (s == "") continue; if (n.Title == "") n.Title = s; else n.Text += (n.Text == "" ? "" : "\n") + s; }
                    if (n.App == "") n.App = "Windows"; if (n.Title == "") n.Title = "New notification"; r.Add(n);
                }
                catch { }
            r.Sort(delegate(Notice a, Notice c) { return c.When.CompareTo(a.When); }); return r;
        }

        public static void Remove(Notice n) { List<Notice> l = new List<Notice>(All); l.Remove(n); All = l; ThreadPool.QueueUserWorkItem(delegate { try { tL.GetMethod("RemoveNotification").Invoke(listener, new object[] { n.Id }); } catch (Exception e) { Program.Log(e); } }); }
        public static void Clear() { List<Notice> l = All; All = new List<Notice>(); ThreadPool.QueueUserWorkItem(delegate { MethodInfo m = tL.GetMethod("RemoveNotification"); foreach (Notice n in l) try { m.Invoke(listener, new object[] { n.Id }); } catch { } }); }

        // Windows' own panel: Win + N on Windows 11, Win + A before that.
        public static void Windows2()
        {
            int build = 0; try { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) int.TryParse(k.GetValue("CurrentBuildNumber") as string, out build); } catch { }
            Native.TapWith(0x5B, build >= 22000 ? (byte)0x4E : (byte)0x41);
        }
        public static string Ago(DateTime t)
        {
            TimeSpan d = DateTime.Now - t; if (d.TotalMinutes < 1) return "now"; if (d.TotalMinutes < 60) return (int)d.TotalMinutes + "m"; if (t.Date == DateTime.Today) return (int)d.TotalHours + "h"; return t.Date == DateTime.Today.AddDays(-1) ? "Yesterday" : t.ToString("d MMM");
        }
    }

    // The glass panel that opens from a dock button.
    abstract class DockPanel : Form
    {
        static DockPanel open; static int closedAt; static Type closedType; public static bool Up { get { return open != null; } }
        protected readonly float D; Bitmap back; protected float Scroll2, Most; protected Point Mouse2 = new Point(-1, -1); protected RectangleF ListBox2; bool closing;
        readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(); readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();

        public static void Toggle(Type t, Func<DockPanel> make)
        {
            if (open != null) { bool same = open.GetType() == t; open.Shut(); if (same) return; }
            else if (closedType == t && Environment.TickCount - closedAt < 250) return;         // the same click that closed it
            DockPanel p = make(); open = p; p.Show(); Native.SetForegroundWindow(p.Handle); p.Activate();
        }
        public static void ShutAll() { if (open != null) open.Shut(); }
        protected int P(float v) { return (int)Math.Round(v * D); }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; return p; } }
        protected abstract void Paint2(Graphics g); protected abstract void Click2(Point p); protected virtual void Beat2() { } protected int Pace = 200;

        protected DockPanel(Rectangle bell, string title, float tall)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) D = g.DpiX / 96f;
            Text = title; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; KeyPreview = true; StartPosition = FormStartPosition.Manual; DoubleBuffered = true; BackColor = Color.Black; Opacity = 0;
            Rectangle s = Screen.PrimaryScreen.Bounds, f = DockWindow.WithoutDock(s); int w = P(380), g2 = P(10), h = Math.Min(f.Height - P(24), P(tall));
            int x = Settings.Edge == 1 ? f.X + g2 : Settings.Edge == 2 ? f.Right - w - g2 : Math.Max(s.X + g2, Math.Min(s.Right - w - g2, bell.X + bell.Width / 2 - w / 2)), y = Settings.Edge == 3 ? f.Y + g2 : Settings.Edge == 0 ? f.Bottom - h - g2 : Math.Max(s.Y + g2, Math.Min(s.Bottom - h - g2, bell.Y + bell.Height / 2 - h / 2));
            Bounds = new Rectangle(x, y, w, h);
            using (GraphicsPath p = GlassWindow.Round(new RectangleF(0, 0, w, h), P(22))) Region = new Region(p);
            back = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(back))
            {
                g.Clear(Color.FromArgb(18, 21, 34)); g.InterpolationMode = InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.Half;
                if (Settings.Black > 0) g.Clear(Color.Black);
                else using (Bitmap b = Wallpaper.Frosted(Bounds, P(Settings.Blur))) if (b != null) g.DrawImage(b, new Rectangle(0, 0, b.Width * Wallpaper.Shrink, b.Height * Wallpaper.Shrink));
                if (Settings.Black == 0) using (SolidBrush b = new SolidBrush(Color.FromArgb(158, 8, 10, 18))) g.FillRectangle(b, 0, 0, w, h);
            }
            tick.Interval = 15; tick.Tick += delegate { Beat(); }; tick.Start();
        }
        void Beat()
        {
            if (closing) { Opacity = Math.Max(0, Opacity - 0.2); if (Opacity <= 0) { tick.Stop(); Close(); } return; }
            if (Opacity < 1) { Opacity = Math.Min(1, Opacity + 0.14); return; }
            if (tick.Interval != Pace) tick.Interval = Pace; Beat2();
        }
        protected void Shut() { if (closing) return; closing = true; if (open == this) { open = null; closedAt = Environment.TickCount; closedType = GetType(); } tick.Interval = 15; }
        protected override void OnDeactivate(EventArgs e) { Shut(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { base.OnFormClosed(e); if (open == this) open = null; foreach (Bitmap b in icons.Values) b.Dispose(); icons.Clear(); if (back != null) { back.Dispose(); back = null; } tick.Dispose(); App.Tidy(); }

        // Call from any thread; pictures arrive one by one.
        protected void Pictures(List<string> want, int size)
        {
            if (want.Count == 0) return;
            Thread t = new Thread(delegate()
            {
                foreach (string s in want)
                {
                    string k = s; if (k == "" || icons.ContainsKey(k)) continue; Bitmap b = null; try { b = Shell.GetIcon(k.IndexOf(":\\") == 1 ? k : @"shell:AppsFolder\" + k, size); } catch { } if (b == null) continue;
                    try { BeginInvoke(new Action(delegate { if (IsDisposed || back == null || icons.ContainsKey(k)) { b.Dispose(); return; } icons[k] = b; Invalidate(); })); } catch (InvalidOperationException) { b.Dispose(); return; }
                }
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        protected void Picture(Graphics g, string key, string name, RectangleF ic)
        {
            Bitmap pic; if (icons.TryGetValue(key, out pic)) { g.DrawImage(pic, ic); return; }
            using (GraphicsPath p = GlassWindow.Round(ic, P(9))) using (LinearGradientBrush b = new LinearGradientBrush(ic, Theme.Current.Accent, Theme.Second(Theme.Current.Accent), 50f)) g.FillPath(b, p);
            Str(g, name.Length > 0 ? name.Substring(0, 1).ToUpper() : "?", ic, 16, FontStyle.Bold, Color.White, StringAlignment.Center);
        }
        protected void Str(Graphics g, string s, RectangleF r, float px, FontStyle st, Color c, StringAlignment al, bool two = false)
        {
            using (Font f = new Font("Segoe UI", px * D, st, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat(two ? StringFormatFlags.LineLimit : StringFormatFlags.NoWrap))
            { sf.Alignment = al; sf.LineAlignment = two ? StringAlignment.Near : StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; g.DrawString(s, f, b, r, sf); }
        }
        protected void Pill(Graphics g, RectangleF r, string t) { using (GraphicsPath p = GlassWindow.Round(r, r.Height / 2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(r.Contains(Mouse2) ? 72 : 32, 255, 255, 255))) g.FillPath(b, p); Str(g, t, r, 12.5f, FontStyle.Bold, Color.White, StringAlignment.Center); }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; if (back == null) return; g.DrawImageUnscaled(back, 0, 0); g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (GraphicsPath p = GlassWindow.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), P(22))) using (Pen n = new Pen(Color.FromArgb(70, 255, 255, 255), Math.Max(1, D))) g.DrawPath(n, p);
            Paint2(g);
            if (Most > 0) { float bh = ListBox2.Height * ListBox2.Height / (Most + ListBox2.Height); using (GraphicsPath p = GlassWindow.Round(new RectangleF(Width - P(10), ListBox2.Y + (ListBox2.Height - bh) * Scroll2 / Most, P(4), bh), P(2))) using (SolidBrush b = new SolidBrush(Color.FromArgb(100, 255, 255, 255))) g.FillPath(b, p); }
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (e.Location == Mouse2) return; Mouse2 = e.Location; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { Mouse2 = new Point(-1, -1); Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { Scroll2 = Math.Max(0, Math.Min(Most, Scroll2 - e.Delta * D * 0.6f)); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left && !closing) Click2(e.Location); }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if (k == Keys.Escape) { Shut(); return true; } return base.ProcessCmdKey(ref m, k); }
    }

    class NoticePanel : DockPanel
    {
        RectangleF clear, foot; List<Notice> show; int beats; long seen;
        public NoticePanel(Rectangle at) : base(at, "SKDock Notifications", 118 + Math.Max(1, Math.Min(5, Notices.All.Count)) * 86) { show = Notices.All; long.TryParse(Settings.BellSeen, out seen); Notices.Seen(); Pics(); }
        protected float Head;
        protected NoticePanel(Rectangle at, string title, float head) : base(at, title, head + 118 + Math.Max(1, Math.Min(3, Notices.All.Count)) * 86) { Head = P(head); show = Notices.All; long.TryParse(Settings.BellSeen, out seen); Notices.Seen(); Pics(); }
        void Pics() { List<string> l = new List<string>(); foreach (Notice n in show) if (n.Target != "" && !l.Contains(n.Target)) l.Add(n.Target); Pictures(l, P(34)); }
        protected override void Beat2()
        {
            if (++beats % 10 == 0) Notices.Tick(true);
            if (Notices.All != show) { show = Notices.All; Notices.Seen(); Pics(); Invalidate(); }
        }
        protected override void Paint2(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(186, 192, 208); float m = P(16), w = Width - m * 2, rh = P(86);
            Str(g, "Notifications", new RectangleF(m + P(4), Head + P(12), w, P(32)), 17, FontStyle.Bold, Color.White, StringAlignment.Near);
            clear = show.Count == 0 ? RectangleF.Empty : new RectangleF(Width - m - P(84), Head + P(14), P(84), P(28)); if (show.Count > 0) Pill(g, clear, "Clear all");
            foot = new RectangleF(m, Height - P(46), w, P(34)); Pill(g, foot, "Open Windows notifications");
            ListBox2 = new RectangleF(m, Head + P(54), w, foot.Y - P(8) - P(54) - Head); Most = Math.Max(0, show.Count * rh - ListBox2.Height); Scroll2 = Math.Max(0, Math.Min(Most, Scroll2));
            if (show.Count == 0) { Str(g, "Nothing new", ListBox2, 15, FontStyle.Regular, dim, StringAlignment.Center); return; }
            Region old = g.Clip; g.SetClip(ListBox2, CombineMode.Intersect);
            for (int i = 0; i < show.Count; i++)
            {
                Notice n = show[i]; RectangleF r = new RectangleF(m, ListBox2.Y + i * rh - Scroll2, w, rh - P(6)); n.Rect = RectangleF.Intersect(r, ListBox2); n.Cross = RectangleF.Empty; if (r.Bottom < ListBox2.Y || r.Y > ListBox2.Bottom) { n.Rect = RectangleF.Empty; continue; }
                bool hot = n.Rect.Contains(Mouse2), fresh = n.When.Ticks > seen;
                using (GraphicsPath p = GlassWindow.Round(r, P(14))) using (SolidBrush b = new SolidBrush(Color.FromArgb(hot ? 48 : 24, 255, 255, 255))) g.FillPath(b, p);
                RectangleF ic = new RectangleF(r.X + P(11), r.Y + P(12), P(34), P(34)); Picture(g, n.Target, n.App, ic);
                if (fresh) using (SolidBrush b = new SolidBrush(acc)) g.FillEllipse(b, ic.Right - P(6), ic.Y - P(3), P(9), P(9));
                float tx = ic.Right + P(11), tw = r.Right - tx - P(10);
                Str(g, n.App, new RectangleF(tx, r.Y + P(6), tw - P(66), P(17)), 11, FontStyle.Regular, dim, StringAlignment.Near);
                if (hot)
                {
                    n.Cross = new RectangleF(r.Right - P(30), r.Y + P(4), P(24), P(22)); float cx = n.Cross.X + P(12), cy = n.Cross.Y + P(11), k = P(4);
                    if (n.Cross.Contains(Mouse2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 255, 255, 255))) g.FillEllipse(b, cx - P(11), cy - P(11), P(22), P(22));
                    using (Pen p = new Pen(Color.White, 1.8f * D)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, cx - k, cy - k, cx + k, cy + k); g.DrawLine(p, cx - k, cy + k, cx + k, cy - k); }
                }
                else Str(g, Notices.Ago(n.When), new RectangleF(r.Right - P(80), r.Y + P(6), P(70), P(17)), 11, FontStyle.Regular, dim, StringAlignment.Far);
                Str(g, n.Title, new RectangleF(tx, r.Y + P(22), tw, P(20)), 13.5f, FontStyle.Bold, Color.White, StringAlignment.Near);
                Str(g, n.Text, new RectangleF(tx, r.Y + P(42), tw, P(35)), 12, FontStyle.Regular, Color.FromArgb(222, 226, 236), StringAlignment.Near, true);
            }
            g.Clip = old; old.Dispose();
        }
        protected override void Click2(Point at)
        {
            if (clear.Contains(at)) { Notices.Clear(); show = Notices.All; Invalidate(); return; }
            if (foot.Contains(at)) { Shut(); App.Me.Later(new Action(Notices.Windows2)); return; }
            foreach (Notice n in show)
            {
                if (n.Cross.Contains(at)) { Notices.Remove(n); show = Notices.All; Invalidate(); return; }
                if (n.Rect.Contains(at)) { Notices.Remove(n); Shut(); if (n.Target != "") Shell.OpenSoon(@"shell:AppsFolder\" + n.Target, n.App); return; }
            }
        }
    }

    // The clock opens this: a month to leaf through, with the notifications under it.
    class CalendarPanel : NoticePanel
    {
        int off; RectangleF back3, next3, today3;
        public CalendarPanel(Rectangle at) : base(at, "SKDock Calendar", 322) { }
        void Arrow(Graphics g, RectangleF r, int dir)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(r.Contains(Mouse2) ? 72 : 30, 255, 255, 255))) g.FillEllipse(b, r); float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, k = P(4);
            using (Pen p = new Pen(Color.White, 1.9f * D)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, new PointF[] { new PointF(cx - dir * k * 0.55f, cy - k), new PointF(cx + dir * k * 0.55f, cy), new PointF(cx - dir * k * 0.55f, cy + k) }); }
        }
        protected override void Paint2(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(186, 192, 208); DateTime now = DateTime.Now, first = new DateTime(now.Year, now.Month, 1).AddMonths(off); float m = P(16), w = Width - m * 2;
            Str(g, now.ToString(Settings.Hours24 ? "HH:mm" : "h:mm tt"), new RectangleF(m + P(4), P(10), w * 0.5f, P(34)), 24, FontStyle.Bold, Color.White, StringAlignment.Near); Str(g, now.ToString("dddd, d MMMM"), new RectangleF(m + w * 0.4f, P(12), w * 0.6f - P(4), P(32)), 13, FontStyle.Regular, dim, StringAlignment.Far);
            next3 = new RectangleF(Width - m - P(30), P(52), P(28), P(28)); back3 = new RectangleF(next3.X - P(34), next3.Y, P(28), P(28)); Arrow(g, next3, 1); Arrow(g, back3, -1); today3 = off == 0 ? RectangleF.Empty : new RectangleF(back3.X - P(72), next3.Y, P(64), P(28)); if (off != 0) Pill(g, today3, "Today");
            Str(g, first.ToString("MMMM yyyy"), new RectangleF(m + P(4), P(50), w * 0.55f, P(32)), 16, FontStyle.Bold, Color.White, StringAlignment.Near); int lead = ((int)first.DayOfWeek + 6) % 7; float cw = w / 7, y = P(88), rh = P(34);
            for (int i = 0; i < 7; i++) Str(g, "MTWTFSS".Substring(i, 1), new RectangleF(m + i * cw, y, cw, P(20)), 11.5f, FontStyle.Bold, dim, StringAlignment.Center); y += P(22); float round = P(30);
            for (int i = 0; i < 42; i++)
            {
                DateTime d = first.AddDays(i - lead); RectangleF c = new RectangleF(m + i % 7 * cw, y + i / 7 * rh, cw, rh); bool mine = d.Month == first.Month, me = d.Date == now.Date; RectangleF o = new RectangleF(c.X + (cw - round) / 2, c.Y + (rh - round) / 2, round, round);
                if (me) using (SolidBrush b = new SolidBrush(acc)) g.FillEllipse(b, o); else if (mine && c.Contains(Mouse2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillEllipse(b, o);
                Str(g, d.Day.ToString(), c, 13, me ? FontStyle.Bold : FontStyle.Regular, me ? (acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White) : mine ? Color.White : Color.FromArgb(70, 255, 255, 255), StringAlignment.Center);
            }
            using (Pen p = new Pen(Color.FromArgb(34, 255, 255, 255), Math.Max(1, D))) g.DrawLine(p, m, Head + P(4), m + w, Head + P(4)); base.Paint2(g);
        }
        protected override void OnMouseWheel(MouseEventArgs e) { if (e.Y < Head) { off += e.Delta > 0 ? -1 : 1; Invalidate(); } else base.OnMouseWheel(e); }
        protected override void Click2(Point p) { if (back3.Contains(p)) off--; else if (next3.Contains(p)) off++; else if (today3.Contains(p)) off = 0; else { base.Click2(p); return; } Invalidate(); }
    }

    // The music pill opens this: the song on a record. Lift the needle off to pause, put it back to play.
    class MusicPanel : DockPanel
    {
        readonly RectangleF[] keys = new RectangleF[3]; RectangleF bar, mix, like; float arm = 4; string told = ""; int toldAt; bool held, moved; Point from;
        public MusicPanel(Rectangle at) : base(at, "SKDock Music", 508) { Pace = 33; }
        Song Now2 { get { return NowPlaying.Current; } }
        PointF Pivot { get { return new PointF(P(318), P(62)); } }
        PointF Tip(float deg) { double a = deg * Math.PI / 180; return new PointF(Pivot.X - (float)Math.Sin(a) * P(154), Pivot.Y + (float)Math.Cos(a) * P(154)); }
        protected override void Beat2()
        {
            Song n = Now2; if (!held) { float to = n != null && n.Playing ? 32 + 12 * (n.Len > 0 ? (float)Math.Min(1, NowPlaying.Where(n) / n.Len) : 0) : 4; arm += (to - arm) * 0.22f; } Invalidate();
        }
        protected override void Paint2(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(190, 196, 212); Song n = Now2; float m = P(18), w = Width - m * 2;
            using (GraphicsPath p = new GraphicsPath()) { RectangleF gl = new RectangleF(P(-30), P(-20), P(370), P(370)); p.AddEllipse(gl); using (PathGradientBrush b = new PathGradientBrush(p)) { b.CenterColor = Color.FromArgb(70, acc); b.SurroundColors = new Color[] { Color.FromArgb(0, acc) }; g.FillPath(b, p); } }
            RectangleF disc = new RectangleF(P(32), P(36), P(226), P(226)); Record.Draw(g, n, disc, 1, acc);
            PointF a0 = Pivot, a1 = Tip(arm); float dx = (a1.X - a0.X) / P(154), dy = (a1.Y - a0.Y) / P(154);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillEllipse(b, a0.X - P(23), a0.Y - P(23), P(46), P(46)); using (SolidBrush b = new SolidBrush(Color.FromArgb(58, 62, 78))) g.FillEllipse(b, a0.X - P(15), a0.Y - P(15), P(30), P(30));
            using (Pen p = new Pen(Color.FromArgb(90, 0, 0, 0), P(6))) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, a0.X + P(3), a0.Y + P(4), a1.X + P(3), a1.Y + P(4)); }
            using (Pen p = new Pen(Color.FromArgb(222, 226, 238), P(4))) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, a0.X - dx * P(22), a0.Y - dy * P(22), a1.X, a1.Y); } using (Pen p = new Pen(Color.FromArgb(150, 156, 176), P(10))) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, a0.X - dx * P(22), a0.Y - dy * P(22), a0.X - dx * P(14), a0.Y - dy * P(14)); }
            using (Pen p = new Pen(held || Near(Mouse2) ? Theme.Mix(acc, Color.White, 0.35f) : acc, P(11))) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, a1.X - dx * P(14), a1.Y - dy * P(14), a1.X, a1.Y); } using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, a0.X - P(5), a0.Y - P(5), P(10), P(10));

            float y = P(276); Str(g, n == null ? "Nothing playing" : n.Title, new RectangleF(m, y, w, P(26)), 17, FontStyle.Bold, Color.White, StringAlignment.Center); Str(g, n == null ? "Play something and it lands on the record" : n.Artist + (n.Phone ? "  \u00B7  Phone" : ""), new RectangleF(m, y + P(25), w, P(20)), 12.5f, FontStyle.Regular, dim, StringAlignment.Center); y += P(54);
            bool words = n != null && !n.Phone && Lyrics.Has; for (int i = 0; i < 2; i++) { string t = words ? Lyrics.Line(i) : i == 0 && n != null && !n.Phone ? Lyrics.State : ""; if (words && i == 0 && t == "") t = "\u266A"; Str(g, t, new RectangleF(m, y + i * P(24), w, P(24)), i == 0 && words ? 14.5f : 12.5f, i == 0 && words ? FontStyle.Bold : FontStyle.Regular, i == 0 && words ? Theme.Mix(acc, Color.White, 0.45f) : Color.FromArgb(120, 255, 255, 255), StringAlignment.Center); }
            y += P(56); bar = RectangleF.Empty;
            if (n != null && n.Len > 0) { double at = NowPlaying.Where(n); bar = new RectangleF(m + P(40), y, w - P(80), P(18)); Record.Progress(g, bar, (float)(at / n.Len), n.Playing, acc, Color.FromArgb(56, 255, 255, 255), D); Str(g, Record.Clock(at), new RectangleF(m, y, P(36), P(18)), 11, FontStyle.Regular, dim, StringAlignment.Near); Str(g, Record.Clock(n.Len), new RectangleF(m + w - P(36), y, P(36), P(18)), 11, FontStyle.Regular, dim, StringAlignment.Far); }
            y = Height - P(70); float cx = Width / 2f; for (int i = 0; i < 3; i++)
            {
                float s2 = i == 1 ? P(52) : P(40); RectangleF k = keys[i] = new RectangleF(cx + (i - 1) * P(68) - s2 / 2, y + (P(52) - s2) / 2, s2, s2); bool hv = k.Contains(Mouse2); using (SolidBrush b = new SolidBrush(i == 1 ? (hv ? Theme.Mix(acc, Color.White, 0.75f) : Color.White) : Color.FromArgb(hv ? 72 : 28, 255, 255, 255))) g.FillEllipse(b, k); float q = s2 * 0.16f, kx = k.X + s2 / 2, ky = k.Y + s2 / 2;
                using (SolidBrush b = new SolidBrush(i == 1 ? Color.FromArgb(14, 16, 26) : Color.White))
                    if (i == 1 && n != null && n.Playing) { g.FillRectangle(b, kx - q, ky - q * 1.1f, q * 0.68f, q * 2.2f); g.FillRectangle(b, kx + q * 0.32f, ky - q * 1.1f, q * 0.68f, q * 2.2f); }
                    else { int dir = i == 0 ? -1 : 1; g.FillPolygon(b, new PointF[] { new PointF(kx - dir * q * 0.8f, ky - q * 1.15f), new PointF(kx + dir * q * 1.1f, ky), new PointF(kx - dir * q * 0.8f, ky + q * 1.15f) }); if (i != 1) g.FillRectangle(b, kx + (dir > 0 ? q * 1.05f : -q * 1.45f), ky - q * 1.1f, q * 0.4f, q * 2.2f); }
            }
            float s3 = P(36); mix = new RectangleF(cx - P(134) - s3 / 2, y + (P(52) - s3) / 2, s3, s3); like = new RectangleF(cx + P(134) - s3 / 2, mix.Y, s3, s3); bool has = Liked.Has(n), can = NowPlaying.CanShuffle, on = can && NowPlaying.Shuffle == 1;
            foreach (RectangleF k in new RectangleF[] { mix, like }) if (k.Contains(Mouse2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(50, 255, 255, 255))) g.FillEllipse(b, k);
            Liked.Cross(g, RectangleF.Inflate(mix, -P(9), -P(9)), on ? Theme.Mix(acc, Color.White, 0.25f) : Color.FromArgb(can ? 220 : 84, 255, 255, 255), on, D); Liked.Heart(g, RectangleF.Inflate(like, -P(9), -P(9)), has ? Liked.Red : Color.FromArgb(n == null ? 84 : 220, 255, 255, 255), has, D);
            if (toldAt != 0 && Environment.TickCount - toldAt < 2200) Str(g, told, new RectangleF(m, Height - P(20), w, P(16)), 11, FontStyle.Regular, dim, StringAlignment.Center);
        }
        bool Near(Point p) { PointF a = Pivot, b = Tip(arm); float vx = b.X - a.X, vy = b.Y - a.Y, t = Math.Max(0.3f, Math.Min(1.05f, ((p.X - a.X) * vx + (p.Y - a.Y) * vy) / (vx * vx + vy * vy))), ex = a.X + vx * t - p.X, ey = a.Y + vy * t - p.Y; return ex * ex + ey * ey < P(15) * P(15); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Now2 != null && Near(e.Location)) { held = true; moved = false; from = e.Location; } }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (!held) { Cursor = Near(e.Location) ? Cursors.Hand : Cursors.Default; return; }
            if (!moved && Math.Abs(e.X - from.X) + Math.Abs(e.Y - from.Y) < P(5)) return; moved = true; arm = Math.Max(0, Math.Min(46, (float)(Math.Atan2(Pivot.X - e.X, Math.Max(1, e.Y - Pivot.Y)) * 180 / Math.PI))); Invalidate();
        }
        protected override void Click2(Point p)
        {
            Song n = Now2; if (held) { held = false; if (n != null && (!moved || n.Playing != arm > 21)) NowPlaying.Command(1); return; }
            if (mix.Contains(p)) { told = NowPlaying.Mix(); toldAt = Environment.TickCount | 1; return; } if (like.Contains(p)) { told = Liked.Toggle(n); toldAt = Environment.TickCount | 1; return; }
            for (int i = 0; i < 3; i++) if (keys[i].Contains(p)) { NowPlaying.Command(i); return; } if (n != null && n.Len > 0 && RectangleF.Inflate(bar, P(4), P(6)).Contains(p)) NowPlaying.Seek(n.Len * Math.Max(0, Math.Min(1, (p.X - bar.X) / bar.Width)));
        }
    }


    // ---------------------------------------------------------------- Apps that keep running out of sight, like behind the little arrow in Windows' taskbar
    class Quiet { public string Name, Exe, Tip = ""; public long Bytes; public bool System; public List<int> Ids = new List<int>(); public RectangleF Rect, Cross; }
    static class Background2
    {
        public static List<Quiet> Find()
        {
            // every running program, grouped by its file
            Dictionary<string, Quiet> run = new Dictionary<string, Quiet>(StringComparer.OrdinalIgnoreCase); int me = Process.GetCurrentProcess().Id, session = Process.GetCurrentProcess().SessionId;
            foreach (Process p in Process.GetProcesses())
                using (p)
                    try
                    {
                        if (p.Id == me || p.Id < 5 || p.SessionId != session) continue;
                        string path = Shell.PathOf((uint)p.Id); if (string.IsNullOrEmpty(path)) continue;
                        Quiet q; if (!run.TryGetValue(path, out q)) { q = new Quiet(); q.Exe = path; run[path] = q; }
                        q.Ids.Add(p.Id); q.Bytes += p.WorkingSet64;
                    }
                    catch { }
            List<Quiet> r = new List<Quiet>(); bool known = false;
            // Windows 11 keeps a list of every program that ever put an icon beside the clock
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
                    if (k != null)
                        foreach (string n in k.GetSubKeyNames())
                            using (RegistryKey i = k.OpenSubKey(n))
                            {
                                string e = i.GetValue("ExecutablePath") as string; if (string.IsNullOrEmpty(e)) continue; known = true;
                                foreach (Quiet q in run.Values) if (Same(q.Exe, e) && !r.Contains(q)) { q.Tip = (i.GetValue("InitialTooltip") as string ?? "").Trim(); r.Add(q); }
                            }
            }
            catch (Exception e) { Program.Log(e); }
            if (!known)                                        // Windows 10: programs outside Windows' own folder that have no window
            {
                List<string> shown = new List<string>(); foreach (IntPtr h in Shell.AppWindows()) { uint id; Native.GetWindowThreadProcessId(h, out id); string p = Shell.PathOf(id); if (p != null) shown.Add(p.ToLower()); }
                foreach (Quiet q in run.Values) if (!Win(q.Exe) && !shown.Contains(q.Exe.ToLower()) && q.Exe.IndexOf("\\Common Files\\", StringComparison.OrdinalIgnoreCase) < 0) r.Add(q);
            }
            r.RemoveAll(delegate(Quiet q) { return q.Exe.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase) || q.Exe.EndsWith("\\SKDock.exe", StringComparison.OrdinalIgnoreCase); });
            foreach (Quiet q in r) { q.Name = Shell.NameOf(q.Exe); q.System = Win(q.Exe); int c = q.Tip.IndexOf('\n'); if (c > 0) q.Tip = q.Tip.Substring(0, c).Trim(); if (q.Tip == q.Name) q.Tip = ""; }
            r.Sort(delegate(Quiet a, Quiet b) { return b.Bytes.CompareTo(a.Bytes); });
            return r;
        }
        static bool Win(string p) { return p.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase); }
        // Windows writes some folders as {long codes}, and Store apps change folder with every update.
        static bool Same(string real, string noted)
        {
            if (string.Equals(real, noted, StringComparison.OrdinalIgnoreCase)) return true;
            if (noted.StartsWith("{")) { int i = noted.IndexOf('}'); return i > 0 && noted.Length > i + 4 && real.EndsWith(noted.Substring(i + 1), StringComparison.OrdinalIgnoreCase); }
            if (noted.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) < 0 || real.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) < 0) return false;
            return Pack(real) == Pack(noted);
        }
        static string Pack(string p) { int i = p.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) + 13, e = p.IndexOf('_', i); return ((e > 0 ? p.Substring(i, e - i) : "") + "|" + Path.GetFileName(p)).ToLower(); }

        // Brings its window up if it has one, or starts it again: programs that are already running then show their window.
        public static void Open(Quiet q)
        {
            foreach (IntPtr h in Shell.AppWindows()) { uint id; Native.GetWindowThreadProcessId(h, out id); if (q.Ids.Contains((int)id)) { Shell.Activate(h); return; } }
            string t = Shell.TargetOfProcess((uint)q.Ids[0]); Shell.OpenSoon(t ?? q.Exe, q.Name);
        }
        public static void End(Quiet q, Action<bool> done)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false;
                foreach (int id in q.Ids) try { using (Process p = Process.GetProcessById(id)) { if (!string.Equals(Shell.PathOf((uint)id), q.Exe, StringComparison.OrdinalIgnoreCase)) continue; p.Kill(); ok = true; } } catch (Exception e) { if (!(e is ArgumentException)) Program.Note("closing " + q.Name + ": " + e.Message); }
                Thread.Sleep(500); done(ok);
            });
        }
    }

    // Today, the next hours and the next days.
    class WeatherPanel : DockPanel
    {
        RectangleF city, web; Weather.Report had;
        public WeatherPanel(Rectangle at) : base(at, "SKDock Weather", 606) { }
        protected override void Beat2() { if (had != Weather.Now) Invalidate(); }
        void Box(Graphics g, RectangleF r, string big, string small)
        {
            using (GraphicsPath p = GlassWindow.Round(r, P(14))) using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 255, 255, 255))) g.FillPath(b, p);
            Str(g, big, new RectangleF(r.X, r.Y + P(6), r.Width, P(22)), 15, FontStyle.Bold, Color.White, StringAlignment.Center); Str(g, small, new RectangleF(r.X, r.Y + P(28), r.Width, P(16)), 11, FontStyle.Regular, Color.FromArgb(186, 192, 208), StringAlignment.Center);
        }
        protected override void Paint2(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(186, 192, 208), wet = Color.FromArgb(110, 186, 255); float m = P(16), w = Width - m * 2; Weather.Report r = had = Weather.Now;
            float half = (w - P(8)) / 2; city = new RectangleF(m, Height - P(46), half, P(34)); web = new RectangleF(m + half + P(8), Height - P(46), half, P(34)); Pill(g, city, "Change city");
            using (GraphicsPath p = GlassWindow.Round(web, web.Height / 2)) using (SolidBrush b = new SolidBrush(web.Contains(Mouse2) ? Theme.Mix(acc, Color.White, 0.2f) : acc)) g.FillPath(b, p); Str(g, "Full forecast", web, 12.5f, FontStyle.Bold, acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White, StringAlignment.Center);
            if (r == null) { Str(g, Weather.Problem == "" ? "Getting the weather..." : Weather.Problem, new RectangleF(m, P(20), w, Height - P(90)), 15, FontStyle.Regular, dim, StringAlignment.Center); return; }
            Weather.Icon(g, r.Code, r.Day, new RectangleF(m + P(2), P(16), P(74), P(74)));
            Str(g, r.Temp + "\u00B0", new RectangleF(m + P(84), P(12), P(110), P(56)), 42, FontStyle.Bold, Color.White, StringAlignment.Near); Str(g, Weather.Words(r.Code), new RectangleF(m + P(86), P(66), P(130), P(22)), 13.5f, FontStyle.Bold, Color.White, StringAlignment.Near);
            float rx = m + w * 0.52f, rw = w * 0.48f - P(4); Str(g, r.Place, new RectangleF(rx, P(18), rw, P(22)), 14.5f, FontStyle.Bold, Color.White, StringAlignment.Far); Str(g, "Feels like " + r.Feels + "\u00B0", new RectangleF(rx, P(42), rw, P(20)), 12, FontStyle.Regular, dim, StringAlignment.Far); Str(g, "High " + r.Hi + "\u00B0   Low " + r.Lo + "\u00B0", new RectangleF(rx, P(66), rw, P(22)), 12, FontStyle.Regular, dim, StringAlignment.Far);
            float y = P(102), bw = (w - P(16)) / 3; Box(g, new RectangleF(m, y, bw, P(50)), r.Rain < 0 ? "-" : r.Rain + "%", "Rain today"); Box(g, new RectangleF(m + bw + P(8), y, bw, P(50)), r.Damp < 0 ? "-" : r.Damp + "%", "Humidity"); Box(g, new RectangleF(m + (bw + P(8)) * 2, y, bw, P(50)), r.Wind < 0 ? "-" : r.Wind + " km/h", "Wind"); y += P(60);

            RectangleF hb = new RectangleF(m, y, w, P(108)); using (GraphicsPath p = GlassWindow.Round(hb, P(14))) using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 255, 255, 255))) g.FillPath(b, p);
            int n = Math.Min(7, r.Hours.Count); float cw = (w - P(12)) / Math.Max(1, n);
            for (int i = 0; i < n; i++)
            {
                Weather.Hour o = r.Hours[i]; float x = m + P(6) + i * cw; Str(g, o.Name, new RectangleF(x, y + P(8), cw, P(16)), 11, i == 0 ? FontStyle.Bold : FontStyle.Regular, i == 0 ? Color.White : dim, StringAlignment.Center); Weather.Icon(g, o.Code, o.Day, new RectangleF(x + (cw - P(26)) / 2, y + P(28), P(26), P(26)));
                Str(g, o.Temp + "\u00B0", new RectangleF(x, y + P(60), cw, P(20)), 13.5f, FontStyle.Bold, Color.White, StringAlignment.Center); if (o.Rain > 0) Str(g, o.Rain + "%", new RectangleF(x, y + P(82), cw, P(16)), 10.5f, FontStyle.Regular, wet, StringAlignment.Center);
            }
            y += P(118); int lo = 99, hi = -99; foreach (Weather.Daily d in r.Days) { lo = Math.Min(lo, d.Lo); hi = Math.Max(hi, d.Hi); } float end = Height - P(46) - (r.Up != "" ? P(34) : P(10)), rh = Math.Min(P(38), (end - y) / Math.Max(1, r.Days.Count));
            foreach (Weather.Daily d in r.Days)
            {
                Str(g, d.Name, new RectangleF(m + P(4), y, P(54), rh), 12.5f, d.Name == "Today" ? FontStyle.Bold : FontStyle.Regular, Color.White, StringAlignment.Near); Weather.Icon(g, d.Code, true, new RectangleF(m + P(58), y + (rh - P(24)) / 2, P(24), P(24))); if (d.Rain > 0) Str(g, d.Rain + "%", new RectangleF(m + P(86), y, P(40), rh), 11, FontStyle.Regular, wet, StringAlignment.Near);
                float bx = m + P(166), bl = w - P(166) - P(42), k = Math.Max(1, hi - lo); Str(g, d.Lo + "\u00B0", new RectangleF(m + P(122), y, P(38), rh), 12, FontStyle.Regular, dim, StringAlignment.Far); Str(g, d.Hi + "\u00B0", new RectangleF(m + w - P(40), y, P(38), rh), 12.5f, FontStyle.Bold, Color.White, StringAlignment.Far);
                RectangleF t = new RectangleF(bx, y + rh / 2 - P(2.5f), bl, P(5)), f = new RectangleF(bx + bl * (d.Lo - lo) / k, t.Y, Math.Max(P(8), bl * (d.Hi - d.Lo) / k), t.Height);
                using (GraphicsPath p = GlassWindow.Round(t, P(3))) using (SolidBrush b = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPath(b, p);
                using (GraphicsPath p = GlassWindow.Round(f, P(3))) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(t, 2, 2), Color.FromArgb(104, 190, 255), Color.FromArgb(255, 170, 74), 0f)) g.FillPath(b, p); y += rh;
            }
            if (r.Up != "") Str(g, "Sunrise " + r.Up + "    \u00B7    Sunset " + r.Down, new RectangleF(m, Height - P(76), w, P(22)), 12, FontStyle.Regular, dim, StringAlignment.Center);
        }
        protected override void Click2(Point p)
        {
            if (city.Contains(p)) { Shut(); App.Me.Later(new Action(Ask.City)); return; }
            if (web.Contains(p)) { string at = Weather.Now == null ? Settings.WeatherCity : Weather.Now.Place; string[] by = { "https://www.google.com/search?q=", "https://www.bing.com/search?q=", "https://duckduckgo.com/?q=" }; Shell.OpenSoon(by[Settings.SearchWith] + Uri.EscapeDataString("weather " + at)); Shut(); }
        }
    }

    // The last thirty days on GitHub, as a small calendar.
    class GitPanel : DockPanel
    {
        RectangleF site, name; readonly RectangleF[] cell = new RectangleF[30]; int over = -1; int[][] had;
        public GitPanel(Rectangle at) : base(at, "SKDock GitHub", 474) { }
        protected override void Beat2() { if (had != GitHub.Month) Invalidate(); }
        static string Many(int n) { return n == 0 ? "Nothing" : n == 1 ? "1 contribution" : n.ToString("N0", CultureInfo.InvariantCulture) + " contributions"; }
        void Box(Graphics g, RectangleF r, string big, string small)
        {
            using (GraphicsPath p = GlassWindow.Round(r, P(14))) using (SolidBrush b = new SolidBrush(Color.FromArgb(24, 255, 255, 255))) g.FillPath(b, p);
            Str(g, big, new RectangleF(r.X, r.Y + P(7), r.Width, P(24)), 18, FontStyle.Bold, Color.White, StringAlignment.Center); Str(g, small, new RectangleF(r.X, r.Y + P(31), r.Width, P(16)), 11, FontStyle.Regular, Color.FromArgb(186, 192, 208), StringAlignment.Center);
        }
        protected override void Paint2(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(186, 192, 208); float m = P(16), w = Width - m * 2; int[][] d = had = GitHub.Month; DateTime from = DateTime.Today.AddDays(-29);
            Str(g, Settings.GitName, new RectangleF(m + P(4), P(12), w * 0.62f, P(32)), 17, FontStyle.Bold, Color.White, StringAlignment.Near); Str(g, "Last 30 days", new RectangleF(m, P(12), w - P(4), P(32)), 12.5f, FontStyle.Regular, dim, StringAlignment.Far);
            float half = (w - P(8)) / 2; name = new RectangleF(m, Height - P(46), half, P(34)); site = new RectangleF(m + half + P(8), Height - P(46), half, P(34)); Pill(g, name, "Change username");
            using (GraphicsPath p = GlassWindow.Round(site, site.Height / 2)) using (SolidBrush b = new SolidBrush(site.Contains(Mouse2) ? Theme.Mix(acc, Color.White, 0.2f) : acc)) g.FillPath(b, p); Str(g, "Open GitHub", site, 12.5f, FontStyle.Bold, acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White, StringAlignment.Center);
            if (d == null) { Str(g, GitHub.Problem == "" ? "Loading..." : GitHub.Problem, new RectangleF(m, P(60), w, Height - P(130)), 15, FontStyle.Regular, dim, StringAlignment.Center); return; }
            int all = 0, best = 0, run = 0; for (int i = 0; i < 30; i++) { all += d[i][0]; if (d[i][0] > d[best][0]) best = i; }
            for (int i = d[29][0] > 0 ? 29 : 28; i >= 0 && d[i][0] > 0; i--) run++;      // today may still be empty
            float bw = (w - P(16)) / 3; Box(g, new RectangleF(m, P(52), bw, P(54)), all.ToString("N0", CultureInfo.InvariantCulture), "in 30 days"); Box(g, new RectangleF(m + bw + P(8), P(52), bw, P(54)), run + (run >= 29 ? "+" : ""), run == 1 ? "day in a row" : "days in a row"); Box(g, new RectangleF(m + (bw + P(8)) * 2, P(52), bw, P(54)), d[best][0].ToString("N0", CultureInfo.InvariantCulture), d[best][0] == 0 ? "best day" : "best, " + from.AddDays(best).ToString("d MMM"));
            int lead = ((int)from.DayOfWeek + 6) % 7, rows = (lead + 30 + 6) / 7; float gap = P(6), cw = (w - gap * 6) / 7, top = P(138), ch = Math.Min(P(38), (Height - P(46) - P(36) - top - gap * (rows - 1)) / rows);
            string[] wd = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }; for (int i = 0; i < 7; i++) Str(g, wd[i], new RectangleF(m + i * (cw + gap), P(114), cw, P(20)), 11, FontStyle.Regular, dim, StringAlignment.Center);
            for (int i = 0; i < 30; i++)
            {
                int k = lead + i, lv = Math.Max(0, Math.Min(4, d[i][1])); RectangleF q = cell[i] = new RectangleF(m + k % 7 * (cw + gap), top + k / 7 * (ch + gap), cw, ch); Color fill = lv == 0 ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(new int[] { 0, 84, 132, 190, 255 }[lv], acc);
                using (GraphicsPath p = GlassWindow.Round(q, P(10))) { using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p); if (i == over || i == 29) using (Pen n = new Pen(Color.FromArgb(i == over ? 255 : 120, 255, 255, 255), Math.Max(1, D * 1.3f))) g.DrawPath(n, p); }
                Str(g, from.AddDays(i).Day.ToString(), q, 12.5f, lv > 0 ? FontStyle.Bold : FontStyle.Regular, lv == 0 ? Color.FromArgb(150, 255, 255, 255) : lv >= 3 && acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White, StringAlignment.Center);
            }
            int s = over < 0 ? 29 : over; Str(g, Many(d[s][0]) + (s == 29 ? " today" : " on " + from.AddDays(s).ToString("dddd, d MMMM")), new RectangleF(m, Height - P(78), w, P(24)), 12.5f, FontStyle.Regular, dim, StringAlignment.Center);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); int o = -1; for (int i = 0; i < 30; i++) if (cell[i].Contains(e.Location)) o = i; if (o != over) { over = o; Invalidate(); }
        }
        protected override void Click2(Point p) { if (site.Contains(p)) { Shell.OpenSoon("https://github.com/" + Settings.GitName); Shut(); } else if (name.Contains(p)) { Shut(); App.Me.Later(new Action(Ask.GitHub2)); } }
    }

    class QuietPanel : DockPanel
    {
        List<Quiet> show; bool loading = true; Quiet sure; int sureAt; RectangleF foot; int beats;
        public QuietPanel(Rectangle at) : base(at, "SKDock Background apps", 5 * 58 + 112) { Load2(); }
        void Load2()
        {
            Thread t = new Thread(delegate()
            {
                List<Quiet> r = new List<Quiet>(); try { r = Background2.Find(); } catch (Exception e) { Program.Log(e); }
                try { BeginInvoke(new Action(delegate { show = r; loading = false; Invalidate(); })); } catch (InvalidOperationException) { return; }
                List<string> want = new List<string>(); foreach (Quiet q in r) want.Add(q.Exe); Pictures(want, P(32));
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        protected override void Beat2() { if (sure != null && Environment.TickCount - sureAt > 4000) { sure = null; Invalidate(); } if (++beats % 20 == 0 && sure == null) Load2(); }

        protected override void Paint2(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(186, 192, 208); float m = P(16), w = Width - m * 2, rh = P(58);
            Str(g, "Background apps", new RectangleF(m + P(4), P(12), w, P(32)), 17, FontStyle.Bold, Color.White, StringAlignment.Near);
            long all = 0; if (show != null) foreach (Quiet q in show) all += q.Bytes; if (all > 0) Str(g, Size2(all), new RectangleF(m, P(12), w - P(4), P(32)), 13, FontStyle.Bold, acc, StringAlignment.Far);
            foot = new RectangleF(m, Height - P(46), w, P(34)); Pill(g, foot, "Show Windows taskbar for 10 seconds");
            ListBox2 = new RectangleF(m, P(52), w, foot.Y - P(8) - P(52));
            if (show == null || show.Count == 0) { Most = 0; Str(g, loading ? "Looking..." : "No background apps", ListBox2, 15, FontStyle.Regular, dim, StringAlignment.Center); return; }
            Most = Math.Max(0, show.Count * rh - ListBox2.Height); Scroll2 = Math.Max(0, Math.Min(Most, Scroll2));
            Region old = g.Clip; g.SetClip(ListBox2, CombineMode.Intersect);
            for (int i = 0; i < show.Count; i++)
            {
                Quiet q = show[i]; RectangleF r = new RectangleF(m, ListBox2.Y + i * rh - Scroll2, w, rh - P(6)); q.Rect = RectangleF.Intersect(r, ListBox2); q.Cross = RectangleF.Empty; if (r.Bottom < ListBox2.Y || r.Y > ListBox2.Bottom) { q.Rect = RectangleF.Empty; continue; }
                bool hot = q.Rect.Contains(Mouse2);
                using (GraphicsPath p = GlassWindow.Round(r, P(14))) using (SolidBrush b = new SolidBrush(Color.FromArgb(hot ? 48 : 24, 255, 255, 255))) g.FillPath(b, p);
                Picture(g, q.Exe, q.Name, new RectangleF(r.X + P(11), r.Y + (r.Height - P(32)) / 2, P(32), P(32)));
                float tx = r.X + P(54), right = r.Right - P(12); bool ask = sure == q;
                if (!q.System && (hot || ask))
                {
                    q.Cross = new RectangleF(right - P(64), r.Y + (r.Height - P(28)) / 2, P(66), P(28));
                    using (GraphicsPath p = GlassWindow.Round(q.Cross, P(14))) using (SolidBrush b = new SolidBrush(ask ? Color.FromArgb(226, 62, 70) : Color.FromArgb(q.Cross.Contains(Mouse2) ? 90 : 50, 255, 255, 255))) g.FillPath(b, p);
                    Str(g, ask ? "Sure?" : "Close", q.Cross, 12, FontStyle.Bold, Color.White, StringAlignment.Center); right = q.Cross.X - P(8);
                }
                else { Str(g, Size2(q.Bytes), new RectangleF(right - P(80), r.Y, P(80), r.Height), 12, FontStyle.Regular, dim, StringAlignment.Far); right -= P(84); }
                bool two = q.Tip != ""; Str(g, q.Name, new RectangleF(tx, r.Y + (two ? P(6) : 0), right - tx, two ? P(22) : r.Height), 13.5f, FontStyle.Bold, Color.White, StringAlignment.Near);
                if (two) Str(g, q.Tip, new RectangleF(tx, r.Y + P(27), right - tx, P(18)), 11.5f, FontStyle.Regular, dim, StringAlignment.Near);
            }
            g.Clip = old; old.Dispose();
        }
        static string Size2(long b) { return b >= 1073741824 ? (b / 1073741824.0).ToString("0.0") + " GB" : b / 1048576 + " MB"; }

        protected override void Click2(Point p)
        {
            if (foot.Contains(p)) { Shut(); App.Me.Later(new Action(Taskbar.Peek)); return; }
            if (show == null) return;
            foreach (Quiet q in show)
            {
                if (q.Cross.Contains(p))
                {
                    if (sure != q) { sure = q; sureAt = Environment.TickCount; Invalidate(); return; }
                    sure = null; string n = q.Name; Background2.End(q, delegate(bool ok) { App.Me.Later(new Action(delegate { App.Me.Notch.Flash(-1, ok ? n + " closed" : "Windows did not allow closing " + n, -1); })); Load2(); }); Invalidate(); return;
                }
                if (q.Rect.Contains(p)) { Shut(); Quiet x = q; App.Me.Later(new Action(delegate { Background2.Open(x); })); return; }
            }
        }
    }

    // ---------------------------------------------------------------- The two things that come from the internet: weather and lyrics
    static class Online
    {
        public static string Get(string url)
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }      // TLS 1.2
            HttpWebRequest q = (HttpWebRequest)WebRequest.Create(url);
            q.UserAgent = "SKDock/5.0 (personal Windows dock)"; q.Timeout = q.ReadWriteTimeout = 9000; q.KeepAlive = false;
            using (WebResponse a = q.GetResponse()) using (StreamReader r = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
        }

        // Just enough JSON reading for these answers. Every method takes the place to start looking.
        public static string Text(string j, string name, int from)
        {
            int i = After(j, name, from); if (i < 0 || i >= j.Length || j[i] != '"') return null;
            StringBuilder b = new StringBuilder();
            for (i++; i < j.Length && j[i] != '"'; i++)
            {
                if (j[i] != '\\' || i + 1 >= j.Length) { b.Append(j[i]); continue; }
                char c = j[++i];
                if (c == 'n') b.Append('\n'); else if (c == 't') b.Append('\t'); else if (c == 'r' || c == 'b' || c == 'f') { }
                else if (c == 'u' && i + 4 < j.Length) { b.Append((char)Convert.ToInt32(j.Substring(i + 1, 4), 16)); i += 4; }
                else b.Append(c);
            }
            return b.ToString();
        }
        public static double Number(string j, string name, int from)
        {
            int i = After(j, name, from), e = i; if (i < 0) return double.NaN;
            while (e < j.Length && "+-.0123456789eE".IndexOf(j[e]) >= 0) e++;
            double v; return double.TryParse(j.Substring(i, e - i), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : double.NaN;
        }
        public static string[] List(string j, string name, int from)
        {
            int i = After(j, name, from); if (i < 0 || j[i] != '[') return new string[0];
            int e = j.IndexOf(']', i); if (e < 0) return new string[0];
            string[] r = j.Substring(i + 1, e - i - 1).Split(','); for (int k = 0; k < r.Length; k++) r[k] = r[k].Trim().Trim('"');
            return r;
        }
        static int After(string j, string name, int from)
        {
            int i = j.IndexOf("\"" + name + "\"", Math.Max(0, from), StringComparison.Ordinal); if (i < 0) return -1;
            i = j.IndexOf(':', i + name.Length + 2); if (i < 0) return -1;
            i++; while (i < j.Length && char.IsWhiteSpace(j[i])) i++;
            return i < j.Length ? i : -1;
        }
        public static double Num(string s) { double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0; }
    }

    // ---------------------------------------------------------------- GitHub: the last seven days of the public activity calendar on a profile. No sign-in.
    static class GitHub
    {
        public static volatile int[][] Days; public static volatile string Problem = "";       // seven pairs, oldest first: how many, and how strong (0 to 4)
        public static volatile int[][] Month;                 // the same for the last thirty days
        static int next = Environment.TickCount, busy;
        public static void Again() { Days = Month = null; Problem = ""; next = Environment.TickCount; }
        public static void Tick()
        {
            if (Settings.GitName == "" || Environment.TickCount - next < 0 || Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            string who = Settings.GitName; next = Environment.TickCount + 15 * 60000;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { int[][] d = Read(Online.Get("https://github.com/users/" + who + "/contributions"), DateTime.Today, 30); if (who == Settings.GitName) { if (d == null) { Problem = "No activity shown"; } else { int[][] w = new int[7][]; Array.Copy(d, 23, w, 0, 7); Month = d; Days = w; Problem = ""; } } }
                catch (WebException e)
                {
                    HttpWebResponse a = e.Response as HttpWebResponse; bool none = a != null && (int)a.StatusCode == 404;
                    if (who == Settings.GitName) { Problem = none ? "Name not found" : "No connection"; if (!none) next = Environment.TickCount + 60000; } else next = Environment.TickCount;
                }
                catch (Exception e) { Program.Log(e); Problem = "Could not read it"; next = Environment.TickCount + 60000; }
                finally { busy = 0; }
            });
        }
        static string Part(string tag, string name) { Match m = Regex.Match(tag, "\\b" + name + "=\"([^\"]*)\""); return m.Success ? m.Groups[1].Value : ""; }
        public static int[][] Read(string page, DateTime today, int count)
        {
            Dictionary<string, int> many = new Dictionary<string, int>();
            foreach (Match m in Regex.Matches(page, "<tool-tip\\b([^>]*)>\\s*([0-9,]+|No)\\s+contribution")) { int n; int.TryParse(m.Groups[2].Value.Replace(",", ""), out n); many[Part(m.Groups[1].Value, "for")] = n; }
            Dictionary<string, int[]> day = new Dictionary<string, int[]>();
            foreach (Match m in Regex.Matches(page, "<td\\b[^>]*data-date=[^>]*>")) { int lv, n; int.TryParse(Part(m.Value, "data-level"), out lv); many.TryGetValue(Part(m.Value, "id"), out n); day[Part(m.Value, "data-date")] = new int[] { n, lv }; }
            if (day.Count == 0) return null; int[][] r = new int[count][];
            for (int i = 0; i < count; i++) { int[] v; r[i] = day.TryGetValue(today.AddDays(i - count + 1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), out v) ? v : new int[2]; }
            return r;
        }
    }

    static class Weather
    {
        const string Geo = "https://geocoding-api.open-meteo.com/v1/search", Api = "https://api.open-meteo.com/v1/forecast";
        public class Hour { public string Name; public int Temp, Code, Rain = -1; public bool Day; }
        public class Daily { public string Name; public int Hi, Lo, Code, Rain = -1; }
        public class Report { public int Temp, Code, Hi, Lo; public bool Day; public string Place; public List<Hour> Hours = new List<Hour>(); public int Feels, Damp = -1, Wind = -1, Rain = -1; public string Up = "", Down = ""; public List<Daily> Days = new List<Daily>(); }
        public static volatile Report Now; public static volatile string Problem = "";
        static int next = Environment.TickCount, busy; static string had = "";

        public static void Tick()
        {
            if (Settings.WeatherCity == "") return;
            if (had != Settings.WeatherCity + Settings.WeatherF) { had = Settings.WeatherCity + Settings.WeatherF; next = Environment.TickCount; Now = null; Problem = ""; }
            if (Environment.TickCount - next < 0 || Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            string city = Settings.WeatherCity, spot = Settings.WeatherSpot;
            ThreadPool.QueueUserWorkItem(delegate
            {
                int wait = 30 * 60000;
                try
                {
                    if (!spot.StartsWith(city + "|"))
                    {
                        string g = Online.Get(Geo + "?count=1&language=en&format=json&name=" + Uri.EscapeDataString(city));
                        double la = Online.Number(g, "latitude", 0), lo = Online.Number(g, "longitude", 0);
                        if (double.IsNaN(la) || double.IsNaN(lo)) { Problem = "City not found"; next = Environment.TickCount + 3600000; return; }
                        spot = city + "|" + la.ToString("0.###", CultureInfo.InvariantCulture) + "|" + lo.ToString("0.###", CultureInfo.InvariantCulture) + "|" + (Online.Text(g, "name", 0) ?? city);
                        if (Settings.WeatherCity == city) { Settings.WeatherSpot = spot; Settings.Save(); }
                    }
                    string[] s = spot.Split('|');
                    string j = Online.Get(Api + "?latitude=" + s[1] + "&longitude=" + s[2] + "&current=temperature_2m,weather_code,is_day,apparent_temperature,relative_humidity_2m,wind_speed_10m&hourly=temperature_2m,weather_code,is_day,precipitation_probability&daily=temperature_2m_max,temperature_2m_min,weather_code,precipitation_probability_max,sunrise,sunset&timezone=auto&forecast_days=6" + (Settings.WeatherF ? "&temperature_unit=fahrenheit" : ""));
                    int c = j.IndexOf("\"current\":"), h = j.IndexOf("\"hourly\":"), d = j.IndexOf("\"daily\":");
                    if (c < 0 || h < 0 || d < 0) throw new InvalidDataException("weather answer");
                    Report r = new Report(); r.Place = s[3];
                    r.Temp = (int)Math.Round(Online.Number(j, "temperature_2m", c)); r.Code = (int)Online.Number(j, "weather_code", c); r.Day = Online.Number(j, "is_day", c) != 0;
                    r.Hi = (int)Math.Round(Online.Num(Online.List(j, "temperature_2m_max", d)[0])); r.Lo = (int)Math.Round(Online.Num(Online.List(j, "temperature_2m_min", d)[0]));
                    try                                         // the extras for the details panel
                    {
                        double f = Online.Number(j, "apparent_temperature", c), hu = Online.Number(j, "relative_humidity_2m", c), wi = Online.Number(j, "wind_speed_10m", c); r.Feels = double.IsNaN(f) ? r.Temp : (int)Math.Round(f); if (!double.IsNaN(hu)) r.Damp = (int)Math.Round(hu); if (!double.IsNaN(wi)) r.Wind = (int)Math.Round(wi);
                        string[] dt = Online.List(j, "time", d), hi = Online.List(j, "temperature_2m_max", d), lo2 = Online.List(j, "temperature_2m_min", d), wc = Online.List(j, "weather_code", d), pr = Online.List(j, "precipitation_probability_max", d), su = Online.List(j, "sunrise", d), sd = Online.List(j, "sunset", d);
                        for (int i = 0; i < dt.Length && i < hi.Length && i < lo2.Length && i < wc.Length; i++)
                        {
                            Daily o = new Daily(); DateTime t; DateTime.TryParse(dt[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out t); o.Name = i == 0 ? "Today" : t.ToString("ddd", CultureInfo.InvariantCulture);
                            o.Hi = (int)Math.Round(Online.Num(hi[i])); o.Lo = (int)Math.Round(Online.Num(lo2[i])); o.Code = (int)Online.Num(wc[i]); double q = i < pr.Length ? Online.Num(pr[i]) : double.NaN; if (!double.IsNaN(q)) o.Rain = (int)q; r.Days.Add(o);
                        }
                        if (r.Days.Count > 0) r.Rain = r.Days[0].Rain; DateTime a1, b1; string tf = Settings.Hours24 ? "HH:mm" : "h:mm tt";
                        if (su.Length > 0 && DateTime.TryParse(su[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out a1)) r.Up = a1.ToString(tf, CultureInfo.InvariantCulture).ToLower(); if (sd.Length > 0 && DateTime.TryParse(sd[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out b1)) r.Down = b1.ToString(tf, CultureInfo.InvariantCulture).ToLower();
                    }
                    catch (Exception e) { Program.Log(e); }
                    string at = Online.Text(j, "time", c) ?? "";
                    string[] ts = Online.List(j, "time", h), te = Online.List(j, "temperature_2m", h), co = Online.List(j, "weather_code", h), dy = Online.List(j, "is_day", h), rn = Online.List(j, "precipitation_probability", h);
                    int first = 0; for (int i = 0; i < ts.Length; i++) if (string.CompareOrdinal(ts[i], at) <= 0) first = i;
                    for (int i = first; i < ts.Length && r.Hours.Count < 8; i++)
                    {
                        Hour o = new Hour(); DateTime t; DateTime.TryParse(ts[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
                        o.Name = i == first ? "Now" : t.ToString(Settings.Hours24 ? "HH" : "h tt", CultureInfo.InvariantCulture).ToLower(); o.Temp = (int)Math.Round(Online.Num(te[i])); o.Code = (int)Online.Num(co[i]); o.Day = i >= dy.Length || dy[i] != "0"; double rp = i < rn.Length ? Online.Num(rn[i]) : double.NaN; if (!double.IsNaN(rp)) o.Rain = (int)rp;
                        if (i == first) { o.Temp = r.Temp; o.Code = r.Code; o.Day = r.Day; } r.Hours.Add(o);
                    }
                    if (Settings.WeatherCity == city) Now = r; Problem = "";
                }
                catch (Exception e) { if (Problem == "") Program.Note("weather: " + e.Message); Problem = "No connection"; wait = 120000; }
                finally { if (Problem != "City not found") next = Environment.TickCount + wait; busy = 0; }
            });
        }

        public static string Words(int c)
        {
            return c == 0 ? "Clear" : c == 1 ? "Mostly clear" : c == 2 ? "Partly cloudy" : c == 3 ? "Cloudy" : c < 50 ? "Fog" : c < 58 ? "Drizzle" : c < 68 ? "Rain" : c < 78 ? "Snow" : c < 83 ? "Showers" : c < 87 ? "Snow showers" : "Thunderstorm";
        }

        public static void Icon(Graphics g, int c, bool day, RectangleF r)
        {
            float x = r.X, y = r.Y, u = r.Width; bool cloud = c >= 2, sun = c <= 2 || c >= 80 && c < 83;
            if (sun)
            {
                RectangleF s = cloud ? new RectangleF(x + u * .38f, y + u * .04f, u * .52f, u * .52f) : new RectangleF(x + u * .16f, y + u * .16f, u * .68f, u * .68f);
                if (day) using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(s, 1, 1), Color.FromArgb(255, 222, 110), Color.FromArgb(255, 158, 46), 60f)) g.FillEllipse(b, s);
                else
                    using (GraphicsPath p = new GraphicsPath(FillMode.Winding))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(214, 224, 255)))
                    {   // a crescent
                        float cr = s.Width / 2, ix = s.X + cr + cr * .389f, iy = s.Y + cr - cr * .389f, ir = cr * .85f;
                        p.AddArc(s, 13.2f, 243.6f); p.AddArc(ix - ir, iy - ir, ir * 2, ir * 2, -136.5f, -177f); p.CloseFigure(); g.FillPath(b, p);
                    }
            }
            if (!cloud) return;
            float cy = y + (c >= 50 ? u * .16f : u * .26f);
            using (GraphicsPath p = new GraphicsPath(FillMode.Winding))
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, cy - 1, u, u * .56f), Color.White, c >= 60 ? Color.FromArgb(150, 166, 196) : Color.FromArgb(200, 214, 236), 90f))
            {
                p.AddEllipse(x + u * .06f, cy + u * .20f, u * .34f, u * .34f); p.AddEllipse(x + u * .24f, cy, u * .42f, u * .42f); p.AddEllipse(x + u * .52f, cy + u * .13f, u * .40f, u * .40f);
                p.AddRectangle(new RectangleF(x + u * .23f, cy + u * .32f, u * .50f, u * .215f)); g.FillPath(b, p);
            }
            if (c < 50) { if (c >= 45) using (Pen n = new Pen(Color.FromArgb(200, 220, 230, 245), u * .06f)) for (int i = 0; i < 2; i++) g.DrawLine(n, x + u * (.16f + i * .1f), cy + u * (.62f + i * .11f), x + u * (.78f + i * .06f), cy + u * (.62f + i * .11f)); return; }
            bool snow = c >= 70 && c < 78 || c == 85 || c == 86;
            for (int i = 0; i < 3; i++)
            {
                float dx = x + u * (.28f + i * .2f), dy = cy + u * .62f;
                if (snow) using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, dx, dy + u * (i % 2) * .08f, u * .09f, u * .09f);
                else using (Pen n = new Pen(Color.FromArgb(96, 178, 255), u * .06f)) { n.StartCap = n.EndCap = LineCap.Round; g.DrawLine(n, dx + u * .04f, dy, dx - u * .02f, dy + u * .15f); }
            }
            if (c >= 95) using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 206, 70))) g.FillPolygon(b, new PointF[] { new PointF(x + u * .52f, cy + u * .40f), new PointF(x + u * .36f, cy + u * .68f), new PointF(x + u * .48f, cy + u * .68f), new PointF(x + u * .42f, cy + u * .88f), new PointF(x + u * .64f, cy + u * .58f), new PointF(x + u * .51f, cy + u * .58f) });
        }
    }

    static class Lyrics
    {
        const string Api = "https://lrclib.net/api/";
        class Row { public double At; public string Text; }
        class Found { public double Len; public List<Row> Rows; public bool Loose; }
        static volatile List<Row> rows; static string song = ""; static double lenNow; static int since, next, fails, round, busy; static volatile List<Found> found = new List<Found>();
        public static volatile string State = "";              // what to say while there are no words
        public static bool Has { get { return Settings.LyricsOn && rows != null && rows.Count > 0; } }

        public static void Again() { song = ""; rows = null; }

        // Called on every frame. Windows sends a new song's name first and its length a moment later, so nothing is final:
        // all the versions the site knows are kept, and the one with the right length is chosen again whenever the length changes.
        public static void Watch(Song s)
        {
            if (s != null && s.Phone) s = null;                 // Phone Link does not say how far the song is
            if (!Settings.LyricsOn || s == null) { if (song != "") { song = ""; rows = null; } State = ""; return; }
            int now = Environment.TickCount; string k = s.Artist + "\n" + s.Title;
            if (k != song) { song = k; rows = null; found = new List<Found>(); since = now; next = now + 1200; fails = round = 0; lenNow = -1; State = "Looking for lyrics..."; }
            if (s.Len <= 0) { if (now - since > 4000) State = "This player does not share the song's time"; return; }
            if (Math.Abs(s.Len - lenNow) > 0.5) { lenNow = s.Len; Choose(); }
            if (s.Len > 1500) { State = ""; return; }
            if (rows != null || round >= 9 || now - next < 0 || Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            string artist = s.Artist, title = s.Title; int step = round;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<string> ask = Questions(artist, title);
                    if (step >= ask.Count) { if (song == k) { round = 9; if (rows == null) State = "No lyrics found for this song"; } return; }
                    List<Found> got = Take(Online.Get(Api + "search?" + ask[step]), step > 0 && ask[step].StartsWith("q=") && ask[step].IndexOf("%20") < 0);
                    if (song != k) return;
                    List<Found> all = new List<Found>(found); all.AddRange(got); found = all; round = step + 1; next = Environment.TickCount + 300; lenNow = -1;      // makes the next frame choose
                }
                catch (Exception e)
                {
                    if (song != k) return;
                    WebException w = e as WebException; HttpWebResponse a = w == null ? null : w.Response as HttpWebResponse;
                    if (fails == 0) Program.Note("lyrics: " + e.Message);
                    if (a != null && (int)a.StatusCode == 404) { round = step + 1; return; }
                    fails++; next = Environment.TickCount + Math.Min(60000, 4000 * fails); State = "The lyrics site is slow, trying again...";
                    if (fails > 6) { round = 9; State = "The lyrics site did not answer"; }
                }
                finally { busy = 0; }
            });
        }

        static void Choose()
        {
            Found best = null; double near = 1e9;
            foreach (Found f in found) { double d = Math.Abs(f.Len - lenNow); if (d <= (f.Loose ? 2.5 : 10) && d < near) { near = d; best = f; } }
            List<Row> r = best == null ? null : best.Rows; if (r != rows) rows = r;
            if (r != null) State = ""; else if (round >= 9) State = "No lyrics found for this song"; 
        }

        // From the most exact question to the widest one.
        static List<string> Questions(string artist, string title)
        {
            string a = Regex.Replace(artist, @"(\s-\sTopic|VEVO)$", "", RegexOptions.IgnoreCase).Trim(), t = Clean(title), bare = Regex.Replace(t, @"\s*[\(\[][^\)\]]*[\)\]]", "").Trim(), one = Regex.Split(a, @"\s*(?:,|&|/|;|\sfeat\.?\s|\sft\.?\s|\sx\s)\s*", RegexOptions.IgnoreCase)[0].Trim();
            bare = Regex.Replace(bare, @"\s+(?:-\s+)?(?:from|feat\.?|ft\.?)\s.*$", "", RegexOptions.IgnoreCase).Trim(); if (bare.Length < 2) bare = t;
            List<string> l = new List<string>(); bool person = one != "" && one != "YouTube";
            if (person) { Put(l, "track_name=" + E(bare) + "&artist_name=" + E(a)); Put(l, "track_name=" + E(bare) + "&artist_name=" + E(one)); Put(l, "q=" + E(bare + " " + one)); }
            Put(l, "q=" + E(bare));
            int d = bare.IndexOf(" - "); if (d > 0) { Put(l, "track_name=" + E(bare.Substring(d + 3)) + "&artist_name=" + E(bare.Substring(0, d))); Put(l, "track_name=" + E(bare.Substring(0, d)) + "&artist_name=" + E(bare.Substring(d + 3))); }      // video titles often hold both names
            int bar = title.IndexOf('|'); if (bar > 3) Put(l, "q=" + E(Clean(title.Substring(0, bar))));
            return l;
        }
        static void Put(List<string> l, string q) { if (!l.Contains(q)) l.Add(q); }
        static string E(string s) { return Uri.EscapeDataString(s); }
        static string Clean(string t)
        {
            t = Regex.Replace(t, @"[\(\[][^\)\]]*(official|video|audio|lyric|visuali|remaster|4k|hd|full song)[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase);
            int bar = t.IndexOf('|'); if (bar > 3) t = t.Substring(0, bar);
            t = Regex.Replace(t, @"\b(full video song|full video|video song|lyrical video|lyrical|official video|official music video|full song|lyric video|with lyrics)\b\s*:?", "", RegexOptions.IgnoreCase);
            return Regex.Replace(t, @"\s+", " ").Trim(' ', '-', ':');
        }

        // Keeps each version with timed words, one for each length.
        static List<Found> Take(string j, bool loose)
        {
            List<Found> l = new List<Found>();
            for (int i = j.IndexOf("\"duration\":"); i >= 0 && l.Count < 12; )
            {
                int stop = j.IndexOf("\"duration\":", i + 10), at = j.IndexOf("\"syncedLyrics\":", i); double d = Online.Number(j, "duration", i);
                if (at > 0 && (stop < 0 || at < stop) && !double.IsNaN(d) && !l.Exists(delegate(Found x) { return Math.Abs(x.Len - d) < 0.6; }))
                {
                    List<Row> r = Read(Online.Text(j, "syncedLyrics", at)); if (r != null) { Found f = new Found(); f.Len = d; f.Rows = r; f.Loose = loose; l.Add(f); }
                }
                i = stop;
            }
            return l;
        }
        static List<Row> Read(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            List<Row> r = new List<Row>();
            foreach (string line in s.Split('\n'))
            {
                MatchCollection m = Regex.Matches(line, @"\[(\d+):(\d+(?:\.\d+)?)\]"); if (m.Count == 0) continue;
                string t = line.Substring(m[m.Count - 1].Index + m[m.Count - 1].Length).Trim();
                foreach (Match x in m) { Row w = new Row(); w.At = Online.Num(x.Groups[1].Value) * 60 + Online.Num(x.Groups[2].Value); w.Text = t; r.Add(w); }
            }
            r.Sort(delegate(Row a, Row b) { return a.At.CompareTo(b.At); });
            return r.Count > 1 ? r : null;
        }

        // 0 is the line being sung now, -1 the one before, 1 the next.
        public static string Line(int off)
        {
            List<Row> r = rows; Song s = NowPlaying.Current; if (!Has || r == null || s == null || s.Phone) return "";
            double p = NowPlaying.Where(s) + 0.25 + Settings.LyricsShift / 10.0; int i = -1; while (i + 1 < r.Count && r[i + 1].At <= p) i++;
            i += off; return i >= 0 && i < r.Count ? r[i].Text : "";
        }
    }

    // ---------------------------------------------------------------- Water: a count for today
    static class Water
    {
        public static int Ml { get { return Settings.WaterDay == Today ? Settings.WaterMl : 0; } }
        static int Today { get { DateTime n = DateTime.Now; return n.Year * 10000 + n.Month * 100 + n.Day; } }
        public static float Part { get { return Math.Min(1f, Ml / (float)Settings.WaterGoal); } }
        public static void Add(int n) { int v = Math.Max(0, Ml + n); Settings.WaterDay = Today; Settings.WaterMl = v; Settings.Save(); }
        public static string L(int ml) { return (ml / 1000f).ToString(ml % 1000 == 0 ? "0" : ml % 100 == 0 ? "0.0" : "0.00") + " L"; }
        // A wavy fill inside any shape, from the bottom up.
        public static void Fill(Graphics g, GraphicsPath shape, RectangleF r, float part, Color c)
        {
            Region old = g.Clip; g.SetClip(shape, CombineMode.Intersect);
            for (int k = 0; k < 2; k++)
                using (GraphicsPath p = new GraphicsPath()) using (SolidBrush b = new SolidBrush(Color.FromArgb(k == 0 ? 110 : 215, c)))
                {
                    float top = r.Bottom - r.Height * part, a = part <= 0 || part >= 1 ? 0 : r.Height * .035f; PointF[] w = new PointF[17];
                    for (int i = 0; i < 17; i++) w[i] = new PointF(r.X + r.Width * i / 16f, top - (k == 0 ? a : 0) + a * (float)Math.Sin(i * .72f + k * 2.1f));
                    p.AddLines(w); p.AddLine(r.Right, r.Bottom + 1, r.X, r.Bottom + 1); p.CloseFigure(); g.FillPath(b, p);
                }
            g.Clip = old; old.Dispose();
        }
    }

    // One question, one answer.
    class Ask : Form
    {
        public static void For(string title, string label, string value, Action<string> done)
        {
            float d; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) d = g.DpiX / 96f;
            Ask f = new Ask(); f.Text = title; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false; f.StartPosition = FormStartPosition.CenterScreen;
            f.ClientSize = new Size((int)(380 * d), (int)(140 * d)); f.BackColor = Color.FromArgb(22, 24, 34); f.ForeColor = Color.White; f.Font = new Font("Segoe UI", 10f); f.TopMost = true;
            Label l = new Label(); l.Text = label; l.SetBounds((int)(20 * d), (int)(16 * d), (int)(340 * d), (int)(26 * d)); f.Controls.Add(l);
            TextBox t = new TextBox(); t.Text = value; t.MaxLength = 60; t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Color.FromArgb(40, 43, 58); t.ForeColor = Color.White; t.SetBounds((int)(20 * d), (int)(46 * d), (int)(340 * d), (int)(28 * d)); f.Controls.Add(t);
            Button ok = new Button(); ok.Text = "Save"; ok.FlatStyle = FlatStyle.Flat; ok.BackColor = Theme.Current.Accent; ok.ForeColor = Theme.Current.Accent.GetBrightness() > 0.55f ? Color.Black : Color.White; ok.SetBounds((int)(260 * d), (int)(92 * d), (int)(100 * d), (int)(34 * d)); f.Controls.Add(ok); f.AcceptButton = ok;
            ok.Click += delegate { string v = t.Text.Trim(); f.Close(); done(v); };
            f.KeyPreview = true; f.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) f.Close(); };
            f.Show(); Native.SetForegroundWindow(f.Handle); t.Focus();
        }
        public static void GitHub2()
        {
            For("GitHub", "Your GitHub username?", Settings.GitName, delegate(string v)
            {
                v = Regex.Replace(v.Trim(), "^(https?://)?(www\\.)?github\\.com/", "", RegexOptions.IgnoreCase).TrimStart('@').Split('/')[0].Trim();
                Settings.GitName = Regex.IsMatch(v, "^[A-Za-z0-9-]{1,39}$") ? v : ""; Settings.Save(); GitHub.Again(); App.Me.Apply(true);
            });
        }
        public static void Name2() { For("Your name", "What should the notch call you?", Settings.NotchName, delegate(string v) { Settings.NotchName = v.Length > 24 ? v.Substring(0, 24) : v; Settings.Save(); App.Me.Apply(true); }); }
        public static void City() { For("Weather", "Which city?", Settings.WeatherCity, delegate(string v) { Settings.WeatherCity = v; Settings.WeatherSpot = ""; if (v != "" && !Desk.Has("weather")) Desk.Toggle("weather"); App.Me.Apply(true); }); }
    }

    class DeskWeather2 : DeskWidget
    {
        public DeskWeather2() : base("weather") { }
        protected override SizeF Natural() { return new SizeF(310, 236); }
        protected override string Key() { Weather.Tick(); Weather.Report r = Weather.Now; return Settings.WeatherCity + Weather.Problem + (r == null ? "" : r.Temp + "," + r.Code + r.Hours.Count + (r.Hours.Count > 1 ? r.Hours[1].Name : "") + r.Hi + r.Lo); }
        protected override bool OnControl(Point p) { return Settings.WeatherCity == ""; }
        protected override void Press(Point p) { App.Me.Later(new Action(Ask.City)); }
        protected override void Extra(ToolStripItemCollection m)
        {
            m.Add("Change city...", null, delegate { App.Me.Later(new Action(Ask.City)); });
            Item(m, "Fahrenheit", Settings.WeatherF, delegate { Settings.WeatherF = !Settings.WeatherF; });
            m.Add("Weather data by Open-Meteo.com", null, delegate { Shell.OpenSoon("https://open-meteo.com/"); });
        }
        protected override void Paint2()
        {
            Theme t = Theme.Current; float u = U; Weather.Report r = Weather.Now; Color dim = Color.FromArgb(205, t.Text);
            RectangleF c = new RectangleF(8 * u, 8 * u, At.Width - 16 * u, At.Height - 16 * u);
            Card(c, 26 * u);
            if (r == null)
            {
                Weather.Icon(G, 2, true, new RectangleF(c.X + c.Width / 2 - 38 * u, c.Y + 34 * u, 76 * u, 76 * u));
                Str(Settings.WeatherCity == "" ? "Click to choose your city" : Weather.Problem == "" ? "Getting the weather..." : Weather.Problem, new RectangleF(c.X + 10 * u, c.Y + 128 * u, c.Width - 20 * u, 26 * u), 15 * u, FontStyle.Bold, t.Text, StringAlignment.Center);
                Str(Settings.WeatherCity, new RectangleF(c.X, c.Y + 154 * u, c.Width, 22 * u), 13 * u, FontStyle.Regular, dim, StringAlignment.Center);
                return;
            }
            // the sky fills the top of the card and follows the weather
            Color s1 = !r.Day ? Color.FromArgb(150, 24, 30, 84) : r.Code < 3 ? Color.FromArgb(150, 38, 128, 236) : Color.FromArgb(150, 84, 106, 140), s2 = Color.FromArgb(0, s1);
            RectangleF sky = new RectangleF(c.X, c.Y, c.Width, 150 * u);
            Region old = G.Clip; using (GraphicsPath p = Round(c, 26 * u)) G.SetClip(p, CombineMode.Intersect);
            using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(sky, 1, 1), s1, s2, 90f)) G.FillRectangle(b, sky);
            G.Clip = old; old.Dispose();
            float x = c.X + 18 * u;
            Str(r.Temp + "\u00B0", new RectangleF(x - 5 * u, c.Y + 10 * u, 150 * u, 68 * u), 58 * u, FontStyle.Regular, t.Text, StringAlignment.Near);
            Str(Weather.Words(r.Code), new RectangleF(x, c.Y + 78 * u, 170 * u, 24 * u), 16 * u, FontStyle.Bold, t.Text, StringAlignment.Near);
            Str(r.Place + "   " + r.Lo + "\u00B0 to " + r.Hi + "\u00B0", new RectangleF(x, c.Y + 101 * u, c.Width - 36 * u, 22 * u), 13 * u, FontStyle.Regular, dim, StringAlignment.Near);
            Weather.Icon(G, r.Code, r.Day, new RectangleF(c.Right - 104 * u, c.Y + 12 * u, 86 * u, 86 * u));
            float w = (c.Width - 20 * u) / 5;
            for (int i = 0; i < Math.Min(5, r.Hours.Count); i++)
            {
                Weather.Hour h = r.Hours[i]; float hx = c.X + 10 * u + i * w;
                Str(h.Name, new RectangleF(hx, c.Y + 133 * u, w, 18 * u), 11.5f * u, FontStyle.Regular, dim, StringAlignment.Center);
                Weather.Icon(G, h.Code, h.Day, new RectangleF(hx + (w - 26 * u) / 2, c.Y + 153 * u, 26 * u, 26 * u));
                Str(h.Temp + "\u00B0", new RectangleF(hx, c.Y + 183 * u, w, 22 * u), 14 * u, FontStyle.Bold, t.Text, StringAlignment.Center);
            }
        }
    }

    class DeskWater2 : DeskWidget
    {
        readonly RectangleF[] keys = new RectangleF[2];
        public DeskWater2() : base("water") { }
        protected override SizeF Natural() { return new SizeF(210, 226); }
        protected override string Key() { return Water.Ml + "," + Settings.WaterGoal + "," + Settings.WaterCup; }
        protected override bool OnControl(Point p) { return keys[0].Contains(p) || keys[1].Contains(p); }
        protected override void Press(Point p) { Water.Add(keys[1].Contains(p) ? Settings.WaterCup : -Settings.WaterCup); Second(true); App.Me.Dock.Second(); }
        protected override void Extra(ToolStripItemCollection m)
        {
            ToolStripMenuItem g = new ToolStripMenuItem("Daily goal"), c = new ToolStripMenuItem("One glass is");
            foreach (int v in new int[] { 1500, 2000, 2500, 3000, 3500 }) { int k = v; Item(g.DropDownItems, Water.L(v), Settings.WaterGoal == v, delegate { Settings.WaterGoal = k; }); }
            foreach (int v in new int[] { 150, 200, 250, 300, 500 }) { int k = v; Item(c.DropDownItems, v + " ml", Settings.WaterCup == v, delegate { Settings.WaterCup = k; }); }
            m.Add(g); m.Add(c); Item(m, "Start today again", false, delegate { Water.Add(-Water.Ml); });
        }
        protected override void Paint2()
        {
            Theme t = Theme.Current; float u = U; Color blue = Color.FromArgb(46, 150, 255);
            RectangleF c = new RectangleF(8 * u, 8 * u, At.Width - 16 * u, At.Height - 16 * u), q = new RectangleF(At.Width / 2f - 58 * u, c.Y + 16 * u, 116 * u, 116 * u);
            Card(c, 26 * u);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(q); using (SolidBrush b = new SolidBrush(Color.FromArgb(34, t.Text))) G.FillPath(b, p);
                Water.Fill(G, p, q, Water.Part, blue);
                using (Pen n = new Pen(Color.FromArgb(120, t.Text), 2 * u)) G.DrawPath(n, p);
            }
            Str(Water.L(Water.Ml), new RectangleF(q.X, q.Y + 28 * u, q.Width, 34 * u), 25 * u, FontStyle.Bold, t.Text, StringAlignment.Center);
            Str("of " + Water.L(Settings.WaterGoal), new RectangleF(q.X, q.Y + 60 * u, q.Width, 20 * u), 13 * u, FontStyle.Regular, t.Text, StringAlignment.Center);
            for (int i = 0; i < 2; i++)
            {
                RectangleF k = new RectangleF(i == 0 ? c.X + 18 * u : c.X + 66 * u, c.Bottom - 52 * u, i == 0 ? 40 * u : c.Width - 84 * u, 38 * u); keys[i] = k;
                using (GraphicsPath p = Round(k, 19 * u)) using (SolidBrush b = new SolidBrush(i == 0 ? Color.FromArgb(44, t.Text) : blue)) G.FillPath(b, p);
                Str(i == 0 ? "\u2212" : "+ " + Settings.WaterCup + " ml", k, (i == 0 ? 20 : 14) * u, FontStyle.Bold, i == 0 ? t.Text : Color.White, StringAlignment.Center);
            }
        }
    }

    // The to do list: one task on each line of todo.txt, "1|" in front of the finished ones.
    static class Todo
    {
        public class Task { public string Text; public bool Done; }
        static List<Task> all; public static int Changed;
        static string File2 { get { return Path.Combine(Settings.Dir, "todo.txt"); } }
        public static List<Task> All
        {
            get
            {
                if (all != null) return all; all = new List<Task>();
                try { if (File.Exists(File2)) foreach (string l in File.ReadAllLines(File2, Encoding.UTF8)) if (l.Length > 2 && l[1] == '|') { Task t = new Task(); t.Done = l[0] == '1'; t.Text = l.Substring(2); all.Add(t); } } catch (Exception e) { Program.Log(e); }
                return all;
            }
        }
        public static int Left { get { int n = 0; foreach (Task t in All) if (!t.Done) n++; return n; } }
        public static void Save()
        {
            Changed++; StringBuilder b = new StringBuilder(); foreach (Task t in All) b.Append(t.Done ? "1|" : "0|").Append(t.Text).Append("\r\n");
            try { Directory.CreateDirectory(Settings.Dir); string n = File2 + ".new"; File.WriteAllText(n, b.ToString(), Encoding.UTF8); File.Copy(n, File2, true); File.Delete(n); } catch (Exception e) { Program.Log(e); }
        }
        static string Clean(string t) { return Regex.Replace(t ?? "", "\\s+", " ").Trim(); }
        // New tasks go below the open ones; finished ones stay at the end.
        public static void Add(string text) { text = Clean(text); if (text == "") return; Task t = new Task(); t.Text = text; All.Insert(Left, t); Save(); }
        public static void Tick(Task t) { if (!All.Remove(t)) return; t.Done = !t.Done; All.Insert(Left, t); Save(); }
        public static void Remove(Task t) { if (All.Remove(t)) Save(); }
        public static void Edit(Task t, string text) { text = Clean(text); if (text == "") Remove(t); else { t.Text = text; Save(); } }
        public static void Sweep() { All.RemoveAll(delegate(Task t) { return t.Done; }); Save(); }
        public static void Up(Task t, int by) { int i = All.IndexOf(t), to = i + by; if (i < 0 || t.Done || to < 0 || to >= Left) return; All.RemoveAt(i); All.Insert(to, t); Save(); }
    }

    // The place to type, laid exactly over the widget's lowest line. Enter adds the task and waits for the next one.
    class TodoBox : Form
    {
        static TodoBox open; readonly TextBox t = new TextBox(); bool done;
        public static void Show2(Rectangle at, float px, string text, bool stay, Action<string> save)
        {
            if (open != null) open.Close(); TodoBox f = new TodoBox(at, px, text, stay, save); open = f; f.Show(); Native.SetForegroundWindow(f.Handle); f.Activate(); f.t.Focus(); f.t.SelectionStart = f.t.Text.Length;
        }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; return p; } }
        TodoBox(Rectangle at, float px, string text, bool stay, Action<string> save)
        {
            Text = "SKDock task"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; BackColor = Color.FromArgb(28, 31, 44); Bounds = at;
            using (GraphicsPath p = GlassWindow.Round(new RectangleF(0, 0, at.Width, at.Height), at.Height / 2f)) Region = new Region(p);
            t.BorderStyle = BorderStyle.None; t.BackColor = BackColor; t.ForeColor = Color.White; t.Font = new Font("Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel); t.MaxLength = 200; t.Text = text; int m = at.Height / 2; t.SetBounds(m, (at.Height - t.PreferredHeight) / 2, at.Width - m * 2, t.PreferredHeight); Controls.Add(t);
            t.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; done = true; Close(); }
                else if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; string v = t.Text; if (v.Trim() == "" && stay) { done = true; Close(); return; } save(v); if (stay) t.Text = ""; else { done = true; Close(); } }
            };
            Deactivate += delegate { if (done) return; done = true; if (t.Text.Trim() != "") save(t.Text); BeginInvoke(new Action(Close)); };      // clicking elsewhere keeps what was typed
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (open == this) open = null; base.OnFormClosed(e); BeginInvoke2(); }
        void BeginInvoke2() { App.Me.Later(new Action(Dispose)); }
    }

    class DeskTodo2 : DeskWidget
    {
        const int Rows = 6; readonly List<RectangleF> lines = new List<RectangleF>(); readonly List<Todo.Task> shown = new List<Todo.Task>(); RectangleF add, list; int top, hot = -1; bool cross;
        public DeskTodo2() : base("todo") { }
        protected override SizeF Natural() { return new SizeF(300, 352); }
        protected override string Key() { return Todo.Changed + "," + top; }
        int At2(Point p) { if (add.Contains(p)) return 1000; for (int i = 0; i < lines.Count; i++) if (lines[i].Contains(p)) return i; return -1; }
        RectangleF Cross(RectangleF l) { return new RectangleF(l.Right - 30 * U, l.Y, 30 * U, l.Height); }
        protected override bool OnControl(Point p) { return At2(p) >= 0; }
        protected override void Moved2() { int h = At2(Mouse); bool c = h >= 0 && h < lines.Count && Cross(lines[h]).Contains(Mouse); if (h != hot || c != cross) { hot = h; cross = c; Render(); } }
        protected override void OnMouseWheel(MouseEventArgs e) { int to = Math.Max(0, Math.Min(Math.Max(0, Todo.All.Count - Rows), top + (e.Delta > 0 ? -1 : 1))); if (to != top) { top = to; Render(); } }
        void Type2(RectangleF r, string text, bool stay, Action<string> save)
        {
            Rectangle a = Rectangle.Round(r); a.Offset(At.Location); float px = 13.5f * U; App.Me.Later(new Action(delegate { TodoBox.Show2(a, px, text, stay, delegate(string v) { save(v); Second(true); }); }));
        }
        protected override void Press(Point p)
        {
            int k = At2(p); if (k == 1000) { Type2(add, "", true, delegate(string v) { Todo.Add(v); top = Math.Max(0, Todo.Left - Rows); }); return; }
            if (k < 0 || k >= shown.Count) return; if (Cross(lines[k]).Contains(p)) Todo.Remove(shown[k]); else Todo.Tick(shown[k]); Second(true);
        }
        protected override void Extra(ToolStripItemCollection m)
        {
            int k = At2(Mouse); if (k >= 0 && k < shown.Count)
            {
                Todo.Task t = shown[k]; RectangleF r = lines[k]; m.Add(new ToolStripSeparator()); m.Add("Change this task...", null, delegate { Type2(r, t.Text, false, delegate(string v) { Todo.Edit(t, v); }); });
                if (!t.Done) { Item(m, "Move up", false, delegate { Todo.Up(t, -1); }); Item(m, "Move down", false, delegate { Todo.Up(t, 1); }); } Item(m, "Remove this task", false, delegate { Todo.Remove(t); });
            }
            if (Todo.Left < Todo.All.Count) Item(m, "Clear finished tasks", false, delegate { Todo.Sweep(); });
        }
        protected override void Paint2()
        {
            Theme t = Theme.Current; float u = U; Color acc = t.Accent, ink = t.Text, soft = Color.FromArgb(165, ink); RectangleF c = new RectangleF(8 * u, 8 * u, At.Width - 16 * u, At.Height - 16 * u); Card(c, 26 * u); List<Todo.Task> all = Todo.All; int left = Todo.Left, n = all.Count;
            top = Math.Max(0, Math.Min(Math.Max(0, n - Rows), top)); float x = c.X + 18 * u, w = c.Width - 36 * u;
            Str("To do", new RectangleF(x, c.Y + 12 * u, w * 0.5f, 28 * u), 18 * u, FontStyle.Bold, ink, StringAlignment.Near); Str(n == 0 ? "" : left == 0 ? "All done" : left + " left", new RectangleF(x + w * 0.5f, c.Y + 12 * u, w * 0.5f, 28 * u), 12.5f * u, FontStyle.Regular, left == 0 ? Theme.Mix(acc, ink, 0.35f) : soft, StringAlignment.Far);
            RectangleF bar = new RectangleF(x + 2 * u, c.Y + 45 * u, w - 4 * u, 4 * u); using (GraphicsPath p = Round(bar, 2 * u)) using (SolidBrush b = new SolidBrush(Color.FromArgb(44, ink))) G.FillPath(b, p); if (n > left) { bar.Width = Math.Max(4 * u, bar.Width * (n - left) / n); using (GraphicsPath p = Round(bar, 2 * u)) using (SolidBrush b = new SolidBrush(acc)) G.FillPath(b, p); }
            lines.Clear(); shown.Clear(); float rh = 38 * u; list = new RectangleF(c.X + 10 * u, c.Y + 57 * u, c.Width - 20 * u, rh * Rows);
            if (n == 0) Str("Nothing here yet", new RectangleF(list.X, list.Y, list.Width, list.Height), 14 * u, FontStyle.Regular, soft, StringAlignment.Center);
            for (int i = 0; i < Rows && top + i < n; i++)
            {
                Todo.Task k = all[top + i]; RectangleF l = new RectangleF(list.X, list.Y + i * rh, list.Width, rh - 3 * u); lines.Add(l); shown.Add(k); bool hv = Hover && hot == i; if (hv) using (GraphicsPath p = Round(l, 11 * u)) using (SolidBrush b = new SolidBrush(Color.FromArgb(30, ink))) G.FillPath(b, p);
                RectangleF o = new RectangleF(l.X + 9 * u, l.Y + (l.Height - 19 * u) / 2, 19 * u, 19 * u);
                if (k.Done) { using (SolidBrush b = new SolidBrush(acc)) G.FillEllipse(b, o); using (Pen p = new Pen(acc.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White, 2 * u)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; G.DrawLines(p, new PointF[] { new PointF(o.X + 5.4f * u, o.Y + 9.8f * u), new PointF(o.X + 8.4f * u, o.Y + 12.8f * u), new PointF(o.X + 13.8f * u, o.Y + 6.6f * u) }); } }
                else using (Pen p = new Pen(hv && !cross ? acc : Color.FromArgb(150, ink), 1.7f * u)) G.DrawEllipse(p, o);
                RectangleF tr = new RectangleF(o.Right + 7 * u, l.Y, l.Right - o.Right - (hv ? 36 : 14) * u, l.Height);
                float room = l.Right - o.Right - 14 * u, fs = 14 * u; bool two = false; using (Font f = new Font("Segoe UI", fs, FontStyle.Regular, GraphicsUnit.Pixel)) two = G.MeasureString(k.Text, f).Width > room - 2; if (two) fs = 11.5f * u;      // a long task gets two smaller lines
                using (Font f = new Font("Segoe UI", fs, k.Done ? FontStyle.Strikeout : FontStyle.Regular, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(k.Done ? Color.FromArgb(130, ink) : ink)) using (StringFormat sf = two ? new StringFormat() : new StringFormat(StringFormatFlags.NoWrap)) { sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; G.DrawString(k.Text, f, b, tr, sf); }
                if (hv) { RectangleF q = Cross(l); float cx = q.X + q.Width / 2, cy = q.Y + q.Height / 2, d = 3.8f * u; using (Pen p = new Pen(cross ? Color.FromArgb(255, 110, 104) : soft, 1.8f * u)) { p.StartCap = p.EndCap = LineCap.Round; G.DrawLine(p, cx - d, cy - d, cx + d, cy + d); G.DrawLine(p, cx - d, cy + d, cx + d, cy - d); } }
            }
            if (n > Rows) { float bh = list.Height * Rows / n; using (SolidBrush b = new SolidBrush(Color.FromArgb(90, ink))) using (GraphicsPath p = Round(new RectangleF(c.Right - 7 * u, list.Y + (list.Height - bh) * top / (n - Rows), 3 * u, bh), 1.5f * u)) G.FillPath(b, p); }
            add = new RectangleF(c.X + 14 * u, c.Bottom - 45 * u, c.Width - 28 * u, 33 * u); using (GraphicsPath p = Round(add, add.Height / 2)) using (SolidBrush b = new SolidBrush(Color.FromArgb(Hover && hot == 1000 ? 66 : 36, ink))) G.FillPath(b, p); Str("+   Add a task", new RectangleF(add.X + 14 * u, add.Y, add.Width - 20 * u, add.Height), 13.5f * u, FontStyle.Bold, ink, StringAlignment.Near);
        }
    }

    // Three lines straight on the wallpaper, in time with the song.
    class DeskLyrics2 : DeskText
    {
        readonly System.Windows.Forms.Timer beat2 = new System.Windows.Forms.Timer();
        public DeskLyrics2() : base("lyrics") { beat2.Interval = 200; beat2.Tick += delegate { try { Lyrics.Watch(NowPlaying.Current); if (InView()) Second(false); } catch (Exception e) { Program.Log(e); } }; beat2.Start(); }
        protected override void Dispose(bool d) { beat2.Dispose(); base.Dispose(d); }
        protected override SizeF Natural() { return new SizeF(820, 150); }
        protected override bool Wanted() { Song s = NowPlaying.Current; return s != null && s.Playing && (Lyrics.Has || Lyrics.State != ""); }
        protected override string Key() { return Lyrics.State + Lyrics.Line(-1) + "\n" + Lyrics.Line(0) + "\n" + Lyrics.Line(1); }
        protected override void Extra(ToolStripItemCollection m) { FontMenu(m); }
        protected override void Paint2()
        {
            Color far = Color.FromArgb(225, 255, 255, 255); Heavy2 = 3.2f;
            if (!Lyrics.Has) { Line(Lyrics.State, 48 * U, 40 * U, 22 * U, Words, FontStyle.Regular, far, far, false); return; }
            Line(Lyrics.Line(-1), 4 * U, 34 * U, 20 * U, Words, FontStyle.Regular, far, far, false);
            Line(Lyrics.Line(0), 42 * U, 58 * U, 36 * U, Words, FontStyle.Bold, Desk.Ink1, Desk.Ink2, false);
            Line(Lyrics.Line(1), 106 * U, 34 * U, 20 * U, Words, FontStyle.Regular, far, far, false);
        }
    }

    // ---------------------------------------------------------------- A record that turns with the music, and the line that shows how far the song is
    static class Record
    {
        static float turn; static int at;
        public static string Clock(double s) { int v = (int)Math.Max(0, s); return v / 60 + ":" + (v % 60).ToString("00"); }
        public static void Draw(Graphics g, Song s, RectangleF r, float a, Color acc)
        {
            int now = Environment.TickCount, step = Math.Min(200, Math.Max(0, now - at)); at = now;
            if (s != null && s.Playing) turn = (turn + step * 0.075f) % 360;
            float u = r.Width, cx = r.X + u / 2, cy = r.Y + u / 2; int al = (int)(255 * a);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(al, 14, 14, 18))) g.FillEllipse(b, r);
            for (int i = 0; i < 4; i++) using (Pen p = new Pen(Color.FromArgb(al * 26 / 255, 255, 255, 255), Math.Max(0.7f, u * 0.009f))) { float q = u * (0.46f - i * 0.045f); g.DrawEllipse(p, cx - q, cy - q, q * 2, q * 2); }
            for (int i = 0; i < 2; i++) using (Pen p = new Pen(Color.FromArgb(al * 34 / 255, 255, 255, 255), u * 0.15f)) g.DrawArc(p, r.X + u * .1f, r.Y + u * .1f, u * .8f, u * .8f, turn + 200 + i * 180, 34);       // light on the grooves
            RectangleF m = new RectangleF(cx - u * .27f, cy - u * .27f, u * .54f, u * .54f);
            if (s != null && s.Art != null)
                using (TextureBrush b = new TextureBrush(s.Art))
                {
                    b.TranslateTransform(cx, cy); b.RotateTransform(turn); b.ScaleTransform(m.Width / 128f, m.Height / 128f); b.TranslateTransform(-64, -64); g.FillEllipse(b, m);
                    if (a < 1) using (SolidBrush d = new SolidBrush(Color.FromArgb((int)(255 * (1 - a)), 10, 11, 16))) g.FillEllipse(d, m);
                }
            else
            {
                using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(m, 1, 1), Color.FromArgb(al, acc), Color.FromArgb(al, Theme.Second(acc)), turn)) g.FillEllipse(b, m);
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(al, 14, 14, 18))) g.FillEllipse(b, cx - u * .045f, cy - u * .045f, u * .09f, u * .09f);
            using (Pen p = new Pen(Color.FromArgb(al * 60 / 255, 255, 255, 255), Math.Max(1, u * .012f))) g.DrawEllipse(p, r);
        }
        public static void Progress(Graphics g, RectangleF r, float f, bool playing, Color done, Color rest, float px)
        {
            float cy = r.Y + r.Height / 2, x1 = r.X + r.Width * Math.Max(0, Math.Min(1, f)), amp = playing ? 3.2f * px : 0, ph = Environment.TickCount / 260f;
            using (Pen p = new Pen(rest, 3 * px)) { p.StartCap = p.EndCap = LineCap.Round; if (r.Right - x1 > 4 * px) g.DrawLine(p, x1 + 2 * px, cy, r.Right, cy); }
            int n = Math.Max(2, (int)((x1 - r.X) / (2 * px))); PointF[] w = new PointF[n + 1];
            for (int i = 0; i <= n; i++) { float x = r.X + (x1 - r.X) * i / n, e = Math.Min(1, Math.Min(x - r.X, x1 - x) / (10 * px)); w[i] = new PointF(x, cy + amp * e * (float)Math.Sin(x / (3.4f * px) - ph)); }
            using (Pen p = new Pen(done, 3 * px)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; if (x1 - r.X > 1) g.DrawLines(p, w); }
            using (SolidBrush b = new SolidBrush(done)) g.FillEllipse(b, x1 - 5 * px, cy - 5 * px, 10 * px, 10 * px);
        }
    }

    // ---------------------------------------------------------------- Drawn here rather than taken from a font: the handwritten hello and the round digits
    static class Hand
    {
        static PointF[] hello;
        public static void Hello(Graphics g, RectangleF r, float part, Color c)
        {
            if (hello == null)
                using (GraphicsPath p = new GraphicsPath())
                {
                    float[] q = { 0,.15f, .5f,.4f,1,1.4f,.95f,1.9f, .92f,2.25f,.62f,2.15f,.6f,1.7f, .55f,1.1f,.5f,.5f,.45f,0, .5f,.6f,.8f,1.05f,1.05f,1, 1.3f,.95f,1.1f,.3f,1.15f,.1f, 1.2f,-.05f,1.45f,0,1.65f,.3f,
                                  1.9f,.5f,2.3f,.72f,2.22f,.95f, 2.12f,1.12f,1.7f,.98f,1.75f,.45f, 1.8f,-.06f,2.2f,-.06f,2.5f,.3f, 2.9f,.8f,3.2f,1.5f,3.12f,1.95f, 3.02f,2.25f,2.75f,1.95f,2.75f,1.3f, 2.75f,.6f,2.75f,0,3,0, 3.2f,0,3.3f,.2f,3.4f,.35f,
                                  3.8f,.85f,4.1f,1.5f,4.02f,1.95f, 3.92f,2.25f,3.65f,1.95f,3.65f,1.3f, 3.65f,.6f,3.65f,0,3.9f,0, 4.15f,0,4.3f,.25f,4.38f,.5f, 4.45f,.75f,4.65f,1,4.92f,1, 5.3f,1,5.38f,.6f,5.3f,.35f, 5.18f,0,4.75f,-.1f,4.55f,.15f, 4.35f,.45f,4.5f,.98f,4.95f,1, 5.2f,1,5.4f,.9f,5.6f,.98f };
                    PointF[] b = new PointF[q.Length / 2]; for (int i = 0; i < b.Length; i++) b[i] = new PointF(q[i * 2], 2.2f - q[i * 2 + 1]);
                    p.AddBeziers(b); p.Flatten(null, 0.004f); hello = p.PathPoints;
                }
            float k = Math.Min(r.Width / 5.6f, r.Height / 2.3f), ox = r.X + (r.Width - 5.6f * k) / 2, oy = r.Y + (r.Height - 2.25f * k) / 2, all = 0;
            for (int i = 1; i < hello.Length; i++) all += Far(hello[i - 1], hello[i]);
            float left = all * Math.Max(0, Math.Min(1, part)); List<PointF> o = new List<PointF>(); o.Add(new PointF(ox + hello[0].X * k, oy + hello[0].Y * k));
            for (int i = 1; i < hello.Length && left > 0; i++)
            {
                float d = Far(hello[i - 1], hello[i]), f = d <= 0 ? 1 : Math.Min(1, left / d); left -= d;
                o.Add(new PointF(ox + (hello[i - 1].X + (hello[i].X - hello[i - 1].X) * f) * k, oy + (hello[i - 1].Y + (hello[i].Y - hello[i - 1].Y) * f) * k));
            }
            if (o.Count > 1) using (Pen p = new Pen(c, k * 0.2f)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLines(p, o.ToArray()); }
        }
        static float Far(PointF a, PointF b) { float x = a.X - b.X, y = a.Y - b.Y; return (float)Math.Sqrt(x * x + y * y); }

        // Turns curves into short straight steps and drops points that sit on top of each other, which would leave little spikes.
        public static void Even(GraphicsPath p)
        {
            if (p.PointCount == 0) return;
            p.Flatten(null, 0.12f); PointF[] a = p.PathPoints; byte[] t = p.PathTypes; p.Reset(); List<PointF> l = new List<PointF>();
            for (int i = 0; i <= a.Length; i++)
            {
                if (i == a.Length || (t[i] & 7) == 0)
                {
                    if (l.Count > 1) { bool ring = (t[i - 1] & 0x80) != 0; if (ring && l.Count > 3 && Far(l[0], l[l.Count - 1]) < 0.8f) l.RemoveAt(l.Count - 1); p.StartFigure(); p.AddLines(l.ToArray()); if (ring) p.CloseFigure(); }
                    l.Clear(); if (i == a.Length) break;
                }
                if (l.Count > 1 && Far(l[l.Count - 1], a[i]) < 0.8f) continue;
                l.Add(a[i]);
            }
        }

        // The middle line of a digit in a box w wide and h tall; a thick round pen gives it its body.
        public static void Digit(GraphicsPath p, char c, float x, float y, float w, float h)
        {
            float d = w, r = w / 2, b = y + h, m = y + h * .5f; p.StartFigure();
            switch (c)
            {
                case '0': p.AddArc(x, y, d, d, 180, 180); p.AddArc(x, b - d, d, d, 0, 180); p.CloseFigure(); break;
                case '1': p.AddLine(x + w * .12f, y + h * .13f, x + w * .62f, y); p.AddLine(x + w * .62f, y, x + w * .62f, b); break;
                case '2': p.AddArc(x, y, d, d, 180, 180); p.AddBezier(x + w, y + r, x + w, y + h * .52f, x, y + h * .66f, x, b); p.AddLine(x, b, x + w, b); break;
                case '3': p.AddArc(x, y, d, d, 180, 180); p.AddArc(x, m - d, d, d, 0, 90); p.StartFigure(); p.AddArc(x, m, d, d, 270, 90); p.AddArc(x, b - d, d, d, 0, 180); break;
                case '4': p.AddLine(x + w * .60f, y, x, y + h * .70f); p.AddLine(x, y + h * .70f, x + w * 1.06f, y + h * .70f); p.StartFigure(); p.AddLine(x + w * .76f, y + h * .44f, x + w * .76f, b); break;
                case '5': p.AddLine(x + w * .96f, y, x, y); p.AddLine(x, y, x, y + h * .44f); p.AddBezier(x, y + h * .44f, x + w * .2f, y + h * .36f, x + w, y + h * .36f, x + w, y + h * .62f); p.AddArc(x, b - d, d, d, 0, 180); break;
                case '6': p.AddArc(x, y, d, d, 0, -180); p.AddArc(x, b - d, d, d, 180, -180); p.AddArc(x, y + h * .42f, d, d, 0, -180); break;
                case '7': p.AddLine(x, y, x + w, y); p.AddLine(x + w, y, x + w * .30f, b); break;
                case '8': p.AddArc(x, y, d, d, 180, 180); p.AddArc(x, m - d, d, d, 0, 180); p.CloseFigure(); p.StartFigure(); p.AddArc(x, m, d, d, 180, 180); p.AddArc(x, b - d, d, d, 0, 180); p.CloseFigure(); break;
                case '9': p.AddArc(x, b - d, d, d, 180, -180); p.AddArc(x, y, d, d, 0, -180); p.AddArc(x, y + h * .58f - d, d, d, 180, -180); break;
                case ':': p.AddLine(x, y + h * .34f, x, y + h * .34f + .01f); p.StartFigure(); p.AddLine(x, y + h * .68f, x, y + h * .68f + .01f); break;
            }
        }
    }

    // ---------------------------------------------------------------- Full-screen launcher
    class AppEntry
    {
        public string Name, Target; public Bitmap Icon; public bool Asked; public RectangleF Rect;
    }

    class Launcher : Form
    {
        readonly App app;
        readonly float D;
        readonly System.Windows.Forms.Timer frame = new System.Windows.Forms.Timer();
        List<AppEntry> all = new List<AppEntry>(), show = new List<AppEntry>();
        string query = "";
        int selected, cols = 6;
        float scroll, scrollGoal, maxScroll;
        Bitmap back;
        bool loading, closing, menu;
        DateTime loadedAt = DateTime.MinValue;
        RectangleF gridBox;
        readonly RectangleF[] hot = new RectangleF[7];         // three media buttons, four power buttons
        static readonly string[] PowerNames = { "Lock", "Sleep", "Restart", "Shut down" };

        public Launcher(App a)
        {
            app = a;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) D = g.DpiX / 96f;
            Text = "SKDock Launcher";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false; TopMost = true; KeyPreview = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Color.Black;
            Opacity = 0;
            frame.Interval = 15;
            frame.Tick += delegate { Frame(); };
            IntPtr make = Handle; GC.KeepAlive(make);
        }

        int P(float v) { return (int)Math.Round(v * D); }

        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; return p; } }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312) app.Key((int)m.WParam);
            base.WndProc(ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Keys2();
        }

        // All shortcuts are Ctrl + Alt + something.
        public void Keys2()
        {
            for (int i = 1; i < 40; i++) Native.UnregisterHotKey(Handle, i);
            Native.RegisterHotKey(Handle, 1, 1 | 2 | 0x4000, 0x20);                    // Space: all apps
            if (!Settings.Shortcuts) return;
            for (int i = 0; i < 9; i++) Native.RegisterHotKey(Handle, 11 + i, 1 | 2 | 0x4000, (uint)(0x31 + i));   // 1 to 9
            Native.RegisterHotKey(Handle, 21, 1 | 2 | 0x4000, 0x54);                   // T: arrange windows
            Native.RegisterHotKey(Handle, 22, 1 | 2 | 0x4000, 0x5A);                   // Z: put them back
            Native.RegisterHotKey(Handle, 23, 1 | 2 | 0x4000, 0x42);                   // B: Windows taskbar for a moment
            Native.RegisterHotKey(Handle, 33, 1 | 2 | 0x4000, 0x4C);                   // L: live wallpaper on or off
            Native.RegisterHotKey(Handle, 31, 1 | 2 | 0x4000, 0x22);                   // Page Down: next wallpaper
            Native.RegisterHotKey(Handle, 32, 1 | 2 | 0x4000, 0x21);                   // Page Up: previous
        }

        DateTime hiddenAt = DateTime.MinValue;
        public void Toggle(bool key = false)
        {
            if (Visible) { Shut(); return; }
            if (!key && (DateTime.Now - hiddenAt).TotalMilliseconds < 250) return;   // the same click that closed it
            compact = Settings.StartStyle >= 1; page = Settings.StartTab; group = null; powerRow = false; hotGroup = hotFile = -1; cellH = P(122); lastMouse = new Point(-1, -1);
            Bounds = compact ? MenuPlace() : Screen.PrimaryScreen.Bounds;
            if (Region != null) { Region.Dispose(); Region = null; }
            if (compact) { using (GraphicsPath rp = GlassWindow.Round(new RectangleF(0, 0, Width, Height), P(24))) Region = new Region(rp); LoadFiles(); }
            query = ""; selected = 0; scroll = scrollGoal = 0; closing = false;
            MakeBack();
            if ((DateTime.Now - loadedAt).TotalMinutes > 5) LoadApps();
            Filter();
            Opacity = 0;
            Show();
            Native.SetForegroundWindow(Handle);
            Activate();
            frame.Start();
        }

        public void Shut() { closing = true; frame.Start(); }
        protected override void OnDeactivate(EventArgs e) { if (Visible && !menu) Shut(); }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Shut(); }
        }

        void Frame()
        {
            double goal = closing ? 0 : 1;
            if (Opacity != goal) Opacity = closing ? Math.Max(0, Opacity - 0.2) : Math.Min(1, Opacity + 0.14);
            if (closing && Opacity <= 0)
            {
                frame.Stop(); hiddenAt = DateTime.Now; Hide();
                if (back != null) { back.Dispose(); back = null; }
                if (Settings.RamSaver && !loading)
                {
                    foreach (AppEntry e in all) if (e.Icon != null) e.Icon.Dispose();
                    foreach (AppEntry e in pinned) if (e.Icon != null && !all.Contains(e)) e.Icon.Dispose(); pinned.Clear(); groups.Clear();
                    all.Clear(); show.Clear(); loadedAt = DateTime.MinValue;
                }
                App.Tidy();
                return;
            }
            if (DockWindow.Step(ref scroll, scrollGoal, 0.25f)) Invalidate();
            if (!compact && DateTime.Now.Second != lastSecond) { lastSecond = DateTime.Now.Second; Invalidate(); }
        }
        int lastSecond = -1;

        void MakeBack()
        {
            Theme t = Theme.Current;
            bool oled = t.Name == "OLED black" && Settings.Tint < 0 || Settings.Black > 0;
            back = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(back))
            {
                g.Clear(oled ? Color.Black : Color.FromArgb(18, 21, 34));
                if (oled) return;
                g.InterpolationMode = InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.Half;
                using (Bitmap w = Wallpaper.Frosted(Bounds, P(Settings.Blur))) if (w != null) g.DrawImage(w, new Rectangle(0, 0, w.Width * Wallpaper.Shrink, w.Height * Wallpaper.Shrink));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(150, 8, 10, 18))) g.FillRectangle(b, 0, 0, Width, Height);
            }
        }

        // ------------------------------------------------ the compact Start menu: tabs, groups, recent files
        class FileRow { public string Name, Path; public DateTime When; public RectangleF Rect; }
        bool compact, powerRow; int page; string group; float cellH; volatile List<FileRow> files = new List<FileRow>();
        readonly RectangleF[] tabBox = new RectangleF[4], pw = new RectangleF[4]; RectangleF gearBox, powerBox, groupBack;
        class Group { public string Name; public List<AppEntry> Apps = new List<AppEntry>(); public RectangleF Rect; }
        List<Group> groups = new List<Group>(); List<AppEntry> pinned = new List<AppEntry>(); int hotGroup = -1, hotFile = -1;
        static readonly string[] Pages = { "All apps", "Pinned", "Groups", "Files" };
        static readonly string[] GroupNames = { "AI", "Games", "Media", "Photos and video", "Developer", "Internet", "Work", "Tools" };
        static readonly string[] GroupWords =
        {
            "chatgpt|claude|copilot|gemini|perplexity|ollama|lm studio|deepseek|grok|cursor|jan",
            "games?|xbox|steam|epic|solitaire|minecraft|valorant|roblox|riot|ubisoft|battle\\.net|rockstar|bluestacks|chess",
            "spotify|music|vlc|media player|movies|netflix|prime video|youtube|sound recorder|voice recorder|itunes|podcasts?|wynk|gaana|jiosaavn|hotstar|jiohotstar|audacity",
            "photos?|paint|camera|snipping|clipchamp|premiere|photoshop|lightroom|canva|obs|figma|blender|video editor|capcut|gimp|illustrator|inkscape|davinci|kinemaster|filmora|3d viewer",
            "visual studio|vs code|code|git|github|python|idle|node|node\\.js|terminal|powershell|command prompt|android studio|arduino|matlab|docker|java|jupyter|anaconda|spyder|ltspice|proteus|vivado|keil|multisim|postman|wsl|ubuntu|mysql|sql|notepad\\+\\+|pycharm|intellij|eclipse|octave|gnu radio|kicad|esp",
            "chrome|edge|firefox|brave|opera|vivaldi|whatsapp|telegram|discord|zoom|teams|mail|instagram|facebook|messenger|skype|phone link|remote desktop|quick assist|anydesk|teamviewer|x|linkedin|internet explorer|browser|qbittorrent|utorrent",
            "word|excel|powerpoint|onenote|outlook|office|microsoft 365|acrobat|adobe reader|pdf|notion|notepad|sticky notes|calendar|to do|google drive|onedrive|dropbox|calculator|libreoffice|publisher|slides|docs|sheets|journal|wordpad|wps|evernote|obsidian|clock"
        };

        void Sort2()
        {
            Group[] g = new Group[GroupNames.Length]; for (int i = 0; i < g.Length; i++) { g[i] = new Group(); g[i].Name = GroupNames[i]; }
            foreach (AppEntry e in all)
            {
                int k = 0; string n = e.Name.ToLower();
                while (k < GroupWords.Length && !Regex.IsMatch(n, @"(?<![a-z0-9])(" + GroupWords[k] + @")(?![a-z0-9])")) k++;
                g[k].Apps.Add(e);
            }
            groups = new List<Group>(); foreach (Group x in g) if (x.Apps.Count > 0) groups.Add(x);
            // pinned apps borrow the icon of the same installed app
            List<AppEntry> p = new List<AppEntry>();
            foreach (string t in Settings.Pins)
            {
                AppEntry e = all.Find(delegate(AppEntry a) { return string.Equals(a.Target, t, StringComparison.OrdinalIgnoreCase) || a.Name == Shell.NameOf(t); });
                if (e == null) { e = pinned.Find(delegate(AppEntry a) { return a.Target == t; }); if (e == null) { e = new AppEntry(); e.Name = Shell.NameOf(t); e.Target = t; } }
                p.Add(e);
            }
            pinned = p;
        }

        void LoadFiles()
        {
            Thread t = new Thread(delegate()
            {
                List<FileRow> r = new List<FileRow>();
                try
                {
                    foreach (FileInfo f in new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)).GetFiles("*.lnk"))
                    {
                        string n = Path.GetFileNameWithoutExtension(f.Name), x = Path.GetExtension(n); if (x.Length < 2 || x.Length > 6 || x.IndexOf(' ') >= 0 || n.StartsWith("ms-")) continue;    // folders have no ending
                        FileRow w = new FileRow(); w.Name = n; w.Path = f.FullName; w.When = f.LastWriteTime; r.Add(w);
                    }
                    r.Sort(delegate(FileRow a, FileRow b) { return b.When.CompareTo(a.When); });
                    if (r.Count > 14) r.RemoveRange(14, r.Count - 14);
                }
                catch (Exception e) { Program.Log(e); }
                files = r; Post(delegate { if (Visible) Invalidate(); });
            });
            t.IsBackground = true; t.Start();
        }

        // Sits right above the dock, or beside it when the dock is on another edge.
        Rectangle MenuPlace()
        {
            Rectangle s = Screen.PrimaryScreen.Bounds, f = DockWindow.WithoutDock(s); int w = Math.Min(P(640), s.Width - P(20)), h = Math.Min(P(640), f.Height - P(24)), g = P(10);
            int x = Settings.Edge == 1 ? f.X + g : Settings.Edge == 2 ? f.Right - w - g : s.X + (s.Width - w) / 2, y = Settings.Edge == 3 ? f.Y + g : f.Bottom - h - g;
            return new Rectangle(x, y, w, h);
        }

        void PaintMenu(Graphics g)
        {
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(190, 196, 212); float m = P(20), w = Width - m * 2, y = P(18); string q = query.Trim();
            using (GraphicsPath p = GlassWindow.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), P(24))) using (Pen n = new Pen(Color.FromArgb(70, 255, 255, 255), Math.Max(1, D))) g.DrawPath(n, p);

            RectangleF sb = new RectangleF(m, y, w, P(42));
            Card(g, sb, P(21), 26);
            using (Pen p = new Pen(dim, 2 * D)) { g.DrawEllipse(p, sb.X + P(17), sb.Y + P(13), P(12), P(12)); g.DrawLine(p, sb.X + P(28), sb.Y + P(24), sb.X + P(33), sb.Y + P(29)); }
            Str(g, query == "" ? "Search apps or the web, or type a sum" : query + "|", new RectangleF(sb.X + P(44), sb.Y, sb.Width - P(60), sb.Height), 15, FontStyle.Regular, query == "" ? dim : Color.White, StringAlignment.Near);
            y += P(54);

            for (int i = 0; i < 4; i++)
            {
                RectangleF t = new RectangleF(m + i * (w + P(6)) / 4, y, (w + P(6)) / 4 - P(6), P(32)); tabBox[i] = t; bool on = q == "" && page == i;
                using (GraphicsPath p = GlassWindow.Round(t, P(16))) using (SolidBrush b = new SolidBrush(on ? acc : Color.FromArgb(t.Contains(lastMouse) ? 40 : 14, 255, 255, 255))) g.FillPath(b, p);
                Str(g, Pages[i], t, 13, on ? FontStyle.Bold : FontStyle.Regular, on ? (acc.GetBrightness() > 0.55f ? Color.FromArgb(12, 14, 24) : Color.White) : Color.White, StringAlignment.Center);
            }
            y += P(44);
            float foot = Height - P(62); groupBack = RectangleF.Empty;
            foreach (Group x in groups) x.Rect = RectangleF.Empty; List<FileRow> fl = files; foreach (FileRow f in fl) f.Rect = RectangleF.Empty;

            if (q == "" && page == 3)
            {
                gridBox = RectangleF.Empty; maxScroll = 0;
                Files(g, fl, m, y, w, foot - y, 14, dim);
                if (fl.Count == 0) Str(g, "No recent files", new RectangleF(m, y, w, foot - y), 16, FontStyle.Regular, dim, StringAlignment.Center);
            }
            else
            {
                bool rec = q == "" && group == null && fl.Count > 0; float end = rec ? foot - P(136) : foot - P(6);
                if (q == "" && page == 2 && group != null)
                {
                    groupBack = new RectangleF(m, y, P(200), P(30));
                    using (Pen p = new Pen(Color.White, 2 * D)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLines(p, new PointF[] { new PointF(m + P(14), y + P(9)), new PointF(m + P(8), y + P(15)), new PointF(m + P(14), y + P(21)) }); }
                    Str(g, group, new RectangleF(m + P(26), y, P(300), P(30)), 16, FontStyle.Bold, Color.White, StringAlignment.Near); y += P(36);
                }
                if (q == "" && page == 2 && group == null)
                {
                    gridBox = RectangleF.Empty; maxScroll = 0; float cw = w / 4, ch = Math.Min(P(134), (end - y) / 2);
                    for (int i = 0; i < groups.Count; i++) GroupTile(g, groups[i], new RectangleF(m + i % 4 * cw, y + i / 4 * ch, cw, ch), i == hotGroup, acc);
                    if (groups.Count == 0) Str(g, loading ? "Finding your apps..." : "No apps found", new RectangleF(m, y, w, end - y), 16, FontStyle.Regular, dim, StringAlignment.Center);
                }
                else Grid(g, m, y, w, end - y, dim, acc);
                if (rec) { Str(g, "Recent files", new RectangleF(m + P(4), end + P(4), w, P(24)), 13, FontStyle.Bold, Color.White, StringAlignment.Near); Files(g, fl, m, end + P(32), w, P(92), 4, dim); }
            }

            // who is signed in, settings, power
            using (Pen p = new Pen(Color.FromArgb(34, 255, 255, 255), Math.Max(1, D))) g.DrawLine(p, m, foot, m + w, foot);
            string user = Environment.UserName; RectangleF av = new RectangleF(m, foot + P(13), P(34), P(34));
            for (int i = 0; i < 4; i++) pw[i] = RectangleF.Empty;
            powerBox = new RectangleF(m + w - P(34), av.Y, P(34), P(34)); gearBox = powerRow ? RectangleF.Empty : new RectangleF(powerBox.X - P(42), av.Y, P(34), P(34));
            if (powerRow)
                for (int i = 0; i < 4; i++)
                {
                    float bw = (w - P(44)) / 4; pw[i] = new RectangleF(m + i * bw, av.Y, bw - P(6), P(34));
                    using (GraphicsPath p = GlassWindow.Round(pw[i], P(17))) using (SolidBrush b = new SolidBrush(Color.FromArgb(pw[i].Contains(lastMouse) ? 70 : 32, 255, 255, 255))) g.FillPath(b, p);
                    Str(g, PowerNames[i], pw[i], 13, FontStyle.Regular, Color.White, StringAlignment.Center);
                }
            else
            {
                using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(av, 1, 1), acc, Theme.Second(acc), 45f)) g.FillEllipse(b, av);
                Str(g, user.Length > 0 ? user.Substring(0, 1).ToUpper() : "?", av, 15, FontStyle.Bold, acc.GetBrightness() > 0.55f ? Color.FromArgb(12, 14, 24) : Color.White, StringAlignment.Center);
                Str(g, user, new RectangleF(av.Right + P(10), av.Y, P(300), P(34)), 14, FontStyle.Bold, Color.White, StringAlignment.Near);
                Round2(g, gearBox); float cx = gearBox.X + gearBox.Width / 2, cy = gearBox.Y + gearBox.Height / 2, u = P(6);
                using (Pen p = new Pen(Color.White, 1.8f * D)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawEllipse(p, cx - u * .7f, cy - u * .7f, u * 1.4f, u * 1.4f); for (int i = 0; i < 8; i++) { float s = (float)Math.Sin(i * Math.PI / 4), c = (float)Math.Cos(i * Math.PI / 4); g.DrawLine(p, cx + c * u * .95f, cy + s * u * .95f, cx + c * u * 1.25f, cy + s * u * 1.25f); } }
            }
            Round2(g, powerBox); float px = powerBox.X + powerBox.Width / 2, py = powerBox.Y + powerBox.Height / 2, k = P(6);
            using (Pen p = new Pen(powerRow ? Color.White : Color.FromArgb(255, 128, 128), 2 * D)) { p.StartCap = p.EndCap = LineCap.Round; if (powerRow) { g.DrawLine(p, px - k * .8f, py - k * .8f, px + k * .8f, py + k * .8f); g.DrawLine(p, px - k * .8f, py + k * .8f, px + k * .8f, py - k * .8f); } else { g.DrawArc(p, px - k, py - k * .9f, k * 2, k * 2, -55, 290); g.DrawLine(p, px, py - k * 1.2f, px, py - k * .1f); } }
        }
        void Round2(Graphics g, RectangleF r) { using (SolidBrush b = new SolidBrush(Color.FromArgb(r.Contains(lastMouse) ? 70 : 30, 255, 255, 255))) g.FillEllipse(b, r); }

        void Grid(Graphics g, float x, float y, float w, float h, Color dim, Color acc)
        {
            gridBox = new RectangleF(x, y, w, h); cols = 6; cellH = P(100); float cw = w / cols, ic = P(46);
            maxScroll = Math.Max(0, (show.Count + cols - 1) / cols * cellH - h); scrollGoal = Math.Max(0, Math.Min(maxScroll, scrollGoal)); if (scroll > maxScroll) scroll = maxScroll;
            Region old = g.Clip; g.SetClip(gridBox, CombineMode.Intersect);
            for (int i = 0; i < show.Count; i++)
            {
                AppEntry a = show[i]; a.Rect = new RectangleF(x + i % cols * cw, y + i / cols * cellH - scroll, cw, cellH);
                if (a.Rect.Bottom < y || a.Rect.Y > y + h) continue;
                if (i == selected) Card(g, RectangleF.Inflate(a.Rect, -P(4), -P(3)), P(16), 34);
                Icon2(g, a, new RectangleF(a.Rect.X + (cw - ic) / 2, a.Rect.Y + P(13), ic, ic), acc);
                Str(g, a.Name, new RectangleF(a.Rect.X + P(6), a.Rect.Y + P(66), cw - P(12), P(22)), 12, FontStyle.Regular, Color.White, StringAlignment.Center);
            }
            g.Clip = old; old.Dispose();
            if (show.Count == 0) Str(g, loading ? "Finding your apps..." : query != "" ? "No app matches \"" + query + "\"" : page == 1 ? "Pin apps to the dock and they show here too" : "No apps found", gridBox, 16, FontStyle.Regular, dim, StringAlignment.Center);
            if (maxScroll > 0) { float bh = h * h / (maxScroll + h); using (GraphicsPath p = GlassWindow.Round(new RectangleF(x + w + P(7), y + (h - bh) * scroll / maxScroll, P(4), bh), P(2))) using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) g.FillPath(b, p); }
        }

        void Icon2(Graphics g, AppEntry a, RectangleF r, Color acc)
        {
            if (a.Icon != null) { g.DrawImage(a.Icon, r); return; }
            using (GraphicsPath p = GlassWindow.Round(r, r.Width * .24f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(a.Asked ? 200 : 40, acc))) g.FillPath(b, p);
            if (a.Asked) Str(g, a.Target.StartsWith("http") ? "?" : a.Name.Substring(0, 1).ToUpper(), r, r.Width / D * .44f, FontStyle.Bold, Color.White, StringAlignment.Center);
        }

        void GroupTile(Graphics g, Group x, RectangleF r, bool hot, Color acc)
        {
            x.Rect = r; float s = Math.Min(P(82), r.Height - P(40)); RectangleF t = new RectangleF(r.X + (r.Width - s) / 2, r.Y + P(6), s, s); if (hot) t.Inflate(P(3), P(3));
            Card(g, t, t.Width * .26f, hot ? 46 : 24); float e = t.Width * .13f, c = (t.Width - e * 2 - t.Width * .08f) / 2;
            for (int i = 0; i < 4 && i < x.Apps.Count; i++) Icon2(g, x.Apps[i], new RectangleF(t.X + e + i % 2 * (c + t.Width * .08f), t.Y + e + i / 2 * (c + t.Width * .08f), c, c), acc);
            Str(g, x.Name, new RectangleF(r.X, r.Y + s + P(10), r.Width, P(22)), 13, FontStyle.Regular, Color.White, StringAlignment.Center);
        }

        void Files(Graphics g, List<FileRow> l, float x, float y, float w, float h, int most, Color dim)
        {
            float rh = P(46), cw = (w - P(8)) / 2;
            for (int i = 0; i < l.Count && i < most; i++)
            {
                FileRow f = l[i]; RectangleF r = new RectangleF(x + i % 2 * (cw + P(8)), y + i / 2 * rh, cw, rh - P(4)); if (r.Bottom > y + h + 1) break;
                f.Rect = r; if (i == hotFile) Card(g, r, P(12), 30);
                string e = Path.GetExtension(f.Name).TrimStart('.').ToUpper(); RectangleF t = new RectangleF(r.X + P(8), r.Y + (r.Height - P(28)) / 2, P(34), P(28));
                using (GraphicsPath p = GlassWindow.Round(t, P(7))) using (SolidBrush b = new SolidBrush(FileColor(e))) g.FillPath(b, p);
                Str(g, e.Length > 4 ? e.Substring(0, 4) : e, new RectangleF(t.X - P(4), t.Y, t.Width + P(8), t.Height), e.Length > 3 ? 9 : 10.5f, FontStyle.Bold, Color.White, StringAlignment.Center);
                Str(g, Path.GetFileNameWithoutExtension(f.Name), new RectangleF(t.Right + P(9), r.Y + P(2), r.Right - t.Right - P(14), P(21)), 12.5f, FontStyle.Bold, Color.White, StringAlignment.Near);
                Str(g, f.When.Date == DateTime.Today ? "Today, " + f.When.ToString(Settings.Hours24 ? "HH:mm" : "h:mm tt") : f.When.ToString("d MMM"), new RectangleF(t.Right + P(9), r.Y + P(21), r.Right - t.Right - P(14), P(18)), 11, FontStyle.Regular, dim, StringAlignment.Near);
            }
        }
        static Color FileColor(string e)
        {
            switch (e)
            {
                case "PDF": return Color.FromArgb(214, 54, 54);
                case "DOC": case "DOCX": case "TXT": case "RTF": return Color.FromArgb(44, 104, 214);
                case "XLS": case "XLSX": case "CSV": return Color.FromArgb(28, 140, 84);
                case "PPT": case "PPTX": return Color.FromArgb(214, 92, 36);
                case "PNG": case "JPG": case "JPEG": case "WEBP": case "GIF": case "HEIC": return Color.FromArgb(142, 82, 220);
                case "MP4": case "MKV": case "MOV": case "MP3": case "WAV": return Color.FromArgb(206, 58, 134);
                case "ZIP": case "RAR": case "7Z": return Color.FromArgb(168, 124, 30);
            }
            return Color.FromArgb(84, 96, 122);
        }

        void OpenPage(int i) { page = Settings.StartTab = i; group = null; query = ""; scroll = 0; Filter(); }

        bool MenuClick(Point p)
        {
            for (int i = 0; i < 4; i++) if (tabBox[i].Contains(p)) { OpenPage(i); return true; }
            if (groupBack.Contains(p)) { group = null; scroll = 0; Filter(); return true; }
            if (query.Trim() == "") foreach (Group x in groups) if (x.Rect.Contains(p)) { group = x.Name; hotGroup = -1; scroll = 0; Filter(); return true; }
            foreach (FileRow f in files) if (f.Rect.Contains(p)) { Shut(); Shell.OpenSoon(f.Path, f.Name); return true; }
            if (gearBox.Contains(p)) { Shut(); app.OpenSettings(); return true; }
            if (powerBox.Contains(p)) { powerRow = !powerRow; Invalidate(); return true; }
            for (int i = 0; i < 4; i++) if (pw[i].Contains(p)) { Power(i); return true; }
            return true;                                        // an empty part of the menu keeps it open
        }
        void MenuMove(Point p)
        {
            int a = -1, b = -1; for (int i = 0; i < groups.Count; i++) if (groups[i].Rect.Contains(p)) a = i; List<FileRow> l = files; for (int i = 0; i < l.Count; i++) if (l[i].Rect.Contains(p)) b = i;
            int z = a * 100 + b * 7; foreach (RectangleF r in tabBox) z = z * 2 + (r.Contains(p) ? 1 : 0); foreach (RectangleF r in pw) z = z * 2 + (r.Contains(p) ? 1 : 0); z = z * 4 + (gearBox.Contains(p) ? 1 : 0) + (powerBox.Contains(p) ? 2 : 0);
            hotGroup = a; hotFile = b; if (z != hotSum) { hotSum = z; Invalidate(); }
        }
        int hotSum;

        // ------------------------------------------------ apps
        void LoadApps()
        {
            if (loading) return;
            loading = true;
            Thread t = new Thread(delegate()
            {
                List<AppEntry> r = Shell.InstalledApps();
                Post(delegate
                {
                    foreach (AppEntry e in r) foreach (AppEntry o in all) if (o.Target == e.Target) { e.Icon = o.Icon; e.Asked = o.Asked; }
                    all = r; loading = false; loadedAt = DateTime.Now; Filter();
                });
                foreach (AppEntry e in r)
                {
                    if (e.Asked) continue;
                    AppEntry x = e;
                    Bitmap b = Shell.GetIcon(x.Target, P(60));
                    x.Asked = true;
                    Post(delegate { if (!all.Contains(x)) { if (b != null) b.Dispose(); return; } x.Icon = b; if (Visible) { if (compact) Invalidate(); else Invalidate(Rectangle.Round(RectangleF.Inflate(x.Rect, 2, 2))); } });
                }
                foreach (AppEntry e in pinned)                  // pins that are not in the list of apps
                {
                    if (e.Asked) continue; AppEntry x = e; Bitmap b = Shell.GetIcon(x.Target, P(60)); x.Asked = true; Post(delegate { x.Icon = b; if (Visible) Invalidate(); });
                }
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }
        void Post(Action a) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }

        void Filter()
        {
            string q = query.Trim().ToLower(); if (compact) Sort2();
            List<AppEntry> starts = new List<AppEntry>(), has = new List<AppEntry>();
            foreach (AppEntry e in all)
            {
                string n = e.Name.ToLower();
                if (q == "" || n.StartsWith(q)) starts.Add(e);
                else if (n.Contains(q)) has.Add(e);
            }
            starts.AddRange(has);
            if (q != "")
            {
                string sum = Sums.Try(q);
                if (sum != null) { AppEntry a = new AppEntry(); a.Name = "= " + sum; a.Target = "copy:" + sum; a.Asked = true; starts.Insert(0, a); }
                string[] sites = { "https://www.google.com/search?q=", "https://www.bing.com/search?q=", "https://duckduckgo.com/?q=" };
                AppEntry w = new AppEntry(); w.Name = "Search the web"; w.Target = sites[Settings.SearchWith] + Uri.EscapeDataString(query.Trim()); w.Asked = true;
                starts.Add(w);
            }
            if (compact && q == "")
            {
                if (page == 1) starts = new List<AppEntry>(pinned);
                else if (page == 2) { Group x = groups.Find(delegate(Group y) { return y.Name == group; }); starts = x == null ? new List<AppEntry>() : new List<AppEntry>(x.Apps); }
                else if (page == 3) starts = new List<AppEntry>();
            }
            show = starts; selected = 0; scrollGoal = 0;
            Invalidate();
        }

        void Run(AppEntry e)
        {
            Shut();
            if (e.Target.StartsWith("copy:")) { try { Clipboard.SetText(e.Target.Substring(5)); } catch { } app.Notch.Flash(-1, "Copied " + e.Target.Substring(5), -1); return; }
            Shell.OpenSoon(e.Target, e.Name);
        }

        // ------------------------------------------------ drawing
        void Str(Graphics g, string s, RectangleF r, float px, FontStyle st, Color c, StringAlignment al)
        {
            using (Font f = new Font("Segoe UI", px * D, st, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(s, f, b, r, sf);
            }
        }

        static void Card(Graphics g, RectangleF r, float rad, int alpha)
        {
            using (GraphicsPath p = GlassWindow.Round(r, rad))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            using (Pen pen = new Pen(Color.FromArgb(alpha + 14, 255, 255, 255))) { g.FillPath(b, p); g.DrawPath(pen, p); }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (back == null) { g.Clear(Color.Black); return; }
            g.DrawImageUnscaled(back, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            if (compact) { PaintMenu(g); return; }
            Color acc = Theme.Current.Accent, dim = Color.FromArgb(178, 184, 200);

            float side = Math.Min(P(270), Width * 0.21f), m = P(48), top = P(64);
            bool sides = Width >= P(1100);
            float gx = sides ? m + side + P(40) : m, gw = Width - gx * 2;

            // search
            RectangleF sb = new RectangleF(Width / 2f - P(210), top, P(420), P(44));
            Card(g, sb, P(22), 26);
            using (Pen p = new Pen(dim, 2 * D)) { g.DrawEllipse(p, sb.X + P(18), sb.Y + P(14), P(12), P(12)); g.DrawLine(p, sb.X + P(29), sb.Y + P(25), sb.X + P(34), sb.Y + P(30)); }
            Str(g, query == "" ? "Search apps or the web, or type a sum" : query + "|", new RectangleF(sb.X + P(44), sb.Y, sb.Width - P(60), sb.Height), 16, FontStyle.Regular, query == "" ? dim : Color.White, StringAlignment.Near);

            // app grid
            gridBox = new RectangleF(gx, top + P(72), gw, Height - top - P(72) - P(56));
            float cellH = P(122);
            cols = Math.Max(3, (int)(gw / P(128)));
            float cw = gw / cols;
            int rows = (show.Count + cols - 1) / cols;
            maxScroll = Math.Max(0, rows * cellH - gridBox.Height);
            scrollGoal = Math.Max(0, Math.Min(maxScroll, scrollGoal));
            g.SetClip(gridBox);
            for (int i = 0; i < show.Count; i++)
            {
                AppEntry a = show[i];
                a.Rect = new RectangleF(gx + (i % cols) * cw, gridBox.Y + (i / cols) * cellH - scroll, cw, cellH);
                if (a.Rect.Bottom < gridBox.Y || a.Rect.Y > gridBox.Bottom) continue;
                if (i == selected) Card(g, RectangleF.Inflate(a.Rect, -P(6), -P(3)), P(18), 34);
                float ic = P(60);
                RectangleF ir = new RectangleF(a.Rect.X + (cw - ic) / 2, a.Rect.Y + P(14), ic, ic);
                if (a.Icon != null) g.DrawImage(a.Icon, ir);
                else
                {
                    using (GraphicsPath p = GlassWindow.Round(ir, P(14))) using (SolidBrush b = new SolidBrush(Color.FromArgb(a.Asked ? 200 : 40, acc))) g.FillPath(b, p);
                    if (a.Asked) Str(g, a.Target.StartsWith("http") ? "?" : a.Name.Substring(0, 1).ToUpper(), ir, 26, FontStyle.Bold, Color.White, StringAlignment.Center);
                }
                Str(g, a.Name, new RectangleF(a.Rect.X + P(8), a.Rect.Y + P(82), cw - P(16), P(24)), 13, FontStyle.Regular, Color.White, StringAlignment.Center);
            }
            g.ResetClip();
            if (show.Count == 0) Str(g, loading ? "Finding your apps..." : query == "" ? "No apps found" : "No app matches \"" + query + "\"", gridBox, 17, FontStyle.Regular, dim, StringAlignment.Center);
            if (maxScroll > 0)
            {
                float bh = gridBox.Height * gridBox.Height / (maxScroll + gridBox.Height);
                RectangleF bar = new RectangleF(gridBox.Right + P(8), gridBox.Y + (gridBox.Height - bh) * scroll / maxScroll, P(4), bh);
                using (GraphicsPath p = GlassWindow.Round(bar, P(2))) using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) g.FillPath(b, p);
            }
            for (int i = 0; i < 7; i++) hot[i] = RectangleF.Empty;
            if (!sides) return;

            // left: time, month, media
            DateTime now = DateTime.Now;
            float y = gridBox.Y;
            RectangleF c1 = new RectangleF(m, y, side, P(116));
            Card(g, c1, P(22), 18);
            Str(g, now.ToString(Settings.Hours24 ? "HH:mm" : "h:mm"), new RectangleF(m + P(16), y + P(14), side - P(32), P(56)), 48, FontStyle.Bold, Color.White, StringAlignment.Near);
            Str(g, now.ToString("dddd, d MMMM"), new RectangleF(m + P(19), y + P(74), side - P(32), P(24)), 14, FontStyle.Regular, dim, StringAlignment.Near);
            y = c1.Bottom + P(16);
            DateTime first = new DateTime(now.Year, now.Month, 1);
            int lead = ((int)first.DayOfWeek + 6) % 7, days = DateTime.DaysInMonth(now.Year, now.Month), weeks = (lead + days + 6) / 7;
            RectangleF c2 = new RectangleF(m, y, side, P(76) + weeks * P(30));
            Card(g, c2, P(22), 18);
            Str(g, now.ToString("MMMM yyyy"), new RectangleF(m + P(19), y + P(12), side, P(24)), 15, FontStyle.Bold, Color.White, StringAlignment.Near);
            float dw = (side - P(28)) / 7;
            for (int i = 0; i < 7; i++) Str(g, "MTWTFSS".Substring(i, 1), new RectangleF(m + P(14) + i * dw, y + P(40), dw, P(22)), 11, FontStyle.Bold, dim, StringAlignment.Center);
            for (int d = 1; d <= days; d++)
            {
                int k = lead + d - 1;
                RectangleF q = new RectangleF(m + P(14) + (k % 7) * dw, y + P(64) + (k / 7) * P(30), dw, P(28));
                if (d == now.Day) using (SolidBrush b = new SolidBrush(acc)) g.FillEllipse(b, q.X + dw / 2 - P(14), q.Y, P(28), P(28));
                Str(g, d.ToString(), q, 13, d == now.Day ? FontStyle.Bold : FontStyle.Regular, d == now.Day ? Color.FromArgb(12, 14, 24) : Color.White, StringAlignment.Center);
            }
            y = c2.Bottom + P(16);
            Song song = NowPlaying.Current;
            Card(g, new RectangleF(m, y, side, song == null ? P(76) : P(140)), P(22), 18);
            if (song != null)
            {
                NowPlaying.DrawArt(g, song, new RectangleF(m + P(16), y + P(16), P(50), P(50)), P(11), 1, acc);
                Str(g, song.Title, new RectangleF(m + P(76), y + P(18), side - P(90), P(24)), 15, FontStyle.Bold, Color.White, StringAlignment.Near);
                Str(g, song.Artist, new RectangleF(m + P(76), y + P(42), side - P(90), P(20)), 13, FontStyle.Regular, dim, StringAlignment.Near);
                y += P(64);
            }
            for (int i = 0; i < 3; i++)
            {
                RectangleF q = new RectangleF(m + side / 2 - P(72) + i * P(50), y + P(16), P(44), P(44));
                hot[i] = q;
                using (SolidBrush b = new SolidBrush(i == 1 ? acc : Color.FromArgb(34, 255, 255, 255))) g.FillEllipse(b, q);
                float cx = q.X + q.Width / 2, cy = q.Y + q.Height / 2, u = P(9); int s = i == 0 ? -1 : 1;
                using (SolidBrush b = new SolidBrush(i == 1 ? Color.FromArgb(12, 14, 24) : Color.White))
                {
                    float o = i == 1 ? -u * 0.35f : 0;
                    g.FillPolygon(b, new PointF[] { new PointF(cx + o - s * u * 0.6f, cy - u * 0.7f), new PointF(cx + o + s * u * 0.5f, cy), new PointF(cx + o - s * u * 0.6f, cy + u * 0.7f) });
                    if (i == 1) { g.FillRectangle(b, cx + u * 0.4f, cy - u * 0.65f, u * 0.28f, u * 1.3f); g.FillRectangle(b, cx + u * 0.9f, cy - u * 0.65f, u * 0.28f, u * 1.3f); }
                    else g.FillRectangle(b, cx + s * u * 0.62f - u * 0.12f, cy - u * 0.65f, u * 0.28f, u * 1.3f);
                }
            }

            // right: this PC, power
            float rx = Width - m - side; y = gridBox.Y;
            Card(g, new RectangleF(rx, y, side, P(262)), P(22), 18);
            Str(g, "This PC", new RectangleF(rx + P(19), y + P(12), side, P(24)), 15, FontStyle.Bold, Color.White, StringAlignment.Near);
            Meter(g, "CPU", (int)(Stats.Cpu * 100) + "%", Stats.Cpu, rx, y + P(48), side, Color.FromArgb(255, 122, 92));
            Meter(g, "Memory", (int)(Stats.Ram * 100) + "%", Stats.Ram, rx, y + P(98), side, Color.FromArgb(94, 206, 255));
            Meter(g, "Disk", Stats.DiskFree / 1073741824 + " GB free", Stats.Disk, rx, y + P(148), side, Color.FromArgb(120, 226, 150));
            if (Stats.Battery >= 0) Meter(g, Stats.Charging ? "Battery, charging" : "Battery", (int)Math.Round(Stats.Battery * 100) + "%", Stats.Battery, rx, y + P(198), side, Color.FromArgb(255, 200, 88));
            else Str(g, "Down " + Stats.Speed(Stats.Down) + "B/s, up " + Stats.Speed(Stats.Up) + "B/s", new RectangleF(rx + P(19), y + P(204), side - P(38), P(30)), 13, FontStyle.Regular, dim, StringAlignment.Near);
            y += P(278);
            float bw = (side - P(12)) / 2;
            for (int i = 0; i < 4; i++)
            {
                RectangleF q = new RectangleF(rx + (i % 2) * (bw + P(12)), y + (i / 2) * P(58), bw, P(46));
                hot[3 + i] = q;
                Card(g, q, P(16), 18);
                Str(g, PowerNames[i], q, 14, FontStyle.Regular, Color.White, StringAlignment.Center);
            }
        }

        void Meter(Graphics g, string n, string val, float v, float x, float y, float side, Color c)
        {
            RectangleF t = new RectangleF(x + P(19), y, side - P(38), P(22));
            Str(g, n, t, 13, FontStyle.Regular, Color.FromArgb(178, 184, 200), StringAlignment.Near);
            Str(g, val, t, 13, FontStyle.Bold, Color.White, StringAlignment.Far);
            RectangleF r = new RectangleF(t.X, y + P(27), t.Width, P(6));
            using (GraphicsPath p = GlassWindow.Round(r, P(3))) using (SolidBrush b = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillPath(b, p);
            r.Width = Math.Max(P(6), r.Width * Math.Min(1, v));
            using (GraphicsPath p = GlassWindow.Round(r, P(3))) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        // ------------------------------------------------ input
        int At(Point p)
        {
            if (!gridBox.Contains(p)) return -1;
            for (int i = 0; i < show.Count; i++) if (show[i].Rect.Contains(p)) return i;
            return -1;
        }

        Point lastMouse;
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Location == lastMouse) return;
            lastMouse = e.Location; if (compact) MenuMove(e.Location);
            int i = At(e.Location);
            if (i < 0 || i == selected) return;
            if (selected < show.Count) Invalidate(Rectangle.Round(show[selected].Rect));
            selected = i;
            Invalidate(Rectangle.Round(show[i].Rect));
        }
        protected override void OnMouseWheel(MouseEventArgs e) { scrollGoal = Math.Max(0, Math.Min(maxScroll, scrollGoal - e.Delta * D * 1.02f)); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int i = At(e.Location);
            if (e.Button == MouseButtons.Right && i >= 0 && !show[i].Target.StartsWith("copy:") && !show[i].Target.StartsWith("http"))
            {
                AppEntry x = show[i];
                ContextMenuStrip c = new ContextMenuStrip();
                c.Items.Add("Open", null, delegate { Run(x); });
                c.Items.Add("Keep in dock", null, delegate { app.Dock.Pin(x.Target); });
                menu = true;
                c.Closed += delegate { menu = false; BeginInvoke(new Action(c.Dispose)); };
                c.Show(this, e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (i >= 0) { Run(show[i]); return; }
            if (compact && MenuClick(e.Location)) return;
            for (int k = 0; k < 7; k++)
            {
                if (!hot[k].Contains(e.Location)) continue;
                if (k < 3) { NowPlaying.Command(k); Invalidate(); } else Power(k - 3);
                return;
            }
            Shut();
        }

        void Power(int k)
        {
            if (k < 2) { Shut(); SKDock.Power.Do(k); return; }
            menu = true;
            bool yes = MessageBox.Show(this, PowerNames[k] + " this PC now? Save your work first.", "SKDock", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.OK;
            menu = false;
            if (!yes) return;
            SKDock.Power.Do(k);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar) || (e.KeyChar == ' ' && query == "") || query.Length > 40) return;
            query += e.KeyChar; Filter();
        }

        protected override bool ProcessCmdKey(ref Message m, Keys k)
        {
            int n = show.Count;
            switch (k)
            {
                case Keys.Escape: if (query != "") { query = ""; Filter(); } else if (compact && group != null) { group = null; Filter(); } else Shut(); return true;
                case Keys.Back: if (query.Length > 0) { query = query.Substring(0, query.Length - 1); Filter(); } return true;
                case Keys.Enter: if (selected < n) Run(show[selected]); return true;
                case Keys.Tab: if (compact) OpenPage((page + 1) % 4); return true;
                case Keys.Right: Move2(1); return true;
                case Keys.Left: Move2(-1); return true;
                case Keys.Down: Move2(cols); return true;
                case Keys.Up: Move2(-cols); return true;
            }
            return base.ProcessCmdKey(ref m, k);
        }

        void Move2(int by)
        {
            int t = selected + by;
            if (t < 0 || t >= show.Count) return;
            selected = t;
            float y = (t / cols) * cellH;
            if (y < scrollGoal) scrollGoal = y;
            if (y + cellH > scrollGoal + gridBox.Height) scrollGoal = y + cellH - gridBox.Height;
            Invalidate();
        }
    }

    // Listens to what the speakers are playing and splits it into 32 tones for the graphs.
    // The sound is only measured in memory for a moment; nothing is recorded or saved.
    static class Tones
    {
        public const int Count = 32, Size = 1024;
        public static readonly float[] Band = new float[Count];
        public static volatile bool Live;
        static Native.IAudioClient client; static Native.IAudioCaptureClient tap;
        static int channels, rate, at; static readonly float[] ring = new float[Size]; static float[] chunk = new float[0];
        static int retry;

        public static void Pump()
        {
            if (client == null)
            {
                if (retry != 0 && Environment.TickCount - retry < 5000) return;
                retry = Environment.TickCount;
                try { Open(); } catch (Exception e) { if (!logged) { logged = true; Program.Log(e); } Close(); return; }
            }
            try
            {
                int got = 0; uint n;
                tap.GetNextPacketSize(out n);
                while (n > 0)
                {
                    IntPtr data; uint frames, flags; long a, b;
                    tap.GetBuffer(out data, out frames, out flags, out a, out b);
                    int all = (int)frames * channels;
                    if (chunk.Length < all) chunk = new float[all];
                    bool quiet = (flags & 2) != 0;
                    if (!quiet) Marshal.Copy(data, chunk, 0, all);
                    for (int i = 0; i < frames; i++)
                    {
                        float v = 0;
                        if (!quiet) { for (int c = 0; c < channels; c++) v += chunk[i * channels + c]; v /= channels; }
                        ring[at] = v; at = (at + 1) % Size;
                    }
                    got += (int)frames;
                    tap.ReleaseBuffer(frames);
                    tap.GetNextPacketSize(out n);
                }
                float top = 0;
                for (int i = 0; i < Size; i += 4) top = Math.Max(top, Math.Abs(ring[i]));
                int now = Environment.TickCount;
                if (got > 0 && top > 0.00002f) heard = now;
                else if (heard == 0) heard = now;
                else if (now - heard > 1500)                    // silence: is the music coming out somewhere else?
                {
                    heard = now;
                    StringBuilder n2 = reported ? null : new StringBuilder(); float peak;
                    Volume.Loudest(out peak, n2);
                    if (!reported) { reported = true; Program.Note("sound: silent stream, " + channels + " channels at " + rate + ", " + n2); }
                    Close(); if (peak > 0.0005f) retry = 0;     // yes: open that one straight away
                    Mute = peak <= 0.0005f;
                    return;
                }
                Mute = false;
                if (got > 0) Measure(ring, at, rate); else for (int i = 0; i < Count; i++) Band[i] *= 0.85f;
                Live = true;
            }
            catch { Close(); }                                  // the speaker changed: open again on the next round
        }
        static bool logged, reported; static int heard;
        public static volatile bool Mute;

        static void Open()
        {
            client = Volume.Client();
            IntPtr f;
            client.GetMixFormat(out f);
            channels = Marshal.ReadInt16(f, 2); rate = Marshal.ReadInt32(f, 4);
            int bits = Marshal.ReadInt16(f, 14);
            if (bits != 32 || channels < 1) { Marshal.FreeCoTaskMem(f); throw new NotSupportedException("sound format " + bits); }
            client.Initialize(0, 0x20000, 2000000, 0, f, IntPtr.Zero);
            Marshal.FreeCoTaskMem(f);
            Guid g = typeof(Native.IAudioCaptureClient).GUID; object o;
            client.GetService(ref g, out o);
            tap = (Native.IAudioCaptureClient)o;
            client.Start();
        }

        public static void Again() { retry = 0; }
        public static void Close()
        {
            Live = false;
            try { if (client != null) client.Stop(); } catch { }
            try { if (tap != null) Marshal.ReleaseComObject(tap); if (client != null) Marshal.ReleaseComObject(client); } catch { }
            client = null; tap = null; heard = 0; Array.Clear(ring, 0, Size);
            Array.Clear(Band, 0, Count);
        }

        static float loud;
        static readonly float[] re = new float[Size], im = new float[Size];
        public static void Measure(float[] s, int from, int hz)
        {
            for (int i = 0; i < Size; i++) { re[i] = s[(from + i) % Size] * (0.5f - 0.5f * (float)Math.Cos(2 * Math.PI * i / Size)); im[i] = 0; }
            for (int i = 1, j = 0; i < Size; i++)               // fast Fourier transform
            {
                int bit = Size >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { float t = re[i]; re[i] = re[j]; re[j] = t; }
            }
            for (int len = 2; len <= Size; len <<= 1)
            {
                double an = -2 * Math.PI / len; float wr = (float)Math.Cos(an), wi = (float)Math.Sin(an);
                for (int i = 0; i < Size; i += len)
                {
                    float cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int p = i + k, q = p + len / 2;
                        float xr = re[q] * cr - im[q] * ci, xi = re[q] * ci + im[q] * cr;
                        re[q] = re[p] - xr; im[q] = im[p] - xi; re[p] += xr; im[p] += xi;
                        float nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                    }
                }
            }
            float peak = 0; for (int i = 0; i < Size; i++) peak = Math.Max(peak, Math.Abs(s[i]));
            loud = Math.Max(peak, loud * 0.996f); float boost = loud < 0.0004f ? 0 : 20 * (float)Math.Log10(0.6f / Math.Max(0.0015f, loud));       // a song played softly fills the graph too
            double lo = 45, hi = Math.Min(14000, hz / 2 - 1);
            for (int b = 0; b < Count; b++)
            {
                int k0 = (int)(lo * Math.Pow(hi / lo, (double)b / Count) * Size / hz), k1 = Math.Max(k0 + 1, (int)(lo * Math.Pow(hi / lo, (b + 1.0) / Count) * Size / hz));
                float m = 0;
                for (int k = Math.Max(1, k0); k < Math.Max(2, k1) && k < Size / 2; k++) m = Math.Max(m, re[k] * re[k] + im[k] * im[k]);
                float db = 10 * (float)Math.Log10(m / (Size * Size / 16f) + 1e-9f) + b * 0.45f + boost;      // high tones are naturally quieter
                float v = Math.Max(0, Math.Min(1, (db + 62) / 56));
                Band[b] += (v - Band[b]) * (v > Band[b] ? 0.75f : 0.16f);
            }
        }
    }

    static class Power
    {
        public static readonly string[] Names = { "Lock", "Sleep", "Restart", "Shut down" };
        public static void Do(int k)
        {
            if (k == 0) { Native.LockWorkStation(); return; }
            if (k == 1) { Application.SetSuspendState(PowerState.Suspend, false, false); return; }
            ProcessStartInfo p = new ProcessStartInfo("shutdown.exe", k == 2 ? "/r /t 0" : "/s /t 0");
            p.CreateNoWindow = true; p.UseShellExecute = false;
            using (Process.Start(p)) { }
        }
    }

    // ---------------------------------------------------------------- How loud the PC is right now, for the music bars
    static class Loudness
    {
        public static volatile float Level;
        public static volatile bool Wanted;                    // nobody watching: do almost nothing
        public static volatile bool WantedGraph;
        public static volatile bool WantedHere;                // the same, for the home screen player
        public static volatile float Volume = -1;

        public static void Start()
        {
            Native.IAudioEndpointVolume knob = null; int knobAt = 0;
            App.Background("SKDock volume", ApartmentState.MTA, 180, delegate
            {
                if (!Settings.Popups) { knob = null; Volume = -1; Thread.Sleep(1000); return; }
                try
                {
                    if (knob == null || Environment.TickCount - knobAt > 10000) { knob = SKDock.Volume.Get(); knobAt = Environment.TickCount; }
                    float v; knob.GetMasterVolumeLevelScalar(out v); Volume = v;
                }
                catch { knob = null; Volume = -1; Thread.Sleep(3000); }
            });
            Native.IAudioMeterInformation meter = null; bool asleep = false;
            int since = 0;
            App.Background("SKDock sound", ApartmentState.MTA, 22, delegate
            {
                if (!Wanted && !WantedHere && !WantedGraph) { Level = 0; meter = null; if (!asleep) { asleep = true; Tones.Close(); Tones.Again(); } Thread.Sleep(150); return; }
                if (Away) { Level = 0; meter = null; Tones.Close(); Thread.Sleep(200); return; }       // the phone's own speaker plays it: there is nothing to listen to here
                asleep = false;
                Tones.Pump();
                if (Tones.Live) return;
                try
                {
                    if (meter == null || Environment.TickCount - since > 5000)   // the speaker may have changed
                    {
                        meter = SKDock.Volume.Meter(); since = Environment.TickCount;
                    }
                    float v; meter.GetPeakValue(out v);
                    Level = Math.Max(v, Level * 0.88f);
                }
                catch { meter = null; Level = 0.35f; Thread.Sleep(1000); }
            });
        }

        // One value between 0 and 1 for each column of a graph.
        static float best;
        // The song comes out of the phone, so the laptop cannot hear it. The graph then moves to a made-up beat, a different one for every song.
        public static bool Away { get { Song s = NowPlaying.Current; return s != null && s.Phone; } }
        static double Dice(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFF) / 65535.0; }
        static float Beat(int i, int count, Song s)
        {
            int seed = 7; foreach (char c in s.Title) seed = seed * 31 + c & 0xFFFFFF;
            double t = (Environment.TickCount & 0x7FFFFFF) / 1000.0 * (88 + seed % 44) / 60.0, p = count < 2 ? 0 : (double)i / (count - 1); int beat = (int)t, col = (int)(p * 23), half = (int)(t * 2), quick = (int)(t * 4);
            double f = t - beat, f2 = t * 2 - half, f4 = t * 4 - quick, ease = f4 * f4 * (3 - 2 * f4);
            double low = Math.Exp(-3.2 * f) * Math.Max(0, 1 - p * 2.4) * (beat % 4 == 0 ? 1 : 0.78), mid = beat % 2 == 1 ? Math.Exp(-4.0 * f) * Math.Exp(-Math.Pow((p - 0.45) / 0.2, 2)) * 0.62 : 0, high = Math.Exp(-3.5 * f2) * Math.Max(0, p - 0.5) * 0.75;
            double tune = (Dice(seed + quick, col) * (1 - ease) + Dice(seed + quick + 1, col) * ease) * (0.52 - 0.22 * p), swell = 0.86 + 0.14 * Math.Sin(t * 0.39);
            return (float)Math.Max(0.05, Math.Min(1, (0.05 + tune + (low + mid + high) * (0.65 + 0.35 * Dice(beat, col))) * swell));
        }
        static float Height(int i, int count)
        {
            Song now = NowPlaying.Current; if (now != null && now.Phone) return Beat(i, count, now);
            if (Tones.Live)
            {
                float p = count < 2 ? 0 : (float)i / (count - 1) * (Tones.Count - 1); int k = (int)p;
                return Tones.Band[k] + (Tones.Band[Math.Min(Tones.Count - 1, k + 1)] - Tones.Band[k]) * (p - k);
            }
            double t = Environment.TickCount / 1000.0;          // no access to the sound itself: follow the loudness
            if (Level < 0.004f)                                 // playing, but Windows gives us no sound to measure: a moving pattern instead
            {
                double p = count < 2 ? 0 : (double)i / (count - 1), beat = Math.Pow(Math.Abs(Math.Sin(t * 3.3)), 3);
                double v = 0.30 + 0.20 * Math.Sin(t * 5.3 + p * 9) + 0.16 * Math.Sin(t * 8.1 - p * 17) + 0.12 * Math.Sin(t * 12.7 + p * 31) + 0.28 * beat * (1 - p);
                return (float)Math.Max(0.06, Math.Min(0.95, v * (1.1 - 0.45 * p)));
            }
            best = Math.Max(Level, best * 0.9995f);
            return (float)Math.Sqrt(Math.Min(1, Level / Math.Max(0.02f, best))) * (float)(0.55 + 0.45 * Math.Sin(t * (5.1 + i * 1.37 % 4) + i * 2.1));
        }

        public static readonly string[] Styles = { "Bars", "Wave", "Blocks", "Mirror" };

        public static void Graph(Graphics g, RectangleF r, int count, Color a, Color b)
        {
            int style = Settings.GraphStyle;
            if (style == 1)
            {
                PointF[] p = new PointF[count + 2];
                for (int i = 0; i < count; i++) p[i + 1] = new PointF(r.X + r.Width * i / (count - 1), r.Bottom - Math.Max(0.06f, Height(i, count)) * r.Height);
                p[0] = new PointF(r.X, r.Bottom); p[count + 1] = new PointF(r.Right, r.Bottom);
                using (GraphicsPath q = new GraphicsPath())
                {
                    q.AddCurve(p, 1, count - 1, 0.45f); q.AddLine(r.Right, r.Bottom, r.X, r.Bottom); q.CloseFigure();
                    using (LinearGradientBrush f = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), Color.FromArgb(a.A * 150 / 255, a), Color.FromArgb(a.A * 90 / 255, b), 0f)) g.FillPath(f, q);
                }
                using (LinearGradientBrush f = new LinearGradientBrush(RectangleF.Inflate(r, 2, 2), a, b, 0f)) using (Pen n = new Pen(f, Math.Max(1.5f, r.Height * 0.045f))) { n.LineJoin = LineJoin.Round; g.DrawCurve(n, p, 1, count - 1, 0.45f); }
                return;
            }
            float w = r.Width / (count * 1.55f - 0.55f);
            for (int i = 0; i < count; i++)
            {
                float v = Height(i, count), x = r.X + i * w * 1.55f;
                Color c = Theme.Mix(a, b, count < 2 ? 0 : (float)i / (count - 1));
                using (SolidBrush br = new SolidBrush(c))
                {
                    if (style == 2)
                    {
                        float bh = Math.Max(2, Math.Min(w * 0.7f, r.Height / 6)), step = bh * 1.45f; int n = Math.Max(1, (int)(r.Height / step)), lit = Math.Max(1, (int)Math.Round(v * n));
                        for (int k = 0; k < lit; k++) g.FillRectangle(br, x, r.Bottom - (k + 1) * step + step - bh, w, bh);
                        continue;
                    }
                    float h = Math.Max(Math.Min(w, r.Height), r.Height * v);
                    RectangleF q = new RectangleF(x, style == 3 ? r.Y + (r.Height - h) / 2 : r.Bottom - h, w, h);
                    using (GraphicsPath p = GlassWindow.Round(q, w / 2)) g.FillPath(br, p);
                }
            }
        }

        // For the thin strip: fine lines that always use the whole height, however quiet the song is.
        static float top = 0.5f;
        public static void Strip(Graphics g, RectangleF r, float px, Color a, Color b)
        {
            int count = Math.Max(8, (int)(r.Width / (4.2f * px))); float w = 2.2f * px, step = (r.Width - w) / (count - 1), most = 0; float[] v = new float[count];
            for (int i = 0; i < count; i++) { v[i] = Height(i, count); most = Math.Max(most, v[i]); }
            top = most > top ? most : top + (Math.Max(0.22f, most) - top) * 0.03f;
            for (int i = 0; i < count; i++)
            {
                float h = Math.Max(w, r.Height * (float)Math.Pow(Math.Min(1, v[i] / top), 0.8));
                using (GraphicsPath p = GlassWindow.Round(new RectangleF(r.X + i * step, r.Y + (r.Height - h) / 2, w, h), w / 2)) using (SolidBrush br = new SolidBrush(Theme.Mix(a, b, (float)i / (count - 1)))) g.FillPath(br, p);
            }
        }

        // The tiny version in the closed notch.
        public static void Bars(Graphics g, RectangleF r, int count, Color a, Color b)
        {
            float w = r.Width / (count * 1.7f - 0.7f);
            for (int i = 0; i < count; i++)
            {
                float h = Math.Max(w, r.Height * Height(i, count));
                using (GraphicsPath p = GlassWindow.Round(new RectangleF(r.X + i * w * 1.7f, r.Y + (r.Height - h) / 2, w, h), w / 2)) using (SolidBrush br = new SolidBrush(Theme.Mix(a, b, count < 2 ? 0 : (float)i / (count - 1)))) g.FillPath(br, p);
            }
        }
    }

    // ---------------------------------------------------------------- Home screen widgets: on the desktop, behind every window
    static class Desk
    {
        public static readonly string[,] Kinds = { { "clock", "Time" }, { "music", "Music player" }, { "graph", "Sound graph" }, { "system", "This PC" }, { "calendar", "Calendar" }, { "date", "Date on its own" }, { "weather", "Weather" }, { "water", "Water" }, { "lyrics", "Song lyrics" }, { "todo", "To do list" } };
        static readonly Dictionary<string, DeskWidget> open = new Dictionary<string, DeskWidget>();

        public static bool Has(string id) { return ("," + Settings.DeskWidgets + ",").Contains("," + id + ","); }
        public static void Toggle(string id)
        {
            List<string> l = new List<string>(Settings.DeskWidgets.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            if (!l.Remove(id)) l.Add(id);
            Settings.DeskWidgets = string.Join(",", l.ToArray());
        }

        // Places are kept as "id=middle:top:size", middle and top in thousandths of the screen, size in percent.
        static int fit;
        public static int[] Place(string id)
        {
            foreach (string s in Settings.DeskLayout.Split(';'))
            {
                string[] a = s.Split('='); if (a.Length != 2 || a[0] != id) continue;
                string[] b = a[1].Split(':'); int x, y, z;
                if (b.Length == 3 && int.TryParse(b[0], out x) && int.TryParse(b[1], out y) && int.TryParse(b[2], out z)) return new int[] { x, y, Math.Max(40, Math.Min(250, z)) };
            }
            if (fit == 0) using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) fit = (int)Math.Max(60, Math.Min(100, Screen.PrimaryScreen.Bounds.Height * 96f / g.DpiY * 100 / 1080));      // smaller on small screens, so nothing overlaps
            switch (id)
            {
                case "clock": return new int[] { 500, 95, fit };
                case "music": return new int[] { 500, Settings.DeskStyle == 2 && Settings.DeskSeconds == 2 ? 660 : Settings.DeskStyle == 2 || Settings.DeskStyle >= 4 ? 560 : 420, fit };
                case "graph": return new int[] { 500, 720, fit };
                case "system": return new int[] { 885, 95, fit };
                case "date": return new int[] { 140, 480, fit };
                case "weather": return new int[] { 115, Has("calendar") ? 560 : 95, fit };
                case "water": return new int[] { 885, Has("system") ? 290 : 95, fit };
                case "lyrics": return new int[] { 500, 755, fit };
                case "todo": return new int[] { 885, 95 + (Has("system") ? 195 : 0) + (Has("water") ? 225 : 0), fit };
                default: return new int[] { 115, 95, fit };
            }
        }
        public static void Put(string id, int x, int y, int size)
        {
            List<string> l = new List<string>();
            foreach (string s in Settings.DeskLayout.Split(';')) if (s.Length > 0 && !s.StartsWith(id + "=")) l.Add(s);
            l.Add(id + "=" + x + ":" + y + ":" + size);
            Settings.DeskLayout = string.Join(";", l.ToArray());
        }

        public static void Sync(bool force)
        {
            for (int i = 0; i < Kinds.GetLength(0); i++)
            {
                string id = Kinds[i, 0]; DeskWidget w; bool is_ = open.TryGetValue(id, out w), want = Has(id);
                if (want && !is_) { w = i == 0 ? new DeskClock2() : i == 1 ? new DeskMusic2() : i == 2 ? new DeskGraph2() : i == 3 ? (DeskWidget)new DeskSystem2() : i == 4 ? (DeskWidget)new DeskCalendar2() : i == 5 ? (DeskWidget)new DeskDate2() : i == 6 ? (DeskWidget)new DeskWeather2() : i == 7 ? (DeskWidget)new DeskWater2() : i == 9 ? (DeskWidget)new DeskTodo2() : new DeskLyrics2(); open[id] = w; }
                if (!want && is_) { open.Remove(id); w.Close(); w.Dispose(); continue; }
                if (want) w.Second(force);
            }
        }
        public static void CloseAll() { foreach (DeskWidget w in open.Values) { w.Close(); w.Dispose(); } open.Clear(); }
        public static List<Rectangle> Others(DeskWidget me) { List<Rectangle> r = new List<Rectangle>(); foreach (DeskWidget w in open.Values) if (w != me && w.Shown2) r.Add(w.At); return r; }

        // Belonging to the desktop keeps these visible after "Show desktop" (Win + D).
        public static void Settle(IntPtr h)
        {
            IntPtr d = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
            if (d == IntPtr.Zero) return;
            try { if (IntPtr.Size == 8) Native.SetOwner64(h, -8, d); else Native.SetOwner32(h, -8, d); } catch { }
        }
        public static bool Seen() { IntPtr fg = Native.GetForegroundWindow(); return !Native.IsZoomed(fg) && !Shell.IsFullScreen(fg); }

        public static Color Ink1 { get { return Settings.DeskInk == 1 ? Color.White : Settings.DeskInk == 2 ? Theme.Current.Accent : Settings.DeskInk == 3 ? Color.FromArgb(Settings.DeskInkOwn | unchecked((int)0xFF000000)) : Theme.Mix(Color.White, Theme.Current.Accent, 0.12f); } }
        public static Color Ink2 { get { return Settings.DeskInk == 1 ? Color.White : Settings.DeskInk == 2 ? Theme.Second(Theme.Current.Accent) : Settings.DeskInk == 3 ? Theme.Mix(Ink1, Color.White, 0.25f) : Theme.Mix(Color.White, Theme.Second(Theme.Current.Accent), 0.75f); } }
    }

    abstract class DeskWidget : GlassWindow
    {
        public readonly string Id;
        public Rectangle At; public bool Shown2;
        protected float U;                                      // one design unit in pixels
        protected bool Hover;
        protected Point Mouse = new Point(-1, -1);
        int size; bool held, sizing, moved; Point grab; Rectangle from;
        readonly System.Windows.Forms.Timer beat = new System.Windows.Forms.Timer();

        protected DeskWidget(string id)
        {
            Id = id; Text = "SKDock Home " + id;
            Desk.Settle(Handle);
            beat.Interval = 30; beat.Tick += delegate { Beat(); };
        }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle &= ~0x8; return p; } }
        protected override void Frame() { }
        protected override void Dispose(bool d) { beat.Dispose(); base.Dispose(d); }

        // Each widget says how big it is, whether it has news, and how it looks.
        protected abstract SizeF Natural();
        protected virtual string Key() { return ""; }
        protected virtual bool Wanted() { return true; }
        protected virtual bool Lively() { return false; }
        protected virtual bool OnControl(Point p) { return false; }
        protected virtual void Press(Point p) { }
        protected abstract void Paint2();
        protected virtual void Extra(ToolStripItemCollection m) { }
        bool covered; int checkedAt;
        // Nobody can see a widget that has a window on top of it, so it does not need to move.
        protected bool InView()
        {
            if (Environment.TickCount - checkedAt > 700) { checkedAt = Environment.TickCount; covered = Behind.Windowed(At); }
            return !covered && Desk.Seen();
        }
        protected virtual void Idle2() { }
        protected virtual void Moved2() { }
        protected void Tick2() { beat.Start(); }
        protected virtual void Again() { Render(); }            // a cheaper redraw for moving parts

        void Arrange()
        {
            int[] p = Desk.Place(Id); size = p[2];
            Rectangle b = Screen.PrimaryScreen.Bounds;
            U = size / 100f * Dpi;
            SizeF n = Natural(); int w = (int)(n.Width * U), h = (int)(n.Height * U);
            int x = b.X + p[0] * b.Width / 1000 - w / 2, y = b.Y + p[1] * b.Height / 1000;
            At = new Rectangle(Math.Max(b.X - w / 2, Math.Min(b.Right - w / 2, x)), Math.Max(b.Y, Math.Min(b.Bottom - Px(40), y)), w, h);
        }

        string last = "";
        public void Second(bool force)
        {
            if (held) return;
            if (!Wanted()) { if (Shown2) { Native.ShowWindow(Handle, 0); Shown2 = false; } beat.Stop(); return; }
            Arrange();
            string k = Key() + At + Theme.Current.Name + Wallpaper.Stamp();
            if (force || k != last || !Shown2) { last = k; Render(); }
            if (!Shown2) { Native.ShowWindow(Handle, 8); Shown2 = true; }
            Native.SetWindowPos(Handle, new IntPtr(1), 0, 0, 0, 0, 0x13);
            if (Hover || Lively()) beat.Start(); else beat.Stop();
        }

        void Beat()
        {
            if (held && (Control.MouseButtons & MouseButtons.Left) == 0) { bool m = moved; held = false; Capture = false; if (m) Keep(); }
            if (Hover && !held)
            {
                Point c = Cursor.Position;
                Mouse = new Point(c.X - At.X, c.Y - At.Y);
                if (!At.Contains(c)) { Hover = false; Mouse = new Point(-1, -1); Render(); return; }
            }
            Idle2();
            if (Lively() && InView()) Again();
        }

        protected void Render()
        {
            EnsureCanvas(At.Width, At.Height);
            G.Clear(Color.Transparent);
            Paint2();
            if (Hover && !Settings.DeskLock) Frame2();
            else if (!Settings.DeskLock) using (SolidBrush b = new SolidBrush(Color.FromArgb(2, 255, 255, 255))) G.FillRectangle(b, At.Width - Px(24), At.Height - Px(24), Px(24), Px(24));   // unseen, but the mouse can find it
            Present(At.X, At.Y, 1);
        }

        // While the mouse is on a widget: a thin outline, and a corner to resize it.
        void Frame2()
        {
            RectangleF r = new RectangleF(1, 1, At.Width - 3, At.Height - 3);
            using (GraphicsPath p = Round(r, Px(16)))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(10, 255, 255, 255))) G.FillPath(b, p);
                using (Pen n = new Pen(Color.FromArgb(150, Theme.Current.Accent), 1.5f * Dpi)) { n.DashStyle = DashStyle.Dash; G.DrawPath(n, p); }
            }
            using (SolidBrush b = new SolidBrush(Theme.Current.Accent)) G.FillEllipse(b, At.Width - Px(18), At.Height - Px(18), Px(15), Px(15));
        }
        bool OnCorner(Point p) { return p.X > At.Width - Px(24) && p.Y > At.Height - Px(24); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Mouse = e.Location;
            if (!Hover) { Hover = true; beat.Start(); Render(); }
            Cursor = Settings.DeskLock || OnControl(e.Location) ? Cursors.Default : OnCorner(e.Location) ? Cursors.SizeNWSE : Cursors.SizeAll;
            Moved2();
            if (!held) return;
            Point c = Cursor.Position;
            if (!moved && Math.Abs(c.X - grab.X) + Math.Abs(c.Y - grab.Y) < Px(5)) return;
            moved = true;
            Rectangle b = Screen.PrimaryScreen.Bounds;
            if (sizing)
            {
                SizeF n = Natural();
                size = (int)Math.Max(40, Math.Min(250, (from.Width + c.X - grab.X) * 100f / (n.Width * Dpi)));
                U = size / 100f * Dpi;
                At = new Rectangle(from.X, from.Y, (int)(n.Width * U), (int)(n.Height * U));
            }
            else
            {
                int x = from.X + c.X - grab.X, y = Math.Max(b.Y, Math.Min(b.Bottom - Px(40), from.Y + c.Y - grab.Y)), mid = x + At.Width / 2, near = Px(12);
                if (Math.Abs(mid - (b.X + b.Width / 2)) < near) x = b.X + (b.Width - At.Width) / 2;            // snaps to the screen's middle
                else foreach (Rectangle o in Desk.Others(this))                                                     // and to the other widgets
                    {
                        if (Math.Abs(mid - (o.X + o.Width / 2)) < near) { x = o.X + (o.Width - At.Width) / 2; break; }
                        if (Math.Abs(x - o.X) < near) { x = o.X; break; }
                        if (Math.Abs(x + At.Width - o.Right) < near) { x = o.Right - At.Width; break; }
                    }
                At.Location = new Point(x, y);
            }
            Render();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || OnControl(e.Location) || Settings.DeskLock) return;
            held = true; moved = false; sizing = OnCorner(e.Location); grab = Cursor.Position; from = At;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = held && moved; held = false;
            if (was)
            {
                Keep();
                return;
            }
            if (e.Button == MouseButtons.Left) { if (OnControl(e.Location)) Press(e.Location); return; }
            if (e.Button == MouseButtons.Right) Menu2(e.Location);
        }

        void Keep()
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            Desk.Put(Id, (int)Math.Round((At.X + At.Width / 2f - b.X) * 1000 / b.Width), (int)Math.Round((At.Y - b.Y) * 1000f / b.Height), size);
            Settings.Save(); last = ""; Second(true);
        }

        void Menu2(Point at)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            ToolStripMenuItem z = new ToolStripMenuItem("Size");
            foreach (int v in new int[] { 60, 80, 100, 125, 150, 200 }) { int k = v; Item(z.DropDownItems, v + "%", size == v, delegate { int[] p = Desk.Place(Id); Desk.Put(Id, p[0], p[1], k); }); }
            m.Items.Add(z);
            Extra(m.Items);
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem add = new ToolStripMenuItem("Widgets");
            for (int i = 0; i < Desk.Kinds.GetLength(0); i++) { string id = Desk.Kinds[i, 0]; Item(add.DropDownItems, Desk.Kinds[i, 1], Desk.Has(id), delegate { Desk.Toggle(id); }); }
            m.Items.Add(add);
            Item(m.Items, "Lock widgets in place", Settings.DeskLock, delegate { Settings.DeskLock = !Settings.DeskLock; });
            Item(m.Items, "Put all widgets back", false, delegate { Settings.DeskLayout = ""; });
            m.Items.Add("Hide this widget", null, delegate { BeginInvoke(new Action(delegate { Desk.Toggle(Id); App.Me.Apply(true); })); });
            m.Items.Add("Settings...", null, delegate { App.Me.OpenSettings(); });
            App.MenuOpen = true;
            m.Closed += delegate { App.MenuOpen = false; App.Me.Later(new Action(m.Dispose)); };
            Native.SetForegroundWindow(Handle);
            m.Show(this, at);
        }
        protected void Item(ToolStripItemCollection c, string t, bool on, Action a)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(t); i.Checked = on;
            i.Click += delegate { a(); App.Me.Later(new Action(delegate { App.Me.Apply(true); })); };
            c.Add(i);
        }

        // ------------------------------------------------ shared drawing
        protected void Card(RectangleF r, float round)
        {
            using (GraphicsPath p = Round(r, round)) { Neon(r, p); Plate(r, p, At, Settings.DeskSolid * 255 / 100); }
        }
        protected void Str(string t, RectangleF r, float px, FontStyle st, Color c, StringAlignment al)
        {
            using (Font f = new Font("Segoe UI", px, st, GraphicsUnit.Pixel)) using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap)) { sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter; G.DrawString(t, f, b, r, sf); }
        }
    }

    // Your own words above the clock.
    class Greeting : Form
    {
        static readonly string[] Usual = { "", "Good morning", "Good afternoon", "Good evening", "Good night" };
        public static string Now(int hour)
        {
            if (Settings.HelloAll.Trim() != "") return Settings.HelloAll.Trim();
            int i = hour < 5 ? 4 : hour < 12 ? 1 : hour < 17 ? 2 : hour < 21 ? 3 : 4;
            string own = new string[] { "", Settings.HelloMorning, Settings.HelloAfternoon, Settings.HelloEvening, Settings.HelloNight }[i].Trim();
            return own != "" ? own : Usual[i];
        }

        static Greeting open;
        public static void Edit() { if (open == null) { open = new Greeting(); open.FormClosed += delegate { open = null; }; open.Show(); } Native.SetForegroundWindow(open.Handle); }

        Greeting()
        {
            float d; using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) d = g.DpiX / 96f;
            Text = "Edit greeting"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size((int)(440 * d), (int)(340 * d));
            BackColor = Color.FromArgb(22, 24, 34); ForeColor = Color.White; Font = new Font("Segoe UI", 10f);
            string[] names = { "All day", "Morning", "Afternoon", "Evening", "Night" };
            string[] has = { Settings.HelloAll, Settings.HelloMorning, Settings.HelloAfternoon, Settings.HelloEvening, Settings.HelloNight };
            TextBox[] box = new TextBox[5];
            for (int i = 0; i < 5; i++)
            {
                Label l = new Label(); l.Text = names[i]; l.SetBounds((int)(20 * d), (int)((22 + i * 44) * d), (int)(100 * d), (int)(26 * d)); Controls.Add(l);
                TextBox t = new TextBox(); box[i] = t; t.Text = has[i]; t.MaxLength = 60; t.BorderStyle = BorderStyle.FixedSingle; t.BackColor = Color.FromArgb(40, 43, 58); t.ForeColor = Color.White;
                t.SetBounds((int)(125 * d), (int)((19 + i * 44) * d), (int)(295 * d), (int)(28 * d)); Controls.Add(t);
            }
            Label n = new Label(); n.Text = "Fill in \"All day\" to always show the same words. Leave a box empty for the usual greeting."; n.ForeColor = Color.FromArgb(165, 172, 190);
            n.SetBounds((int)(20 * d), (int)(240 * d), (int)(400 * d), (int)(44 * d)); Controls.Add(n);
            Button ok = new Button(); ok.Text = "Save"; ok.FlatStyle = FlatStyle.Flat; ok.BackColor = Theme.Current.Accent; ok.ForeColor = Theme.Current.Accent.GetBrightness() > 0.55f ? Color.Black : Color.White;
            ok.SetBounds((int)(320 * d), (int)(292 * d), (int)(100 * d), (int)(34 * d)); Controls.Add(ok); AcceptButton = ok;
            ok.Click += delegate
            {
                Settings.HelloAll = box[0].Text.Trim(); Settings.HelloMorning = box[1].Text.Trim(); Settings.HelloAfternoon = box[2].Text.Trim(); Settings.HelloEvening = box[3].Text.Trim(); Settings.HelloNight = box[4].Text.Trim();
                Settings.DeskHello = true;
                Close(); App.Me.Apply(true);
            };
            KeyPreview = true; KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
        }
    }

    // ---------------------------------------------------------------- Letters straight on the wallpaper: the clock and the date
    static class ClockFonts
    {
        static readonly string[] Known = { "Segoe UI", "Bahnschrift", "Bahnschrift Condensed", "Impact", "Georgia", "Consolas", "Arial Black", "Century Gothic", "Trebuchet MS", "Comic Sans MS", "Segoe Print", "Segoe Script", "Ink Free", "Gabriola" };
        static string[] here;
        // Only the ones this PC really has.
        public static string[] List { get { if (here == null) { List<string> l = new List<string>(); foreach (string s in Known) if (Installed(s)) l.Add(s); here = l.ToArray(); } return here; } }
        static bool Installed(string n) { try { using (FontFamily f = new FontFamily(n)) return string.Equals(f.Name, n, StringComparison.OrdinalIgnoreCase); } catch (ArgumentException) { return false; } }

        public static string[] Options { get { List<string> l = new List<string>(); l.Add("Style's own"); l.AddRange(List); l.Add("More fonts..."); return l.ToArray(); } }
        public static int Index { get { if (Settings.DeskFont == "") return 0; int i = Array.IndexOf(List, Settings.DeskFont); return i >= 0 ? i + 1 : List.Length + 1; } }
        public static void Pick(int i)
        {
            if (i == 0) Settings.DeskFont = ""; else if (i <= List.Length) Settings.DeskFont = List[i - 1];
            else App.Me.Later(new Action(delegate
            {
                try
                {
                    using (FontDialog d = new FontDialog())
                    {
                        d.ShowEffects = false; d.FontMustExist = true; d.AllowVerticalFonts = false;
                        try { if (Settings.DeskFont != "") d.Font = new Font(Settings.DeskFont, 20); } catch (ArgumentException) { }
                        if (d.ShowDialog() == DialogResult.OK) { Settings.DeskFont = d.Font.FontFamily.Name; App.Me.Apply(true); }
                    }
                }
                catch (ArgumentException) { MessageBox.Show("Windows cannot use that font here. Please choose another one.", "SKDock"); }
            }));
        }

        static readonly string[] shapes = { "dddd, d MMMM", "ddd, d MMM", "dddd, d MMMM yyyy", "d MMMM yyyy", "MMMM d, yyyy", "dd'/'MM'/'yyyy", "dd'.'MM'.'yy", "yyyy'-'MM'-'dd", "ddd d MMM" };
        public static string Date(DateTime n) { string s = n.ToString(shapes[Settings.DeskDateStyle]); return Settings.DeskDateStyle == 8 ? s.ToUpper() : s; }
        public static string[] Samples() { string[] r = new string[shapes.Length]; for (int i = 0; i < r.Length; i++) { r[i] = DateTime.Now.ToString(shapes[i]); if (i == 8) r[i] = r[i].ToUpper(); } return r; }
    }

    abstract class DeskText : DeskWidget
    {
        protected DeskText(string id) : base(id) { }
        protected float Heavy2 = 1;                             // how dark the shadow behind the letters is

        protected void FontMenu(ToolStripItemCollection m)
        {
            ToolStripMenuItem f = new ToolStripMenuItem("Font"); string[] o = ClockFonts.Options; int on = ClockFonts.Index;
            for (int i = 0; i < o.Length; i++)
            {
                int k = i; Item(f.DropDownItems, o[i], on == i, delegate { ClockFonts.Pick(k); });
                if (i > 0 && i < o.Length - 1) try { Font face = new Font(o[i], 11); ToolStripItem it = f.DropDownItems[i]; it.Font = face; it.Disposed += delegate { face.Dispose(); }; } catch (ArgumentException) { }
            }
            m.Add(f);
        }
        protected void DateMenu(ToolStripItemCollection m)
        {
            ToolStripMenuItem d = new ToolStripMenuItem("Date style"); string[] s = ClockFonts.Samples();
            for (int i = 0; i < s.Length; i++) { int k = i; Item(d.DropDownItems, s[i], Settings.DeskDateStyle == i, delegate { Settings.DeskDateStyle = k; Settings.DeskDate = true; }); }
            m.Add(d);
        }

        // The words around the clock follow the chosen font too, unless that is switched off.
        protected string Words { get { return Settings.DeskFont != "" && Settings.DeskFontAll ? Settings.DeskFont : "Segoe UI"; } }

        protected void Shape(GraphicsPath p, string t, string face, FontStyle st, float px)
        {
            using (Font font = new Font(face, 10)) using (FontFamily f = font.FontFamily)
            {
                if (!f.IsStyleAvailable(st)) foreach (FontStyle s in new FontStyle[] { FontStyle.Regular, FontStyle.Bold, FontStyle.Italic, FontStyle.Bold | FontStyle.Italic }) if (f.IsStyleAvailable(s)) { st = s; break; }
                p.AddString(t, f, (int)st, px, new PointF(0, 0), StringFormat.GenericTypographic);
            }
        }

        protected void Line(string t, float y, float h, float px, string face, FontStyle st, Color top, Color bottom, bool hollow)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                foreach (char ch in t) if (ch >= 0x900 && ch < 0xE00) { face = "Nirmala UI"; break; }     // Hindi and other Indian scripts
                Shape(p, t, face, st, px);
                RectangleF b0 = p.GetBounds();
                if (b0.Width < 1) return;
                float k = Math.Min(1, Math.Min((At.Width - 20 * Dpi) / b0.Width, h * 1.15f / b0.Height));   // long words shrink to fit
                using (Matrix m = new Matrix()) { m.Scale(k, k); p.Transform(m); }
                b0 = p.GetBounds();
                using (Matrix m = new Matrix()) { m.Translate((At.Width - b0.Width) / 2 - b0.X, y + (h - b0.Height) / 2 - b0.Y); p.Transform(m); }
                Ink(p, top, bottom, hollow, px);
            }
        }

        protected void Ink(GraphicsPath p, Color top, Color bottom, bool hollow, float px)
        {
            if (p.PointCount == 0) return;
            for (int i = 4; i >= 1; i--)                    // soft shadow, so it reads on bright wallpapers
                using (Pen pen = new Pen(Color.FromArgb((int)(16 * Heavy2), 0, 0, 0), i * 2.4f * Dpi)) { pen.LineJoin = LineJoin.Round; G.DrawPath(pen, p); }
            using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(p.GetBounds(), 1, 1), top, bottom, 90f))
                if (hollow) using (Pen pen = new Pen(b, px * 0.022f)) { pen.LineJoin = LineJoin.Round; G.DrawPath(pen, p); }
                else G.FillPath(b, p);
        }
    }

    // The date on its own, so it can sit anywhere.
    class DeskDate2 : DeskText
    {
        public DeskDate2() : base("date") { }
        protected override SizeF Natural() { return new SizeF(440, 84); }
        protected override string Key() { return DateTime.Now.ToString("yyyyMMdd"); }
        protected override void Extra(ToolStripItemCollection m) { FontMenu(m); DateMenu(m); }
        protected override void Paint2() { Line(ClockFonts.Date(DateTime.Now), 8 * U, At.Height - 16 * U, 46 * U, Words, FontStyle.Bold, Desk.Ink1, Desk.Ink2, false); }
    }

    class DeskClock2 : DeskText
    {
        readonly System.Windows.Forms.Timer second = new System.Windows.Forms.Timer();
        public DeskClock2() : base("clock")
        {
            second.Tick += delegate { Aim(); try { Second(false); } catch (Exception e) { Program.Log(e); } };
            Aim(); second.Start();
        }
        protected override void Dispose(bool d) { second.Dispose(); base.Dispose(d); }
        // Wakes just after each second begins, so none is skipped. Without seconds it only checks now and then.
        void Aim() { int ms = DateTime.Now.Millisecond; second.Interval = Settings.DeskSeconds == 0 ? 5000 : Math.Max(20, 1012 - ms); }

        bool Long { get { return Settings.DeskStyle == 2 || Settings.DeskStyle >= 4; } }
        bool Full { get { return Settings.DeskSeconds == 2; } }
        protected override SizeF Natural()
        {
            int st = Settings.DeskStyle;
            return new SizeF(st == 2 ? 480 : Settings.DeskSeconds == 0 ? 620 : !Full ? 700 : st >= 4 ? 860 : 760,
                (Long ? 430 : 262) + (st == 2 && Full ? 163 : 0) - (Settings.DeskDate ? 0 : st >= 4 ? 60 : 46) - (Settings.DeskHello ? 0 : 38));
        }
        protected override string Key() { DateTime n = DateTime.Now; return n.ToString("yyyyMMddHHmm") + (Settings.DeskSeconds > 0 && InView() ? n.ToString("ss") : ""); }

        protected override void Extra(ToolStripItemCollection m)
        {
            ToolStripMenuItem s = new ToolStripMenuItem("Style"); string[] n = { "Bold", "Thin", "Stacked", "Outline", "Tall glass", "Carved glass" };
            for (int i = 0; i < 6; i++) { int k = i; Item(s.DropDownItems, n[i], Settings.DeskStyle == i, delegate { Settings.DeskStyle = k; }); }
            m.Add(s);
            FontMenu(m);
            ToolStripMenuItem q = new ToolStripMenuItem("Seconds"); string[] qn = { "Off", "Small", "Full size" };
            for (int i = 0; i < 3; i++) { int k = i; Item(q.DropDownItems, qn[i], Settings.DeskSeconds == i, delegate { Settings.DeskSeconds = k; }); }
            m.Add(q);
            ToolStripMenuItem c = new ToolStripMenuItem("Colour"); string[] cn = { "Theme", "White", "Accent" };
            for (int i = 0; i < 3; i++) { int k = i; Item(c.DropDownItems, cn[i], Settings.DeskInk == i, delegate { Settings.DeskInk = k; }); }
            Item(c.DropDownItems, "Choose...", Settings.DeskInk == 3, delegate
            {
                using (ColorDialog d = new ColorDialog()) { d.FullOpen = true; if (d.ShowDialog() == DialogResult.OK) { Settings.DeskInkOwn = d.Color.ToArgb() & 0xFFFFFF; Settings.DeskInk = 3; } }
            });
            m.Add(c);
            DateMenu(m);
            Item(m, "Date above the time", DateOnTop, delegate { Settings.DeskDatePlace = DateOnTop ? 2 : 1; });
            Item(m, "Date", Settings.DeskDate, delegate { Settings.DeskDate = !Settings.DeskDate; });
            m.Add("Edit greeting...", null, delegate { App.Me.Later(new Action(Greeting.Edit)); });
            Item(m, "Greeting", Settings.DeskHello, delegate { Settings.DeskHello = !Settings.DeskHello; });
        }
        public static bool DateOnTop { get { return Settings.DeskDatePlace == 1 || Settings.DeskDatePlace == 0 && Settings.DeskStyle >= 4; } }

        protected override void Paint2()
        {
            DateTime n = DateTime.Now;
            float u = U * 262, y = 6 * U; int st = Settings.DeskStyle, sec = Settings.DeskSeconds;
            Color a = Desk.Ink1, b = Desk.Ink2, acc = Theme.Current.Accent, acc2 = Theme.Second(acc);
            if (Settings.DeskHello) { Line(Greeting.Now(n.Hour), y, u * 0.14f, u * 0.105f, Words, FontStyle.Regular, Color.White, Color.White, false); y += 38 * U; }
            if (Settings.DeskDate && DateOnTop) y = DateLine(n, y, u, st);
            string face = Settings.DeskFont != "" ? Settings.DeskFont : st == 1 ? "Segoe UI Light" : "Segoe UI"; FontStyle fs = st == 1 || st >= 4 || Heavy(face) ? FontStyle.Regular : FontStyle.Bold;
            string hm = n.ToString(Settings.Hours24 ? "HH:mm" : "h:mm"), ss = n.ToString("ss");
            if (sec == 2 && st != 2) hm += ":" + ss;
            string small = sec == 1 ? ss : "";
            if (st == 5 && Settings.DeskFont == "") { Carved(hm, small, y, u * 1.2f); y += u * 1.22f; }
            else if (st >= 4) { Time(hm, small, y, u * 1.2f, face, fs, a, b, st); y += u * 1.22f; }
            else if (st == 2)
            {
                Time(n.ToString(Settings.Hours24 ? "HH" : "hh"), "", y, u * 0.62f, face, fs, a, Theme.Mix(a, acc, 0.4f), 2);
                Time(n.ToString("mm"), small, y + u * 0.62f, u * 0.62f, face, fs, acc, acc2, 2);
                if (sec == 2) { Time(ss, "", y + u * 1.24f, u * 0.62f, face, fs, a, Theme.Mix(a, acc, 0.4f), 2); y += u * 0.62f; }
                y += u * 1.27f;
            }
            else { Time(hm, small, y, u * 0.64f, face, fs, st == 3 ? acc : a, b, st); y += u * 0.65f; }
            if (Settings.DeskDate && !DateOnTop) DateLine(n, y, u, st);
        }
        static bool Heavy(string f) { return f == "Impact" || f == "Arial Black" || f == "Gabriola" || f == "Ink Free"; }

        float DateLine(DateTime n, float y, float u, int st)
        {
            if (st >= 4) { Line(ClockFonts.Date(n), y, u * 0.20f, u * 0.15f, Words == "Segoe UI" ? "Segoe UI Semibold" : Words, FontStyle.Regular, Color.White, Color.FromArgb(225, 255, 255, 255), false); return y + 60 * U; }
            Line(ClockFonts.Date(n), y, u * 0.16f, u * 0.12f, Words, FontStyle.Regular, Color.White, Color.White, false); return y + 44 * U;
        }

        // How big this font's digits are, measured once at 100 pixels. Every digit gets the same room, so nothing jumps as the time changes.
        string sized = ""; float cell, colon, top, tallness;
        void Measure(string face, FontStyle fs)
        {
            if (sized == face + fs) return;
            sized = face + fs; cell = colon = 0; float lo = 1e6f, hi = -1e6f;
            foreach (char c in "0123456789:")
                using (GraphicsPath p = new GraphicsPath())
                {
                    Shape(p, c.ToString(), face, fs, 100); RectangleF b = p.GetBounds();
                    if (c == ':') { colon = b.Width; continue; }
                    cell = Math.Max(cell, b.Width); lo = Math.Min(lo, b.Y); hi = Math.Max(hi, b.Bottom);
                }
            top = lo; tallness = Math.Max(1, hi - lo); cell = Math.Max(1, cell) + tallness * 0.12f; colon += tallness * 0.16f;
        }
        float Wide(string t) { float w = 0; foreach (char c in t) w += c == ':' ? colon : cell; return w; }
        void Digits(GraphicsPath to, string t, float x, float y, float sx, float sy, string face, FontStyle fs)
        {
            foreach (char c in t)
                using (GraphicsPath p = new GraphicsPath())
                {
                    float w = c == ':' ? colon : cell;
                    Shape(p, c.ToString(), face, fs, 100); RectangleF b = p.GetBounds();
                    using (Matrix m = new Matrix(sx, 0, 0, sy, x + (w - b.Width) / 2 * sx - b.X * sx, y - top * sy)) p.Transform(m);
                    to.AddPath(p, false); x += w * sx;
                }
        }

        // style 4 is long, narrow, see-through glass; the others are plain letters
        void Time(string t, string small, float y, float h, string face, FontStyle fs, Color a, Color c, int style)
        {
            Measure(face, fs);
            const float little = 0.34f;
            float tall = style >= 4 ? h * 0.94f : style == 2 ? h * 0.82f : h * 0.70f, sy = tall / tallness, sx = style >= 4 ? tall * 0.43f / cell : sy;
            bool beside = small != "" && style == 2;                // stacked: hours and minutes stay in one column
            float ls = style >= 4 ? little * 0.8f : little, lx = style >= 4 ? sy * ls * 0.8f : sy * ls, gap = tall * 0.07f;
            float w = Wide(t) * sx, more = small == "" ? 0 : gap + Wide(small) * lx, room = At.Width - 24 * Dpi, need = beside ? w + 2 * more : w + more;
            if (need > room) { float k = room / need; sx *= k; lx *= k; w *= k; more *= k; gap *= k; if (style < 4) { sy *= k; tall *= k; } }
            float x = (At.Width - (beside ? w : w + more)) / 2, y0 = y + (h - tall) / 2;
            using (GraphicsPath p = new GraphicsPath(FillMode.Winding)) using (GraphicsPath q = new GraphicsPath(FillMode.Winding))
            {
                Digits(p, t, x, y0, sx, sy, face, fs);
                float sh = sy * ls;
                if (small != "") Digits(q, small, x + w + gap, y0 + tall - tallness * sh, lx, sh, face, fs);
                Color s1 = Theme.Current.Accent, s2 = Theme.Second(s1);
                if (style == 5) { outline = true; Relief(p, 0, h); if (small != "") Relief(q, 0, h * 0.4f); outline = false; }
                else if (style == 4) { Glassy(p, y, h, a, c, h * 0.035f); if (small != "") Glassy(q, y + h * 0.6f, h * 0.4f, Theme.Mix(s1, Color.White, 0.35f), s1, h * 0.012f); }
                else { Ink(p, a, c, style == 3, h); if (small != "") Ink(q, style == 2 ? a : s1, style == 2 ? c : s2, style == 3, h * 0.5f); }
            }
        }

        // Digits pressed out of clear glass: light from the upper left, shade at the lower right, nearly nothing in between.
        void Carved(string t, string small, float y, float h)
        {
            float fat = h * 0.105f, tall = h * 0.94f - fat, w = tall * 0.255f, gap = fat * 1.75f, k2 = 0.34f, dot = fat * 0.1f, total = -gap, extra = 0;
            foreach (char c in t) total += (c == ':' ? dot : w) + gap;
            if (small != "") extra = gap * 0.9f + (small.Length * w + (small.Length - 1) * gap) * k2;
            float room = At.Width - 30 * Dpi - fat, fit = Math.Min(1, room / (total + extra)); w *= fit; gap *= fit; total *= fit; extra *= fit;
            float x = (At.Width - total - extra) / 2, y0 = y + (h - tall) / 2, x1 = x + total + gap * 0.9f, s2 = tall * k2;
            using (GraphicsPath p = new GraphicsPath()) using (GraphicsPath q = new GraphicsPath())
            {
                foreach (char c in t) { float cw = c == ':' ? dot : w; Hand.Digit(p, c, x, y0, cw, tall); x += cw + gap; }
                foreach (char c in small) { Hand.Digit(q, c, x1, y0 + tall - s2 + fat * (1 - k2) / 2, w * k2, s2); x1 += (w + gap) * k2; }
                Hand.Even(p); Hand.Even(q);
                Relief(p, fat, h); if (small != "") Relief(q, fat * k2 * 1.1f, h * 0.4f);
            }
        }
        // fat > 0: the path is a middle line for a round pen. fat = 0: the path is an outline to fill.
        void Relief(GraphicsPath p, float fat, float h)
        {
            Color a = Desk.Ink1; bool own = Settings.DeskInk > 1; float o = Math.Max(1.2f * Dpi, h * 0.0075f);
            Lay2(p, fat + 7 * o, 0, o * 2, Color.FromArgb(14, 0, 0, 0)); Lay2(p, fat + 4 * o, 0, o, Color.FromArgb(20, 0, 0, 0));
            Lay2(p, fat, o, o * 1.2f, Color.FromArgb(120, 8, 16, 44)); Lay2(p, fat, -o * .8f, -o, Color.FromArgb(235, own ? Theme.Mix(a, Color.White, 0.55f) : Color.White));
            Lay2(p, fat, 0, 0, Color.FromArgb(160, own ? a : Color.White));
            G.CompositingMode = CompositingMode.SourceCopy;
            Lay2(p, fat > 0 ? fat - o * 1.6f : 0, 0, 0, Color.FromArgb(own ? 96 : 50, a));
            G.CompositingMode = CompositingMode.SourceOver;
        }
        void Lay2(GraphicsPath p, float fat, float dx, float dy, Color c)
        {
            G.TranslateTransform(dx, dy);
            using (Pen n = new Pen(c, Math.Max(0.1f, fat))) { n.StartCap = n.EndCap = LineCap.Round; n.LineJoin = LineJoin.Round; if (fat > 0) G.DrawPath(n, p); }
            if (outline) using (SolidBrush b = new SolidBrush(c)) G.FillPath(b, p);
            G.ResetTransform();
        }
        bool outline;

        void Glassy(GraphicsPath p, float y, float h, Color a, Color c, float fat)
        {
            using (Pen shade = new Pen(Color.FromArgb(26, 0, 0, 0), fat + 5 * Dpi)) { shade.LineJoin = LineJoin.Round; G.DrawPath(shade, p); }
            using (Pen rim = new Pen(Theme.Mix(Color.White, a, 0.5f), fat + 2.2f * Dpi)) { rim.LineJoin = LineJoin.Round; G.DrawPath(rim, p); }
            G.CompositingMode = CompositingMode.SourceCopy; // cut the inside back to glass
            using (LinearGradientBrush g = new LinearGradientBrush(new RectangleF(0, y - 1, At.Width, h + 2), Color.FromArgb(150, a), Color.FromArgb(76, c), 90f))
            {
                using (Pen fill = new Pen(g, fat)) { fill.LineJoin = LineJoin.Round; G.DrawPath(fill, p); }
                G.FillPath(g, p);
            }
            G.CompositingMode = CompositingMode.SourceOver;
        }
    }

    class DeskMusic2 : DeskWidget
    {
        readonly RectangleF[] keys = new RectangleF[3];
        Bitmap still; Rectangle graph; int hot = -1; Song drawn;
        protected override void Idle2() { if (flash >= 0) { if (Environment.TickCount - flashAt > 260) flash = -1; Render(); } else { Song s = NowPlaying.Current; if (s != drawn && (s == null || drawn == null || s.Title != drawn.Title || s.Playing != drawn.Playing || s.Art != drawn.Art)) Render(); } }
        public DeskMusic2() : base("music") { }
        protected override SizeF Natural() { return new SizeF(460, 172); }
        protected override bool Wanted() { return NowPlaying.Current != null || Settings.DeskMusicIdle; }
        protected override string Key() { Song s = NowPlaying.Current; return s == null ? "" : s.Title + s.Playing + (s.Art != null) + Hover; }
        protected override bool Lively() { Song s = NowPlaying.Current; bool l = Settings.MusicBars && s != null && s.Playing; Loudness.WantedHere = l && InView(); return l; }
        protected override bool OnControl(Point p) { foreach (RectangleF r in keys) if (r.Contains(p)) return true; return false; }
        protected override void Press(Point p) { for (int i = 0; i < 3; i++) if (keys[i].Contains(p)) { NowPlaying.Command(i); flash = i; flashAt = Environment.TickCount; Render(); Tick2(); } }
        int flash = -1, flashAt;
        protected override void Moved2() { int h = -1; for (int i = 0; i < 3; i++) if (keys[i].Contains(Mouse)) h = i; if (h != hot) { hot = h; Render(); } }
        protected override void OnMouseWheel(MouseEventArgs e) { if (Settings.Wheel) Native.Tap(e.Delta > 0 ? (byte)0xAF : (byte)0xAE); }
        protected override void Dispose(bool d) { Loudness.WantedHere = false; if (still != null) { still.Dispose(); still = null; } base.Dispose(d); }
        protected override void Extra(ToolStripItemCollection m) { GraphMenu(m); Item(m, "Keep when nothing is playing", Settings.DeskMusicIdle, delegate { Settings.DeskMusicIdle = !Settings.DeskMusicIdle; }); }
        public void GraphMenu(ToolStripItemCollection m)
        {
            ToolStripMenuItem s = new ToolStripMenuItem("Graph");
            for (int i = 0; i < Loudness.Styles.Length; i++) { int k = i; Item(s.DropDownItems, Loudness.Styles[i], Settings.GraphStyle == i, delegate { Settings.GraphStyle = k; }); }
            m.Add(s);
        }

        protected override void Again()
        {
            int h = -1; for (int i = 0; i < 3; i++) if (keys[i].Contains(Mouse)) h = i;
            if (h != hot || still == null || still.Width != Canvas.Width || drawn != NowPlaying.Current && (drawn == null || NowPlaying.Current == null || drawn.Title != NowPlaying.Current.Title)) { hot = h; Render(); return; }
            G.CompositingMode = CompositingMode.SourceCopy;     // only the graph changes from frame to frame
            G.DrawImage(still, graph, graph.X, graph.Y, graph.Width, graph.Height, GraphicsUnit.Pixel);
            G.CompositingMode = CompositingMode.SourceOver;
            if (Hover && !Settings.DeskLock) using (SolidBrush b = new SolidBrush(Color.FromArgb(10, 255, 255, 255))) G.FillRectangle(b, graph);
            Moving();
            Present(At.X, At.Y, 1);
        }
        void Moving() { Loudness.Graph(G, RectangleF.Inflate(graph, -2, -2), 40, Theme.Current.Accent, Theme.Second(Theme.Current.Accent)); }

        protected override void Paint2()
        {
            Theme t = Theme.Current; Song s = NowPlaying.Current; drawn = s;
            float u = U, m = 8 * u; Color a = t.Accent;
            RectangleF card = new RectangleF(m, m, At.Width - 2 * m, At.Height - 2 * m);
            Card(card, 26 * u);
            float art = 78 * u, x = card.X + 14 * u, top = card.Y + 14 * u, tx = x + art + 16 * u, d = 36 * u;
            NowPlaying.DrawArt(G, s ?? new Song(), new RectangleF(x, top, art, art), 17 * u, 1, a);
            float tw = card.Right - tx - 16 * u;
            Str(s == null ? "Nothing playing" : s.Title, new RectangleF(tx, top - 2 * u, tw, 26 * u), 18 * u, FontStyle.Bold, t.Text, StringAlignment.Near);
            Str(s == null ? "Play something and it shows here" : (s.Playing ? "" : "Paused   ") + s.Artist, new RectangleF(tx, top + 22 * u, tw, 20 * u), 13.5f * u, FontStyle.Regular, Color.FromArgb(205, t.Text), StringAlignment.Near);
            for (int i = 0; i < 3; i++)
            {
                RectangleF q = new RectangleF(tx + i * (d + 6 * u), top + art - d, d, d); keys[i] = q;
                Color fill = i == 1 ? (hot == 1 ? Theme.Mix(a, Color.White, 0.25f) : a) : Color.FromArgb(hot == i ? 90 : 38, t.Text), ink = i == 1 ? (a.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White) : t.Text;
                using (SolidBrush b = new SolidBrush(fill)) G.FillEllipse(b, q);
                if (flash == i) { float g = Math.Min(1, (Environment.TickCount - flashAt) / 260f) * 9 * u; using (Pen n = new Pen(Color.FromArgb((int)(220 * (1 - g / (9.5f * u))), a), 2.5f * u)) G.DrawEllipse(n, RectangleF.Inflate(q, g, g)); }
                float cx = q.X + d / 2, cy = q.Y + d / 2, k = d * 0.2f;
                using (SolidBrush b = new SolidBrush(ink))
                {
                    if (i == 1 && s != null && s.Playing) { G.FillRectangle(b, cx - k * 0.85f, cy - k, k * 0.6f, k * 2); G.FillRectangle(b, cx + k * 0.25f, cy - k, k * 0.6f, k * 2); continue; }
                    int dir = i == 0 ? -1 : 1; float o = i == 1 ? k * 0.15f : 0;
                    G.FillPolygon(b, new PointF[] { new PointF(cx + o - dir * k * 0.7f, cy - k), new PointF(cx + o + dir * k * 0.8f, cy), new PointF(cx + o - dir * k * 0.7f, cy + k) });
                    if (i != 1) G.FillRectangle(b, cx + dir * k * 0.9f - k * 0.15f, cy - k, k * 0.3f, k * 2);
                }
            }
            float gy = top + art + 8 * u;
            graph = Rectangle.Round(new RectangleF(x, gy, card.Right - 14 * u - x, card.Bottom - 10 * u - gy));
            G.Flush(FlushIntention.Sync);
            if (still != null) still.Dispose();
            still = Canvas.Clone(new Rectangle(0, 0, Canvas.Width, Canvas.Height), PixelFormat.Format32bppPArgb);
            if (s != null && s.Playing && Settings.MusicBars) Moving();
        }
    }

    class DeskGraph2 : DeskWidget
    {
        public DeskGraph2() : base("graph") { }
        protected override SizeF Natural() { return new SizeF(760, 170); }
        protected override bool Wanted() { return NowPlaying.Current != null; }
        protected override bool Lively() { Song s = NowPlaying.Current; bool l = s != null && s.Playing; Loudness.WantedGraph = l && InView(); return l; }
        protected override void Dispose(bool d) { Loudness.WantedGraph = false; base.Dispose(d); }
        protected override void Paint2() { Loudness.Graph(G, new RectangleF(8 * U, 8 * U, At.Width - 16 * U, At.Height - 16 * U), 56, Color.FromArgb(225, Theme.Current.Accent), Color.FromArgb(225, Theme.Second(Theme.Current.Accent))); }
        protected override void Extra(ToolStripItemCollection m)
        {
            ToolStripMenuItem s = new ToolStripMenuItem("Graph");
            for (int i = 0; i < Loudness.Styles.Length; i++) { int k = i; Item(s.DropDownItems, Loudness.Styles[i], Settings.GraphStyle == i, delegate { Settings.GraphStyle = k; }); }
            m.Add(s);
        }
    }

    class DeskSystem2 : DeskWidget
    {
        public DeskSystem2() : base("system") { }
        protected override SizeF Natural() { return new SizeF(320, 176); }
        protected override string Key() { return (int)(Stats.Cpu * 100) + "," + (int)(Stats.Ram * 100) + "," + (int)(Stats.Battery * 100) + "," + Stats.Speed(Stats.Down) + Stats.Speed(Stats.Up); }
        protected override void Paint2()
        {
            Theme t = Theme.Current; float u = U;
            RectangleF c = new RectangleF(8 * u, 8 * u, At.Width - 16 * u, At.Height - 16 * u);
            Card(c, 26 * u);
            bool bat = Stats.Battery >= 0; int n = bat ? 4 : 3; float w = (c.Width - 20 * u) / n;
            string[] names = { "CPU", "RAM", "Disk", "Battery" }; float[] v = { Stats.Cpu, Stats.Ram, Stats.Disk, Stats.Battery };
            Color[] k = { Color.FromArgb(255, 122, 92), Color.FromArgb(94, 206, 255), Color.FromArgb(255, 200, 88), Color.FromArgb(72, 224, 132) };
            for (int i = 0; i < n; i++)
            {
                float d = Math.Min(w - 12 * u, 62 * u), x = c.X + 10 * u + i * w + (w - d) / 2, y = c.Y + 18 * u;
                using (Pen p = new Pen(Color.FromArgb(46, t.Text), 6 * u)) G.DrawEllipse(p, x, y, d, d);
                using (Pen p = new Pen(k[i], 6 * u)) { p.StartCap = p.EndCap = LineCap.Round; G.DrawArc(p, x, y, d, d, -90, Math.Max(1, 360 * v[i])); }
                Str(((int)Math.Round(v[i] * 100)).ToString(), new RectangleF(x, y, d, d), 17 * u, FontStyle.Bold, t.Text, StringAlignment.Center);
                Str(names[i], new RectangleF(x - 12 * u, y + d + 6 * u, d + 24 * u, 20 * u), 12.5f * u, FontStyle.Regular, Color.FromArgb(205, t.Text), StringAlignment.Center);
            }
            Str("Down " + Stats.Speed(Stats.Down) + "B/s    Up " + Stats.Speed(Stats.Up) + "B/s", new RectangleF(c.X, c.Bottom - 34 * u, c.Width, 22 * u), 12.5f * u, FontStyle.Regular, Color.FromArgb(205, t.Text), StringAlignment.Center);
        }
    }

    class DeskCalendar2 : DeskWidget
    {
        public DeskCalendar2() : base("calendar") { }
        protected override SizeF Natural() { return new SizeF(290, 292); }
        protected override string Key() { return DateTime.Now.ToString("yyyyMMdd"); }
        protected override void Paint2()
        {
            Theme t = Theme.Current; float u = U; DateTime n = DateTime.Now;
            RectangleF c = new RectangleF(8 * u, 8 * u, At.Width - 16 * u, At.Height - 16 * u);
            Card(c, 26 * u);
            Str(n.ToString("MMMM yyyy"), new RectangleF(c.X + 20 * u, c.Y + 12 * u, c.Width, 28 * u), 17 * u, FontStyle.Bold, t.Text, StringAlignment.Near);
            DateTime first = new DateTime(n.Year, n.Month, 1); int lead = ((int)first.DayOfWeek + 6) % 7, days = DateTime.DaysInMonth(n.Year, n.Month);
            float w = (c.Width - 24 * u) / 7;
            for (int i = 0; i < 7; i++) Str("MTWTFSS".Substring(i, 1), new RectangleF(c.X + 12 * u + i * w, c.Y + 42 * u, w, 22 * u), 11.5f * u, FontStyle.Bold, Color.FromArgb(170, t.Text), StringAlignment.Center);
            for (int d = 1; d <= days; d++)
            {
                int k = lead + d - 1; RectangleF q = new RectangleF(c.X + 12 * u + (k % 7) * w, c.Y + 66 * u + (k / 7) * 32 * u, w, 30 * u); bool now = d == n.Day;
                if (now) using (SolidBrush b = new SolidBrush(t.Accent)) G.FillEllipse(b, q.X + w / 2 - 15 * u, q.Y, 30 * u, 30 * u);
                Str(d.ToString(), q, 13.5f * u, now ? FontStyle.Bold : FontStyle.Regular, now ? (t.Accent.GetBrightness() > 0.55f ? Color.FromArgb(14, 16, 26) : Color.White) : t.Text, StringAlignment.Center);
            }
        }
    }

    // ---------------------------------------------------------------- Live window previews (Windows draws them, so they cost almost no memory)
    class PreviewWindow : Form
    {
        readonly float D;
        List<IntPtr> windows = new List<IntPtr>();
        readonly List<IntPtr> thumbs = new List<IntPtr>();
        List<RectangleF> cells = new List<RectangleF>();
        public object Owner2;                                  // the dock icon this belongs to
        int hot = -1; bool hotClose;
        Bitmap glass;

        public PreviewWindow()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) D = g.DpiX / 96f;
            Text = "SKDock Preview";
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true; BackColor = Color.FromArgb(20, 22, 32);
        }

        int P(float v) { return (int)Math.Round(v * D); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80 | 0x08000000 | 0x8; return p; } }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }
            base.WndProc(ref m);
        }

        public void Open(object owner, List<IntPtr> hs, Rectangle icon, int edge)
        {
            Drop();
            Owner2 = owner;
            windows = new List<IntPtr>(hs);
            if (windows.Count > 6) windows.RemoveRange(6, windows.Count - 6);
            bool tall = edge == 1 || edge == 2;
            int cw = P(212), ch = P(150), pad = P(8), n = windows.Count;
            Size s = tall ? new Size(cw + pad * 2, n * ch + pad * 2) : new Size(n * cw + pad * 2, ch + pad * 2);
            Rectangle b = Screen.PrimaryScreen.Bounds;
            int x = icon.X + (icon.Width - s.Width) / 2, y = icon.Y + (icon.Height - s.Height) / 2, gap = P(10);
            if (edge == 0) y = icon.Y - gap - s.Height; else if (edge == 3) y = icon.Bottom + gap; else if (edge == 1) x = icon.Right + gap; else x = icon.X - gap - s.Width;
            x = Math.Max(b.X + 4, Math.Min(b.Right - s.Width - 4, x)); y = Math.Max(b.Y + 4, Math.Min(b.Bottom - s.Height - 4, y));
            Bounds = new Rectangle(x, y, s.Width, s.Height);
            int round = 2;
            try { Native.DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch { }   // round corners on Windows 11
            glass = Wallpaper.Frosted(Bounds, P(Settings.Blur));
            cells = new List<RectangleF>();
            for (int i = 0; i < n; i++)
            {
                RectangleF c = tall ? new RectangleF(pad, pad + i * ch, cw, ch) : new RectangleF(pad + i * cw, pad, cw, ch);
                cells.Add(c);
                IntPtr id = IntPtr.Zero;
                try
                {
                    if (Native.DwmRegisterThumbnail(Handle, windows[i], out id) == 0)
                    {
                        Native.POINT src;
                        Native.DwmQueryThumbnailSourceSize(id, out src);
                        RectangleF box = new RectangleF(c.X + P(8), c.Y + P(32), c.Width - P(16), c.Height - P(40));
                        float k = src.X < 1 || src.Y < 1 ? 1 : Math.Min(box.Width / src.X, box.Height / src.Y);
                        float w = src.X * k, h = src.Y * k;
                        Native.THUMB t = new Native.THUMB();
                        t.flags = 1 | 4 | 8; t.opacity = 255; t.visible = 1;
                        t.dst.L = (int)(box.X + (box.Width - w) / 2); t.dst.T = (int)(box.Y + (box.Height - h) / 2);
                        t.dst.R = (int)(t.dst.L + w); t.dst.B = (int)(t.dst.T + h);
                        Native.DwmUpdateThumbnailProperties(id, ref t);
                    }
                }
                catch { }
                thumbs.Add(id);
            }
            hot = -1;
            Native.ShowWindow(Handle, 8);
            Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            Invalidate();
        }

        void Drop()
        {
            foreach (IntPtr t in thumbs) if (t != IntPtr.Zero) try { Native.DwmUnregisterThumbnail(t); } catch { }
            thumbs.Clear();
            if (glass != null) { glass.Dispose(); glass = null; }
        }

        public bool Shown2 { get { return Owner2 != null; } }
        public void Shut()
        {
            if (Owner2 == null) return;
            Owner2 = null;
            Native.ShowWindow(Handle, 0);
            Drop();
        }
        protected override void Dispose(bool d) { Drop(); base.Dispose(d); }

        RectangleF CloseBox(int i) { return new RectangleF(cells[i].Right - P(30), cells[i].Y + P(6), P(22), P(22)); }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme t = Theme.Current;
            g.InterpolationMode = InterpolationMode.Bilinear; g.PixelOffsetMode = PixelOffsetMode.Half;
            g.Clear(Color.FromArgb(20, 22, 32));
            if (glass != null) g.DrawImage(glass, ClientRectangle);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(Math.Max(130, (int)t.Tint.A), t.Tint))) g.FillRectangle(b, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (Font f = new Font("Segoe UI", 12.5f * D, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                for (int i = 0; i < cells.Count; i++)
                {
                    RectangleF c = cells[i];
                    if (i == hot) using (GraphicsPath p = GlassWindow.Round(RectangleF.Inflate(c, -P(2), -P(2)), P(10))) using (SolidBrush b = new SolidBrush(Color.FromArgb(56, t.Accent))) g.FillPath(b, p);
                    sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                    using (SolidBrush b = new SolidBrush(t.Text)) g.DrawString(Shell.Title(windows[i]), f, b, new RectangleF(c.X + P(8), c.Y + P(4), c.Width - P(44), P(26)), sf);
                    if (i == hot)
                    {
                        RectangleF x = CloseBox(i);
                        using (SolidBrush b = new SolidBrush(hotClose ? Color.FromArgb(226, 62, 62) : Color.FromArgb(50, t.Text))) g.FillEllipse(b, x);
                        using (Pen p = new Pen(hotClose ? Color.White : t.Text, 1.6f * D)) { float k = P(7); g.DrawLine(p, x.X + k, x.Y + k, x.Right - k, x.Bottom - k); g.DrawLine(p, x.Right - k, x.Y + k, x.X + k, x.Bottom - k); }
                    }
                    if (Native.IsIconic(windows[i]) || thumbs[i] == IntPtr.Zero)
                    {
                        sf.Alignment = StringAlignment.Center;
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(170, t.Text))) g.DrawString("Minimised", f, b, new RectangleF(c.X, c.Y + P(30), c.Width, c.Height - P(36)), sf);
                        sf.Alignment = StringAlignment.Near;
                    }
                }
            using (Pen p = new Pen(t.Accent, 2 * D)) g.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1;
            for (int i = 0; i < cells.Count; i++) if (cells[i].Contains(e.Location)) h = i;
            bool x = h >= 0 && CloseBox(h).Contains(e.Location);
            if (h != hot || x != hotClose) { hot = h; hotClose = x; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (hot < 0 || hot >= windows.Count) return;
            IntPtr h = windows[hot];
            if (e.Button == MouseButtons.Middle || hotClose) Native.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);
            else if (e.Button == MouseButtons.Left) Shell.Activate(h);
            Shut();
        }
    }

    // ---------------------------------------------------------------- Colour picker: click anywhere to copy that colour
    class Picker : Form
    {
        static bool open;
        readonly Action<string> done;

        public static int[] Recent()
        {
            int[] r = { 0x7AA2FF, 0xFFB446 };
            string[] p = Settings.Picked.Split(',');
            for (int i = 0; i < 2 && i < p.Length; i++) { int v; if (int.TryParse(p[i], System.Globalization.NumberStyles.HexNumber, null, out v)) r[i] = v & 0xFFFFFF; }
            return r;
        }

        public static void Start(Action<string> done) { if (!open) new Picker(done).Show(); }

        Picker(Action<string> d)
        {
            done = d; open = true;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; KeyPreview = true;
            StartPosition = FormStartPosition.Manual; Bounds = SystemInformation.VirtualScreen;
            BackColor = Color.Black; Opacity = 0.01; Cursor = Cursors.Cross; Text = "SKDock Picker";
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Native.SetForegroundWindow(Handle); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); }
        protected override void OnFormClosed(FormClosedEventArgs e) { open = false; base.OnFormClosed(e); BeginInvoke(new Action(Dispose)); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) { Close(); return; }
            Point c = Cursor.Position;
            Opacity = 0; Hide(); Thread.Sleep(50);
            string hex = null;
            try
            {
                using (Bitmap b = new Bitmap(1, 1))
                {
                    using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(c, Point.Empty, new Size(1, 1));
                    hex = (b.GetPixel(0, 0).ToArgb() & 0xFFFFFF).ToString("X6");
                }
                Clipboard.SetText("#" + hex);
                Settings.Picked = hex + "," + Recent()[0].ToString("X6");
                Settings.Save();
            }
            catch (Exception x) { Program.Log(x); }
            Close();
            if (hex != null) done("#" + hex);
        }
    }

    // ---------------------------------------------------------------- Window tiling
    static class Tiler
    {
        public static readonly string[] Names = { "Main and side", "Main on top", "Grid", "Spiral" };
        static readonly Dictionary<IntPtr, Place> before = new Dictionary<IntPtr, Place>();
        struct Place { public Native.RECT At; public bool Full; }
        static List<IntPtr> order = new List<IntPtr>();
        static readonly object gate = new object();

        static List<IntPtr> Tileable()
        {
            List<IntPtr> r = new List<IntPtr>();
            foreach (IntPtr h in Shell.AppWindows())
            {
                int st = Native.GetWindowLong(h, -16);
                if (Native.IsIconic(h) || (st & 0x40000) == 0 || (st & 0xC00000) != 0xC00000) continue;   // only normal, resizable windows
                if (Shell.IsFullScreen(h) || !Screen.FromHandle(h).Primary) continue;
                r.Add(h);
                if (r.Count == 8) break;
            }
            return r;
        }

        public static void Tile(bool keepOrder)
        {
            ThreadPool.QueueUserWorkItem(delegate { try { lock (gate) Run(keepOrder); } catch (Exception e) { Program.Log(e); } });
        }

        // Runs on its own thread: a window that is not answering must not freeze the dock.
        static void Run(bool keepOrder)
        {
            List<IntPtr> now = Tileable();
            if (keepOrder)                                      // new windows join at the end, the rest stay put
            {
                List<IntPtr> o = order.FindAll(delegate(IntPtr h) { return now.Contains(h); });
                foreach (IntPtr h in now) if (!o.Contains(h)) o.Add(h);
                now = o;
            }
            order = now;
            if (now.Count == 0) return;
            Rectangle a = Screen.PrimaryScreen.WorkingArea;
            int g = Settings.TileGap;
            if (Settings.HideMode == 0) a = DockWindow.WithoutDock(a);
            a.Inflate(-g, -g);
            List<Rectangle> r = Layout(a, now.Count, g);
            for (int i = 0; i < now.Count; i++)
            {
                IntPtr h = now[i];
                if (!before.ContainsKey(h))
                {
                    Place p = new Place();
                    p.Full = Native.IsZoomed(h);
                    if (p.Full) Native.ShowWindow(h, 9);
                    if (Native.GetWindowRect(h, out p.At)) before[h] = p;
                }
                if (Native.IsZoomed(h)) Native.ShowWindow(h, 9);
                Rectangle q = r[i];
                Native.RECT w, v;                               // windows have an invisible border, so allow for it
                Native.GetWindowRect(h, out w);
                bool ok = false; v = w;
                try { ok = Native.DwmGetFrame(h, 9, out v, 16) == 0 && v.R > v.L; } catch { }
                if (ok) q = Rectangle.FromLTRB(q.Left - (v.L - w.L), q.Top - (v.T - w.T), q.Right + (w.R - v.R), q.Bottom + (w.B - v.B));
                Native.SetWindowPos(h, IntPtr.Zero, q.X, q.Y, q.Width, q.Height, 0x4014);
            }
        }

        static List<Rectangle> Layout(Rectangle a, int n, int g)
        {
            List<Rectangle> r = new List<Rectangle>();
            if (n == 1) { r.Add(a); return r; }
            int m = Settings.TileLayout;
            if (m == 0 || m == 1)
            {
                int big = (int)((m == 0 ? a.Width : a.Height) * 0.56f);
                r.Add(m == 0 ? new Rectangle(a.X, a.Y, big - g / 2, a.Height) : new Rectangle(a.X, a.Y, a.Width, big - g / 2));
                float len = ((m == 0 ? a.Height : a.Width) - g * (n - 2)) / (float)(n - 1);
                for (int i = 0; i < n - 1; i++)
                {
                    int s = (int)(i * (len + g));
                    r.Add(m == 0 ? new Rectangle(a.X + big + g / 2, a.Y + s, a.Width - big - g / 2, (int)len) : new Rectangle(a.X + s, a.Y + big + g / 2, (int)len, a.Height - big - g / 2));
                }
                return r;
            }
            if (m == 2)
            {
                int cols = (int)Math.Ceiling(Math.Sqrt(n)), rows = (n + cols - 1) / cols;
                for (int i = 0; i < n; i++)
                {
                    int row = i / cols, inRow = row == rows - 1 ? n - row * cols : cols;
                    float w = (a.Width - g * (inRow - 1)) / (float)inRow, h = (a.Height - g * (rows - 1)) / (float)rows;
                    r.Add(new Rectangle((int)(a.X + (i - row * cols) * (w + g)), (int)(a.Y + row * (h + g)), (int)w, (int)h));
                }
                return r;
            }
            Rectangle left = a;
            for (int i = 0; i < n; i++)
            {
                if (i == n - 1) { r.Add(left); break; }
                if (left.Width >= left.Height) { int w = (left.Width - g) / 2; r.Add(new Rectangle(left.X, left.Y, w, left.Height)); left = Rectangle.FromLTRB(left.X + w + g, left.Y, left.Right, left.Bottom); }
                else { int h = (left.Height - g) / 2; r.Add(new Rectangle(left.X, left.Y, left.Width, h)); left = Rectangle.FromLTRB(left.X, left.Y + h + g, left.Right, left.Bottom); }
            }
            return r;
        }

        public static void Undo()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                lock (gate)
                {
                    foreach (KeyValuePair<IntPtr, Place> k in before)
                    {
                        if (!Native.IsWindow(k.Key)) continue;
                        Native.RECT q = k.Value.At;
                        Native.SetWindowPos(k.Key, IntPtr.Zero, q.L, q.T, q.R - q.L, q.B - q.T, 0x4014);
                        if (k.Value.Full) Native.ShowWindowAsync(k.Key, 3);
                    }
                    before.Clear(); order.Clear();
                }
            });
        }

        // Automatic mode: arrange again when a window opens, closes or is minimised.
        static string last = "";
        public static void Watch()
        {
            if (!Settings.AutoTile) { last = ""; return; }
            List<IntPtr> h = Tileable();
            h.Sort(delegate(IntPtr a, IntPtr b) { return a.ToInt64().CompareTo(b.ToInt64()); });
            string s = "";
            foreach (IntPtr x in h) s += x + ",";
            if (s == last) return;
            last = s;
            Tile(true);
        }
    }

    // Colours the edge of the window you are using (Windows 11 only; older versions ignore it).
    static class ActiveEdge
    {
        static IntPtr current;
        static int colour = -1;
        public static void Set(IntPtr h)
        {
            Color a = Theme.Current.Accent;
            int c = Settings.WindowEdge ? a.R | a.G << 8 | a.B << 16 : -1;
            if (h == current && c == colour) return;
            int none = -1;                                      // -1 = back to the Windows default
            try
            {
                if (current != IntPtr.Zero && colour != -1) Native.DwmSetWindowAttribute(current, 34, ref none, 4);
                if (c != -1 && h != IntPtr.Zero) Native.DwmSetWindowAttribute(h, 34, ref c, 4);
            }
            catch { }
            current = h; colour = c;
        }
        public static void Clear() { bool was = Settings.WindowEdge; Settings.WindowEdge = false; Set(IntPtr.Zero); Settings.WindowEdge = was; }
    }

    // ---------------------------------------------------------------- Small sums typed into the launcher
    static class Sums
    {
        static string s; static int i;
        public static string Try(string text)
        {
            s = text.Replace(" ", "").Replace("x", "*").Replace("\u00d7", "*").Replace("\u00f7", "/").Replace(",", ""); i = 0;
            if (s.Length < 3 || s.IndexOfAny("+-*/^%".ToCharArray(), 1) < 0) return null;
            foreach (char c in s) if ("0123456789.+-*/^%()".IndexOf(c) < 0) return null;
            try
            {
                double v = Add();
                if (i != s.Length || double.IsNaN(v) || double.IsInfinity(v)) return null;
                return Math.Round(v, 10).ToString("0.##########", System.Globalization.CultureInfo.InvariantCulture);
            }
            catch { return null; }
        }
        static double Add() { double v = Mul(); while (i < s.Length && (s[i] == '+' || s[i] == '-')) { char o = s[i++]; double b = Mul(); v = o == '+' ? v + b : v - b; } return v; }
        static double Mul() { double v = Neg(); while (i < s.Length && (s[i] == '*' || s[i] == '/' || s[i] == '%')) { char o = s[i++]; double b = Neg(); v = o == '*' ? v * b : o == '/' ? v / b : v % b; } return v; }
        static double Neg() { if (i < s.Length && s[i] == '-') { i++; return -Neg(); } return Pow(); }
        static double Pow() { double v = One(); if (i < s.Length && s[i] == '^') { i++; return Math.Pow(v, Neg()); } return v; }
        static double One()
        {
            if (s[i] == '(') { i++; double v = Add(); if (s[i++] != ')') throw new FormatException(); return v; }
            int a = i;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
            return double.Parse(s.Substring(a, i - a), System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    // ---------------------------------------------------------------- Details behind the Wi-Fi and Bluetooth switches
    class NetRow { public string Name, Note = "", Profile = ""; public int Signal = -1, Battery = -1; public bool On, Known, Locked, Le; public string Mac = ""; public int Kind; }

    static class Details
    {
        public static volatile List<NetRow> Rows = new List<NetRow>();
        public static volatile string Info = "", Problem = "";
        static int busy; static volatile int want;

        public static void Load(int page, bool scan, Action done)
        {
            want = page;
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<NetRow> r = new List<NetRow>(); string info = "", problem = "";
                try { if (page == 1) Networks(r, scan, ref info, ref problem); else Devices(r, ref info); }
                catch (Exception e) { Program.Log(e); problem = "Windows did not give the list"; }
                if (want != page) { busy = 0; Load(want, true, done); return; }       // the other page was opened meanwhile
                Rows = r; Info = info; Problem = problem; busy = 0;
                done();
            });
        }

        // ------------------------------------------------ Wi-Fi
        static IntPtr Card(IntPtr h, out Guid id)
        {
            id = Guid.Empty; IntPtr list;
            if (Native.WlanEnumInterfaces(h, IntPtr.Zero, out list) != 0) return IntPtr.Zero;
            bool any = Marshal.ReadInt32(list) > 0;
            if (any) id = (Guid)Marshal.PtrToStructure(new IntPtr(list.ToInt64() + 8), typeof(Guid));
            Native.WlanFreeMemory(list);
            return any ? h : IntPtr.Zero;
        }

        static void Networks(List<NetRow> rows, bool scan, ref string info, ref string problem)
        {
            foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 || n.OperationalStatus != OperationalStatus.Up) continue;
                foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254")) { info = n.Speed / 1000000 + " Mbps   IP " + a.Address; break; }
                if (info != "") break;
            }
            uint ver; IntPtr h, list; Guid id;
            if (Native.WlanOpenHandle(2, IntPtr.Zero, out ver, out h) != 0) { problem = "Wi-Fi is not available"; return; }
            try
            {
                if (Card(h, out id) == IntPtr.Zero) { problem = "No Wi-Fi adapter found"; return; }
                if (scan) Native.WlanScan(h, ref id, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                int e = Native.WlanGetAvailableNetworkList(h, ref id, 0, IntPtr.Zero, out list);
                if (e == 5) { problem = "location"; if (Switches.Network != "") { NetRow me = new NetRow(); me.Name = Switches.Network; me.On = me.Known = true; me.Note = "Connected"; rows.Add(me); } return; }
                if (e != 0) { problem = Switches.Wifi == 1 ? "Looking for networks..." : ""; return; }
                int count = Marshal.ReadInt32(list);
                for (int i = 0; i < count; i++)
                {
                    long at = list.ToInt64() + 8 + i * 628L;
                    int len = Math.Min(32, Marshal.ReadInt32(new IntPtr(at + 512)));
                    if (len <= 0) continue;                     // hidden network
                    byte[] b = new byte[len]; Marshal.Copy(new IntPtr(at + 516), b, 0, len);
                    int flags = Marshal.ReadInt32(new IntPtr(at + 620));
                    NetRow w = new NetRow();
                    w.Name = Encoding.UTF8.GetString(b); w.Profile = Marshal.PtrToStringUni(new IntPtr(at));
                    w.Signal = Marshal.ReadInt32(new IntPtr(at + 604)); w.Locked = Marshal.ReadInt32(new IntPtr(at + 608)) != 0;
                    w.On = (flags & 1) != 0; w.Known = (flags & 2) != 0;
                    NetRow twin = rows.Find(delegate(NetRow x) { return x.Name == w.Name; });
                    if (twin != null) { if (!w.On && (twin.On || twin.Known || !w.Known)) continue; rows.Remove(twin); }
                    rows.Add(w);
                }
                Native.WlanFreeMemory(list);
                foreach (NetRow w in rows) w.Note = w.On ? "Connected" : w.Known ? "Saved" : w.Locked ? "Needs a password" : "Open";
                rows.Sort(delegate(NetRow a, NetRow b) { return Rank(b).CompareTo(Rank(a)); });
            }
            finally { Native.WlanCloseHandle(h, IntPtr.Zero); }
        }
        static int Rank(NetRow r) { return (r.On ? 1000 : 0) + (r.Known ? 200 : 0) + r.Signal; }

        // Joins a network that Windows already knows. New ones need a password, and Windows' own list asks for that.
        public static void Join(NetRow r, Action<string> say)
        {
            if (r.On) return;
            if (!r.Known) { Shell.OpenSoon("ms-availablenetworks:"); return; }
            Wlan(delegate(IntPtr h, Guid id)
            {
                Native.WLANJOIN p = new Native.WLANJOIN(); p.profile = r.Profile; p.kind = 1;
                return Native.WlanConnect(h, ref id, ref p, IntPtr.Zero) == 0;
            }, "Connecting to " + r.Name, say);
        }
        public static void Leave(Action<string> say) { Wlan(delegate(IntPtr h, Guid id) { return Native.WlanDisconnect(h, ref id, IntPtr.Zero) == 0; }, "Disconnected", say); }

        static void Wlan(Func<IntPtr, Guid, bool> work, string good, Action<string> say)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                uint v; IntPtr h; bool ok = false;
                try { if (Native.WlanOpenHandle(2, IntPtr.Zero, out v, out h) == 0) { Guid id; if (Card(h, out id) != IntPtr.Zero) ok = work(h, id); Native.WlanCloseHandle(h, IntPtr.Zero); } }
                catch (Exception e) { Program.Log(e); }
                say(ok ? good : "Windows could not do that");
            });
        }

        // ------------------------------------------------ Bluetooth
        static void Devices(List<NetRow> rows, ref string info)
        {
            List<string> have = new List<string>();
            Classic(rows, have);
            try { LowEnergy(rows, have); } catch { }            // mice, pens and watches
            int on = 0; foreach (NetRow r in rows) if (r.On) on++;
            info = rows.Count == 0 ? "" : on == 0 ? "Nothing connected" : on == 1 ? "1 device connected" : on + " devices connected";
            rows.Sort(delegate(NetRow a, NetRow b) { return a.On != b.On ? (a.On ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
        }

        static void Classic(List<NetRow> rows, List<string> have)
        {
            Native.BTSEARCH q = new Native.BTSEARCH(); q.size = Marshal.SizeOf(typeof(Native.BTSEARCH)); q.paired = q.remembered = q.connected = 1;
            Native.BTDEVICE d = new Native.BTDEVICE(); d.size = Marshal.SizeOf(typeof(Native.BTDEVICE));
            IntPtr f = Native.BluetoothFindFirstDevice(ref q, ref d);
            if (f != IntPtr.Zero)
            {
                do
                {
                    if (d.paired == 0 && d.connected == 0) continue;
                    string mac = (d.address & 0xFFFFFFFFFFFFL).ToString("X12");
                    have.Add(mac); NetRow c = Device(d.name, mac, d.connected != 0, (int)(d.kind >> 8 & 31)); c.Mac = mac; c.Kind = (int)(d.kind >> 8 & 31); rows.Add(c);
                } while (Native.BluetoothFindNextDevice(f, ref d));
                Native.BluetoothFindDeviceClose(f);
            }
        }

        // Which device is connected right now, for the switch and the small notch. Headphones come before anything else.
        static int leAt; static List<NetRow> le = new List<NetRow>();
        public static void Joined()
        {
            if (Interlocked.CompareExchange(ref joining, 1, 0) != 0) return;
            try { Joined2(); } catch (Exception e) { Program.Log(e); } finally { joining = 0; }
        }
        static int joining;
        static void Joined2()
        {
            List<NetRow> rows = new List<NetRow>(); List<string> have = new List<string>();
            try { Classic(rows, have); } catch (Exception e) { if (leAt == 0) Program.Log(e); }
            if (leAt == 0 || Environment.TickCount - leAt > 45000)            // mice and pens take longer to ask, so less often
            {
                leAt = Environment.TickCount | 1; List<NetRow> l = new List<NetRow>(); try { LowEnergy(l, new List<string>(have)); } catch { } le = l;
            }
            rows.AddRange(le);
            NetRow best = null; int on = 0;
            foreach (NetRow r in rows) if (r.On) { on++; if (best == null || r.Note.EndsWith("audio") && !best.Note.EndsWith("audio")) best = r; }
            Switches.BtBattery = best == null ? -1 : best.Battery; Switches.BtMore = Math.Max(0, on - 1); Switches.BtName = best == null ? "" : best.Name;
        }

        static NetRow Device(string name, string mac, bool on, int kind)
        {
            NetRow r = new NetRow(); r.Name = string.IsNullOrEmpty(name) ? "Unnamed device" : name; r.On = on; r.Known = true;
            if (on) r.Battery = BatteryOf(mac);
            string type = kind == 1 ? "Computer" : kind == 2 ? "Phone" : kind == 4 ? "Audio" : kind == 5 ? "Mouse or keyboard" : kind == 7 ? "Watch" : "";
            r.Note = (on ? "Connected" : "Paired") + (type != "" ? ", " + type.ToLower() : "");
            return r;
        }

        static void LowEnergy(List<NetRow> rows, List<string> have)
        {
            Type le = NowPlaying.Rt("Windows.Devices.Bluetooth.BluetoothLEDevice", "Windows.Devices.Bluetooth"), info = NowPlaying.Rt("Windows.Devices.Enumeration.DeviceInformation", "Windows.Devices.Enumeration"),
                 many = NowPlaying.Rt("Windows.Devices.Enumeration.DeviceInformationCollection", "Windows.Devices.Enumeration");
            object sel = le.GetMethod("GetDeviceSelectorFromPairingState").Invoke(null, new object[] { true });
            object list = NowPlaying.Wait(info.GetMethod("FindAllAsync", new Type[] { typeof(string) }).Invoke(null, new object[] { sel }), many);
            foreach (object o in (System.Collections.IEnumerable)list)
            {
                string id = info.GetProperty("Id").GetValue(o, null) as string;
                object dev = NowPlaying.Wait(le.GetMethod("FromIdAsync").Invoke(null, new object[] { id }), le);
                if (dev == null) continue;
                string mac = ((ulong)le.GetProperty("BluetoothAddress").GetValue(dev, null)).ToString("X12");
                bool on = Convert.ToInt32(le.GetProperty("ConnectionStatus").GetValue(dev, null)) == 1;
                if (!have.Contains(mac)) { have.Add(mac); NetRow c = Device(info.GetProperty("Name").GetValue(o, null) as string, mac, on, 0); c.Mac = mac; c.Le = true; rows.Add(c); }
                IDisposable x = dev as IDisposable; if (x != null) x.Dispose();
            }
        }

        // Connect, disconnect and remove. Headphones and speakers are asked through Windows' own sound driver, as the sound settings do;
        // anything else can be let go through the Bluetooth radio, and comes back by itself when it is used.
        public static volatile string Working = "", WorkingOn = ""; public static void Work(string mac, string what) { WorkingOn = what; Working = mac; }
        public static void Link(NetRow r, bool on, Action<string> say, Action again)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool asked = false; try { asked = Sound(r, on); } catch (Exception e) { Program.Log(e); }
                if (!on) { try { if (!asked || !Until(r, false, 2500)) asked |= Drop(r.Mac); } catch (Exception e) { Program.Log(e); } }
                bool good = asked && Until(r, on, on ? 12000 : 4000); Working = ""; Program.Note("bluetooth " + (on ? "connect" : "disconnect") + ", kind " + r.Kind + ", asked " + asked + ", done " + good);
                say(good ? r.Name + (on ? " connected" : " disconnected") : on ? (r.Kind == 4 ? "No answer. Is " + r.Name + " on and near?" : "Connect from the device itself") : "Windows could not do that"); again();
            });
        }
        public static void Forget(NetRow r, Action<string> say, Action again)
        {
            ThreadPool.QueueUserWorkItem(delegate { int e = -1; try { long a = Convert.ToInt64(r.Mac, 16); e = Native.BluetoothRemoveDevice(ref a); } catch (Exception x) { Program.Log(x); } Working = ""; say(e == 0 ? r.Name + " removed" : "Windows could not do that"); Thread.Sleep(600); again(); });
        }
        static bool Until(NetRow r, bool on, int ms)
        {
            int t = Environment.TickCount; while (true) { List<NetRow> l = new List<NetRow>(); Classic(l, new List<string>()); NetRow x = l.Find(delegate(NetRow q) { return q.Mac == r.Mac; }); if (x != null ? x.On == on : !on) return true; if (Environment.TickCount - t > ms) return false; Thread.Sleep(500); }
        }
        static bool Drop(string mac)
        {
            bool ok = false; Native.BTRADIO q = new Native.BTRADIO(); q.size = Marshal.SizeOf(typeof(Native.BTRADIO)); IntPtr radio, f = Native.BluetoothFindFirstRadio(ref q, out radio); if (f == IntPtr.Zero) return false;
            do { long a = Convert.ToInt64(mac, 16); int got; if (Native.BtControl(radio, 0x41000C, ref a, 8, IntPtr.Zero, 0, out got, IntPtr.Zero)) ok = true; Native.CloseHandle(radio); } while (Native.BluetoothFindNextRadio(f, out radio));
            Native.BluetoothFindRadioClose(f); return ok;
        }
        static string NameOf(Native.IMMDevice d)
        {
            try { Native.IPropertyStore ps; d.OpenPropertyStore(0, out ps); Native.PROPKEY k = new Native.PROPKEY(); k.set = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"); k.id = 14; Native.PROPVARIANT v = new Native.PROPVARIANT(); ps.GetValue(ref k, ref v); string s = v.kind == 31 ? Marshal.PtrToStringUni(v.data) : ""; Native.PropVariantClear(ref v); return s ?? ""; } catch { return ""; }
        }
        static bool Sound(NetRow r, bool on)
        {
            bool ok = false; object en = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); Native.IMMDeviceEnumerator all = (Native.IMMDeviceEnumerator)en; Native.IMMDeviceCollection list; all.EnumAudioEndpoints(2, 15, out list); uint n; list.GetCount(out n); List<string> done = new List<string>();
            for (uint i = 0; i < n; i++)
            {
                try
                {
                    Native.IMMDevice d; list.Item(i, out d); object o; Guid g = typeof(Native.IDeviceTopology).GUID; d.Activate(ref g, 23, IntPtr.Zero, out o); Native.IConnector c; if (((Native.IDeviceTopology)o).GetConnector(0, out c) != 0) continue; string id; if (c.GetDeviceIdConnectedTo(out id) != 0 || id == null) continue;
                    string low = id.ToLowerInvariant(); if (low.IndexOf("bth") < 0 || done.Contains(low)) continue;
                    if (low.IndexOf(r.Mac.ToLowerInvariant()) < 0 && NameOf(d).IndexOf(r.Name, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    done.Add(low); Native.IMMDevice k; all.GetDevice(id, out k); Guid kg = typeof(Native.IKsControl).GUID; k.Activate(ref kg, 23, IntPtr.Zero, out o);
                    Native.KSPROP p = new Native.KSPROP(); p.set = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"); p.id = on ? 0 : 1; p.flags = 1; int got; int hr = ((Native.IKsControl)o).KsProperty(ref p, Marshal.SizeOf(typeof(Native.KSPROP)), IntPtr.Zero, 0, out got); if (hr >= 0) ok = true; else Program.Note("bluetooth sound 0x" + hr.ToString("X8"));
                }
                catch (Exception e) { Program.Note("bluetooth sound " + e.Message); }
            }
            return ok;
        }

        // Windows keeps the battery level that headsets and mice report as a property of the device.
        static int BatteryOf(string mac)
        {
            try
            {
                foreach (string bus in new string[] { "BTHENUM", "BTHLE", "BTHLEDevice" })
                {
                    int len; if (Native.CM_Get_Device_ID_List_Size(out len, bus, 0x101) != 0 || len < 2) continue;
                    char[] all = new char[len]; if (Native.CM_Get_Device_ID_List(bus, all, len, 0x101) != 0) continue;
                    foreach (string id in new string(all).Split(new char[] { '\0' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (id.IndexOf(mac, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        uint node; if (Native.CM_Locate_DevNode(out node, id, 0) != 0) continue;
                        Native.PROPKEY k = new Native.PROPKEY(); k.set = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"); k.id = 2;
                        uint type, size = 4; byte[] v = new byte[4];
                        if (Native.CM_Get_DevNode_Property(node, ref k, out type, v, ref size, 0) == 0 && size >= 1 && v[0] <= 100) return v[0];
                    }
                }
            }
            catch { }
            return -1;
        }
    }

    // ---------------------------------------------------------------- Quick switches: Wi-Fi, Bluetooth and friends
    static class Switches
    {
        public static readonly string[] Names = { "Wi-Fi", "Bluetooth", "Flight mode", "Dark mode", "Keep awake", "Power", "Microphone", "Night light" };
        static readonly string[] Pages = { "ms-settings:network-wifi", "ms-settings:bluetooth", "ms-settings:network-airplanemode", "ms-settings:colors", "ms-settings:powersleep", "ms-settings:powersleep", "ms-settings:sound", "ms-settings:nightlight" };
        // -1 not available, 0 off, 1 on
        public static volatile bool Muted;
        public static volatile int Wifi = -1, Bluetooth = -1, Mic = -1, Dark = -1, PowerMode = -1;
        public static volatile bool Awake;
        public static volatile string Network = "";
        public static volatile string BtName = ""; public static volatile int BtBattery = -1, BtMore = 0; static int btCount;
        static object wifi, blue;
        static Type tRadio, tState, tNet;
        static bool tried; static int count, busy;
        static bool wifiWas = true, blueWas = true;

        public static int State(int i)
        {
            switch (i)
            {
                case 0: return Wifi;
                case 1: return Bluetooth;
                case 2: return Wifi < 0 && Bluetooth < 0 ? -1 : Wifi != 1 && Bluetooth != 1 ? 1 : 0;
                case 3: return Dark;
                case 4: return Awake ? 1 : 0;
                case 5: return PowerMode < 0 ? -1 : PowerMode == 1 ? 0 : 1;
                case 6: return Mic;
                case 7: return Settings.NightOn ? 1 : 0;
                default: return 0;
            }
        }

        public static string Label(int i)
        {
            if (i == 0 && Wifi == 1 && Network != "") return Network;
            if (i == 1 && Bluetooth != 0 && BtName != "") return BtName + (BtMore > 0 ? " +" + BtMore : "");
            if (i == 5 && PowerMode >= 0) return new string[] { "Saver", "Balanced", "Full power" }[PowerMode];
            if (i == 6) return Mic == 0 ? "Mic off" : "Mic";
            return Names[i];
        }

        public static void OpenPage(int i) { Shell.OpenSoon(Pages[i]); }

        // Called every second by the stats thread; the slower checks run every third time.
        public static void Poll(bool now)
        {
            if (!now && count++ % 3 != 0) return;
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            try
            {
                if (!tried)
                {
                    tried = true;
                    try { FindRadios(); } catch (Exception e) { Program.Log(e); }
                    try { tNet = NowPlaying.Rt("Windows.Networking.Connectivity.NetworkInformation", "Windows.Networking.Connectivity"); } catch { }
                }
                Wifi = Read(wifi); Bluetooth = Read(blue);
                if (Bluetooth == 0) { BtName = ""; BtBattery = -1; BtMore = 0; }
                else if (now || btCount++ % 3 == 0) ThreadPool.QueueUserWorkItem(delegate { Details.Joined(); });
                if (!now) return;                               // the rest only matters while the notch is open
                Network = Wifi == 1 ? NetName() : "";
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Themes))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    Dark = v is int && (int)v == 0 ? 1 : 0;
                }
                try
                {
                    Guid g;
                    if (Native.PowerGetEffectiveOverlayScheme(out g) != 0) PowerMode = -1;
                    else PowerMode = g == Saver ? 0 : g == Full ? 2 : 1;
                }
                catch { PowerMode = -1; }
                try
                {
                    Native.IAudioEndpointVolume v = Volume.Mic();
                    int m; v.GetMute(out m); Mic = m == 0 ? 1 : 0;
                    try { int q; Volume.Get().GetMute(out q); Muted = q != 0; } catch { }
                    Marshal.ReleaseComObject(v);
                }
                catch { Mic = -1; }
            }
            finally { busy = 0; }
        }

        const string Themes = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        static readonly Guid Saver = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"), Full = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");

        static void FindRadios()
        {
            tRadio = NowPlaying.Rt("Windows.Devices.Radios.Radio", "Windows.System.Devices");
            tState = NowPlaying.Rt("Windows.Devices.Radios.RadioState", "Windows.System.Devices");
            Type access = NowPlaying.Rt("Windows.Devices.Radios.RadioAccessStatus", "Windows.System.Devices");
            NowPlaying.Wait(tRadio.GetMethod("RequestAccessAsync").Invoke(null, null), access);
            object list = NowPlaying.Wait(tRadio.GetMethod("GetRadiosAsync").Invoke(null, null), typeof(IReadOnlyList<>).MakeGenericType(tRadio));
            foreach (object r in (System.Collections.IEnumerable)list)
            {
                int kind = Convert.ToInt32(tRadio.GetProperty("Kind").GetValue(r, null));
                if (kind == 1 && wifi == null) wifi = r;
                if (kind == 3 && blue == null) blue = r;
            }
        }

        static int Read(object radio)
        {
            if (radio == null) return -1;
            try { return Convert.ToInt32(tRadio.GetProperty("State").GetValue(radio, null)) == 1 ? 1 : 0; } catch { return -1; }
        }

        static string NetName()
        {
            if (tNet == null) return "";
            try
            {
                object p = tNet.GetMethod("GetInternetConnectionProfile").Invoke(null, null);
                if (p == null) return "";
                Type t = NowPlaying.Rt("Windows.Networking.Connectivity.ConnectionProfile", "Windows.Networking.Connectivity");
                if (!(bool)t.GetProperty("IsWlanConnectionProfile").GetValue(p, null)) return "";
                return t.GetProperty("ProfileName").GetValue(p, null) as string ?? "";
            }
            catch { return ""; }
        }

        static bool SetRadio(object radio, bool on)
        {
            if (radio == null) return false;
            Type access = NowPlaying.Rt("Windows.Devices.Radios.RadioAccessStatus", "Windows.System.Devices");
            object r = NowPlaying.Wait(tRadio.GetMethod("SetStateAsync").Invoke(radio, new object[] { Enum.ToObject(tState, on ? 1 : 2) }), access);
            return Convert.ToInt32(r) == 1;
        }

        // Runs from the notch. Slow parts happen in the background; done is called with a short message.
        public static void Press(int i, Action<string> done)
        {
            if (i == 4)
            {
                Awake = !Awake;                                 // must be set from a thread that stays alive: this one
                Native.SetThreadExecutionState(Awake ? 0x80000003 : 0x80000000);
                done(Awake ? "Screen will stay on" : "Screen can sleep again");
                return;
            }
            if (i == 7)
            {
                Settings.NightOn = !Settings.NightOn; Settings.Save();
                NightLight.Go(delegate(bool ok) { if (!ok) { Settings.NightOn = false; Settings.Save(); OpenPage(7); } done(!ok ? "This screen needs Windows' night light" : Settings.NightOn ? "Night light on" : "Night light off"); }); return;
            }
            if (State(i) < 0) { OpenPage(i); return; }
            int was = State(i);
            if (i == 0) Wifi = 1 - was; else if (i == 1) Bluetooth = 1 - was; else if (i == 3) Dark = 1 - was; else if (i == 6) Mic = 1 - was;   // show it at once
            else if (i == 5) PowerMode = (PowerMode + 1) % 3;
            int mode = PowerMode;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string say = null;
                try
                {
                    bool ok = true;
                    if (i == 0) { ok = SetRadio(wifi, was == 0); say = was == 0 ? "Wi-Fi on" : "Wi-Fi off"; }
                    else if (i == 1) { ok = SetRadio(blue, was == 0); say = was == 0 ? "Bluetooth on" : "Bluetooth off"; }
                    else if (i == 2)
                    {
                        if (was == 0) { wifiWas = Wifi == 1; blueWas = Bluetooth == 1; SetRadio(wifi, false); SetRadio(blue, false); say = "Flight mode on"; }
                        else { if (wifiWas) SetRadio(wifi, true); if (blueWas) SetRadio(blue, true); say = "Flight mode off"; }
                    }
                    else if (i == 3)
                    {
                        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Themes))
                        {
                            k.SetValue("AppsUseLightTheme", was == 1 ? 1 : 0, RegistryValueKind.DWord);
                            k.SetValue("SystemUsesLightTheme", was == 1 ? 1 : 0, RegistryValueKind.DWord);
                        }
                        IntPtr r;
                        Native.SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 300, out r);
                        say = was == 1 ? "Light mode" : "Dark mode";
                    }
                    else if (i == 5) { ok = Native.PowerSetActiveOverlayScheme(mode == 0 ? Saver : mode == 2 ? Full : Guid.Empty) == 0; say = "Power: " + Label(5); }
                    else if (i == 6) { Guid g = Guid.Empty; Volume.Mic().SetMute(was, ref g); say = was == 1 ? "Microphone off" : "Microphone on"; }
                    if (!ok) { say = "Windows did not allow that"; OpenPage(i); }
                }
                catch (Exception e) { Program.Log(e); say = "That did not work here"; OpenPage(i); }
                Poll(true);
                done(say);
            });
        }

        // ------------------------------------------------ icons
        public static void Icon(Graphics g, int i, RectangleF r, Color c, int state, float dpi)
        {
            float x = r.X + r.Width / 2, y = r.Y + r.Height / 2, u = r.Width / 2;
            using (SolidBrush b = new SolidBrush(c))
            using (Pen p = new Pen(c, Math.Max(1.3f, u * 0.17f)))
            {
                p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (i)
                {
                    case 0:
                        for (int k = 1; k <= 3; k++) { float q = u * 0.42f * k; g.DrawArc(p, x - q, y + u * 0.62f - q, q * 2, q * 2, 225, 90); }
                        g.FillEllipse(b, x - u * 0.13f, y + u * 0.5f, u * 0.26f, u * 0.26f);
                        break;
                    case 1:
                        g.DrawLines(p, new PointF[] { new PointF(x - u * .45f, y - u * .42f), new PointF(x + u * .42f, y + u * .42f), new PointF(x, y + u * .85f), new PointF(x, y - u * .85f), new PointF(x + u * .42f, y - u * .42f), new PointF(x - u * .45f, y + u * .42f) });
                        break;
                    case 2:
                        g.FillPolygon(b, new PointF[] { new PointF(x, y - u * .95f), new PointF(x + u * .16f, y - u * .6f), new PointF(x + u * .16f, y - u * .2f), new PointF(x + u * .9f, y + u * .25f), new PointF(x + u * .9f, y + u * .45f), new PointF(x + u * .16f, y + u * .22f), new PointF(x + u * .13f, y + u * .6f), new PointF(x + u * .38f, y + u * .82f), new PointF(x + u * .38f, y + u * .95f), new PointF(x, y + u * .82f), new PointF(x - u * .38f, y + u * .95f), new PointF(x - u * .38f, y + u * .82f), new PointF(x - u * .13f, y + u * .6f), new PointF(x - u * .16f, y + u * .22f), new PointF(x - u * .9f, y + u * .45f), new PointF(x - u * .9f, y + u * .25f), new PointF(x - u * .16f, y - u * .2f), new PointF(x - u * .16f, y - u * .6f) });
                        break;
                    case 3:
                        g.DrawEllipse(p, x - u * .75f, y - u * .75f, u * 1.5f, u * 1.5f);
                        g.FillPie(b, x - u * .75f, y - u * .75f, u * 1.5f, u * 1.5f, -90, 180);
                        break;
                    case 4:
                        g.DrawLines(p, new PointF[] { new PointF(x - u * .7f, y - u * .2f), new PointF(x - u * .6f, y + u * .7f), new PointF(x + u * .3f, y + u * .7f), new PointF(x + u * .4f, y - u * .2f), new PointF(x - u * .7f, y - u * .2f) });
                        g.DrawArc(p, x + u * .15f, y - u * .05f, u * .6f, u * .5f, -80, 170);
                        g.DrawLine(p, x - u * .4f, y - u * .8f, x - u * .4f, y - u * .52f); g.DrawLine(p, x + u * .08f, y - u * .8f, x + u * .08f, y - u * .52f);
                        break;
                    case 5:
                        g.FillPolygon(b, new PointF[] { new PointF(x + u * .2f, y - u * .95f), new PointF(x - u * .55f, y + u * .15f), new PointF(x - u * .05f, y + u * .15f), new PointF(x - u * .2f, y + u * .95f), new PointF(x + u * .55f, y - u * .2f), new PointF(x + u * .05f, y - u * .2f) });
                        break;
                    case 6:
                        using (GraphicsPath m = GlassWindow.Round(new RectangleF(x - u * .27f, y - u * .9f, u * .54f, u * 1.05f), u * .27f)) g.FillPath(b, m);
                        g.DrawArc(p, x - u * .55f, y - u * .6f, u * 1.1f, u * 1.1f, 15, 150);
                        g.DrawLine(p, x, y + u * .55f, x, y + u * .88f);
                        if (state == 0) g.DrawLine(p, x - u * .75f, y - u * .8f, x + u * .75f, y + u * .8f);
                        break;
                    default:
                        List<PointF> l = new List<PointF>();    // a crescent
                        for (int a = 20; a <= 250; a += 10) l.Add(new PointF(x + (float)Math.Cos(a * Math.PI / 180) * u * .82f, y + (float)Math.Sin(a * Math.PI / 180) * u * .82f));
                        for (int a = 235; a >= 35; a -= 10) l.Add(new PointF(x + u * .3f + (float)Math.Cos(a * Math.PI / 180) * u * .62f, y - u * .22f + (float)Math.Sin(a * Math.PI / 180) * u * .62f));
                        g.FillPolygon(b, l.ToArray());
                        break;
                }
            }
        }
    }

    // ---------------------------------------------------------------- Settings window (drawn by hand, freed when closed)
    class SettingsWindow : Form
    {
        enum R { Head, Switch, Slider, Choice, Colors, Button, Note }
        class Row
        {
            public R Kind; public string Text; public Func<int> Get; public Action<int> Set;
            public int Min, Max; public string Unit = ""; public string[] Options; public int[] Swatches;
            public Func<string> Note; public RectangleF Box, Hit; public string App;
        }

        readonly App app;
        readonly float D;
        readonly string[] tabs = { "Look", "Dock", "Hover", "Home screen", "Widgets", "Notch", "Notifications", "Music", "Windows", "Wallpaper", "System" }; static readonly int[] pages = { 0, 1, 2, 3, 4, 5, 9, 10, 6, 7, 8 };
        int tab, drag = -1, hoverRow = -1; float scroll, tall;
        List<Row> rows = new List<Row>();
        readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
        static readonly Color Bg = Color.FromArgb(22, 24, 34), Side = Color.FromArgb(16, 18, 26), Dim = Color.FromArgb(160, 167, 186);

        public SettingsWindow(App a)
        {
            app = a;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) D = g.DpiX / 96f;
            Text = "SKDock settings";
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            ClientSize = new Size(P(760), P(656));
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + Math.Max(0, (wa.Height - Height) / 3));
            DoubleBuffered = true; BackColor = Bg;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            tick.Interval = 1000; tick.Tick += delegate { if (pages[tab] == 8) Invalidate(); }; tick.Start();
            Fill();
        }

        protected override void Dispose(bool d) { tick.Dispose(); foreach (Bitmap b in faces.Values) if (b != null) b.Dispose(); faces.Clear(); base.Dispose(d); }
        int P(float v) { return (int)Math.Round(v * D); }

        // ------------------------------------------------ what each page holds
        Row Add(R k, string t) { Row r = new Row(); r.Kind = k; r.Text = t; rows.Add(r); return r; }
        void Head(string t) { Add(R.Head, t); }
        void Switch(string t, Func<bool> g, Action<bool> s) { Row r = Add(R.Switch, t); r.Get = delegate { return g() ? 1 : 0; }; r.Set = delegate(int v) { s(v == 1); }; }
        void Slider(string t, int min, int max, string unit, Func<int> g, Action<int> s) { Row r = Add(R.Slider, t); r.Min = min; r.Max = max; r.Unit = unit; r.Get = g; r.Set = s; }
        void Choice(string t, string[] o, Func<int> g, Action<int> s) { Row r = Add(R.Choice, t); r.Options = o; r.Get = g; r.Set = s; }
        void Colors(string t, int[] c, Func<int> g, Action<int> s) { Row r = Add(R.Colors, t); r.Swatches = c; r.Get = g; r.Set = s; }
        bool PickVideo()
        {
            using (OpenFileDialog f = new OpenFileDialog())
            {
                f.Title = "Choose a video for the desktop"; f.Filter = "Videos|*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.webm|All files|*.*"; try { if (Settings.LiveFile != "") f.InitialDirectory = Path.GetDirectoryName(Settings.LiveFile); } catch { }
                if (f.ShowDialog(this) != DialogResult.OK) return false; Settings.LiveFile = f.FileName; return true;
            }
        }
        void Button(string t, Action s) { Row r = Add(R.Button, t); r.Set = delegate { s(); }; }
        void Note(Func<string> n) { Row r = Add(R.Note, ""); r.Note = n; }

        int shownTab = -1, lookedFor; readonly Dictionary<string, Bitmap> faces = new Dictionary<string, Bitmap>(); bool drawing2;
        // Small pictures for the list of apps, fetched one after another.
        void Faces()
        {
            if (drawing2) return; List<string> want = new List<string>(); foreach (Row q in rows) if (q.App != null && !faces.ContainsKey(q.App)) want.Add(q.App); if (want.Count == 0) return; drawing2 = true; int size = P(22);
            Thread t = new Thread(delegate()
            {
                foreach (string w in want) { string k = w; Bitmap b = null; try { b = Shell.GetIcon(k.IndexOf(":\\") == 1 ? k : @"shell:AppsFolder\" + k, size); } catch { } try { BeginInvoke(new Action(delegate { if (IsDisposed || faces.ContainsKey(k)) { if (b != null) b.Dispose(); return; } faces[k] = b; Invalidate(); })); } catch (InvalidOperationException) { if (b != null) b.Dispose(); return; } }
                try { BeginInvoke(new Action(delegate { drawing2 = false; })); } catch (InvalidOperationException) { }
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        protected override void OnMouseWheel(MouseEventArgs e) { scroll = Math.Max(0, Math.Min(Math.Max(0, tall - ClientSize.Height), scroll - e.Delta * 0.6f * D)); Invalidate(); }

        void Fill()
        {
            rows = new List<Row>(); int tab = pages[this.tab];
            if (tab != shownTab) { scroll = 0; shownTab = tab; }
            if (tab == 0)
            {
                string[] names = new string[Theme.All.Length];
                for (int i = 0; i < names.Length; i++) names[i] = Theme.All[i].Name;
                Choice("Theme", names, delegate { return Array.IndexOf(names, Settings.Theme); }, delegate(int v) { Settings.Theme = names[v]; Settings.Tint = Settings.Accent = Settings.Glass = -1; Settings.AutoAccent = false; });
                Choice("Black look", new string[] { "Off", "Notch, menus", "Everything" }, delegate { return Settings.Black; }, delegate(int v) { Settings.Black = v; });
                Choice("Windows Start menu", StartLook.Names, delegate { return Settings.StartColour; }, delegate(int v) { if (v != Settings.StartColour) StartLook.Apply(v); });
                Note(delegate { return "Also colours Windows' notification and quick settings panels. \"Windows' own\" brings your old colours back."; });
                Colors("Glass colour", new int[] { 0x101422, 0x2A1140, 0x0B2F4A, 0x083A34, 0x4A1F0C, 0x4A0F22, 0xF4F7FF }, delegate { return Settings.Tint; }, delegate(int v) { Settings.Tint = v; });
                Colors("Accent colour", new int[] { 0x7AA2FF, 0x9E80FF, 0xFF6FA8, 0xFF7A5C, 0xFFB446, 0x5CE0C4, 0x78E296 }, delegate { return Settings.Accent; }, delegate(int v) { Settings.Accent = v; Settings.AutoAccent = false; });
                Switch("Take the accent from my wallpaper", delegate { return Settings.AutoAccent; }, delegate(bool v) { Settings.AutoAccent = v; });
                Slider("Neon edge", 0, 100, "%", delegate { return Settings.Glow; }, delegate(int v) { Settings.Glow = v; });
                Slider("See-through", 0, 95, "%", delegate { return Settings.Glass >= 0 ? Settings.Glass : 100 - Theme.Current.Tint.A * 100 / 255; }, delegate(int v) { Settings.Glass = v; });
                Switch("Glass shows what is behind it, not the wallpaper", delegate { return Settings.GlassBehind; }, delegate(bool v) { Settings.GlassBehind = v; });
                Slider("Blur", 4, 40, "", delegate { return Settings.Blur; }, delegate(int v) { Settings.Blur = v; });
                Slider("Corner roundness", 0, 70, "", delegate { return Settings.Corners; }, delegate(int v) { Settings.Corners = v; });
            }
            else if (tab == 1)
            {
                Switch("Show the dock", delegate { return Settings.DockOn; }, delegate(bool v) { app.Turn(v); });
                if (!Settings.DockOn) { Note(delegate { return "The dock is off and the Windows taskbar is back. The notch, widgets and everything else keep working."; }); Invalidate(); return; }
                Choice("Layout", new string[] { "Classic", "Wide bar", "Islands" }, delegate { return Settings.WidgetStyle; }, delegate(int v) { if (v == 2) { Settings.Islands(); return; } bool back = Settings.Isle && Settings.OldLook.Contains("WidgetStyle:" + v); if (Settings.Isle && Settings.OldLook != "") Settings.Before(); if (!back) { if (v == 1) Settings.WideBar(); else Settings.Classic(); } });
                Note(delegate { return Settings.Isle ? "Separate glass pills in the colours of your wallpaper. The layout you had before comes back as you left it." : "Islands: separate glass pills in the colours of your wallpaper."; });
                if (Settings.Isle) { Note(delegate { return "Drag anything on the dock to where you want it: between two pills it gets its own pill, on a pill it joins that one. Drag the Start button to move all the apps."; }); Button("Put the pills back in order", delegate { Settings.IsleOrder = ""; }); }
                Choice("Dock width", new string[] { "Fit", "Full width" }, delegate { return Settings.DockWidth; }, delegate(int v) { Settings.DockWidth = v; });
                Slider("Icon size", 28, 72, " px", delegate { return Settings.IconSize; }, delegate(int v) { Settings.IconSize = v; });
                Slider("Space between icons", 5, 50, "%", delegate { return Settings.Spacing; }, delegate(int v) { Settings.Spacing = v; });
                Slider("Gap from screen edge", 0, 40, " px", delegate { return Settings.Margin; }, delegate(int v) { Settings.Margin = v; });
                Choice("Screen edge", new string[] { "Bottom", "Left", "Right", "Top" }, delegate { return Settings.Edge; }, delegate(int v) { Settings.Edge = v; });
                Slider("Position along that edge", 0, 100, "%", delegate { return Settings.DockPos / 10; }, delegate(int v) { Settings.DockPos = Math.Abs(v - 50) < 3 ? 500 : v * 10; });
                Switch("Move the dock by dragging it", delegate { return Settings.DockDrag; }, delegate(bool v) { Settings.DockDrag = v; });
                Choice("Hide the dock", new string[] { "Never", "When covered", "Always" }, delegate { return Settings.HideMode; }, delegate(int v) { Settings.HideMode = v; });
                Choice("Open app marker", new string[] { "Dot", "Line", "None" }, delegate { return Settings.Marker; }, delegate(int v) { Settings.Marker = v; });
                Switch("Live window previews on hover", delegate { return Settings.Previews; }, delegate(bool v) { Settings.Previews = v; });
                Switch("Scroll wheel: change window or volume", delegate { return Settings.Wheel; }, delegate(bool v) { Settings.Wheel = v; });
                Switch("Show names on hover", delegate { return Settings.Labels; }, delegate(bool v) { Settings.Labels = v; });
                Switch("Show open apps that are not pinned", delegate { return Settings.OpenApps; }, delegate(bool v) { Settings.OpenApps = v; });
                Switch("Unread counts from window titles", delegate { return Settings.Badges; }, delegate(bool v) { Settings.Badges = v; });
                Switch("Show the All apps button", delegate { return Settings.StartButton; }, delegate(bool v) { Settings.StartButton = v; });
                Switch("Show the background apps button", delegate { return Settings.TrayButton; }, delegate(bool v) { Settings.TrayButton = v; });
                Switch("Show Wi-Fi, sound and battery", delegate { return Settings.SysButton; }, delegate(bool v) { Settings.SysButton = v; });
                Switch("Show the Recycle Bin", delegate { return Settings.BinButton; }, delegate(bool v) { Settings.BinButton = v; });
            }
            else if (tab == 2)
            {
                Note(delegate { return "Change anything here and the dock shows you the movement."; });
                Choice("Style", DockWindow.Styles, delegate { return Settings.HoverStyle; }, delegate(int v) { Settings.HoverStyle = v; app.Dock.Demo(); });
                Slider("Strength", 0, 100, "%", delegate { return Settings.Zoom; }, delegate(int v) { Settings.Zoom = v; app.Dock.Demo(); });
                Slider("Icons that react", 10, 45, "", delegate { return Settings.Spread; }, delegate(int v) { Settings.Spread = v; app.Dock.Demo(); });
                Slider("Springiness", 0, 100, "%", delegate { return Settings.Spring; }, delegate(int v) { Settings.Spring = v; app.Dock.Demo(); });
                Slider("Speed", 30, 250, "%", delegate { return Settings.Speed; }, delegate(int v) { Settings.Speed = v; app.Dock.Demo(); });
                Button("Show me", delegate { app.Dock.Demo(); });
                Switch("Whole dock floats gently", delegate { return Settings.DockFloat; }, delegate(bool v) { Settings.DockFloat = v; });
                Switch("Sparks when you click", delegate { return Settings.Sparks; }, delegate(bool v) { Settings.Sparks = v; });
            }
            else if (tab == 3)
            {
                Note(delegate { return "Drag any widget to move it, drag its corner to resize it, right-click it for more."; });
                for (int i = 0; i < Desk.Kinds.GetLength(0); i++)
                {
                    string id = Desk.Kinds[i, 0];
                    Switch(Desk.Kinds[i, 1], delegate { return Desk.Has(id); }, delegate(bool v) { if (Desk.Has(id) != v) Desk.Toggle(id); });
                }
                Switch("Lock widgets in place", delegate { return Settings.DeskLock; }, delegate(bool v) { Settings.DeskLock = v; });
                Slider("Card background", 0, 100, "%", delegate { return Settings.DeskSolid; }, delegate(int v) { Settings.DeskSolid = v; });
                Button("Put all widgets back", delegate { Settings.DeskLayout = ""; });
                Head("Weather and water");
                Button("Your GitHub username", delegate { Ask.GitHub2(); });
                Note(delegate { return Settings.GitName == "" ? "Shows your public activity in the dock. Only the username is needed, no password." : "GitHub: " + Settings.GitName + ". Only public activity is read, about every 15 minutes."; });
                Button("Choose your city", delegate { Ask.City(); });
                Note(delegate { return Settings.WeatherCity == "" ? "The weather needs a city. It comes from Open-Meteo.com." : "City: " + Settings.WeatherCity + ". Weather from Open-Meteo.com."; });
                Choice("Temperature", new string[] { "Celsius", "Fahrenheit" }, delegate { return Settings.WeatherF ? 1 : 0; }, delegate(int v) { Settings.WeatherF = v == 1; });
                Slider("Water goal", 5, 60, "00 ml", delegate { return Settings.WaterGoal / 100; }, delegate(int v) { Settings.WaterGoal = v * 100; });
                Slider("One glass", 50, 500, " ml", delegate { return Settings.WaterCup; }, delegate(int v) { Settings.WaterCup = v / 10 * 10; });
                Head("Time");
                Choice("Style", new string[] { "Bold", "Thin", "Stacked", "Outline", "Tall glass", "Carved glass" }, delegate { return Settings.DeskStyle; }, delegate(int v) { Settings.DeskStyle = v; });
                Choice("Font", ClockFonts.Options, delegate { return ClockFonts.Index; }, delegate(int v) { ClockFonts.Pick(v); });
                Switch("Use that font for the date and greeting too", delegate { return Settings.DeskFontAll; }, delegate(bool v) { Settings.DeskFontAll = v; });
                Choice("Seconds", new string[] { "Off", "Small", "Full size" }, delegate { return Settings.DeskSeconds; }, delegate(int v) { Settings.DeskSeconds = v; });
                Switch("24-hour time", delegate { return Settings.Hours24; }, delegate(bool v) { Settings.Hours24 = v; });
                Choice("Colour", new string[] { "Theme", "White", "Accent", "Own" }, delegate { return Settings.DeskInk; }, delegate(int v) { Settings.DeskInk = v; });
                Colors("Own colour", new int[] { 0xFFFFFF, 0xFFD166, 0xFF7A5C, 0xFF6FA8, 0x9E80FF, 0x7AA2FF, 0x5CE0C4 }, delegate { return Settings.DeskInkOwn; }, delegate(int v) { Settings.DeskInkOwn = v; Settings.DeskInk = 3; });
                Slider("Size", 40, 250, "%", delegate { return Desk.Place("clock")[2]; }, delegate(int v) { int[] p = Desk.Place("clock"); Desk.Put("clock", p[0], p[1], v); });
                Switch("Greeting", delegate { return Settings.DeskHello; }, delegate(bool v) { Settings.DeskHello = v; });
                Button("Edit greeting", delegate { Greeting.Edit(); });
                Head("Date");
                Switch("Date with the time", delegate { return Settings.DeskDate; }, delegate(bool v) { Settings.DeskDate = v; });
                Choice("Date style", ClockFonts.Samples(), delegate { return Settings.DeskDateStyle; }, delegate(int v) { Settings.DeskDateStyle = v; });
                Choice("Place", new string[] { "Above the time", "Below the time" }, delegate { return DeskClock2.DateOnTop ? 0 : 1; }, delegate(int v) { Settings.DeskDatePlace = v + 1; });
                Head("Music");
                Choice("Sound graph", Loudness.Styles, delegate { return Settings.GraphStyle; }, delegate(int v) { Settings.GraphStyle = v; });
                Slider("Player size", 40, 250, "%", delegate { return Desk.Place("music")[2]; }, delegate(int v) { int[] p = Desk.Place("music"); Desk.Put("music", p[0], p[1], v); });
                Switch("Keep it there when nothing is playing", delegate { return Settings.DeskMusicIdle; }, delegate(bool v) { Settings.DeskMusicIdle = v; });
            }
            else if (tab == 4)
            {
                for (int i = 0; i < App.WidgetNames.GetLength(0); i++)
                {
                    string id = App.WidgetNames[i, 0];
                    Switch(App.WidgetNames[i, 1], delegate { return Settings.Has(id); }, delegate(bool v) { if (Settings.Has(id) != v) Settings.Toggle(id); });
                }
                Head("Style");
                if (!Settings.Isle) Choice("Widgets look like", new string[] { "Tiles", "Cards" }, delegate { return Settings.WidgetStyle; }, delegate(int v) { Settings.WidgetStyle = v; });
                Choice("Side of the apps", new string[] { "Before", "After" }, delegate { return Settings.WidgetSide; }, delegate(int v) { Settings.WidgetSide = v; });
                Choice("Clock tile", new string[] { "Hands", "Digits" }, delegate { return Settings.ClockStyle; }, delegate(int v) { Settings.ClockStyle = v; });
                Switch("24-hour time", delegate { return Settings.Hours24; }, delegate(bool v) { Settings.Hours24 = v; });
                Note(delegate { return "Widgets share one background check, so extra ones add almost no memory."; });
            }
            else if (tab == 5)
            {
                Switch("Show the notch", delegate { return Settings.Notch; }, delegate(bool v) { Settings.Notch = v; });
                Switch("Glass notch", delegate { return Settings.GlassNotch; }, delegate(bool v) { Settings.GlassNotch = v; });
                Choice("Shape", new string[] { "Attached", "Floating" }, delegate { return Settings.NotchY > 0 ? 1 : 0; }, delegate(int v) { if (v == 0) Settings.NotchY = 0; else if (Settings.NotchY == 0) Settings.NotchY = 9; });
                Choice("Opened notch", new string[] { "Tall", "Wide" }, delegate { return Settings.NotchLook; }, delegate(int v) { Settings.NotchLook = v; });
                if (Settings.NotchLook == 1) Switch("Open on the tab I used last", delegate { return Settings.NotchKeep; }, delegate(bool v) { Settings.NotchKeep = v; });
                if (Settings.NotchLook == 1) Switch("Say hi with my name and a new quote", delegate { return Settings.NotchHi; }, delegate(bool v) { Settings.NotchHi = v; });
                if (Settings.NotchLook == 1) Button("Change my name", delegate { Ask.Name2(); });
                Switch("Dots when an app uses the microphone or camera", delegate { return Settings.NotchPeek; }, delegate(bool v) { Settings.NotchPeek = v; });
                Switch("Handwritten hello when SKDock starts", delegate { return Settings.NotchHello; }, delegate(bool v) { Settings.NotchHello = v; });
                Switch("Quick switches: Wi-Fi, Bluetooth and more", delegate { return Settings.NotchSwitches; }, delegate(bool v) { Settings.NotchSwitches = v; });
                Switch("Wi-Fi and Bluetooth icons when closed", delegate { return Settings.NotchIcons; }, delegate(bool v) { Settings.NotchIcons = v; });
                Switch("Lock the notch in place", delegate { return Settings.NotchLock; }, delegate(bool v) { Settings.NotchLock = v; });
                Note(delegate { return "Drag an empty part to move it. On the left or right edge it turns vertical. Double-click: back to the top."; });
                Switch("Pop-ups for volume, charging and new songs", delegate { return Settings.Popups; }, delegate(bool v) { Settings.Popups = v; });
                Switch("Shrink when a window is under it", delegate { return Settings.NotchTuck; }, delegate(bool v) { Settings.NotchTuck = v; });
                Switch("Then show the time and sound graph, with a neon edge", delegate { return Settings.NotchSlim; }, delegate(bool v) { Settings.NotchSlim = v; if (v) Settings.NotchTuck = true; });
                Switch("Neon shows charging, low battery and notifications", delegate { return Settings.NeonState; }, delegate(bool v) { Settings.NeonState = v; });
                Switch("Blink red at 20% battery and below", delegate { return Settings.NeonBlink; }, delegate(bool v) { Settings.NeonBlink = v; });
                Note(delegate { return "Green while charging, red from 20% down, and another colour for a few seconds when a notification comes. That one is under Notifications."; });
                Slider("Width when closed", 160, 340, " px", delegate { return Settings.NotchWidth; }, delegate(int v) { Settings.NotchWidth = v; });
                Slider("Timer starts at", 1, 120, " min", delegate { return Settings.FocusMinutes; }, delegate(int v) { Settings.FocusMinutes = v; });
                Slider("Night light warmth", 10, 100, "%", delegate { return Settings.NightWarm; }, delegate(int v) { Settings.NightWarm = v; if (Settings.NightOn) NightLight.Go(null); });
                Switch("Count my screen time", delegate { return Settings.ScreenTimeOn; }, delegate(bool v) { Settings.ScreenTimeOn = v; });
                Note(delegate { return "Counted and kept only on this PC, for 30 days."; });
                Button("Clear screen time", delegate { ScreenTime.Clear(); });
                Button("Put the notch back at the top", delegate { Settings.NotchX = 500; Settings.NotchY = 0; });
            }
            else if (tab == 9)
            {
                Switch("New notifications open from the notch", delegate { return Settings.NoteTop; }, delegate(bool v) { Settings.NoteTop = v; });
                if (Settings.NoteTop) { Switch("Show what the message says", delegate { return Settings.NoteText; }, delegate(bool v) { Settings.NoteText = v; }); Switch("Also over full-screen videos and games", delegate { return Settings.NoteFull; }, delegate(bool v) { Settings.NoteFull = v; }); Slider("Stays open for", 3, 20, " s", delegate { return Settings.NoteSecs; }, delegate(int v) { Settings.NoteSecs = v; }); Button("Show me a notification", delegate { Banner.Sample(); }); }
                Colors("Edge colour when one comes", new int[] { 0xFFBE28, 0x38D6FF, 0xFF5CD6, 0xB08CFF, 0xFFFFFF, 0xFF8A3C }, delegate { return Settings.NeonNews; }, delegate(int v) { Settings.NeonNews = v; Notices.Arrived = Environment.TickCount | 1; });
                Switch("Show the notifications bell", delegate { return Settings.BellButton; }, delegate(bool v) { Settings.BellButton = v; });
                Choice("The bell opens", new string[] { "Windows panel", "SKDock panel" }, delegate { return Settings.BellWindows ? 0 : 1; }, delegate(int v) { Settings.BellWindows = v == 0; });
                Head("Which apps");
                Note(delegate { return "Show: the whole message.   Name only: just the app, without the message.   Off: only in the bell."; });
                Button("Show all apps", delegate { Settings.NoteDefault = 0; Settings.NoteRules = ""; });
                Button("Turn all apps off", delegate { Settings.NoteDefault = 2; Settings.NoteRules = ""; });
                Note(delegate { return Settings.NoteDefault == 2 ? "New apps start switched off, so only the ones you pick here will open." : "New apps are added to this list the first time they send something, and start switched on."; });
                if (!NoteApps.Ready || lookedFor != 9) { lookedFor = 9; NoteApps.Find(delegate { try { BeginInvoke(new Action(delegate { if (pages[this.tab] == 9) Fill(); })); } catch (InvalidOperationException) { } }); }
                if (NoteApps.All.Count == 0) Note(delegate { return NoteApps.Ready ? "No app has sent a notification yet." : "Looking for your apps..."; });
                foreach (NoteApps.One one in NoteApps.All) { string id = one.Id; Choice(one.Name, new string[] { "Show", "Name only", "Off" }, delegate { return NoteApps.Rule(id, ""); }, delegate(int v) { NoteApps.Set(id, v); }); rows[rows.Count - 1].App = id; }
                Faces();
                Head("Coding agents");
                for (int ag = 0; ag < Agents.Names.Length; ag++) { int an = ag; Switch("Tell me when " + Agents.Names[an] + " finishes" + (an == 0 || an == 4 ? " or needs me" : ""), delegate { return Agents.On(an); }, delegate(bool v) { string told = Agents.Set(an, v); Banner.Say(Agents.Names[an], told); }); }
                Note(delegate { return "Each switch adds one small entry to that program's own settings, and takes it out again when you turn it off."; });
            }
            else if (tab == 10)
            {
                Choice("Cover or record", new string[] { "Cover", "Record" }, delegate { return Settings.NotchMusic; }, delegate(int v) { Settings.NotchMusic = v; });
                Switch("Sound graph while music plays", delegate { return Settings.MusicBars; }, delegate(bool v) { Settings.MusicBars = v; });
                Switch("Show the song on the closed notch", delegate { return Settings.NotchSong; }, delegate(bool v) { Settings.NotchSong = v; });
                Switch("Lyrics on the dock's music pill", delegate { return Settings.DockLyrics; }, delegate(bool v) { Settings.DockLyrics = v; });
                Switch("Song lyrics", delegate { return Settings.LyricsOn; }, delegate(bool v) { Settings.LyricsOn = v; });
                Switch("Lyrics on the thin strip, over a dimmed graph", delegate { return Settings.NotchWords; }, delegate(bool v) { Settings.NotchWords = v; });
                Slider("Lyrics earlier or later", -50, 50, "", delegate { return Settings.LyricsShift; }, delegate(int v) { Settings.LyricsShift = v; });
                Button("Look for the lyrics again", delegate { Lyrics.Again(); });
                Note(delegate { return "Lyrics come from LRCLIB.net. Only the song's name, artist and length are used to find them."; });
                Switch("Phone Link: phone's music in the notch", delegate { return Settings.PhoneOn; }, delegate(bool v) { Settings.PhoneOn = v; });
                Switch("Start Phone Link quietly with SKDock", delegate { return Settings.PhoneAuto; }, delegate(bool v) { Settings.PhoneAuto = v; });
                Note(delegate { return "Phone Link is Microsoft's own app and uses its own memory, so it is only started if you want it."; });
            }
            else if (tab == 6)
            {
                Choice("Layout", Tiler.Names, delegate { return Settings.TileLayout; }, delegate(int v) { Settings.TileLayout = v; if (Settings.AutoTile) Tiler.Tile(true); });
                Slider("Gap between windows", 0, 40, " px", delegate { return Settings.TileGap; }, delegate(int v) { Settings.TileGap = v; });
                Switch("Arrange windows automatically", delegate { return Settings.AutoTile; }, delegate(bool v) { Settings.AutoTile = v; if (!v) Tiler.Undo(); });
                Switch("Colour the edge of the active window", delegate { return Settings.WindowEdge; }, delegate(bool v) { Settings.WindowEdge = v; });
                Note(delegate { return "The coloured edge needs Windows 11."; });
                Button("Arrange windows now", delegate { Tiler.Tile(false); });
                Button("Put windows back", delegate { Settings.AutoTile = false; Tiler.Undo(); });
                Head("Shortcuts");
                Switch("Use shortcuts", delegate { return Settings.Shortcuts; }, delegate(bool v) { Settings.Shortcuts = v; });
                Note(delegate { return "Ctrl + Alt + Space: all apps.   Ctrl + Alt + 1 to 9: open or switch to a pinned app."; });
                Note(delegate { return "Ctrl + Alt + T: arrange windows, again for the next layout.   Ctrl + Alt + Z: put them back."; });
                Note(delegate { return "Ctrl + Alt + B: show the Windows taskbar for 10 seconds."; });
            }
            else if (tab == 7)
            {
                Head("Live wallpaper");
                Choice("Show", new string[] { "Off", "Video", "Snow", "Rain", "Fireflies", "Stars" }, delegate { return Settings.LiveKind; }, delegate(int v) { if (v == 1 && !File.Exists(Settings.LiveFile) && !PickVideo()) return; Settings.LiveKind = v; });
                if (Settings.LiveKind > 1) Slider("How much", 10, 100, "%", delegate { return Settings.LiveMuch; }, delegate(int v) { Settings.LiveMuch = v; });
                Button(Settings.LiveFile == "" ? "Choose a video" : "Choose another video", delegate { if (PickVideo()) Settings.LiveKind = 1; });
                Note(delegate { return LiveWall.Problem != "" ? LiveWall.Problem : Settings.LiveKind == 1 ? "Playing: " + Path.GetFileName(Settings.LiveFile) + ". No sound. A video needs more memory than the others; a short Full HD one is best." : "Snow, rain, fireflies and stars move over your own wallpaper and need very little memory."; });
                Choice("When it plays", new string[] { "Always", "By hand", "Set hours" }, delegate { return Settings.LiveWhen; }, delegate(int v) { Settings.LiveWhen = v; });
                if (Settings.LiveWhen == 2) { Slider("From", 0, 23, ":00", delegate { return Settings.LiveFrom; }, delegate(int v) { Settings.LiveFrom = v; }); Slider("Until", 0, 23, ":00", delegate { return Settings.LiveTo; }, delegate(int v) { Settings.LiveTo = v; }); }
                Switch("Only while the charger is in", delegate { return Settings.LiveSaves; }, delegate(bool v) { Settings.LiveSaves = v; });
                Note(delegate { return "Ctrl + Alt + L turns it on and off at any time. While it is off your own wallpaper shows and no memory is used. It also pauses while a full-size window covers the desktop."; });
                Head("Pictures");
                Note(delegate { return Settings.WallFolder == "" ? "Pick a folder of pictures to switch between them. Glass and accent colours follow the picture." : "Folder: " + Settings.WallFolder; });
                Button("Choose a folder", delegate
                {
                    using (FolderBrowserDialog f = new FolderBrowserDialog())
                    {
                        f.Description = "Folder with your wallpapers";
                        if (f.ShowDialog(this) == DialogResult.OK) Settings.WallFolder = f.SelectedPath;
                    }
                });
                Button("Next wallpaper", delegate { app.Key(31); });
                Slider("Change by itself every", 0, 120, " min", delegate { return Settings.WallMinutes; }, delegate(int v) { Settings.WallMinutes = v; });
                Note(delegate { return "0 means never.   Ctrl + Alt + Page Down: next.   Ctrl + Alt + Page Up: previous."; });
            }
            else
            {
                Choice("All apps button opens", new string[] { "Full screen", "SKDock menu", "Windows Start" }, delegate { return Settings.StartStyle; }, delegate(int v) { Settings.StartStyle = v; });
                Choice("Web search", new string[] { "Google", "Bing", "DuckDuckGo" }, delegate { return Settings.SearchWith; }, delegate(int v) { Settings.SearchWith = v; });
                Switch("RAM saver", delegate { return Settings.RamSaver; }, delegate(bool v) { Settings.RamSaver = v; });
                Note(delegate { return "Skips album covers, checks windows less often, and unloads launcher icons when it closes."; });
                Note(delegate { using (Process p = Process.GetCurrentProcess()) return "SKDock is using about " + p.WorkingSet64 / 1048576 + " MB now, including files it shares with Windows."; });
                Head("Windows");
                Switch("Start with Windows", delegate { return Settings.RunAtLogin; }, delegate(bool v) { Settings.RunAtLogin = v; });
                Switch("Hide the Windows taskbar while SKDock runs", delegate { return Settings.HideTaskbar; }, delegate(bool v) { Settings.HideTaskbar = v; if (Settings.BarGone) Taskbar.Hide(); else Taskbar.Show(); });
                Button("Reset look and layout", delegate { Settings.ResetLook(); });
            }
            Invalidate();
        }

        // ------------------------------------------------ drawing
        void Str(Graphics g, string s, RectangleF r, float px, FontStyle st, Color c, StringAlignment al, bool wrap = false)
        {
            using (Font f = new Font("Segoe UI", px * D, st, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat(wrap ? 0 : StringFormatFlags.NoWrap)) { sf.Alignment = al; sf.LineAlignment = StringAlignment.Center; if (!wrap) sf.Trimming = StringTrimming.EllipsisCharacter; g.DrawString(s, f, b, r, sf); }
        }
        static void Pill(Graphics g, RectangleF r, float rad, Color c) { using (GraphicsPath p = GlassWindow.Round(r, rad)) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p); }
        static Color Rgb(int v) { return Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255); }
        RectangleF TabBox(int i) { return new RectangleF(P(14), P(22) + i * P(44), P(142), P(38)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color acc = Theme.Current.Accent;
            using (GraphicsPath gp = new GraphicsPath())        // a soft light in the corner, in the theme's colours
            {
                gp.AddEllipse(ClientSize.Width - P(330), -P(260), P(560), P(470));
                using (PathGradientBrush pb = new PathGradientBrush(gp)) { pb.CenterColor = Color.FromArgb(80, Theme.Second(acc)); pb.SurroundColors = new Color[] { Color.FromArgb(0, acc) }; g.FillPath(pb, gp); }
            }
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -1, P(170), Height + 2), Theme.Mix(Side, acc, 0.16f), Side, 90f)) g.FillRectangle(b, 0, 0, P(170), Height);
            for (int i = 0; i < tabs.Length; i++)
            {
                RectangleF t = TabBox(i);
                if (i == tab)
                    using (GraphicsPath tp = GlassWindow.Round(t, P(10))) using (LinearGradientBrush tb = new LinearGradientBrush(t, Color.FromArgb(150, acc), Color.FromArgb(60, Theme.Second(acc)), 0f)) g.FillPath(tb, tp);
                Str(g, tabs[i], new RectangleF(t.X + P(14), t.Y, t.Width, t.Height), 15, i == tab ? FontStyle.Bold : FontStyle.Regular, i == tab ? Color.White : Dim, StringAlignment.Near);
            }
            float x = P(200), w = ClientSize.Width - x - P(30), y = P(22) - scroll, cx = x + P(236), cw = w - P(236);
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                bool stack = r.Kind == R.Choice && r.Options.Length > 4 || r.Kind == R.Choice && (r.Options == Tiler.Names || r.Options == StartLook.Names);
                float h = r.Kind == R.Head ? P(44) : r.Kind == R.Note ? P(42) : stack ? P(38) + Lines(r) * P(37) : P(46);
                r.Box = new RectangleF(x, y, w, h);
                y += h;
                if (r.Kind == R.Head) { Str(g, r.Text, new RectangleF(x, r.Box.Y + P(8), w, P(34)), 16, FontStyle.Bold, Color.White, StringAlignment.Near); continue; }
                if (r.Kind == R.Note) { Str(g, r.Note(), r.Box, 13, FontStyle.Regular, Dim, StringAlignment.Near, true); continue; }
                if (r.Kind == R.Button)
                {
                    r.Hit = new RectangleF(x, r.Box.Y + P(8), P(210), P(36));
                    Pill(g, r.Hit, P(10), Color.FromArgb(hoverRow == i ? 60 : 34, 255, 255, 255));
                    Str(g, r.Text, r.Hit, 14, FontStyle.Regular, Color.White, StringAlignment.Center);
                    continue;
                }
                float left = 0; if (r.App != null)
                {
                    left = P(32); RectangleF ic = new RectangleF(x + P(2), r.Box.Y + (h - P(22)) / 2, P(22), P(22)); Bitmap face; faces.TryGetValue(r.App, out face);
                    if (face != null) g.DrawImage(face, ic); else { Pill(g, ic, P(7), Color.FromArgb(150, acc)); Str(g, r.Text.Length > 0 ? r.Text.Substring(0, 1).ToUpper() : "?", ic, 12, FontStyle.Bold, Color.White, StringAlignment.Center); }
                }
                Str(g, r.Text, new RectangleF(x + left, r.Box.Y, r.Kind == R.Switch ? w - P(60) : P(r.App != null ? 228 : 236) - left, stack ? P(36) : h), 14.5f, FontStyle.Regular, Color.White, StringAlignment.Near);
                int v = r.Get();
                if (r.Kind == R.Switch)
                {
                    r.Hit = r.Box;
                    RectangleF s = new RectangleF(x + w - P(44), r.Box.Y + (h - P(24)) / 2, P(44), P(24));
                    Pill(g, s, P(12), v == 1 ? acc : Color.FromArgb(56, 255, 255, 255));
                    using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, v == 1 ? s.Right - P(21) : s.X + P(3), s.Y + P(3), P(18), P(18));
                }
                else if (r.Kind == R.Slider)
                {
                    RectangleF l = new RectangleF(cx, r.Box.Y + h / 2 - P(3), cw - P(66), P(6));
                    r.Hit = l;
                    float k = Math.Max(0, Math.Min(1, (float)(v - r.Min) / (r.Max - r.Min)));
                    Pill(g, l, P(3), Color.FromArgb(50, 255, 255, 255));
                    if (k > 0.01f) Pill(g, new RectangleF(l.X, l.Y, Math.Max(P(6), l.Width * k), l.Height), P(3), acc);
                    using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, l.X + l.Width * k - P(8), l.Y - P(5), P(16), P(16));
                    Str(g, (r.Text == "Icons that react" ? (v / 10f).ToString("0.0") : v.ToString()) + r.Unit, new RectangleF(cx + cw - P(62), r.Box.Y, P(62), h), 13.5f, FontStyle.Regular, Dim, StringAlignment.Far);
                }
                else if (r.Kind == R.Choice)
                {
                    r.Hit = stack ? new RectangleF(x, r.Box.Y + P(36), w, Lines(r) * P(37)) : new RectangleF(cx, r.Box.Y + P(6), cw, P(34));
                    for (int o = 0; o < r.Options.Length; o++)
                    {
                        RectangleF q = OptionBox(r, o);
                        Pill(g, q, P(9), o == v ? acc : Color.FromArgb(28, 255, 255, 255));
                        Str(g, r.Options[o], q, 13, o == v ? FontStyle.Bold : FontStyle.Regular, o == v ? (acc.GetBrightness() > 0.55f ? Color.FromArgb(12, 14, 24) : Color.White) : Color.White, StringAlignment.Center);
                    }
                }
                else
                {
                    r.Hit = new RectangleF(cx, r.Box.Y, cw, h);
                    for (int o = 0; o <= r.Swatches.Length; o++)
                    {
                        RectangleF q = SwatchBox(r, o);
                        bool other = o == r.Swatches.Length, on = other ? v >= 0 && Array.IndexOf(r.Swatches, v) < 0 : r.Swatches[o] == v;
                        if (other && !on) { using (Pen p = new Pen(Dim, 1.5f * D)) { g.DrawEllipse(p, q); g.DrawLine(p, q.X + q.Width * .3f, q.Y + q.Height / 2, q.Right - q.Width * .3f, q.Y + q.Height / 2); g.DrawLine(p, q.X + q.Width / 2, q.Y + q.Height * .3f, q.X + q.Width / 2, q.Bottom - q.Height * .3f); } }
                        else
                        {
                            using (SolidBrush b = new SolidBrush(Rgb(other ? v : r.Swatches[o]))) g.FillEllipse(b, q);
                            using (Pen p = new Pen(Color.FromArgb(70, 255, 255, 255), D)) g.DrawEllipse(p, q);
                        }
                        if (on) using (Pen p = new Pen(Color.White, 2 * D)) g.DrawEllipse(p, RectangleF.Inflate(q, P(4), P(4)));
                    }
                }
            }
            tall = y + scroll + P(16);
            if (tall > ClientSize.Height)
            {
                float vh = ClientSize.Height - P(16), bh = vh * ClientSize.Height / tall, by = P(8) + (vh - bh) * scroll / (tall - ClientSize.Height);
                Pill(g, new RectangleF(ClientSize.Width - P(10), by, P(4), bh), P(2), Color.FromArgb(90, 255, 255, 255));
            }
        }

        static int Lines(Row r) { return r.Options == Tiler.Names || r.Options.Length == 8 ? 2 : (r.Options.Length + 2) / 3; }
        RectangleF OptionBox(Row r, int o)
        {
            int per = r.Options == Tiler.Names ? 2 : r.Options.Length == 4 || r.Options.Length == 8 ? 4 : Math.Min(3, r.Options.Length); float gap = P(6), bw = (r.Hit.Width - gap * (per - 1)) / per;
            return new RectangleF(r.Hit.X + (o % per) * (bw + gap), r.Hit.Y + (o / per) * P(37), bw, P(32));
        }
        RectangleF SwatchBox(Row r, int o) { return new RectangleF(r.Hit.X + P(4) + o * P(36), r.Hit.Y + r.Hit.Height / 2 - P(12), P(24), P(24)); }

        // ------------------------------------------------ input
        void Commit(bool final) { app.Apply(final); if (final) Fill(); Invalidate(); }      // some choices bring others with them

        void Slide(int mx)
        {
            Row r = rows[drag];
            int v = (int)Math.Round(r.Min + Math.Max(0, Math.Min(1, (mx - r.Hit.X) / r.Hit.Width)) * (r.Max - r.Min));
            if (v == r.Get()) return;
            r.Set(v); Commit(false);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < tabs.Length; i++) if (TabBox(i).Contains(e.Location)) { tab = i; hoverRow = -1; Fill(); return; }
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                if (r.Kind == R.Slider && RectangleF.Inflate(r.Hit, P(10), P(16)).Contains(e.Location)) { drag = i; Slide(e.X); return; }
                if (!r.Hit.Contains(e.Location)) continue;
                if (r.Kind == R.Switch) { r.Set(1 - r.Get()); Commit(true); return; }
                if (r.Kind == R.Button) { r.Set(0); Commit(true); return; }
                if (r.Kind == R.Choice)
                    for (int o = 0; o < r.Options.Length; o++) if (OptionBox(r, o).Contains(e.Location)) { r.Set(o); Commit(true); return; }
                if (r.Kind == R.Colors)
                    for (int o = 0; o <= r.Swatches.Length; o++)
                    {
                        if (!RectangleF.Inflate(SwatchBox(r, o), P(4), P(4)).Contains(e.Location)) continue;
                        if (o < r.Swatches.Length) r.Set(r.Swatches[o]);
                        else
                            using (ColorDialog d = new ColorDialog())
                            {
                                d.FullOpen = true;
                                if (r.Get() >= 0) d.Color = Rgb(r.Get());
                                if (d.ShowDialog(this) != DialogResult.OK) return;
                                r.Set(d.Color.ToArgb() & 0xFFFFFF);
                            }
                        Commit(true); return;
                    }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (drag >= 0) { Slide(e.X); return; }
            int h = -1;
            for (int i = 0; i < rows.Count; i++) if (rows[i].Kind == R.Button && rows[i].Hit.Contains(e.Location)) h = i;
            if (h != hoverRow) { hoverRow = h; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e) { if (drag >= 0) { drag = -1; Commit(true); } }
        protected override bool ProcessCmdKey(ref Message m, Keys k)
        {
            if (k == Keys.Escape) { Close(); return true; }
            if (k == (Keys.Control | Keys.Tab)) { tab = (tab + 1) % tabs.Length; Fill(); return true; }
            return base.ProcessCmdKey(ref m, k);
        }
    }

    // ---------------------------------------------------------------- The song that is playing
    // ---------------------------------------------------------------- The phone's music, through Microsoft's Phone Link app.
    // Phone Link does not give its player to other programs, so SKDock finds the play buttons in Phone Link's own window with the
    // Windows accessibility interface (the one screen readers use) and presses them. Only the music player is read, nothing is stored.
    static class PhoneLink
    {
        [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IUia
        {
            void x1(); void x2(); void x3();
            [PreserveSig] int ElementFromHandle(IntPtr h, out IEl e);
            void x5(); void x6(); void x7(); void x8(); void x9(); void x10(); void x11();
            [PreserveSig] int ControlViewWalker(out IWalk w);
            void x13(); void x14(); void x15(); void x16(); void x17(); void x18();
            [PreserveSig] int CreateTrueCondition([MarshalAs(UnmanagedType.IUnknown)] out object c);
        }
        [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEl
        {
            void x1(); void x2(); void x3();
            [PreserveSig] int FindAll(int scope, [MarshalAs(UnmanagedType.IUnknown)] object cond, out IArr a);
            void x5(); void x6(); void x7();
            [PreserveSig] int GetProp(int id, [MarshalAs(UnmanagedType.Struct)] out object v);
            void x9(); void x10(); void x11(); void x12(); void x13();
            [PreserveSig] int GetPattern(int id, [MarshalAs(UnmanagedType.IUnknown)] out object p);
        }
        [ComImport, Guid("14314595-b4bc-4055-95f2-58f2e42c9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IArr { [PreserveSig] int Length(out int n); [PreserveSig] int Get(int i, out IEl e); }
        [ComImport, Guid("4042c624-389c-4afc-a630-9df854a541fc"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IWalk { [PreserveSig] int Parent(IEl e, out IEl p); }
        [ComImport, Guid("fb377fbe-8ea6-46d5-9c73-6499642d3059"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IInvoke { [PreserveSig] int Invoke(); }
        [ComImport, Guid("94cf8058-9b8d-4ab9-8bfd-4cd0a33c8c70"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IToggle { [PreserveSig] int Toggle(); }
        [ComImport, Guid("59213f4f-7346-49e5-b120-80555987a148"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IRange { [PreserveSig] int SetValue(double v); }

        // How the phone is doing. -1 means Phone Link does not say.
        public static volatile int Linked = -1, Battery = -1, Mode = -1; public static volatile bool Charging; public static volatile float Vol = -1;      // Mode: 0 sound on, 1 vibrate, 2 silent
        static IEl eBat, eLink, eMode, eVol; static double volLow, volHigh = 100; static int scanned; static volatile int volAt, volWant = -1; static volatile bool modePress;
        public static void SetVolume(float v) { Vol = v; volAt = Environment.TickCount | 1; volWant = (int)(v * 1000); Rev++; wake.Set(); }
        public static void NextMode() { modePress = true; wake.Set(); }

        static int AsBattery(string name, string id, string help, bool early)
        {
            string t = (name + " " + help).Trim(); if (t.Length > 60) return -1; bool sure = id.ToLowerInvariant().Contains("battery");
            Match m = Regex.Match(t, "^(?:(?:phone|device|mobile)\\s+)?battery\\b[^0-9%]{0,30}(\\d{1,3})(?:\\s*%| percent|$)", RegexOptions.IgnoreCase);
            if (!m.Success) m = Regex.Match(t, "^(\\d{1,3})\\s*(?:%|percent)\\s*(?:battery|charg|remaining).*$", RegexOptions.IgnoreCase);
            if (!m.Success && (sure || early)) m = Regex.Match(t, sure ? "(\\d{1,3})\\s*%?" : "^(\\d{1,3})\\s*%$");
            int v; return m.Success && int.TryParse(m.Groups[1].Value, out v) && v <= 100 ? v : -1;
        }
        static int AsLink(string t)
        {
            if (t.Length > 40) return -1; t = t.ToLowerInvariant();
            if (t.StartsWith("disconnected") || t.StartsWith("not connected") || t.StartsWith("connecting") || t.StartsWith("reconnect") || t.StartsWith("trying to connect") || t.StartsWith("can't connect") || t.StartsWith("unable to connect") || t == "offline") return 0;
            return t == "connected" || t.StartsWith("connected ") || t.StartsWith("connected,") || t.StartsWith("connected.") ? 1 : -1;
        }
        static int AsMode(Part p)
        {
            if (p.Kind != 50000 || p.Name.Length > 40) return -1; string n = p.Name.ToLowerInvariant(), i = p.Id.ToLowerInvariant();
            bool it = i.Contains("ringer") || i.Contains("soundmode") || i.Contains("volumemode") || n.StartsWith("volume") || n.StartsWith("vibrate") || n.StartsWith("silent") || n.StartsWith("sound mode") || n.StartsWith("ringer") || n == "mute" || n == "sound on" || n == "sound off";
            return !it ? -1 : n.Contains("vibrat") ? 1 : n.Contains("off") || n.Contains("silent") || n.Contains("mute") ? 2 : 0;
        }
        static double Num(IEl e, int id, double other) { object v; return e.GetProp(id, out v) == 0 && v is double ? (double)v : other; }

        // Finds the few places that tell about the phone. Names of people and messages are never kept or written down.
        static void Find(List<Part> all)
        {
            scanned = Environment.TickCount | 1; eBat = eLink = eMode = eVol = null; int n = 0; string seen = "";
            foreach (Part p in all)
            {
                n++; string id = p.Id.ToLowerInvariant(), nm = p.Name.ToLowerInvariant(); bool power = id.Contains("battery") || nm.StartsWith("battery") && nm.Length < 40; string help = power ? Str(p.El, 30013) : "";
                if (eBat == null && AsBattery(p.Name, p.Id, help, n < 60 && p.Kind == 50020) >= 0) eBat = p.El;
                if (eLink == null && AsLink(p.Name) >= 0) eLink = p.El;
                if (eMode == null && AsMode(p) >= 0) eMode = p.El;
                if (p.Kind == 50015 && eVol == null && (id.Contains("volume") || nm.Contains("volume"))) eVol = p.El;
                if (p.Kind == 50015 || power || AsMode(p) >= 0) seen += " " + p.Kind + "/" + p.Id;
            }
            Tell("phone details: battery " + (eBat != null) + " link " + (eLink != null) + " sound " + (eMode != null) + " volume " + (eVol != null) + ", controls" + seen);
        }
        // Phone Link writes the phone's battery into the small file behind the phone panel of the Start menu. Only that one line is used.
        static readonly string Panel = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Packages\Microsoft.YourPhone_8wekyb3d8bbwe\LocalState\StartMenu\StartMenuCompanion.json");
        static DateTime panelAt; static int panelBattery = -1; static bool panelPlug;
        static int FromPanel()
        {
            try
            {
                DateTime at = File.GetLastWriteTimeUtc(Panel); if (at.Year < 2000) return -1; if (at == panelAt) return panelBattery;
                string t; using (FileStream f = new FileStream(Panel, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (StreamReader q = new StreamReader(f)) t = q.ReadToEnd();
                int v = -1; bool plug = false; Match m = Regex.Match(t, "\"(?:tooltip|altText)\"\\s*:\\s*\"([^\"]{0,30}\\bbattery\\b[^\"0-9]{0,30}(\\d{1,3})\\s*(?:%|\\\\u0025)[^\"]{0,40})\"", RegexOptions.IgnoreCase);
                if (m.Success && int.TryParse(m.Groups[2].Value, out v) && v <= 100) plug = Regex.IsMatch(m.Groups[1].Value, "charging|plugged", RegexOptions.IgnoreCase); else v = -1;
                panelAt = at; panelBattery = v; panelPlug = plug; Tell("phone battery file: " + (v >= 0 ? "read" : "no battery in it")); return v;
            }
            catch (IOException) { return panelBattery; } catch (UnauthorizedAccessException) { return -1; }
        }
        static bool Details2(bool music)
        {
            int b = -1, l = -1, m = -1; float v = -1; bool lost = false, ch = false;
            if (eBat != null) { string n = Str(eBat, 30005), h = Str(eBat, 30013); b = AsBattery(n, Str(eBat, 30011), h, true); ch = Regex.IsMatch(n + " " + h, "charging|plugged", RegexOptions.IgnoreCase) && !Regex.IsMatch(n + " " + h, "not charging", RegexOptions.IgnoreCase); lost |= b < 0; }
            if (eLink != null) { l = AsLink(Str(eLink, 30005)); lost |= l < 0; }
            if (eMode != null)
            {
                Part p = new Part(); p.Kind = 50000; p.Name = Str(eMode, 30005).Trim(); p.Id = Str(eMode, 30011); m = AsMode(p); lost |= m < 0;
                if (modePress && m >= 0) { if (Push(eMode)) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(900); wake.Set(); }); }
            }
            modePress = false;
            if (eVol != null)
            {
                volLow = Num(eVol, 30049, 0); volHigh = Num(eVol, 30050, 100); double at = Num(eVol, 30047, double.NaN); if (volHigh <= volLow) volHigh = volLow + 100;
                if (volWant >= 0) { int w = volWant; volWant = -1; object q; if (eVol.GetPattern(10003, out q) == 0 && q is IRange) ((IRange)q).SetValue(volLow + (volHigh - volLow) * w / 1000.0); at = volLow + (volHigh - volLow) * w / 1000.0; }
                if (double.IsNaN(at)) lost = true; else v = (float)Math.Max(0, Math.Min(1, (at - volLow) / (volHigh - volLow)));
                if (volAt != 0 && Environment.TickCount - volAt < 1500) v = Vol;
            }
            if (b < 0) { b = FromPanel(); ch = b >= 0 && panelPlug; if (l < 0 && music) l = 1; } else if (l < 0) l = 1;              // it could not know these without the phone
            if (b != Battery || l != Linked || m != Mode || ch != Charging || Math.Abs(v - Vol) > 0.004f) { Battery = b; Linked = l; Mode = m; Charging = ch; Vol = v; Rev++; }
            return lost;
        }

        class Part { public IEl El; public int Kind; public string Name = "", Id = ""; }
        public static volatile Song Now; public static volatile int State, Rev;      // 0 not running, 1 running without a window, 2 ready
        public static string Say { get { return State >= 2 ? (Linked == 0 ? "The phone is not connected" : "No music on the phone") : waiting ? "Starting..." : "Tap to start it in the background"; } }
        const string App0 = "PhoneExperienceHost";
        static volatile bool waiting; static volatile int press = -1; static Action<string> after; static readonly AutoResetEvent wake = new AutoResetEvent(false);
        static IUia uia; static IWalk walk; static object every; static IEl box; static readonly List<string> saidAll = new List<string>(); static int told; static int bad;

        public static void Start()
        {
            Thread t = new Thread(delegate()
            {
                Thread.Sleep(2500); if (Settings.PhoneOn && Settings.PhoneAuto) Quietly(null);
                while (true)
                {
                    int wait = 5000;
                    if (Settings.PhoneOn)
                        try { Look(); wait = box != null ? 1500 : waiting ? 1000 : 5000; bad = 0; }
                        catch (Exception e) { box = null; Set(null, State); if (bad++ == 0) Program.Log(e); if (bad > 5) wait = 60000; }
                    else { box = null; Set(null, 0); }
                    wake.WaitOne(wait);
                }
            });
            t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.SetApartmentState(ApartmentState.MTA); t.Start();
        }
        public static void Open() { Shell.OpenSoon("ms-phone:"); wake.Set(); }
        // Starts Phone Link and puts its window straight down, out of the way.
        public static void Quietly(Action<string> say)
        {
            if (waiting) return; waiting = true; Rev++;
            if (say != null && !Settings.PhoneAuto) { Settings.PhoneAuto = true; Settings.Save(); say("Phone Link will now start with SKDock"); }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (Windows(true).Count == 0)
                    {
                        Shell.OpenSoon("ms-phone:");
                        for (int i = 0; i < 60; i++) { Thread.Sleep(250); List<IntPtr> l = Windows(true); if (l.Count == 0) continue; Thread.Sleep(2500); foreach (IntPtr h in Windows(true)) Native.ShowWindowAsync(h, 7); break; }
                    }
                }
                catch (Exception e) { Program.Log(e); }
                waiting = false; Rev++; wake.Set();
            });
        }
        // 0 previous, 1 play or pause, 2 next
        public static void Press(int k, Action<string> say)
        {
            Song c = Now; if (k == 1 && c != null) { Song n = new Song(); n.Title = c.Title; n.Artist = c.Artist; n.Phone = true; n.Playing = !c.Playing; n.Stamp = Environment.TickCount; Now = n; Rev++; }
            after = say; press = k; wake.Set();
        }

        static List<IntPtr> Windows(bool seen)
        {
            List<IntPtr> r = new List<IntPtr>(); List<uint> ids = new List<uint>(); foreach (Process p in Process.GetProcessesByName(App0)) { ids.Add((uint)p.Id); p.Dispose(); }
            running = ids.Count > 0; if (!running) return r;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l) { uint id; Native.GetWindowThreadProcessId(h, out id); if (ids.Contains(id) && Shell.Title(h) != "" && (!seen || Native.IsWindowVisible(h))) r.Add(h); return true; }, IntPtr.Zero);
            return r;
        }
        static volatile bool running; static bool astray;
        static void Set(Song s, int state)
        {
            Song o = Now; bool same = o == null ? s == null : s != null && s.Title == o.Title && s.Artist == o.Artist && s.Playing == o.Playing;
            if (!same) Now = s; if (State != state || !same) { State = state; Rev++; }
        }
        static string Str(IEl e, int id) { object v; return e.GetProp(id, out v) == 0 ? v as string ?? "" : ""; }
        static List<Part> All(IEl root) { return All(root, false); }
        static List<Part> All(IEl root, bool wide)
        {
            List<Part> r = new List<Part>(); IArr a; int n; if (root.FindAll(4, every, out a) != 0 || a == null || a.Length(out n) != 0) return r;
            for (int i = 0; i < n; i++)
            {
                IEl e; object v; if (a.Get(i, out e) != 0 || e == null) continue; Part p = new Part(); p.El = e; p.Kind = e.GetProp(30003, out v) == 0 && v is int ? (int)v : 0;
                if (p.Kind != 50000 && p.Kind != 50020 && (!wide || p.Kind != 50015 && p.Kind != 50006 && p.Kind != 50026 && p.Kind != 50012 && p.Kind != 50025)) continue; p.Name = Str(e, 30005).Trim(); if (wide || p.Kind == 50000) p.Id = Str(e, 30011); if (p.Kind != 50000 && p.Kind != 50020 && p.Kind != 50015 && p.Name == "" && p.Id == "") continue; r.Add(p);
            }
            return r;
        }
        // -1 not a player button, 0 previous, 1 play or pause, 2 next
        static int Which(Part p)
        {
            if (p.Kind != 50000) return -1; string n = p.Name.ToLowerInvariant(), i = p.Id.ToLowerInvariant();
            if (n == "play" || n == "pause" || n == "play/pause" || n.StartsWith("play audio") || n.StartsWith("pause audio") || n == "resume" || i.Contains("playpause") || i.Contains("pausebutton") || i.Contains("playbutton")) return 1;
            if (n == "next" || n.StartsWith("next track") || n.StartsWith("next song") || n.StartsWith("skip forward") || i.Contains("nexttrack") || i.Contains("nextbutton") || i.Contains("skipnext")) return 2;
            if (n == "previous" || n.StartsWith("previous track") || n.StartsWith("previous song") || n.StartsWith("skip back") || i.Contains("previoustrack") || i.Contains("previousbutton") || i.Contains("skipprevious")) return 0;
            return -1;
        }
        static bool Words(string t)
        {
            if (t == "" || Regex.IsMatch(t, "^[-0-9:. /%]+$")) return false; if (t.Length <= 2 && t[0] >= 0xE000 && t[0] <= 0xF8FF) return false;
            string l = t.ToLowerInvariant(); return l != "audio player" && l != "now playing" && l != "media" && l != "music" && !l.StartsWith("playing on");
        }
        static void Look()
        {
            List<IntPtr> open = Windows(false); if (open.Count == 0) { box = eBat = eLink = eMode = eVol = null; scanned = 0; Battery = Linked = Mode = -1; Vol = -1; press = -1; Set(null, running ? 1 : 0); return; }
            if (uia == null)
            {
                uia = (IUia)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e")));
                uia.ControlViewWalker(out walk); uia.CreateTrueCondition(out every);
            }
            List<Part> parts = box == null ? null : All(box); if (parts != null && !Whole(parts)) { box = null; parts = null; }
            bool fresh = false; int since = Environment.TickCount - scanned;
            if (box != null && (scanned == 0 || astray && since > 8000 || since > 60000 && (eBat == null || eLink == null)))
                foreach (IntPtr h in open) { IEl root; if (uia.ElementFromHandle(h, out root) != 0 || root == null) continue; List<Part> all = All(root, true); if (all.Count < 5) continue; Find(all); fresh = true; break; }
            if (box == null)
                foreach (IntPtr h in open)
                {
                    IEl root; if (uia.ElementFromHandle(h, out root) != 0 || root == null) continue;
                    List<Part> all = All(root, true); if (all.Count == 0) continue; if (!fresh || eLink == null && eBat == null) { Find(all); fresh = true; } Part play = null; bool more = false; foreach (Part p in all) { int k = Which(p); if (k == 1 && play == null) play = p; if (k == 2) more = true; }
                    if (play == null || !more) { Tell("phone player: none in the window, " + all.Count + " parts"); continue; }
                    IEl least = null; IEl up = play.El;                           // the smallest part of the window that holds all the buttons and the song's name
                    for (int d = 0, more2 = 0; d < 6 && box == null && more2 < 3; d++) { if (least != null) more2++; IEl q; if (walk.Parent(up, out q) != 0 || q == null) break; up = q; List<Part> l = All(up); int words = 0; foreach (Part p in l) if (p.Kind == 50020 && Words(p.Name)) words++; if (words > 8) break; if (Whole(l) && least == null) least = up; if (Whole(l) && words > 0) { box = up; parts = l; } }
                    if (box == null && least != null) { box = least; parts = All(least); Tell("phone player: buttons found, but not the song's name"); }
                    if (box != null) break;
                }
            astray = Details2(box != null);
            if (box == null) { press = -1; Set(null, 2); return; }
            Song s = new Song(); s.Phone = true; s.Stamp = Environment.TickCount; List<string> buttons = new List<string>(); foreach (Part p in parts) if (p.Kind == 50000) buttons.Add(p.Name);
            foreach (Part p in parts)
            {
                int k = Which(p); if (k == 1) s.Playing = p.Name.ToLowerInvariant().StartsWith("pause");
                if (p.Kind != 50020 || !Words(p.Name) || buttons.Contains(p.Name)) continue; if (s.Title == "") s.Title = p.Name; else if (s.Artist == "" && p.Name != s.Title) s.Artist = p.Name;
            }
            if (s.Title == "") s.Title = "Music on your phone"; else Tell("phone player: found"); s.Artist = s.Artist == "" ? "Phone Link" : s.Artist; int want = press; press = -1;
            if (want >= 0)
            {
                bool ok = false; foreach (Part p in parts) if (Which(p) == want) { ok = Push(p.El); break; }
                Action<string> say = after; after = null; if (!ok) { Tell("phone player: the button did not answer"); if (say != null) say("Phone Link did not answer"); }
                if (ok) { ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(900); wake.Set(); }); return; }      // read it again once the phone has reacted
            }
            Set(s, 2);
        }
        static bool Whole(List<Part> l) { bool a = false, b = false; foreach (Part p in l) { int k = Which(p); a |= k == 1; b |= k == 2; } return a && b; }
        static bool Push(IEl e)
        {
            object p; if (e.GetPattern(10000, out p) == 0 && p is IInvoke) return ((IInvoke)p).Invoke() == 0;
            return e.GetPattern(10015, out p) == 0 && p is IToggle && ((IToggle)p).Toggle() == 0;
        }
        static void Tell(string t) { string k = t.Split(',')[0]; if (saidAll.Contains(k) || told > 20) return; saidAll.Add(k); told++; Program.Note(t); }
    }

    class Song { public string Title = "", Artist = ""; public bool Playing, Phone; public Bitmap Art; public double Pos, Len; public int Stamp; }

    // The songs the user likes, kept here: one per line in liked.txt. Players have no common way to be told about it.
    static class Liked
    {
        public class One { public string Title, Artist, App; }
        static List<One> all; static readonly HashSet<string> keys = new HashSet<string>();
        static string File2 { get { return Path.Combine(Settings.Dir, "liked.txt"); } }
        static string Key(string t, string a) { return (t + "\n" + a).ToLowerInvariant(); }
        public static List<One> All
        {
            get
            {
                if (all != null) return all; all = new List<One>();
                try { if (File.Exists(File2)) foreach (string l in File.ReadAllLines(File2, Encoding.UTF8)) { string[] q = l.Split('\t'); if (q.Length < 3 || q[0] == "" || !keys.Add(Key(q[0], q[1]))) continue; One o = new One(); o.Title = q[0]; o.Artist = q[1]; o.App = q[2]; all.Add(o); } } catch (Exception e) { Program.Log(e); }
                return all;
            }
        }
        static string Flat(string t) { return (t ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim(); }
        public static bool Has(Song s) { return s != null && All != null && keys.Contains(Key(Flat(s.Title), Flat(s.Artist))); }
        static void Save()
        {
            StringBuilder b = new StringBuilder(); foreach (One o in All) b.Append(o.Title).Append('\t').Append(o.Artist).Append('\t').Append(o.App).Append("\r\n");
            try { Directory.CreateDirectory(Settings.Dir); string n = File2 + ".new"; File.WriteAllText(n, b.ToString(), Encoding.UTF8); File.Copy(n, File2, true); File.Delete(n); } catch (Exception e) { Program.Log(e); }
        }
        public static string Toggle(Song s)
        {
            if (s == null) return "Nothing is playing"; if (Has(s)) { string k = Key(Flat(s.Title), Flat(s.Artist)); One x = All.Find(delegate(One q) { return Key(q.Title, q.Artist) == k; }); if (x != null) Remove(x); return "Like removed"; }
            One o = new One(); o.Title = Flat(s.Title); o.Artist = Flat(s.Artist); o.App = !s.Phone && NowPlaying.From.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0 ? "spotify" : "web"; if (o.Title == "") return ""; All.Insert(0, o); keys.Add(Key(o.Title, o.Artist)); Save(); return "Liked";
        }
        public static void Remove(One o) { if (All.Remove(o)) { keys.Remove(Key(o.Title, o.Artist)); Save(); } }
        // Looks the song up where it was heard: in Spotify, or on YouTube.
        public static void Open(One o) { string q = Uri.EscapeDataString((o.Title + " " + (o.Artist == "YouTube" ? "" : o.Artist)).Trim()); Shell.OpenSoon(o.App == "spotify" ? "spotify:search:" + q : "https://www.youtube.com/results?search_query=" + q); }

        public static void Heart(Graphics g, RectangleF r, Color c, bool full, float d)
        {
            float u = Math.Min(r.Width, r.Height) / 2, x = r.X + r.Width / 2, y = r.Y + r.Height / 2 + u * 0.06f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(x, y + u * 0.88f, x - u * 0.42f, y + u * 0.52f, x - u, y + u * 0.18f, x - u, y - u * 0.30f); p.AddBezier(x - u, y - u * 0.30f, x - u, y - u * 0.98f, x - u * 0.24f, y - u * 1.04f, x, y - u * 0.44f); p.AddBezier(x, y - u * 0.44f, x + u * 0.24f, y - u * 1.04f, x + u, y - u * 0.98f, x + u, y - u * 0.30f); p.AddBezier(x + u, y - u * 0.30f, x + u, y + u * 0.18f, x + u * 0.42f, y + u * 0.52f, x, y + u * 0.88f); p.CloseFigure();
                if (full) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p); else using (Pen n = new Pen(c, 1.6f * d)) { n.LineJoin = LineJoin.Round; g.DrawPath(n, p); }
            }
        }
        public static void Cross(Graphics g, RectangleF r, Color c, bool on, float d)        // two crossing arrows, with a dot under them while shuffle is on
        {
            float u = Math.Min(r.Width, r.Height) / 2, x = r.X + r.Width / 2, y = r.Y + r.Height / 2, t = u * 0.50f, e = u * 0.95f, k = u * 0.34f;
            using (Pen n = new Pen(c, 1.6f * d))
            {
                n.StartCap = n.EndCap = LineCap.Round; n.LineJoin = LineJoin.Round;
                g.DrawBezier(n, x - e, y + t, x - u * 0.15f, y + t, x - u * 0.05f, y - t, x + e * 0.85f, y - t); g.DrawBezier(n, x - e, y - t, x - u * 0.62f, y - t, x - u * 0.48f, y - t * 0.8f, x - u * 0.30f, y - t * 0.42f); g.DrawBezier(n, x + u * 0.08f, y + t * 0.42f, x + u * 0.26f, y + t * 0.85f, x + u * 0.45f, y + t, x + e * 0.85f, y + t);
                for (int i = -1; i <= 1; i += 2) g.DrawLines(n, new PointF[] { new PointF(x + e - k, y + i * t - k), new PointF(x + e, y + i * t), new PointF(x + e - k, y + i * t + k) });
            }
            if (on) using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - 2 * d, r.Bottom + 1.5f * d, 4 * d, 4 * d);
        }
        public static readonly Color Red = Color.FromArgb(255, 86, 116);
    }

    static class NowPlaying
    {
        public static volatile Song Current;                   // null when nothing is open
        public static volatile int Shuffle = -1;               // -1 this player cannot, 0 off, 1 on
        public static volatile string From = ""; static int shuffledAt;      // the app that plays
        public static bool CanShuffle { get { Song c = Current; return c != null && !c.Phone && Shuffle >= 0; } }
        public static string Mix()
        {
            Song c = Current; object s = session2; if (c == null) return "Nothing is playing"; if (c.Phone) return "Not on the phone"; if (s == null || Shuffle < 0) return "No shuffle here";
            bool on = Shuffle == 0; Shuffle = on ? 1 : 0; shuffledAt = Environment.TickCount | 1;
            ThreadPool.QueueUserWorkItem(delegate { bool ok = false; try { ok = (bool)Wait(tSession.GetMethod("TryChangeShuffleActiveAsync").Invoke(s, new object[] { on }), typeof(bool)); } catch (Exception e) { Program.Log(e); } if (!ok) { shuffledAt = 0; Program.Note("shuffle refused by " + From); } wake.Set(); });
            return on ? "Shuffle on" : "Shuffle off";
        }
        static void ReadShuffle(object session)
        {
            if (shuffledAt != 0 && Environment.TickCount - shuffledAt < 2500) return; int v = -1;
            try
            {
                object info = tSession.GetMethod("GetPlaybackInfo").Invoke(session, null), c = tInfo.GetProperty("Controls").GetValue(info, null); Type tc = Rt(Ns + "SessionPlaybackControls", "Windows.Media.Control");
                if ((bool)tc.GetProperty("IsShuffleEnabled").GetValue(c, null)) { object on = tInfo.GetProperty("IsShuffleActive").GetValue(info, null); v = on is bool && (bool)on ? 1 : 0; }
            }
            catch { }
            Shuffle = v;
        }
        const string Ns = "Windows.Media.Control.GlobalSystemMediaTransportControls";
        static Type tManager, tSession, tProps, tInfo;
        static object manager, session2;
        static volatile int pressedAt;
        static readonly AutoResetEvent wake = new AutoResetEvent(false);

        // 0 previous, 1 play or pause, 2 next. Goes straight to the player that is shown, or as a media key if that fails.
        public static void Command(int k)
        {
            Song c = Current;
            if (k == 1 && c != null) { Song n = new Song(); n.Title = c.Title; n.Artist = c.Artist; n.Art = c.Art; n.Playing = !c.Playing; n.Pos = Where(c); n.Len = c.Len; n.Phone = c.Phone; n.Stamp = Environment.TickCount; Current = n; }
            if (c != null && c.Phone) { pressedAt = Environment.TickCount | 1; PhoneLink.Press(k, null); return; }
            pressedAt = Environment.TickCount | 1;
            object s = session2;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false;
                try { if (s != null) ok = (bool)Wait(tSession.GetMethod(k == 0 ? "TrySkipPreviousAsync" : k == 1 ? "TryTogglePlayPauseAsync" : "TrySkipNextAsync").Invoke(s, null), typeof(bool)); }
                catch { }
                if (!ok) { byte[] keys = { 0xB1, 0xB3, 0xB0 }; Native.Tap(keys[k]); }
                if (k != 1) pressedAt = (Environment.TickCount - 600) | 1;
                wake.Set();
            });
        }
        // Seconds into the song right now. Players only report it now and then, so it is counted on from there.
        public static double Where(Song s) { double p = s.Pos + (s.Playing ? (Environment.TickCount - s.Stamp) / 1000.0 : 0); return s.Len > 0 ? Math.Max(0, Math.Min(s.Len, p)) : p; }
        public static void Seek(double sec)
        {
            Song c = Current; object s = session2; if (c == null || s == null || c.Len <= 0) return;
            Song n = new Song(); n.Title = c.Title; n.Artist = c.Artist; n.Art = c.Art; n.Playing = c.Playing; n.Len = c.Len; n.Pos = sec; n.Stamp = Environment.TickCount; Current = n;
            pressedAt = Environment.TickCount | 1;
            ThreadPool.QueueUserWorkItem(delegate { try { Wait(tSession.GetMethod("TryChangePlaybackPositionAsync").Invoke(s, new object[] { (long)(sec * 10000000) }), typeof(bool)); } catch (Exception e) { Program.Log(e); } wake.Set(); });
        }
        static bool useWindows = true;
        static int artTries; static bool noLine;

        public static void Start()
        {
            Thread t = new Thread(delegate()
            {
                try { Connect(); } catch (Exception e) { Program.Log(e); useWindows = false; }
                int errors = 0;
                while (true)
                {
                    Song s = null;
                    if (useWindows)
                        try { s = FromWindows(); errors = 0; }
                        catch (Exception e) { if (errors++ == 0) Program.Log(e); }
                    if (s == null) try { s = FromTitles(); } catch { }
                    Song ph = Settings.PhoneOn ? PhoneLink.Now : null; if (ph != null && (s == null || !s.Playing && ph.Playing)) s = ph;      // the PC comes first, then the phone
                    if (Environment.TickCount - pressedAt > 700 || pressedAt == 0) Current = s;     // a press shows at once; let the player catch up
                    wake.WaitOne(Environment.TickCount - pressedAt < 3000 && pressedAt != 0 ? 200 : 600);
                }
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }

        // These Windows 10/11 types are looked up while running, so no extra SDK is needed to build.
        public static Type Rt(string name, string space) { return Type.GetType(name + ", " + space + ", ContentType=WindowsRuntime", true); }

        static void Connect()
        {
            tManager = Rt(Ns + "SessionManager", "Windows.Media.Control");
            tSession = Rt(Ns + "Session", "Windows.Media.Control");
            tProps = Rt(Ns + "SessionMediaProperties", "Windows.Media.Control");
            tInfo = Rt(Ns + "SessionPlaybackInfo", "Windows.Media.Control");
            manager = Wait(tManager.GetMethod("RequestAsync").Invoke(null, null), tManager);
        }

        static Assembly Bridge() { return Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"); }

        public static object Wait(object op, Type result)
        {
            foreach (MethodInfo m in Bridge().GetType("System.WindowsRuntimeSystemExtensions", true).GetMethods())
            {
                if (m.Name != "AsTask" || !m.IsGenericMethodDefinition) continue;
                ParameterInfo[] p = m.GetParameters();
                if (p.Length != 1 || p[0].ParameterType.Name != "IAsyncOperation`1") continue;
                System.Threading.Tasks.Task t = (System.Threading.Tasks.Task)m.MakeGenericMethod(result).Invoke(null, new object[] { op });
                if (!t.Wait(4000)) throw new TimeoutException("Windows media info did not answer");
                return typeof(System.Threading.Tasks.Task<>).MakeGenericType(result).GetProperty("Result").GetValue(t, null);
            }
            throw new MissingMethodException("AsTask");
        }

        static bool IsPlaying(object session)
        {
            object info = tSession.GetMethod("GetPlaybackInfo").Invoke(session, null);
            return info != null && Convert.ToInt32(tInfo.GetProperty("PlaybackStatus").GetValue(info, null)) == 4;
        }

        static Song FromWindows()
        {
            object session = tManager.GetMethod("GetCurrentSession").Invoke(manager, null);
            if (session == null) { session2 = null; Shuffle = -1; return null; }
            bool playing = IsPlaying(session);
            if (!playing)                                       // another app may be the one making sound
                try
                {
                    foreach (object o in (System.Collections.IEnumerable)tManager.GetMethod("GetSessions").Invoke(manager, null))
                        if (IsPlaying(o)) { session = o; playing = true; break; }
                }
                catch { }
            session2 = session; ReadShuffle(session); try { From = tSession.GetProperty("SourceAppUserModelId").GetValue(session, null) as string ?? ""; } catch { From = ""; }
            object props = Wait(tSession.GetMethod("TryGetMediaPropertiesAsync").Invoke(session, null), tProps);
            if (props == null) return null;
            Song s = new Song();
            s.Title = (tProps.GetProperty("Title").GetValue(props, null) as string ?? "").Trim();
            s.Artist = (tProps.GetProperty("Artist").GetValue(props, null) as string ?? "").Trim();
            s.Playing = playing;
            if (s.Title == "") return null;
            try
            {
                object line = tSession.GetMethod("GetTimelineProperties").Invoke(session, null); Type tl = Rt(Ns + "SessionTimelineProperties", "Windows.Media.Control");
                s.Len = ((TimeSpan)tl.GetProperty("EndTime").GetValue(line, null)).TotalSeconds; s.Pos = ((TimeSpan)tl.GetProperty("Position").GetValue(line, null)).TotalSeconds;
                double age = (DateTimeOffset.UtcNow - (DateTimeOffset)tl.GetProperty("LastUpdatedTime").GetValue(line, null)).TotalSeconds;
                if (playing && age > 0 && age < 36000) s.Pos += age;
                if (s.Len > 86400) s.Len = 0;                  // live streams
            }
            catch (Exception e) { if (!noLine) { noLine = true; Program.Log(e); } }
            s.Stamp = Environment.TickCount;
            Song old = Current;
            bool same = old != null && old.Title == s.Title && old.Artist == s.Artist;
            if (!same) artTries = 0;
            if (same && old.Art != null && !Settings.RamSaver) s.Art = old.Art;
            else if (!Settings.RamSaver && artTries++ < 4)                            // covers often arrive a moment after the title
                try { s.Art = Cover(tProps.GetProperty("Thumbnail").GetValue(props, null)); }
                catch (Exception e) { if (artTries == 4) Program.Log(e); }
            return s;
        }

        static Bitmap Cover(object reference)
        {
            if (reference == null) return null;
            Type tRef = Rt("Windows.Storage.Streams.IRandomAccessStreamReference", "Windows.Storage.Streams");
            Type tStream = Rt("Windows.Storage.Streams.IRandomAccessStreamWithContentType", "Windows.Storage.Streams");
            object ras = Wait(tRef.GetMethod("OpenReadAsync").Invoke(reference, null), tStream);
            foreach (MethodInfo m in Bridge().GetType("System.IO.WindowsRuntimeStreamExtensions", true).GetMethods())
            {
                if (m.Name != "AsStreamForRead" || m.GetParameters().Length != 1) continue;
                using (Stream st = (Stream)m.Invoke(null, new object[] { ras }))
                using (MemoryStream ms = new MemoryStream())
                {
                    st.CopyTo(ms);
                    using (Image img = Image.FromStream(ms))
                    {
                        Bitmap b = new Bitmap(128, 128, PixelFormat.Format32bppPArgb);
                        float side = Math.Min(img.Width, img.Height);
                        using (Graphics g = Graphics.FromImage(b))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(img, new RectangleF(0, 0, 128, 128), new RectangleF((img.Width - side) / 2, (img.Height - side) / 2, side, side), GraphicsUnit.Pixel);
                        }
                        return b;
                    }
                }
            }
            return null;
        }

        // Backup: Spotify and YouTube put the song in the window title.
        static Song FromTitles()
        {
            foreach (IntPtr h in Shell.AppWindows())
            {
                string t = Shell.Title(h), app = Shell.TargetOfWindow(h) ?? "";
                int d = t.IndexOf(" - ");
                if (d <= 0) continue;
                Song s = new Song();
                s.Playing = true;
                if (app.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0) { s.Artist = t.Substring(0, d); s.Title = t.Substring(d + 3); return s; }
                int y = t.IndexOf(" - YouTube");
                if (y > 0)
                {
                    s.Title = t.Substring(0, y); s.Artist = "YouTube";
                    if (s.Title.StartsWith("(") && s.Title.IndexOf(") ") > 0) s.Title = s.Title.Substring(s.Title.IndexOf(") ") + 2);   // "(3) " notification count
                    return s;
                }
            }
            return null;
        }

        public static void DrawArt(Graphics g, Song s, RectangleF r, float rad, float a, Color acc)
        {
            using (GraphicsPath p = GlassWindow.Round(r, rad))
            {
                if (s.Art != null)
                    using (TextureBrush b = new TextureBrush(s.Art))
                    {
                        b.TranslateTransform(r.X, r.Y); b.ScaleTransform(r.Width / 128f, r.Height / 128f);
                        g.FillPath(b, p);
                        if (a < 1) using (SolidBrush d = new SolidBrush(Color.FromArgb((int)(255 * (1 - a)), 10, 11, 16))) g.FillPath(d, p);
                        return;
                    }
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(210 * a), acc))) g.FillPath(b, p);
            }
            float u = r.Width;                                  // a small music note
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * a), 255, 255, 255)))
            using (Pen n = new Pen(b, u * 0.07f))
            {
                g.FillEllipse(b, r.X + u * 0.30f, r.Y + u * 0.60f, u * 0.20f, u * 0.16f);
                g.FillEllipse(b, r.X + u * 0.56f, r.Y + u * 0.54f, u * 0.20f, u * 0.16f);
                g.DrawLines(n, new PointF[] { new PointF(r.X + u * 0.47f, r.Y + u * 0.68f), new PointF(r.X + u * 0.47f, r.Y + u * 0.30f), new PointF(r.X + u * 0.73f, r.Y + u * 0.24f), new PointF(r.X + u * 0.73f, r.Y + u * 0.62f) });
            }
        }
    }

    // ---------------------------------------------------------------- Wallpaper
    // ---------------------------------------------------------------- Live wallpaper: a window of ours between the wallpaper and the desktop icons
    static class LiveWall
    {
        public static volatile string Problem = ""; static Thread thread; static volatile bool stop; static string now = ""; static int again;
        static string Key() { return Settings.LiveKind + "|" + (Settings.LiveKind == 1 ? Settings.LiveFile : Settings.LiveMuch + Wallpaper.Stamp()) + "|" + Screen.PrimaryScreen.Bounds; }

        // Turned on or off by hand, until SKDock starts again or the times below change it: 0 nothing pressed, 1 on, -1 off
        static int hand; static bool byRule; static string rule = "";
        public static bool Playing { get { return Settings.LiveKind > 0 && Due(); } }
        static bool Rule()
        {
            if (Settings.LiveSaves && Stats.Battery >= 0 && !Stats.Charging) return false; if (Settings.LiveWhen == 0) return true; if (Settings.LiveWhen == 1) return false;
            int h = DateTime.Now.Hour, a = Settings.LiveFrom, b = Settings.LiveTo; return a == b || (a < b ? h >= a && h < b : h >= a || h < b);
        }
        static bool Due()
        {
            bool now2 = Rule(); string k = Settings.LiveWhen + "|" + Settings.LiveFrom + "|" + Settings.LiveTo + "|" + Settings.LiveSaves + "|" + Settings.LiveKind + Settings.LiveFile; if (k != rule || now2 != byRule) { if (rule != "" && !(Settings.LiveWhen == 1 && k == rule)) hand = Settings.LiveWhen == 1 && k != rule ? 1 : 0; rule = k; byRule = now2; }      // a choice made in Settings is shown straight away
            return hand > 0 || hand == 0 && now2;
        }
        public static string Toggle()
        {
            if (Settings.LiveKind == 0) { Settings.LiveKind = File.Exists(Settings.LiveFile) ? 1 : 5; Settings.Save(); Due(); hand = 1; Sync(); return "Live wallpaper on"; }
            bool on = Due(); hand = on ? -1 : 1; Sync(); return on ? "Live wallpaper off" : "Live wallpaper on";
        }

        // About once a second, and after every change in Settings.
        public static void Sync()
        {
            bool alive = thread != null && thread.IsAlive;
            if (!Playing) { Problem = ""; if (alive) stop = true; now = ""; return; }
            string k = Key(); if (k != now) again = 0;
            if (alive) { if (k != now) stop = true; return; }
            if (Environment.TickCount - again < 0) return; again = Environment.TickCount + 5000;      // the desktop was restarted, or it did not work: try again calmly
            now = k; stop = false; int kind = Settings.LiveKind, much = Settings.LiveMuch; string file = Settings.LiveFile;
            thread = new Thread(delegate() { try { new Live(kind, much, file).Run(); } catch (Exception e) { Program.Log(e); if (Problem == "") Problem = "The live wallpaper could not start"; if (again - Environment.TickCount < 60000) again = Environment.TickCount + 60000; } });
            thread.IsBackground = true; thread.Priority = ThreadPriority.BelowNormal; thread.SetApartmentState(ApartmentState.STA); thread.Start();
        }
        public static void End() { stop = true; Thread t = thread; if (t != null) t.Join(2000); }

        class Dot { public float X, Y, Vx, Vy, Size, Phase, Pace; public Rectangle Old; }

        class Live : NativeWindow
        {
            readonly int kind, much; readonly string file; int w, h, asked, frame; bool paused; float u;
            readonly System.Windows.Forms.Timer beat = new System.Windows.Forms.Timer(); IPlayer player; bool shaped; long length;
            IntPtr back, comp, backBmp, compBmp, old1, old2; Dot[] dots = new Dot[0]; Bitmap[] glow = new Bitmap[0]; readonly Random dice = new Random(); int shootAt; Dot shoot; int last;
            public Live(int k, int m, string f) { kind = k; much = m; file = f; }

            public void Run()
            {
                Rectangle s = Screen.PrimaryScreen.Bounds; w = s.Width; h = s.Height; u = h / 1080f; bool layered;
                IntPtr under, host = Host(out under, out layered); if (host == IntPtr.Zero) { Problem = "The desktop could not be reached"; return; }
                POINT o = new POINT(); o.X = s.X; o.Y = s.Y; MapWindowPoints(IntPtr.Zero, host, ref o, 1);
                CreateParams c = new CreateParams(); c.Caption = "SKDock Live wallpaper"; c.Parent = host; c.X = o.X; c.Y = o.Y; c.Width = w; c.Height = h; c.Style = 0x40000000 | 0x04000000 | 0x02000000 | 0x08000000; c.ExStyle = 0x08000000 | (layered ? 0x80000 : 0);
                CreateHandle(c); if (layered) SetLayeredWindowAttributes(Handle, 0, 255, 2);
                try
                {
                    if (kind == 1) Video(); else Effect();
                    if (under != IntPtr.Zero) SetWindowPos(Handle, under, 0, 0, 0, 0, 0x13); if (layered) { IntPtr wk = Native.FindWindowEx(host, IntPtr.Zero, "WorkerW", null); if (wk != IntPtr.Zero) SetWindowPos(wk, Handle, 0, 0, 0, 0, 0x13); }
                    Native.ShowWindow(Handle, 8); Program.Note("live wallpaper: kind " + kind + (layered ? ", new desktop" : "")); last = Environment.TickCount;
                    beat.Interval = kind == 1 ? 60 : 33; beat.Tick += delegate { try { Beat(); } catch (Exception e) { Program.Log(e); Problem = "The live wallpaper stopped"; again = Environment.TickCount + 60000; Application.ExitThread(); } }; beat.Start();
                    Application.Run();
                }
                finally { Free(); }
            }

            // Windows keeps a layer behind the icons. Where it is depends on the Windows version.
            static IntPtr Host(out IntPtr under, out bool layered)
            {
                under = IntPtr.Zero; layered = false; IntPtr prog = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null), r; if (prog == IntPtr.Zero) return prog;
                SendMessageTimeout(prog, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out r);
                IntPtr icons = Native.FindWindowEx(prog, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (icons != IntPtr.Zero) { under = icons; layered = Native.FindWindowEx(prog, IntPtr.Zero, "WorkerW", null) != IntPtr.Zero || (Native.GetWindowLong(prog, -20) & 0x200000) != 0; return prog; }
                IntPtr found = IntPtr.Zero;
                Native.EnumWindows(delegate(IntPtr t, IntPtr l) { if (Native.FindWindowEx(t, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero) return true; found = Native.FindWindowEx(IntPtr.Zero, t, "WorkerW", null); return false; }, IntPtr.Zero);
                return found != IntPtr.Zero ? found : prog;
            }

            void Beat()
            {
                if (stop || !Native.IsWindow(Handle)) { beat.Stop(); Application.ExitThread(); return; }
                if (Environment.TickCount - asked > 500) { asked = Environment.TickCount; bool p = !Desk.Seen(); if (p != paused) { paused = p; last = Environment.TickCount; beat.Interval = p ? 400 : kind == 1 ? 60 : 33; if (player != null) { if (p) player.Pause(); else player.Play(); } } }
                if (paused) return; if (kind == 1) Loop(); else Step();
            }
            void Free()
            {
                beat.Dispose(); if (player != null) { try { player.Shutdown(); Marshal.ReleaseComObject(player); } catch { } player = null; }
                foreach (Bitmap b in glow) b.Dispose();
                if (back != IntPtr.Zero) { Native.SelectObject(back, old1); Native.DeleteObject(backBmp); Native.DeleteDC(back); } if (comp != IntPtr.Zero) { Native.SelectObject(comp, old2); Native.DeleteObject(compBmp); Native.DeleteDC(comp); }
                back = comp = IntPtr.Zero; IntPtr host = GetParent(Handle); DestroyHandle(); if (host != IntPtr.Zero) RedrawWindow(host, IntPtr.Zero, IntPtr.Zero, 0x85); App.Tidy();
            }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x14) { m.Result = new IntPtr(1); return; }
                if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; }      // clicks belong to the desktop
                if (m.Msg == 0x0F)
                {
                    PAINT p; IntPtr dc = BeginPaint(Handle, out p); if (comp != IntPtr.Zero) BitBlt(dc, 0, 0, w, h, comp, 0, 0, 0xCC0020); else if (player != null) player.UpdateVideo(); EndPaint(Handle, ref p); return;
                }
                base.WndProc(ref m);
            }

            // ------------------------------------------------ a video, through the player that comes with Windows
            void Video()
            {
                Problem = ""; if (!File.Exists(file)) { Problem = "The video is not there any more"; throw new FileNotFoundException("live wallpaper video"); }
                int hr; try { hr = MFPCreateMediaPlayer(file, false, 0, IntPtr.Zero, Handle, out player); } catch (DllNotFoundException) { Problem = "Windows' media player parts are missing"; throw; }
                if (hr != 0 || player == null) { Problem = "Windows cannot play this video. Try an MP4 (H.264)"; again = Environment.TickCount + 600000; throw new InvalidOperationException("live wallpaper: video 0x" + hr.ToString("X")); }
                player.SetMute(1); player.SetBorderColor(0); player.SetAspectRatioMode(0); player.Play();
            }
            void Loop()
            {
                if (!shaped)                                    // fill the screen and cut off what is too much
                {
                    Size v, a; if (player.GetNativeVideoSize(out v, out a) == 0 && v.Width > 0 && v.Height > 0)
                    {
                        float k = (float)w / h, q = (a.Width > 0 && a.Height > 0 ? (float)a.Width / a.Height : (float)v.Width / v.Height); FRECT f = new FRECT(); f.R = f.B = 1;
                        if (q > k) { f.L = (1 - k / q) / 2; f.R = 1 - f.L; } else { f.T = (1 - q / k) / 2; f.B = 1 - f.T; } player.SetVideoSourceRect(ref f); player.SetAspectRatioMode(0); player.UpdateVideo(); shaped = true;
                    }
                }
                Guid none = Guid.Empty; PROP v2 = new PROP(); if (length == 0 && player.GetDuration(ref none, out v2) == 0) length = v2.Value;
                int st; if (player.GetState(out st) != 0) return; bool end = false; if (st == 2 && length > 5000000 && player.GetPosition(ref none, out v2) == 0) end = length - v2.Value < 900000;
                if (end || st == 1 && frame > 8) { PROP z = new PROP(); z.Kind = 20; player.SetPosition(ref none, ref z); if (st != 2) player.Play(); }
                frame++;
            }

            // ------------------------------------------------ small moving things over the wallpaper. Only the places that change are drawn.
            void Effect()
            {
                Problem = ""; IntPtr dc = GetDC(IntPtr.Zero); back = Native.CreateCompatibleDC(dc); comp = Native.CreateCompatibleDC(dc); backBmp = CreateCompatibleBitmap(dc, w, h); compBmp = CreateCompatibleBitmap(dc, w, h); old1 = Native.SelectObject(back, backBmp); old2 = Native.SelectObject(comp, compBmp); ReleaseDC(IntPtr.Zero, dc);
                using (Graphics g = Graphics.FromHdc(back))
                {
                    g.Clear(Color.FromArgb(14, 18, 34)); string f = Wallpaper.FilePath();
                    if (f != null) using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (Image img = Image.FromStream(fs, false, false))
                    {
                        float k = Math.Max((float)w / img.Width, (float)h / img.Height); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(img, new RectangleF(0, 0, w, h), new RectangleF((img.Width - w / k) / 2, (img.Height - h / k) / 2, w / k, h / k), GraphicsUnit.Pixel);
                    }
                }
                BitBlt(comp, 0, 0, w, h, back, 0, 0, 0xCC0020);
                int n = kind == 2 ? 230 : kind == 3 ? 260 : kind == 4 ? 70 : 190; n = Math.Max(6, n * much / 100); dots = new Dot[n]; for (int i = 0; i < n; i++) dots[i] = Fresh(new Dot(), true);
                Color c = kind == 4 ? Color.FromArgb(255, 226, 120) : Color.White; glow = new Bitmap[8]; for (int i = 0; i < 8; i++) glow[i] = Glow(c, (i + 1) / 8f, kind == 2 ? 0.45f : kind == 4 ? 0.16f : 0.28f);
                shootAt = Environment.TickCount + 4000;
            }
            // A soft round light: bright in the middle, gone at the rim.
            static Bitmap Glow(Color c, float power, float core)
            {
                const int z = 48; Bitmap b = new Bitmap(z, z, PixelFormat.Format32bppPArgb); BitmapData d = b.LockBits(new Rectangle(0, 0, z, z), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); byte[] q = new byte[d.Stride * z];
                for (int y = 0; y < z; y++) for (int x = 0; x < z; x++)
                {
                    float dx = (x + 0.5f - z / 2f) / (z / 2f), dy = (y + 0.5f - z / 2f) / (z / 2f), e = (float)Math.Sqrt(dx * dx + dy * dy), a = e < core ? 1 : e >= 1 ? 0 : (float)Math.Pow(1 - (e - core) / (1 - core), 2.4) * 0.75f; a *= power; int i = y * d.Stride + x * 4;
                    q[i] = (byte)(c.B * a); q[i + 1] = (byte)(c.G * a); q[i + 2] = (byte)(c.R * a); q[i + 3] = (byte)(255 * a);
                }
                Marshal.Copy(q, 0, d.Scan0, q.Length); b.UnlockBits(d); return b;
            }
            float R(float a, float b) { return a + (float)dice.NextDouble() * (b - a); }
            Dot Fresh(Dot d, bool any)
            {
                d.X = R(0, w); d.Y = any ? R(0, h) : -40 * u; d.Phase = R(0, 6.28f); d.Pace = R(0.5f, 1.4f);
                if (kind == 2) { d.Size = R(5, 17) * u; d.Vy = (22 + d.Size / u * 5.5f) * u; d.Vx = R(-8, 14) * u; }
                else if (kind == 3) { d.Size = R(14, 34) * u; d.Vy = (760 + d.Size / u * 22) * u; d.Vx = d.Vy * 0.10f; }
                else if (kind == 4) { d.Y = R(h * 0.35f, h); d.Size = R(16, 34) * u; d.Vx = R(-16, 16) * u; d.Vy = R(-12, 8) * u; }
                else { d.Y = R(0, h * 0.62f); d.Size = R(5, 13) * u; }
                return d;
            }
            void Step()
            {
                int t = Environment.TickCount; float dt = Math.Min(0.1f, (t - last) / 1000f); last = t; float sec = (t & 0xFFFFFF) / 1000f; Rectangle all = new Rectangle(0, 0, w, h);
                foreach (Dot d in dots) if (!d.Old.IsEmpty) BitBlt(comp, d.Old.X, d.Old.Y, d.Old.Width, d.Old.Height, back, d.Old.X, d.Old.Y, 0xCC0020);
                Rectangle gone = shoot == null ? Rectangle.Empty : shoot.Old; if (!gone.IsEmpty) BitBlt(comp, gone.X, gone.Y, gone.Width, gone.Height, back, gone.X, gone.Y, 0xCC0020);
                Rectangle[] was = new Rectangle[dots.Length];
                using (Graphics g = Graphics.FromHdc(comp)) using (Pen rain = new Pen(Color.FromArgb(105, 205, 222, 255), Math.Max(1, 1.3f * u)))
                {
                    g.InterpolationMode = InterpolationMode.Bilinear; g.SmoothingMode = SmoothingMode.AntiAlias;
                    for (int i = 0; i < dots.Length; i++)
                    {
                        Dot d = dots[i]; was[i] = d.Old; int level = 7; float x = d.X, y = d.Y;
                        d.X += d.Vx * dt; d.Y += d.Vy * dt;
                        if (kind == 2) { x = d.X + (float)Math.Sin(sec * d.Pace + d.Phase) * 16 * u; y = d.Y; level = 3 + (int)(d.Size / u / 17 * 4); }
                        else if (kind == 4) { x = d.X + (float)Math.Sin(sec * d.Pace * 0.6f + d.Phase) * 46 * u; y = d.Y + (float)Math.Cos(sec * d.Pace * 0.47f + d.Phase * 1.7f) * 30 * u; level = (int)((0.5 + 0.5 * Math.Sin(sec * d.Pace * 1.6 + d.Phase)) * 8.4) - 1; }
                        else if (kind == 5) level = 1 + (int)((0.5 + 0.5 * Math.Sin(sec * d.Pace * 1.3 + d.Phase)) * 6);
                        else { x = d.X; y = d.Y; }
                        if (d.Y > h + 40 * u) Fresh(d, false); if (d.X < -60 * u) d.X = w + 50 * u; else if (d.X > w + 60 * u) d.X = -50 * u; if (kind == 4 && d.Y < h * 0.25f) d.Vy = Math.Abs(d.Vy); if (kind == 4 && d.Y > h) d.Vy = -Math.Abs(d.Vy);
                        RectangleF q = kind == 3 ? new RectangleF(x - d.Size * 0.10f, y - d.Size, d.Size * 0.10f, d.Size) : new RectangleF(x - d.Size / 2, y - d.Size / 2, d.Size, d.Size);
                        if (level < 0) { d.Old = Rectangle.Empty; continue; } d.Old = Rectangle.Intersect(all, Rectangle.Inflate(Rectangle.Ceiling(q), 3, 3)); if (d.Old.Width <= 0 || d.Old.Height <= 0) { d.Old = Rectangle.Empty; continue; }
                        if (kind == 3) g.DrawLine(rain, q.Left, q.Top, q.Right, q.Bottom); else g.DrawImage(glow[Math.Min(7, level)], q);
                    }
                    if (kind == 5) Shooting(g, t, dt, all);
                }
                IntPtr dc = GetDC(Handle);
                for (int i = 0; i < dots.Length; i++)
                {
                    Rectangle a = was[i], b = dots[i].Old, c = a.IsEmpty ? b : b.IsEmpty ? a : Rectangle.Union(a, b);
                    if (!a.IsEmpty && !b.IsEmpty && !a.IntersectsWith(b)) { BitBlt(dc, a.X, a.Y, a.Width, a.Height, comp, a.X, a.Y, 0xCC0020); c = b; }
                    if (!c.IsEmpty) BitBlt(dc, c.X, c.Y, c.Width, c.Height, comp, c.X, c.Y, 0xCC0020);
                }
                if (!gone.IsEmpty) BitBlt(dc, gone.X, gone.Y, gone.Width, gone.Height, comp, gone.X, gone.Y, 0xCC0020); if (shoot != null && !shoot.Old.IsEmpty) BitBlt(dc, shoot.Old.X, shoot.Old.Y, shoot.Old.Width, shoot.Old.Height, comp, shoot.Old.X, shoot.Old.Y, 0xCC0020);
                ReleaseDC(Handle, dc);
            }
            // Now and then a shooting star.
            void Shooting(Graphics g, int t, float dt, Rectangle all)
            {
                if (shoot == null) { if (t - shootAt < 0) return; shoot = new Dot(); shoot.X = R(w * 0.2f, w * 0.95f); shoot.Y = R(0, h * 0.25f); shoot.Vx = -R(620, 900) * u; shoot.Vy = R(260, 420) * u; }
                shoot.Phase += dt / 0.9f; shoot.X += shoot.Vx * dt; shoot.Y += shoot.Vy * dt; if (shoot.Phase >= 1) { shoot = null; shootAt = t + dice.Next(6000, 15000); return; }
                PointF a = new PointF(shoot.X, shoot.Y), b = new PointF(shoot.X - shoot.Vx * 0.20f, shoot.Y - shoot.Vy * 0.20f); int al = (int)(230 * Math.Sin(shoot.Phase * Math.PI));
                RectangleF q = RectangleF.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)); shoot.Old = Rectangle.Intersect(all, Rectangle.Inflate(Rectangle.Ceiling(q), 4, 4)); if (shoot.Old.Width <= 0 || shoot.Old.Height <= 0) { shoot.Old = Rectangle.Empty; return; }
                using (LinearGradientBrush l = new LinearGradientBrush(a, b, Color.FromArgb(al, 255, 255, 255), Color.FromArgb(0, 255, 255, 255))) { l.WrapMode = WrapMode.TileFlipXY; using (Pen n = new Pen(l, 2.2f * u)) g.DrawLine(n, a, new PointF(b.X + (a.X - b.X) * 0.02f, b.Y + (a.Y - b.Y) * 0.02f)); }
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct FRECT { public float L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct PROP { public ushort Kind, a, b, c; public long Value; public IntPtr More; }
        [StructLayout(LayoutKind.Sequential)] struct PAINT { public IntPtr Dc; public int Erase, L, T, R, B, Restore, Inc; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Rest; }
        [ComImport, Guid("A714590A-58AF-430a-85BF-44F5EC838D85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPlayer
        {
            [PreserveSig] int Play(); [PreserveSig] int Pause(); [PreserveSig] int Stop(); [PreserveSig] int FrameStep();
            [PreserveSig] int SetPosition(ref Guid kind, ref PROP v); [PreserveSig] int GetPosition(ref Guid kind, out PROP v); [PreserveSig] int GetDuration(ref Guid kind, out PROP v);
            [PreserveSig] int SetRate(float r); [PreserveSig] int GetRate(out float r); [PreserveSig] int GetSupportedRates(int forward, out float a, out float b);
            [PreserveSig] int GetState(out int s);
            void i1(); void i2(); void i3(); void i4(); void i5();      // media items: not used
            [PreserveSig] int GetVolume(out float v); [PreserveSig] int SetVolume(float v); [PreserveSig] int GetBalance(out float v); [PreserveSig] int SetBalance(float v); [PreserveSig] int GetMute(out int m); [PreserveSig] int SetMute(int m);
            [PreserveSig] int GetNativeVideoSize(out Size size, out Size shape); [PreserveSig] int GetIdealVideoSize(out Size a, out Size b);
            [PreserveSig] int SetVideoSourceRect(ref FRECT r); [PreserveSig] int GetVideoSourceRect(out FRECT r); [PreserveSig] int SetAspectRatioMode(int m); [PreserveSig] int GetAspectRatioMode(out int m);
            [PreserveSig] int GetVideoWindow(out IntPtr h); [PreserveSig] int UpdateVideo(); [PreserveSig] int SetBorderColor(int c); [PreserveSig] int GetBorderColor(out int c);
            void e1(); void e2(); void e3(); [PreserveSig] int Shutdown();
        }
        [DllImport("mfplay.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern int MFPCreateMediaPlayer(string url, [MarshalAs(UnmanagedType.Bool)] bool start, int options, IntPtr callback, IntPtr window, out IPlayer player);
        [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll")] static extern int MapWindowPoints(IntPtr from, IntPtr to, ref POINT p, int n);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte alpha, int flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr rgn, uint f);
        [DllImport("user32.dll")] static extern IntPtr BeginPaint(IntPtr h, out PAINT p);
        [DllImport("user32.dll")] static extern bool EndPaint(IntPtr h, ref PAINT p);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int op);
    }

    static class Wallpaper
    {
        static string stamp = ""; static int stampAt = int.MinValue;

        public static string FilePath()
        {
            StringBuilder sb = new StringBuilder(520);
            Native.SystemParametersInfo(0x73, sb.Capacity, sb, 0);
            if (sb.Length == 0) return null;                   // plain colour background
            string t = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
            if (File.Exists(t)) return t;
            return File.Exists(sb.ToString()) ? sb.ToString() : null;
        }

        public static string Stamp()
        {
            int now = Environment.TickCount;
            if (stampAt != int.MinValue && now - stampAt < 5000) return stamp;
            stampAt = now;
            try { string f = FilePath(); stamp = f == null ? "none" : f + File.GetLastWriteTimeUtc(f).Ticks; }
            catch { stamp = "none"; }
            return stamp;
        }

        static string accentFor = ""; static Color accent;
        // The strongest colour in the wallpaper.
        public static Color Accent(Color otherwise)
        {
            if (accentFor == Stamp()) return accent;
            accentFor = Stamp(); accent = otherwise;
            try
            {
                string f = FilePath();
                if (f == null) return accent;
                Bitmap b;
                lock (gate) b = Tiny(Math.Max(2, Settings.Blur));
                if (b == null) return accent;
                {
                    float[] weight = new float[24];
                    for (int y = 0; y < b.Height; y++)
                        for (int x = 0; x < b.Width; x++)
                        {
                            Color c = b.GetPixel(x, y);
                            float v = Math.Max(c.R, Math.Max(c.G, c.B)) / 255f, lo = Math.Min(c.R, Math.Min(c.G, c.B)) / 255f;
                            weight[(int)(c.GetHue() / 15) % 24] += (v - lo) * v;
                        }
                    int best = 0;
                    for (int i = 1; i < 24; i++) if (weight[i] > weight[best]) best = i;
                    if (weight[best] > b.Width * b.Height / 100f) accent = Theme.Hsv(best * 15 + 7, 0.62f, 1f);
                }
            }
            catch (Exception e) { Program.Log(e); }
            return accent;
        }

        // The whole wallpaper blurred down to a few kilobytes. Every glass surface is cut from this one copy.
        static readonly Bitmap[] tinies = new Bitmap[2]; static readonly string[] tinyFor = { "", "" }; static int turn;
        static readonly object gate = new object();
        static Bitmap Tiny(int blur)
        {
            string key = Stamp() + "|" + blur + Screen.PrimaryScreen.Bounds;
            for (int i = 0; i < 2; i++) if (tinyFor[i] == key) return tinies[i];
            int slot = turn = 1 - turn;
            tinyFor[slot] = key;
            if (tinies[slot] != null) { tinies[slot].Dispose(); tinies[slot] = null; }
            string f = FilePath();
            if (f == null) return null;
            Rectangle sc = Screen.PrimaryScreen.Bounds;         // assumes the default "Fill" fit
            using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (Image img = Image.FromStream(fs, false, false))
            {
                float k = Math.Max((float)sc.Width / img.Width, (float)sc.Height / img.Height);
                RectangleF src = new RectangleF((img.Width - sc.Width / k) / 2, (img.Height - sc.Height / k) / 2, sc.Width / k, sc.Height / k);
                Bitmap b = new Bitmap(Math.Max(4, sc.Width / blur), Math.Max(4, sc.Height / blur), PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(img, new RectangleF(0, 0, b.Width, b.Height), src, GraphicsUnit.Pixel);
                }
                tinies[slot] = b;
            }
            GC.Collect();
            return tinies[slot];
        }

        public const int Shrink = 4;                            // glass is smooth, so a quarter of the size looks the same
        public static Bitmap Frosted(Rectangle area, int blur)
        {
            lock (gate)
            try
            {
                Bitmap t = Tiny(Math.Max(2, blur));
                if (t == null) return null;
                Rectangle sc = Screen.PrimaryScreen.Bounds;
                float kx = (float)t.Width / sc.Width, ky = (float)t.Height / sc.Height;
                Bitmap o = new Bitmap(Math.Max(2, area.Width / Shrink + 1), Math.Max(2, area.Height / Shrink + 1), PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(o))
                using (ImageAttributes ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(t, new Rectangle(0, 0, o.Width, o.Height), (area.X - sc.X) * kx, (area.Y - sc.Y) * ky, o.Width * Shrink * kx, o.Height * Shrink * ky, GraphicsUnit.Pixel, ia);
                }
                return o;
            }
            catch (Exception e) { Program.Log(e); return null; }
        }

        // ------------------------------------------------ switching pictures
        static int lastChange = Environment.TickCount;
        public static void Timed()
        {
            if (Settings.WallMinutes > 0 && Environment.TickCount - lastChange > Settings.WallMinutes * 60000) Change(1);
        }

        public static string Change(int by)
        {
            lastChange = Environment.TickCount;
            try
            {
                if (!Directory.Exists(Settings.WallFolder)) return "Choose a wallpaper folder in Settings";
                List<string> l = new List<string>();
                foreach (string f in Directory.GetFiles(Settings.WallFolder))
                {
                    string x = Path.GetExtension(f).ToLowerInvariant();
                    if (x == ".jpg" || x == ".jpeg" || x == ".png" || x == ".bmp") l.Add(f);
                }
                if (l.Count == 0) return "No pictures in that folder";
                l.Sort(StringComparer.OrdinalIgnoreCase);
                StringBuilder now = new StringBuilder(520);
                Native.SystemParametersInfo(0x73, now.Capacity, now, 0);
                int i = l.FindIndex(delegate(string f) { return string.Equals(f, now.ToString(), StringComparison.OrdinalIgnoreCase); });
                string next = l[((i + by) % l.Count + l.Count) % l.Count];
                ThreadPool.QueueUserWorkItem(delegate { Native.SystemParametersInfo(20, 0, new StringBuilder(next), 3); stampAt = int.MinValue; });
                return Path.GetFileNameWithoutExtension(next);
            }
            catch (Exception e) { Program.Log(e); return "Could not change the wallpaper"; }
        }
    }

    // ---------------------------------------------------------------- Windows taskbar
    static class Taskbar
    {
        static void Each(int cmd)
        {
            IntPtr h = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            if (h != IntPtr.Zero) Native.ShowWindow(h, cmd);
            IntPtr s = IntPtr.Zero;
            while ((s = Native.FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) Native.ShowWindow(s, cmd);
        }

        static Native.APPBARDATA Data()
        {
            Native.APPBARDATA d = new Native.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA));
            d.hWnd = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            return d;
        }

        public static void Hide()
        {
            Native.APPBARDATA d = Data();
            if (Settings.TaskbarState < 0)
            {
                Settings.TaskbarState = (int)Native.SHAppBarMessage(4, ref d);
                Settings.Save();
            }
            d.lParam = new IntPtr(1);                          // auto-hide, so windows can use the space
            Native.SHAppBarMessage(10, ref d);
            Each(0);
        }

        static IntPtr bar; static int looked, peekEnd, paced; static bool peeking;

        // Windows brings its taskbar back after some events, so check often. Looking at one known window costs nothing.
        public static void KeepHidden()
        {
            int now = Environment.TickCount;
            if (now - paced < 120 && now >= paced) return;
            paced = now;
            if (peeking) { if (now - peekEnd < 0) return; peeking = false; Each(0); }
            if (bar == IntPtr.Zero || !Native.IsWindow(bar))
            {
                if (now - looked < 1000 && looked != 0) return;
                looked = now;
                IntPtr b = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
                if (b == IntPtr.Zero) return;
                bool again = bar != IntPtr.Zero;                // Explorer was restarted
                bar = b;
                if (again) { Hide(); return; }
            }
            if (Native.IsWindowVisible(bar)) Each(0);
            else if (now - looked > 1000) { looked = now; IntPtr s = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_SecondaryTrayWnd", null); if (s != IntPtr.Zero && Native.IsWindowVisible(s)) Each(0); }
        }

        // Shows it for a moment, for icons that only live there.
        public static void Peek()
        {
            peekEnd = Environment.TickCount + 10000; peeking = true;
            Each(5);
            IntPtr b = Native.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            if (b != IntPtr.Zero) Native.SetForegroundWindow(b);
        }

        public static void Show()
        {
            if (Settings.TaskbarState < 0) return;             // it was never hidden by us
            Native.APPBARDATA d = Data();
            d.lParam = new IntPtr(Settings.TaskbarState);
            Native.SHAppBarMessage(10, ref d);
            Each(5);
            Settings.TaskbarState = -1;
            Settings.Save();
        }
    }

    // ---------------------------------------------------------------- Windows shell helpers
    static class Shell
    {
        const string Apps = @"shell:AppsFolder\";

        public static List<string> ImportTaskbarPins()
        {
            List<string> r = new List<string>();
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            r.Add(Path.Combine(win, "explorer.exe"));
            try
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
                if (Directory.Exists(d))
                    foreach (string f in Directory.GetFiles(d, "*.lnk"))
                    {
                        string t = Resolve(f);
                        if (!r.Exists(delegate(string s) { return string.Equals(s, t, StringComparison.OrdinalIgnoreCase); }) && r.Count < 12
                            && Path.GetFileNameWithoutExtension(f) != "File Explorer") r.Add(t);
                    }
            }
            catch (Exception e) { Program.Log(e); }
            if (r.Count == 1)
            {
                r.Add(Path.Combine(win, "System32\\notepad.exe"));
                r.Add(Path.Combine(win, "System32\\cmd.exe"));
            }
            return r;
        }

        // Everything in the Start menu, Store apps included.
        [ThreadStatic] static object mine;
        public static string AppName(string id) { try { if (mine == null) mine = Call(Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), "NameSpace", "shell:AppsFolder"); object it = Call(mine, "ParseName", id); return it == null ? "" : Get(it, "Name") as string; } catch { return ""; } }
        public static List<AppEntry> InstalledApps()
        {
            SortedDictionary<string, AppEntry> found = new SortedDictionary<string, AppEntry>(StringComparer.CurrentCultureIgnoreCase);
            try
            {
                Type t = Type.GetTypeFromProgID("Shell.Application");
                object sh = Activator.CreateInstance(t);
                object folder = Call(sh, "NameSpace", "shell:AppsFolder");
                object items = Call(folder, "Items");
                int n = (int)Get(items, "Count");
                for (int i = 0; i < n; i++)
                {
                    object it = Call(items, "Item", i);
                    string name = Get(it, "Name") as string, id = Get(it, "Path") as string;
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(id)) continue;
                    if (id.StartsWith("http", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)) continue;
                    string exe = null, args = null;
                    try { exe = Call(it, "ExtendedProperty", "System.Link.TargetParsingPath") as string; args = Call(it, "ExtendedProperty", "System.Link.Arguments") as string; } catch { }
                    if (exe != null && !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && exe.IndexOf('.') > 0) continue;   // help files and web links
                    AppEntry e = new AppEntry();
                    e.Name = name;
                    e.Target = !string.IsNullOrEmpty(exe) && string.IsNullOrEmpty(args) && File.Exists(exe) ? exe : Apps + id;
                    found[name] = e;
                }
            }
            catch (Exception e) { Program.Log(e); }
            if (found.Count == 0)
                foreach (Environment.SpecialFolder f in new Environment.SpecialFolder[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs })
                    try
                    {
                        foreach (string l in Directory.GetFiles(Environment.GetFolderPath(f), "*.lnk", SearchOption.AllDirectories))
                        {
                            AppEntry e = new AppEntry();
                            e.Name = Path.GetFileNameWithoutExtension(l); e.Target = l;
                            found[e.Name] = e;
                        }
                    }
                    catch (Exception e) { Program.Log(e); }
            return new List<AppEntry>(found.Values);
        }
        static object Call(object o, string m, params object[] a) { return o.GetType().InvokeMember(m, BindingFlags.InvokeMethod, null, o, a); }
        static object Get(object o, string m) { return o.GetType().InvokeMember(m, BindingFlags.GetProperty, null, o, null); }

        // Turns a plain shortcut into the program it opens. Shortcuts with arguments are kept as they are.
        public static string Resolve(string f)
        {
            if (!f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return f;
            string args, t = LinkTarget(f, out args);
            return !string.IsNullOrEmpty(t) && string.IsNullOrEmpty(args) && (File.Exists(t) || Directory.Exists(t)) ? t : f;
        }

        static string LinkTarget(string f, out string args)
        {
            args = "";
            object sh = null, l = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                sh = Activator.CreateInstance(t);
                l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { f });
                args = l.GetType().InvokeMember("Arguments", BindingFlags.GetProperty, null, l, null) as string;
                return l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null) as string;
            }
            catch { return null; }
            finally
            {
                if (l != null && Marshal.IsComObject(l)) Marshal.ReleaseComObject(l);
                if (sh != null && Marshal.IsComObject(sh)) Marshal.ReleaseComObject(sh);
            }
        }

        public static string KeyOf(string target)
        {
            if (target.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                string a, t = LinkTarget(target, out a);
                Match site = Regex.Match(a ?? "", @"--app-id=([a-z]{16,})"); if (site.Success) return "_crx_" + site.Groups[1].Value;
                if (!string.IsNullOrEmpty(t)) return t.ToLowerInvariant();
            }
            return target.ToLowerInvariant();
        }

        public static bool Matches(string key, string target)
        {
            string t = target.ToLowerInvariant();
            if (key == t) return true;
            if (t.IndexOf("_crx_") > 0) return SameCode(Code(key), Code(t));        // a pinned site, however its code was written down
            // Discord-style apps start through Update.exe and run from a folder below it
            return key.EndsWith("\\update.exe") && t.StartsWith(key.Substring(0, key.Length - 10));
        }

        public static string NameOf(string target)
        {
            WebApp site = Web(target); if (site != null && site.Name != null) return site.Name;
            try
            {
                if (target.StartsWith(Apps, StringComparison.OrdinalIgnoreCase))
                {
                    Native.IShellItem si = Native.Item(target) as Native.IShellItem;
                    string n;
                    si.GetDisplayName(0, out n);
                    Marshal.ReleaseComObject(si);
                    return n;
                }
                if (target.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase)) return "File Explorer";
                if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    string d = FileVersionInfo.GetVersionInfo(target).FileDescription;
                    if (!string.IsNullOrEmpty(d) && d.Trim().Length > 0) return d.Trim();
                }
            }
            catch { }
            string b = Path.GetFileNameWithoutExtension(target.TrimEnd('\\'));
            return string.IsNullOrEmpty(b) ? target : b;
        }

        static bool Exists(string target) { object o = null; try { o = Native.Item(target); return o != null; } catch { return false; } finally { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); } }
        public static Bitmap GetIcon(string target, int size)
        {
            IntPtr hb = IntPtr.Zero;
            object o = null;
            try
            {
                o = Native.Item(target);
                Native.POINT sz = new Native.POINT(size, size);
                if (((Native.IShellItemImageFactory)o).GetImage(sz, 0x4, out hb) == 0 && hb != IntPtr.Zero)
                {
                    Bitmap b = FromAlphaBitmap(hb);
                    if (b != null) return b;
                }
            }
            catch { }
            finally
            {
                if (hb != IntPtr.Zero) Native.DeleteObject(hb);
                if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o);
            }
            try
            {
                WebApp site = Web(target);
                if (site != null && site.Icon != null) { string f = site.Icon.Trim('"'); int c = f.LastIndexOf(','); if (c > 2) f = f.Substring(0, c); if (f.EndsWith(".ico", StringComparison.OrdinalIgnoreCase) && File.Exists(f)) using (Icon ic = new Icon(f, size, size)) return ic.ToBitmap(); }
            }
            catch { }
            try
            {
                if (File.Exists(target)) using (Icon ic = Icon.ExtractAssociatedIcon(target)) return ic.ToBitmap();
            }
            catch { }
            return null;                                       // the dock draws a letter tile instead
        }

        static Bitmap FromAlphaBitmap(IntPtr hb)
        {
            Native.BITMAP bm = new Native.BITMAP();
            if (Native.GetObject(hb, Marshal.SizeOf(typeof(Native.BITMAP)), ref bm) == 0 || bm.bmBitsPixel != 32) return null;
            Bitmap r = new Bitmap(bm.bmWidth, bm.bmHeight, PixelFormat.Format32bppPArgb);
            BitmapData d = r.LockBits(new Rectangle(0, 0, r.Width, r.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Native.BITMAPINFOHEADER bi = new Native.BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bi.biWidth = r.Width; bi.biHeight = -r.Height; bi.biPlanes = 1; bi.biBitCount = 32;
            IntPtr dc = Native.GetDC(IntPtr.Zero);
            int n = Native.GetDIBits(dc, hb, 0, r.Height, d.Scan0, ref bi, 0);
            Native.ReleaseDC(IntPtr.Zero, dc);
            if (n != 0)
            {
                // Some icons come with full-strength colours at their soft edges. Those have to be toned down by their own transparency, or they turn green and jagged.
                byte[] q = new byte[d.Stride * r.Height]; Marshal.Copy(d.Scan0, q, 0, q.Length); bool raw = false;
                for (int i = 0; i < q.Length && !raw; i += 4) raw = q[i + 3] > 0 && (q[i] > q[i + 3] + 2 || q[i + 1] > q[i + 3] + 2 || q[i + 2] > q[i + 3] + 2);
                if (raw)
                {
                    for (int i = 0; i < q.Length; i += 4) { int a = q[i + 3]; if (a == 255) continue; q[i] = (byte)((q[i] * a + 127) / 255); q[i + 1] = (byte)((q[i + 1] * a + 127) / 255); q[i + 2] = (byte)((q[i + 2] * a + 127) / 255); }
                    Marshal.Copy(q, 0, d.Scan0, q.Length);
                }
            }
            r.UnlockBits(d);
            if (n == 0 || Blank(r)) { r.Dispose(); return null; }
            return r;
        }

        static bool Blank(Bitmap b)
        {
            for (int y = 0; y < b.Height; y += 3) for (int x = 0; x < b.Width; x += 3) if (b.GetPixel(x, y).A > 0) return false;
            return true;
        }

        // Starting a program can take a second, so it happens away from the dock.
        public static void OpenSoon(string target, string name = "this")
        {
            Thread t = new Thread(delegate()
            {
                if (!Open(target)) MessageBox.Show("Could not open " + name + ". It may have been moved or uninstalled.", "SKDock");
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
        }

        public static bool Open(string target)
        {
            try
            {
                ProcessStartInfo p; WebApp site = Web(target);
                if (site != null && site.Command != null && !Exists(target)) { Match c = Regex.Match(site.Command, "^\\s*(?:\"([^\"]+)\"|(\\S+))\\s*(.*)$"); p = new ProcessStartInfo(c.Groups[1].Value + c.Groups[2].Value, c.Groups[3].Value); }
                else if (target.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) p = new ProcessStartInfo("explorer.exe", "\"" + target + "\"");
                else p = new ProcessStartInfo(target);
                p.UseShellExecute = true;
                if (File.Exists(target)) p.WorkingDirectory = Path.GetDirectoryName(target);
                using (Process.Start(p)) { }
                return true;
            }
            catch (System.ComponentModel.Win32Exception e) { return e.NativeErrorCode == 1223; }   // the person said No to the admin prompt
            catch (Exception e) { Program.Log(e); return false; }
        }

        public static void Activate(IntPtr h)
        {
            if (Native.IsIconic(h)) Native.ShowWindowAsync(h, 9);
            Native.SetForegroundWindow(h);
        }

        public static string Title(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(256);
            Native.GetWindowText(h, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string ClassOf(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(128);
            Native.GetClassName(h, sb, sb.Capacity);
            return sb.ToString();
        }

        public static List<IntPtr> AppWindows()
        {
            List<IntPtr> r = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || Native.GetWindowTextLength(h) == 0) return true;
                int ex = Native.GetWindowLong(h, -20);
                bool appWin = (ex & 0x40000) != 0;
                if ((ex & 0x80) != 0 && !appWin) return true;
                if (Native.GetWindow(h, 4) != IntPtr.Zero && !appWin) return true;
                int cloaked = 0;
                try { Native.DwmGetWindowAttribute(h, 14, out cloaked, 4); } catch { }
                if (cloaked != 0) return true;
                string c = ClassOf(h);
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return true;
                r.Add(h);
                return true;
            }, IntPtr.Zero);
            return r;
        }

        // Program path, or an AppsFolder id for Store apps.
        // Sites installed as apps run inside the browser's program. Each of their windows carries its own id, which is how Windows tells them apart.
        static readonly string[] Browsers = { "\\chrome.exe", "\\msedge.exe", "\\brave.exe", "\\vivaldi.exe", "\\opera.exe", "\\chromium.exe" };
        public static bool IsBrowser(string p) { if (p != null) foreach (string b in Browsers) if (p.EndsWith(b, StringComparison.OrdinalIgnoreCase)) return true; return false; }
        class WebApp { public string Name, Icon, Command; }
        static readonly Dictionary<string, WebApp> web = new Dictionary<string, WebApp>(StringComparer.OrdinalIgnoreCase);
        static WebApp Web(string target) { WebApp w; lock (web) return target != null && web.TryGetValue(target, out w) ? w : null; }

        static string OwnApp(IntPtr h)
        {
            Native.IPropertyStore ps = null;
            try
            {
                Guid g = typeof(Native.IPropertyStore).GUID; if (Native.SHGetPropertyStoreForWindow(h, ref g, out ps) != 0 || ps == null) return null;
                string id = Prop(ps, 5); if (string.IsNullOrEmpty(id) || id.IndexOf("_crx_", StringComparison.OrdinalIgnoreCase) < 0 && id.IndexOf("_pwa_", StringComparison.OrdinalIgnoreCase) < 0 && id.IndexOf('!') < 0) return null;
                string t = Apps + id;
                if (Web(t) == null)
                {
                    WebApp w = new WebApp(); w.Name = Prop(ps, 4); w.Icon = Prop(ps, 3); w.Command = Prop(ps, 2);
                    if (w.Name != null && w.Name.StartsWith("@")) w.Name = null;
                    if (string.IsNullOrEmpty(w.Name)) w.Name = null; lock (web) web[t] = w;
                }
                return t;
            }
            catch (Exception e) { if (!webNoted) { webNoted = true; Program.Log(e); } return null; }
            finally { if (ps != null) Marshal.ReleaseComObject(ps); }
        }
        static bool webNoted;
        static string Prop(Native.IPropertyStore ps, uint id)
        {
            Native.PROPKEY k = new Native.PROPKEY(); k.set = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"); k.id = id; Native.PROPVARIANT v = new Native.PROPVARIANT();
            if (ps.GetValue(ref k, ref v) != 0) return null;
            try { return v.kind == 31 && v.data != IntPtr.Zero ? Marshal.PtrToStringUni(v.data) : null; } finally { Native.PropVariantClear(ref v); }
        }
        // The id holds the site's own code, sometimes with its middle cut out.
        static string Code(string s) { int i = s.IndexOf("_crx_", StringComparison.OrdinalIgnoreCase); return i < 0 ? "" : s.Substring(i + 5).Trim('_').ToLowerInvariant(); }
        static bool SameCode(string full, string cut) { return full.Length > 15 && cut.Length > 15 && (full == cut || full.StartsWith(cut.Substring(0, 8)) && full.EndsWith(cut.Substring(cut.Length - 8))); }

        public static string TargetOfWindow(IntPtr h)
        {
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            string p = Describe(pid);
            if (IsBrowser(p)) return OwnApp(h) ?? p;
            if (p != null && p.EndsWith("\\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
            {
                IntPtr core = Native.FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null);
                if (core == IntPtr.Zero) return null;
                Native.GetWindowThreadProcessId(core, out pid);
                p = Describe(pid);
            }
            return p;
        }

        public static string PathOf(uint pid)
        {
            IntPtr pr = Native.OpenProcess(0x1000, false, pid); if (pr == IntPtr.Zero) return null;
            try { StringBuilder sb = new StringBuilder(1024); int n = sb.Capacity; return Native.QueryFullProcessImageName(pr, 0, sb, ref n) ? sb.ToString() : null; } finally { Native.CloseHandle(pr); }
        }
        public static string PathOfWindow(IntPtr h) { uint pid; Native.GetWindowThreadProcessId(h, out pid); return PathOf(pid); }
        public static string TargetOfProcess(uint pid) { return Describe(pid); }
        static string Describe(uint pid)
        {
            IntPtr pr = Native.OpenProcess(0x1000, false, pid);
            if (pr == IntPtr.Zero) return null;
            try
            {
                StringBuilder sb = new StringBuilder(1024);
                int n = sb.Capacity;
                if (!Native.QueryFullProcessImageName(pr, 0, sb, ref n)) return null;
                string path = sb.ToString();
                if (path.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("\\SystemApps\\", StringComparison.OrdinalIgnoreCase) >= 0
                    || path.IndexOf("\\ImmersiveControlPanel\\", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    StringBuilder id = new StringBuilder(256);
                    int m = id.Capacity;
                    try { if (Native.GetApplicationUserModelId(pr, ref m, id) == 0) return Apps + id; } catch { }
                }
                return path;
            }
            finally { Native.CloseHandle(pr); }
        }

        static bool IsShell(IntPtr h)
        {
            if (h == IntPtr.Zero || h == Native.GetDesktopWindow()) return true;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            if (pid == (uint)Me) return true;
            string c = ClassOf(h);
            return c == "Progman" || c == "WorkerW" || c.StartsWith("Shell_") || c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow";
        }
        static readonly int Me = Process.GetCurrentProcess().Id;

        public static bool Covers(IntPtr h, Rectangle r)
        {
            if (IsShell(h) || !Native.IsWindowVisible(h) || Native.IsIconic(h)) return false;
            Native.RECT q;
            Native.GetWindowRect(h, out q);
            return Rectangle.FromLTRB(q.L, q.T, q.R, q.B).IntersectsWith(r);
        }

        // Games, videos and slideshows: a window covering the whole screen that is not just maximised.
        public static bool IsFullScreen(IntPtr h)
        {
            if (IsShell(h) || !Native.IsWindowVisible(h)) return false;
            Native.RECT q;
            Native.GetWindowRect(h, out q);
            Rectangle s = Screen.PrimaryScreen.Bounds;
            bool all = q.L <= s.Left && q.T <= s.Top && q.R >= s.Right && q.B >= s.Bottom;
            return all && !(Native.IsZoomed(h) && (Native.GetWindowLong(h, -16) & 0x00040000) != 0);
        }
    }

    // ---------------------------------------------------------------- Windows API
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biX, biY, biClrUsed, biClrImportant; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
        [StructLayout(LayoutKind.Sequential)] public struct MEMORYSTATUSEX { public uint dwLength, dwMemoryLoad; public ulong a, b, c, d, e, f, g; }
        [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int cbSize; public IntPtr hWnd; public int uCallbackMessage, uEdge; public RECT rc; public IntPtr lParam; }
        public delegate bool EnumProc(IntPtr h, IntPtr l);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern int GetDeviceCaps(IntPtr dc, int i);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern int SetStretchBltMode(IntPtr dc, int m);
        [DllImport("gdi32.dll")] public static extern bool StretchBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int fw, int fh, int op);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bi, uint usage, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("gdi32.dll")] public static extern int GetDIBits(IntPtr dc, IntPtr hb, int start, int lines, IntPtr bits, ref BITMAPINFOHEADER bi, uint usage);
        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] public static extern int GetObject(IntPtr o, int n, ref BITMAP b);
        [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pd, ref POINT size, IntPtr src, ref POINT ps, int key, ref BLENDFUNCTION b, int flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(uint a, int n, StringBuilder s, uint f);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
        [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr id);
        [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(IntPtr id);
        [DllImport("dwmapi.dll")] public static extern int DwmQueryThumbnailSourceSize(IntPtr id, out POINT size);
        [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(IntPtr id, ref THUMB p);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetFrame(IntPtr h, int a, out RECT r, int n);
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct THUMB { public int flags; public RECT dst, src; public byte opacity; public int visible, clientOnly; }

        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
        [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint a, bool i, uint pid);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, uint f, StringBuilder s, ref int n);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);

        public static void Tap(byte vk) { keybd_event(vk, 0, 1, UIntPtr.Zero); keybd_event(vk, 0, 3, UIntPtr.Zero); }
        public static void TapWith(byte mod, byte vk, byte mod2 = 0)
        {
            keybd_event(mod, 0, 1, UIntPtr.Zero);
            if (mod2 != 0) keybd_event(mod2, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, 0, UIntPtr.Zero); keybd_event(vk, 0, 2, UIntPtr.Zero);
            if (mod2 != 0) keybd_event(mod2, 0, 2, UIntPtr.Zero);
            keybd_event(mod, 0, 3, UIntPtr.Zero);
        }

        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterApplicationRestart(string args, int flags);
        [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
        [DllImport("powrprof.dll")] public static extern uint PowerSetActiveOverlayScheme(Guid g);
        [DllImport("powrprof.dll")] public static extern uint PowerGetEffectiveOverlayScheme(out Guid g);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetOwner64(IntPtr h, int i, IntPtr v);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] public static extern IntPtr SetOwner32(IntPtr h, int i, IntPtr v);
        [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public int size, time; }
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUT i);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateDC(string driver, string device, string port, IntPtr mode);
        [DllImport("gdi32.dll")] public static extern bool SetDeviceGammaRamp(IntPtr dc, ushort[] ramp);
        [DllImport("gdi32.dll")] public static extern bool GetDeviceGammaRamp(IntPtr dc, [Out] ushort[] ramp);
        [DllImport("wlanapi.dll")] public static extern int WlanOpenHandle(uint v, IntPtr r, out uint got, out IntPtr h);
        [DllImport("wlanapi.dll")] public static extern int WlanCloseHandle(IntPtr h, IntPtr r);
        [DllImport("wlanapi.dll")] public static extern int WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr list);
        [DllImport("wlanapi.dll")] public static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid id, uint flags, IntPtr r, out IntPtr list);
        [DllImport("wlanapi.dll")] public static extern int WlanScan(IntPtr h, ref Guid id, IntPtr ssid, IntPtr ie, IntPtr r);
        [DllImport("wlanapi.dll")] public static extern int WlanConnect(IntPtr h, ref Guid id, ref WLANJOIN p, IntPtr r);
        [DllImport("wlanapi.dll")] public static extern int WlanDisconnect(IntPtr h, ref Guid id, IntPtr r);
        [DllImport("wlanapi.dll")] public static extern void WlanFreeMemory(IntPtr p);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct WLANJOIN { public int mode; [MarshalAs(UnmanagedType.LPWStr)] public string profile; public IntPtr ssid, bssids; public int kind; public uint flags; }
        [StructLayout(LayoutKind.Sequential)] public struct BTSEARCH { public int size, paired, remembered, unknown, connected, inquire; public byte wait; public IntPtr radio; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct BTDEVICE { public int size; public long address; public uint kind; public int connected, remembered, paired; public long seen1, seen2, used1, used2; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string name; }
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)] public static extern IntPtr BluetoothFindFirstDevice(ref BTSEARCH q, ref BTDEVICE d);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)] public static extern bool BluetoothFindNextDevice(IntPtr f, ref BTDEVICE d);
        [DllImport("bthprops.cpl")] public static extern int BluetoothRemoveDevice(ref long address);
        [StructLayout(LayoutKind.Sequential)] public struct BTRADIO { public int size; }
        [DllImport("bthprops.cpl")] public static extern IntPtr BluetoothFindFirstRadio(ref BTRADIO q, out IntPtr radio);
        [DllImport("bthprops.cpl")] public static extern bool BluetoothFindNextRadio(IntPtr f, out IntPtr radio);
        [DllImport("bthprops.cpl")] public static extern bool BluetoothFindRadioClose(IntPtr f);
        [DllImport("kernel32.dll", EntryPoint = "DeviceIoControl", SetLastError = true)] public static extern bool BtControl(IntPtr h, uint code, ref long address, int size, IntPtr o, int os, out int got, IntPtr ov);
        [StructLayout(LayoutKind.Sequential)] public struct KSPROP { public Guid set; public int id, flags; }
        [ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IKsControl { [PreserveSig] int KsProperty(ref KSPROP p, int len, IntPtr data, int size, out int got); }
        [ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IDeviceTopology { [PreserveSig] int GetConnectorCount(out uint n); [PreserveSig] int GetConnector(uint i, out IConnector c); }
        [ComImport, Guid("9C2C4058-23F5-41DE-877A-DF3AF236A09E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IConnector { [PreserveSig] int Kind(out int t); [PreserveSig] int Flow(out int f); [PreserveSig] int ConnectTo(IntPtr c); [PreserveSig] int Disconnect(); [PreserveSig] int IsConnected(out int b); [PreserveSig] int GetConnectedTo(out IntPtr c); [PreserveSig] int GetConnectorIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string s); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string s); }
        [DllImport("bthprops.cpl")] public static extern bool BluetoothFindDeviceClose(IntPtr f);
        [StructLayout(LayoutKind.Sequential)] public struct PROPVARIANT { public ushort kind, a, b, c; public IntPtr data, more; }
        [DllImport("ole32.dll")] public static extern int PropVariantClear(ref PROPVARIANT v);
        [DllImport("shell32.dll")] public static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore ps);
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IPropertyStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PROPKEY k); [PreserveSig] int GetValue(ref PROPKEY k, ref PROPVARIANT v); [PreserveSig] int SetValue(ref PROPKEY k, ref PROPVARIANT v); [PreserveSig] int Commit(); }
        [StructLayout(LayoutKind.Sequential)] public struct PROPKEY { public Guid set; public uint id; }
        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_ID_List_SizeW", CharSet = CharSet.Unicode)] public static extern int CM_Get_Device_ID_List_Size(out int len, string filter, uint flags);
        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_ID_ListW", CharSet = CharSet.Unicode)] public static extern int CM_Get_Device_ID_List(string filter, [Out] char[] buf, int len, uint flags);
        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Locate_DevNodeW", CharSet = CharSet.Unicode)] public static extern int CM_Locate_DevNode(out uint node, string id, uint flags);
        [DllImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_PropertyW")] public static extern int CM_Get_DevNode_Property(uint node, ref PROPKEY k, out uint type, byte[] buf, ref uint size, uint flags);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IMMDeviceEnumerator { void EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection c); void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d); }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IMMDeviceCollection { void GetCount(out uint n); void Item(uint i, out IMMDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IMMDevice { void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void OpenPropertyStore(int mode, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore ps); }
        [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IAudioClient
        {
            void Initialize(int share, uint flags, long length, long period, IntPtr format, IntPtr session);
            void GetBufferSize(out uint n); void GetStreamLatency(out long t); void GetCurrentPadding(out uint n);
            void IsFormatSupported(int share, IntPtr format, out IntPtr closest); void GetMixFormat(out IntPtr format); void GetDevicePeriod(out long usual, out long least);
            void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr h); void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }
        [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IAudioCaptureClient
        {
            void GetBuffer(out IntPtr data, out uint frames, out uint flags, out long position, out long time);
            void ReleaseBuffer(uint frames); void GetNextPacketSize(out uint frames);
        }
        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IAudioMeterInformation { void GetPeakValue(out float v); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IAudioEndpointVolume
        {
            void RegisterControlChangeNotify(IntPtr p); void UnregisterControlChangeNotify(IntPtr p); void GetChannelCount(out int n);
            void SetMasterVolumeLevel(float db, ref Guid ctx); void SetMasterVolumeLevelScalar(float v, ref Guid ctx);
            void GetMasterVolumeLevel(out float db); void GetMasterVolumeLevelScalar(out float v);
            void SetChannelVolumeLevel(uint n, float db, ref Guid ctx); void SetChannelVolumeLevelScalar(uint n, float v, ref Guid ctx);
            void GetChannelVolumeLevel(uint n, out float db); void GetChannelVolumeLevelScalar(uint n, out float v);
            void SetMute(int on, ref Guid ctx); void GetMute(out int on);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes(uint mask, out uint attribs);
            void Compare(IShellItem psi, uint hint, out int order);
        }
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IShellItemImageFactory { [PreserveSig] int GetImage(POINT size, int flags, out IntPtr hbm); }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object o);
        public static object Item(string path)
        {
            Guid g = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");
            object o;
            SHCreateItemFromParsingName(path, IntPtr.Zero, ref g, out o);
            return o;
        }
    }
}
