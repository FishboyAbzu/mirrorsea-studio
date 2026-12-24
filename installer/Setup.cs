// Mirrorsea Studio Setup: installs, updates and removes Mirrorsea Studio for the person who is logged on. No administrator, nothing outside of the chosen folder but two shortcuts and the entry in Windows' list of apps.
// The app (the zip of the release) lies inside this program as "app.zip". "remove.exe", also inside, is the same program without it: it stays in the app's folder and is what Windows calls to remove the app.
// Switches: --silent (no window), --to <folder>, --no-desktop, --no-start-menu, --lang <code>, --remove <folder>, --own (with --remove: the player's own files, too).
// C# 5, so that the compiler every Windows has can build it: build.bat
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Program
{
    [STAThread]
    static int Main(string[] a)
    {
        Func<string, string> after = s => { int i = Array.IndexOf(a, s); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }; Func<string, bool> has = s => Array.IndexOf(a, s) >= 0;
        Texts.Now = Texts.Pick(after("--lang")); if (after("--name") != null) Job.Name = after("--name");
        string gone = after("--remove"); bool remover = !Job.HasApp;
        if (remover && gone == null)
        {   // started from the app's folder: a program cannot delete itself, so a copy in the temp folder does the work
            string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/'), temp = Path.Combine(Path.GetTempPath(), "Mirrorsea Studio Remove"), copy = Path.Combine(temp, "Remove.exe");
            try { Directory.CreateDirectory(temp); File.Copy(Assembly.GetExecutingAssembly().Location, copy, true); Process.Start(new ProcessStartInfo(copy, "--remove \"" + dir + "\"" + (has("--silent") ? " --silent" : "") + (has("--own") ? " --own" : "") + (Job.Name != Job.App ? " --name \"" + Job.Name + "\"" : "")) { WorkingDirectory = temp, UseShellExecute = false }); return 0; }
            catch (Exception) { gone = dir; }
        }
        if (has("--silent"))
        {
            string to = after("--to"); if (to != null) { to = Path.GetFullPath(to); to = Path.GetPathRoot(to) == to ? Job.Into(to) : to.TrimEnd('\\', '/'); }
            try { if (gone != null) Job.Remove(gone, has("--own"), (p, t) => { }); else Job.Install(to ?? Job.Folder(), !has("--no-desktop"), !has("--no-start-menu"), (p, t) => { }, () => false); return 0; }
            catch (Exception e) { Console.Error.WriteLine(e is Trouble ? e.Message : e.ToString()); return 1; }
        }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        using (var w = new Window(gone, after("--to"))) { if (after("--pages") != null) w.Draw(after("--pages")); else Application.Run(w); }
        return 0;
    }
}

/// something went wrong that has a sentence of its own in Texts.cs
class Trouble : Exception { public Trouble(string key, Exception why = null) : base(key, why) { } }

/// the work, without any window
static class Job
{
    public const string App = "Mirrorsea Studio", Exe = "MirrorseaStudio.exe", Remover = "Remove Mirrorsea Studio.exe", List = "setup-files.txt", Web = "https://github.com/FishboyAbzu/mirrorsea-studio";
    public static string Name = App;   // (another name = a test beside a real installation)
    static string Key { get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Name.Replace(" ", ""); } }
    // what the studio writes into its own folder (AppPaths.cs): the player's own things, and what it makes again by itself
    static readonly string[] Own = { "Screenshots", "Poses", "StudioPresets", "Builds", "Homeland designs", "import", "saved_players*.json*", "saved_poses*.json*", "last_pose*.json", "unsaved_*.json", "photos.txt" };
    static readonly string[] Parts = { "MirrorseaStudio_Data", "MonoBleedingEdge" };   // (nothing but the program)
    static readonly string[] Made = { "Cache", "GameTables", "ShaderCache", "hosted", ".setup-new", ".setup-old", "viewer_log*.txt", "player*.log", "game_path.txt", "dlss_*.txt", "nvngx_dlss.dll" };

    static Stream Inside(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    public static bool HasApp { get { using (var s = Inside("app.zip")) return s != null; } }
    public static byte[] Bytes(string name) { using (var s = Inside(name)) { if (s == null) return null; var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); } }

    static string version; static long size;
    static void Look() { if (version != null) return; version = ""; try { using (var z = new ZipArchive(Inside("app.zip"), ZipArchiveMode.Read)) foreach (var e in z.Entries) { size += e.Length; if (e.FullName == "version.json") using (var r = new StreamReader(e.Open())) version = VersionOf(r.ReadToEnd()); } } catch (Exception e) { throw new Trouble("damaged", e); } }
    /// of the app inside, for example 1.0.1945
    public static string Version { get { Look(); return version; } }
    /// what the app takes on the disk, with the copies of the game's shaders that it makes at the first start
    public static long Need { get { Look(); return size + 300L * 1024 * 1024; } }
    static string VersionOf(string json) { return Regex.Match(json, "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value; }
    /// of an installed app; "" when it is not there, "?" when it does not say
    public static string VersionIn(string dir)
    {
        if (!File.Exists(Path.Combine(dir, Exe))) return ""; string f = Path.Combine(dir, "version.json"), v = "";
        try { if (File.Exists(f)) v = VersionOf(File.ReadAllText(f)); } catch (Exception) { } return v == "" ? "?" : v;
    }

    /// where it is, or where it goes when it is not there yet
    public static string Folder()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Key)) if (k != null) { var d = k.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(d) && VersionIn(d) != "") return d.TrimEnd('\\'); } } catch (Exception) { }
        return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), Name);
    }
    /// a folder the player has chosen: the app always gets one of its own
    public static string Into(string chosen)
    {
        string d = Path.GetFullPath(chosen).TrimEnd('\\', '/'); if (VersionIn(d) != "" || string.Equals(Path.GetFileName(d), Name, StringComparison.OrdinalIgnoreCase)) return d;
        return Path.Combine(d.EndsWith(":") ? d + "\\" : d, Name);
    }
    public static long Free(string dir) { try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(dir))).AvailableFreeSpace; } catch (Exception) { return -1; } }

    /// the folder of the installed game, or null. The studio itself searches the same places (and asks when there is nothing)
    public static string Game()
    {
        var l = new List<string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Fixed && d.IsReady) foreach (var f in new[] { @"Program Files (x86)\Kingsglory\Aniimo", @"Program Files\Kingsglory\Aniimo", @"Kingsglory\Aniimo", @"Games\Kingsglory\Aniimo", @"Games\Aniimo", @"Game\Aniimo", @"Aniimo" }) l.Add(Path.Combine(d.RootDirectory.FullName, f));
            foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine }) foreach (var at in new[] { @"Software\Microsoft\Windows\CurrentVersion\Uninstall", @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
                using (var k = root.OpenSubKey(at)) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var e = k.OpenSubKey(n))
                {
                    if (e == null || (e.GetValue("DisplayName") as string ?? "").IndexOf("Aniimo", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    string w = e.GetValue("InstallLocation") as string, i = (e.GetValue("DisplayIcon") as string ?? "").Split(',')[0].Trim('"'); if (!string.IsNullOrEmpty(w)) l.Add(w.Trim('"')); if (i.Length > 3) l.Add(Path.GetDirectoryName(i));
                }
        }
        catch (Exception) { }
        foreach (var d in l) foreach (var s in new[] { "", "game" }) try { string p = s == "" ? d : Path.Combine(d, s); if (Directory.Exists(Path.Combine(p, "Aniimo_Data"))) return p; } catch (Exception) { }
        return null;
    }

    static bool Running(string dir)
    {
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe))) using (p) try { if (Path.GetFullPath(p.MainModule.FileName).StartsWith(Path.GetFullPath(dir) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return true; } catch (Exception) { }
        return false;
    }
    static void Try(Action a, int times = 1) { for (int i = 1; ; i++) try { a(); return; } catch (Exception) { if (i >= times) { if (times > 1) throw; return; } Thread.Sleep(200); } }   // (a virus scanner holds a new file for a moment)
    static void Wipe(string dir) { if (Directory.Exists(dir)) Try(() => Directory.Delete(dir, true)); }
    static void MoveFile(string from, string to) { Directory.CreateDirectory(Path.GetDirectoryName(to)); Try(() => File.Move(from, to), 15); }
    static string In(string dir, string rel) { string p = Path.GetFullPath(Path.Combine(dir, rel)); if (!p.StartsWith(Path.GetFullPath(dir) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new Trouble("damaged"); return p; }
    static string Local(string rel) { return rel.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar); }
    /// the files of the version that is there: the list of the last setup, or, when somebody unpacked the zip there, everything in the two folders that hold nothing but the program
    static List<string> Before(string dir)
    {
        var l = new List<string>(); string root = Path.GetFullPath(dir).TrimEnd('\\', '/'), f = Path.Combine(root, List);
        try
        {
            if (File.Exists(f)) foreach (var s in File.ReadAllLines(f)) { if (s.Trim() != "") l.Add(Local(s.Trim())); }
            else if (VersionIn(root) != "")
            {
                l.AddRange(new[] { Exe, Remover, "UnityPlayer.dll", "UnityCrashHandler64.exe", "NVUnityPlugin.dll", "README.txt", "THIRD-PARTY-NOTICES.txt", "version.json" });
                foreach (var d in Parts) if (Directory.Exists(Path.Combine(root, d))) foreach (var x in Directory.GetFiles(Path.Combine(root, d), "*", SearchOption.AllDirectories)) l.Add(x.Substring(root.Length + 1));
            }
        }
        catch (Exception) { }
        return l;
    }
    static void Empty(string dir) { if (!Directory.Exists(dir)) return; foreach (var d in Directory.GetDirectories(dir)) Empty(d); try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch (Exception) { } }

    /// say(0 .. 1, file), stop() = the player has cancelled. Either everything is new afterwards or nothing has changed
    public static void Install(string dir, bool desktop, bool menu, Action<double, string> say, Func<bool> stop)
    {
        string v = Version; if (v == "") throw new Trouble("damaged"); dir = Path.GetFullPath(dir); bool was = Directory.Exists(dir); if (Running(dir)) throw new Trouble("open");
        try { Directory.CreateDirectory(dir); string t = Path.Combine(dir, ".setup-test"); File.WriteAllText(t, ""); File.Delete(t); } catch (Exception e) { throw new Trouble("no_write", e); }
        long free = Free(dir); if (free >= 0 && free < Need) throw new Trouble("no_space");
        string fresh = Path.Combine(dir, ".setup-new"), old = Path.Combine(dir, ".setup-old"); Wipe(fresh); Wipe(old); var files = new List<string>();
        try
        {   // 1. everything is unpacked beside the old version
            using (var zip = new ZipArchive(Inside("app.zip"), ZipArchiveMode.Read))
            {
                long done = 0; var buf = new byte[1 << 18];
                foreach (var e in zip.Entries)
                {
                    if (e.FullName.EndsWith("/")) continue; if (stop()) throw new OperationCanceledException(); string rel = Local(e.FullName), to = In(fresh, rel); Directory.CreateDirectory(Path.GetDirectoryName(to)); long n = 0;
                    try { using (var i = e.Open()) using (var o = File.Create(to)) for (int k; (k = i.Read(buf, 0, buf.Length)) > 0; n += k, done += k) { o.Write(buf, 0, k); say(.9 * done / size, rel); } } catch (InvalidDataException x) { throw new Trouble("damaged", x); }
                    if (n != e.Length) throw new Trouble("damaged"); try { File.SetLastWriteTime(to, e.LastWriteTime.LocalDateTime); } catch (Exception) { } files.Add(rel);
                }
            }
            var r = Bytes("remove.exe"); if (r != null) { File.WriteAllBytes(In(fresh, Remover), r); files.Add(Remover); } if (stop()) throw new OperationCanceledException();
        }
        catch (Exception e) { Wipe(fresh); if (!was) Empty(dir); if (e is Trouble || e is OperationCanceledException) throw; throw new Trouble("failed", e); }
        if (Running(dir)) { Wipe(fresh); throw new Trouble("open"); }
        var moved = new List<string[]>();
        try
        {   // 2. the new files take the places of the old ones; if one cannot, all go back
            Action<string, string> move = (a, b) => { MoveFile(a, b); moved.Add(new[] { a, b }); }; int n = 0;
            foreach (var rel in Before(dir)) if (!files.Contains(rel, StringComparer.OrdinalIgnoreCase) && File.Exists(In(dir, rel))) move(In(dir, rel), In(old, rel));
            foreach (var rel in files) { if (File.Exists(In(dir, rel))) move(In(dir, rel), In(old, rel)); move(In(fresh, rel), In(dir, rel)); say(.9 + .1 * ++n / files.Count, rel); }
            File.WriteAllLines(Path.Combine(dir, List), files.ToArray());
        }
        catch (Exception e) { moved.Reverse(); foreach (var m in moved) Try(() => MoveFile(m[1], m[0])); Wipe(fresh); Wipe(old); if (!was) Empty(dir); throw new Trouble("failed", e); }
        Wipe(fresh); Wipe(old); foreach (var d in Parts) Empty(Path.Combine(dir, d));
        // 3. shortcuts and Windows' list of apps. None of this is needed to run it, so nothing here can fail the installation
        string exe = Path.Combine(dir, Exe); foreach (var s in new[] { new { on = desktop, f = Desk }, new { on = menu, f = Menu } }) { var t = s; Try(() => { if (t.on) Shortcut.Make(t.f, exe, dir); }); }
        Try(() =>
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                string rm = Path.Combine(dir, Remover); k.SetValue("DisplayName", Name); k.SetValue("DisplayVersion", v); k.SetValue("Publisher", "Abzu"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", dir); k.SetValue("URLInfoAbout", Web); k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                k.SetValue("UninstallString", "\"" + rm + "\""); k.SetValue("QuietUninstallString", "\"" + rm + "\" --silent"); k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        });
        say(1, "");
    }
    static string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"); } }

    static bool Delete(string dir, string what)
    {   // a name, with * for a group of files; true = something of it was there
        bool any = false; string d = Path.Combine(dir, what.Replace("*", "_")); if (what.IndexOf('*') < 0 && Directory.Exists(d)) { any = true; Try(() => Directory.Delete(d, true), 5); }
        if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, what)) { any = true; string g = f; Try(() => File.Delete(g), 5); } return any;
    }
    /// takes away what the setup brought and what the studio makes again by itself; own = also the player's characters, poses, designs, photos and settings. True = something of the player is still there
    public static bool Remove(string dir, bool own, Action<double, string> say)
    {
        dir = Path.GetFullPath(dir).TrimEnd('\\', '/'); if (VersionIn(dir) == "" && Before(dir).Count == 0) throw new Trouble("no_write"); if (Running(dir)) throw new Trouble("open");
        var l = Before(dir); if (l.Count == 0) l.AddRange(new[] { Exe, Remover, "version.json" }); int n = 0;
        try
        {
            foreach (var rel in l) { string f = In(dir, rel); if (File.Exists(f)) Try(() => File.Delete(f), 15); say(.8 * ++n / l.Count, rel); }
            string low = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\Abzu"), App);   // (where the studio goes on when its own folder cannot be written; Unity's log is always there)
            foreach (var d in new[] { dir, low }) if (Name == App || d == dir) { foreach (var w in Made) Delete(d, w); if (own) foreach (var w in Own) Delete(d, w); }
            if (File.Exists(Path.Combine(dir, List))) File.Delete(Path.Combine(dir, List));
        }
        catch (Trouble) { throw; } catch (Exception e) { throw new Trouble("failed", e); }
        foreach (var f in new[] { Desk, Menu }) { string g = f; Try(() => { if (File.Exists(g) && Shortcut.Goes(g, dir)) File.Delete(g); }); }
        Try(() => { using (var k = Registry.CurrentUser.OpenSubKey(Key)) if (k != null && !string.Equals((k.GetValue("InstallLocation") as string ?? dir).TrimEnd('\\'), dir, StringComparison.OrdinalIgnoreCase)) return; Registry.CurrentUser.DeleteSubKeyTree(Key, false); });   // (the entry of another copy stays)
        if (own && Name == App) Try(() => Registry.CurrentUser.DeleteSubKeyTree(@"Software\Abzu\" + App, false));
        Empty(dir); say(1, ""); return Directory.Exists(dir);
    }
}

/// a .lnk file, by Windows' own way (names in any script)
static class Shortcut
{
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr data, uint flags); void GetIDList(out IntPtr l); void SetIDList(IntPtr l);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int max); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int max); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int max); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int max, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r); void Resolve(IntPtr h, uint flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }
    public static void Make(string lnk, string exe, string dir) { var l = (IShellLinkW)new ShellLink(); l.SetPath(exe); l.SetWorkingDirectory(dir); l.SetIconLocation(exe, 0); l.SetDescription("3D photo studio, character creator and Aniilog for Aniimo"); ((IPersistFile)l).Save(lnk, true); }
    public static bool Goes(string lnk, string dir) { var l = (IShellLinkW)new ShellLink(); ((IPersistFile)l).Load(lnk, 0); var s = new StringBuilder(1024); l.GetPath(s, s.Capacity, IntPtr.Zero, 0); return s.ToString().StartsWith(dir, StringComparison.OrdinalIgnoreCase); }
}

/// what every control here knows: the size of the screen's dots, the colours of the studio, round corners
static class Look
{
    public static float K = 1; public static int S(float v) { return (int)Math.Round(v * K); }
    public static readonly Color Paper = Color.FromArgb(234, 238, 247), Card = Color.White, Ink = Color.FromArgb(58, 59, 78), Soft = Color.FromArgb(118, 121, 145), Dark = Color.FromArgb(66, 68, 92), Sea = Color.FromArgb(92, 184, 214), Bad = Color.FromArgb(190, 62, 84), Good = Color.FromArgb(62, 170, 132), Line = Color.FromArgb(226, 230, 241);
    public static GraphicsPath Round(RectangleF r, float d) { d = Math.Max(1, Math.Min(d, Math.Min(r.Width, r.Height))); var p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
    public static void Fill(Graphics g, RectangleF r, float d, Color c) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; using (var p = Round(r, d)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    public static Font Font(float size, bool bold = false) { return new Font(Texts.Font, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point); }
    /// for paths: the Japanese and Korean fonts draw a backslash as a yen or won sign
    public static Font Plain(float size) { return new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Point); }
    public const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
}

abstract class Knob : Control
{
    protected bool over, down;
    protected Knob() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true); Cursor = Cursors.Hand; TabStop = true; BackColor = Look.Paper; }
    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Focus(); Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { e.Handled = true; OnClick(EventArgs.Empty); } base.OnKeyDown(e); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Enter || base.IsInputKey(k); }
}

class Pill : Knob
{
    public bool Main; public float Size9 = 10; public bool Arrow;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor); var r = new RectangleF(1, 1, Width - 2, Height - 2);
        if (Main && Enabled) Look.Fill(g, new RectangleF(1, 1 + Look.S(2), Width - 2, Height - 2 - Look.S(2)), Height, Look.Sea);   // the light edge of the studio's big buttons
        if (Main && Enabled) r.Height -= Look.S(2); Look.Fill(g, r, r.Height, Main ? (down ? Color.FromArgb(48, 50, 70) : over ? Color.FromArgb(82, 85, 114) : Look.Dark) : down ? Color.FromArgb(205, 212, 229) : over ? Color.FromArgb(242, 245, 251) : Color.FromArgb(222, 228, 241));
        if (Focused && ShowFocusCues) using (var p = Look.Round(new RectangleF(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), r.Height)) using (var n = new Pen(Main ? Color.White : Look.Dark, 1.5f)) g.DrawPath(n, p);
        var t = new Rectangle((int)r.X, (int)r.Y, (int)r.Width - (Arrow ? Look.S(12) : 0), (int)r.Height); using (var f = Fit(Text, t.Width - Look.S(Arrow ? 16 : 20), Size9, Main)) TextRenderer.DrawText(g, Text, f, t, Main ? Color.White : Look.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        if (Arrow) { float x = r.Right - Look.S(16), y = r.Y + r.Height / 2, k = Look.S(3); using (var n = new Pen(Look.Soft, Math.Max(1.4f, Look.K * 1.4f))) g.DrawLines(n, new[] { new PointF(x - k, y - k / 2), new PointF(x, y + k / 2), new PointF(x + k, y - k / 2) }); }
    }
    public static Font Fit(string s, int width, float size, bool bold) { for (; ; size -= .5f) { var f = Look.Font(size, bold); if (size <= 7 || TextRenderer.MeasureText(s, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width <= width) return f; f.Dispose(); } }
}

class Tick : Knob
{
    public bool On = true;
    protected override void OnClick(EventArgs e) { On = !On; Invalidate(); base.OnClick(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor); int b = Look.S(18); var r = new RectangleF(1, 1, b, b); Look.Fill(g, r, Look.S(8), On ? Look.Dark : over ? Color.FromArgb(208, 214, 230) : Color.FromArgb(196, 203, 221)); if (!On) Look.Fill(g, new RectangleF(r.X + Look.K * 1.5f, r.Y + Look.K * 1.5f, b - Look.K * 3, b - Look.K * 3), Look.S(6), Color.White);
        if (On) using (var p = new Pen(Color.White, Look.K * 2) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(p, new[] { new PointF(r.X + b * .26f, r.Y + b * .52f), new PointF(r.X + b * .44f, r.Y + b * .69f), new PointF(r.X + b * .75f, r.Y + b * .33f) });
        using (var f = Look.Font(9.75f)) TextRenderer.DrawText(g, Text, f, new Rectangle(b + Look.S(10), 0, Width - b - Look.S(10), Height), Look.Ink, Look.Wrap);
        if (Focused && ShowFocusCues) using (var n = new Pen(Look.Sea, 1.5f)) g.DrawRectangle(n, 0, 0, b + 2, b + 2);
    }
    public int Tall(int width) { using (var f = Look.Font(9.75f)) return Math.Max(Look.S(20), TextRenderer.MeasureText(Text, f, new Size(width - Look.S(28), 9999), Look.Wrap).Height + 2); }
}

class Window : Form
{
    enum Page { Start, Busy, Done, Problem, Removed }
    const int W = 860, H = 540, X = 336, Wide = 488, Side = 300;
    readonly Pill main = new Pill { Main = true, Size9 = 11 }, second = new Pill { Size9 = 10.5f }, change = new Pill { Size9 = 9 }, lang = new Pill { Size9 = 9, Arrow = true }, open = new Pill { Size9 = 9 }; readonly Tick desk = new Tick(), menu = new Tick(), own = new Tick { On = false };
    readonly string gone; string dir, have, game, trouble, detail, file = ""; readonly Image side, logo; Page page; double part; bool asked, busyRemove, kept; Thread work; int card, cardTall; bool started;

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int v, int size);
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ClassStyle |= 0x20000; c.Style |= 0x20000 | 0x80000; return c; } }   // a shadow; minimize from the taskbar
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); try { int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch (Exception) { } }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m); if (m.Msg != 0x84 || (int)m.Result != 1) return; var p = PointToClient(new Point((short)((long)m.LParam & 0xffff), (short)(((long)m.LParam >> 16) & 0xffff)));   // the window is moved by its picture and its upper edge
        if ((p.X < Look.S(Side) || p.Y < Look.S(48)) && Corner(p) < 0) m.Result = (IntPtr)2;
    }

    public Window(string remove, string to)
    {
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) Look.K = Math.Max(1, g.DpiX / 96f); gone = remove; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Text = Job.App + " Setup"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(Look.S(W), Look.S(H)); BackColor = Look.Paper; KeyPreview = true; MaximizeBox = false;
        side = Image.FromStream(new MemoryStream(Job.Bytes("side.jpg"))); logo = Image.FromStream(new MemoryStream(Job.Bytes("logo.png"))); try { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch (Exception) { }
        dir = gone ?? (to != null ? Job.Into(to) : Job.Folder()); have = Job.VersionIn(dir); if (gone == null) game = Job.Game();
        foreach (var c in new Control[] { main, second, change, open, desk, menu, own, lang }) Controls.Add(c); change.BackColor = open.BackColor = Look.Card;
        main.Click += (s, e) => Main1(); second.Click += (s, e) => { if (page == Page.Busy) { asked = true; second.Enabled = false; } else Close(); }; change.Click += (s, e) => Choose(); open.Click += (s, e) => { try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch (Exception) { } };
        lang.Click += (s, e) => { var m = new ContextMenuStrip { ShowImageMargin = false, Font = new Font("Segoe UI", 9.5f) }; for (int i = 0; i < Texts.Names.Length; i++) { int n = i; m.Items.Add(Texts.Names[i], null, (a, b) => { Texts.Now = n; Show(page); }); } m.Show(lang, new Point(0, lang.Height + Look.S(4))); };
        Show(Page.Start); ActiveControl = main;
    }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape && page != Page.Busy) Close(); base.OnKeyDown(e); }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (page == Page.Busy && work != null && work.IsAlive) { asked = true; e.Cancel = !busyRemove || e.CloseReason == CloseReason.UserClosing; } base.OnFormClosing(e); }

    static string T(string k, params object[] a) { return Texts.Get(k, a); }
    void Choose() { using (var d = new FolderBrowserDialog { Description = T("folder"), SelectedPath = Directory.Exists(dir) ? dir : Path.GetDirectoryName(dir), ShowNewFolderButton = true }) if (d.ShowDialog(this) == DialogResult.OK) { try { dir = Job.Into(d.SelectedPath); have = Job.VersionIn(dir); } catch (Exception) { } Show(Page.Start); } }
    void Main1()
    {
        if (page == Page.Done) { if (started) return; started = true; try { Process.Start(new ProcessStartInfo(Path.Combine(dir, Job.Exe)) { WorkingDirectory = dir, UseShellExecute = true }); } catch (Exception) { } Close(); return; }
        if (page == Page.Problem) { Show(Page.Start); return; } if (page != Page.Start) return;
        busyRemove = gone != null; asked = false; part = 0; file = ""; bool a = desk.On, b = menu.On, c = own.On; Show(Page.Busy); int last = 0;
        Action<double, string> say = (p, f) => { int now = Environment.TickCount; if (p < 1 && now - last < 40) return; last = now; try { BeginInvoke((Action)(() => { part = p; file = f; Invalidate(); })); } catch (Exception) { } };
        work = new Thread(() =>
        {
            Exception bad = null; try { if (busyRemove) kept = Job.Remove(dir, c, say); else Job.Install(dir, a, b, say, () => asked); } catch (Exception e) { bad = e; }
            try { BeginInvoke((Action)(() => { work = null; if (bad is OperationCanceledException) { Show(Page.Start); return; } if (bad == null) { Show(busyRemove ? Page.Removed : Page.Done); return; } trouble = bad is Trouble ? bad.Message : "failed"; var why = bad is Trouble ? bad.InnerException : bad; detail = why == null ? "" : why.Message; Show(Page.Problem); })); } catch (Exception) { }
        }) { IsBackground = false }; work.Start();
    }

    // ---- the pages. Every text is measured first, so that all languages have the room they need
    int Tall(string s, float size, bool bold, int width) { using (var f = Look.Font(size, bold)) return TextRenderer.MeasureText(s, f, new Size(Look.S(width), 9999), Look.Wrap).Height; }
    void Put(Control c, float x, float y, float w, float h) { c.SetBounds(Look.S(x), (int)Math.Round(y), Look.S(w), (int)Math.Round(h)); c.Visible = true; }
    string Title() { return page == Page.Problem ? T("failed_title") : page == Page.Done ? T("done_title") : page == Page.Removed ? T("rm_done") : gone != null ? T(page == Page.Busy ? "busy_remove" : "rm_title") : page == Page.Busy ? T("busy_install") : have != "" ? T("update_title") : T("install_title"); }
    string Below()
    {
        if (page == Page.Problem) return trouble == "failed" ? T("failed") : T(trouble); if (page == Page.Done) return T("done_text", Job.Version); if (page == Page.Removed) return kept ? T("rm_kept") : ""; if (page == Page.Busy) return "";
        return gone != null ? T("rm_text") : have != "" ? (have == Job.Version || have == "?" ? "" : T("have", have, Job.Version) + "\n") + T("keeps") : T("about");
    }
    void Show(Page p)
    {
        page = p; SuspendLayout(); foreach (Control c in Controls) if (c != lang) c.Visible = false; lang.Text = Texts.Names[Texts.Now]; Put(lang, X + Wide - 118 - 78, Look.S(14), 118, Look.S(26)); second.Enabled = true;
        float y = Look.S(70); y += Tall(Title(), 21, true, Wide) + Look.S(8); string b = Below(); if (b != "") y += Tall(b, 10.25f, false, Wide) + Look.S(16); else y += Look.S(8); card = (int)y; cardTall = 0;
        if (p == Page.Start && gone == null)
        {
            change.Text = T("change"); Put(change, X + Wide - 16 - 92, y + Look.S(19), 92, Look.S(30)); int g = Math.Max(Look.S(22), Tall(T(game != null ? "game_yes" : "game_no"), 9.75f, false, Wide - 32 - 22)); cardTall = Look.S(78) + g + Look.S(24); y += cardTall + Look.S(18);
            foreach (var t in new[] { desk, menu }) { t.Text = T(t == desk ? "desktop" : "startmenu"); int h = t.Tall(Look.S(Wide)); Put(t, X, y, Wide, h); y += h + Look.S(9); }
        }
        if (p == Page.Start && gone != null) { own.Text = T("rm_own"); Put(own, X, y + Look.S(6), Wide, own.Tall(Look.S(Wide))); }
        if (p == Page.Done || p == Page.Removed && kept) { cardTall = Look.S(56); open.Text = T("openfolder"); using (var f = Look.Font(9)) { int w = Math.Min(200, (int)(TextRenderer.MeasureText(open.Text, f).Width / Look.K) + 34); Put(open, X + Wide - 16 - w, y + Look.S(13), w, Look.S(30)); } }
        string m = p == Page.Start ? (gone != null ? T("remove") : have == "" ? T("install") : have == Job.Version ? T("again") : T("update")) : p == Page.Done ? T("start") : p == Page.Problem ? T("retry") : "", s = p == Page.Start || p == Page.Busy || p == Page.Problem ? T("cancel") : T("close");
        float at = Look.S(H - 100); if (m != "") { main.Text = m; Put(main, X + Wide - 176, at, 176, Look.S(46)); } if (p != Page.Busy || !busyRemove) { second.Text = s; Put(second, m != "" ? X + Wide - 176 - 12 - 140 : X + Wide - 140, at, 140, Look.S(46)); }
        ResumeLayout(); if (main.Visible) main.Focus(); Invalidate(true);
    }

    static readonly RectangleF[] Corners = { new RectangleF(X + Wide - 66, 13, 28, 28), new RectangleF(X + Wide - 28, 13, 28, 28) }; int hot = -1;   // minimize, close
    int Corner(Point p) { for (int i = 0; i < 2; i++) { var r = Corners[i]; if (new RectangleF(r.X * Look.K, r.Y * Look.K, r.Width * Look.K, r.Height * Look.K).Contains(p)) return i; } return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = Corner(e.Location); if (h != hot) { hot = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseUp(MouseEventArgs e) { int h = Corner(e.Location); if (h == 0) WindowState = FormWindowState.Minimized; else if (h == 1) { if (page == Page.Busy) asked = true; else Close(); } base.OnMouseUp(e); }

    void Words(Graphics g, string s, float size, bool bold, Color c, int x, int y, int width, TextFormatFlags f = Look.Wrap) { using (var n = Look.Font(size, bold)) TextRenderer.DrawText(g, s, n, new Rectangle(Look.S(x), y, Look.S(width), Look.S(400)), c, f); }
    const TextFormatFlags One = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Look.Paper); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; int sw = Look.S(Side), hh = ClientSize.Height;
        float k = Math.Max((float)sw / side.Width, (float)hh / side.Height); g.SetClip(new Rectangle(0, 0, sw, hh)); g.DrawImage(side, (sw - side.Width * k) / 2, (hh - side.Height * k) / 2, side.Width * k, side.Height * k);
        using (var b = new LinearGradientBrush(new Rectangle(0, hh - Look.S(190), sw, Look.S(190) + 1), Color.FromArgb(0, 24, 28, 58), Color.FromArgb(225, 24, 28, 58), 90f)) g.FillRectangle(b, 0, hh - Look.S(189), sw, Look.S(190));
        g.DrawImage(logo, Look.S(24), hh - Look.S(84), Look.S(56), Look.S(56)); TextRenderer.DrawText(g, "Mirrorsea Studio", new Font("Segoe UI", 15, FontStyle.Bold), new Point(Look.S(90), hh - Look.S(82)), Color.White, One); TextRenderer.DrawText(g, (gone == null ? Job.Version + "  ·  " : "") + "by Abzu", new Font("Segoe UI", 9.5f), new Point(Look.S(91), hh - Look.S(52)), Color.FromArgb(205, 214, 240), One); g.ResetClip();
        g.SmoothingMode = SmoothingMode.AntiAlias; for (int i = 0; i < 2; i++) { var r = Corners[i]; float s = Look.K, cx = (r.X + 14) * s, cy = (r.Y + 14) * s, d = 5 * s; if (hot == i) Look.Fill(g, new RectangleF(r.X * s, r.Y * s, 28 * s, 28 * s), 28 * s, i == 1 ? Color.FromArgb(226, 98, 116) : Color.FromArgb(214, 220, 235)); using (var n = new Pen(hot == i && i == 1 ? Color.White : Look.Ink, 1.5f * s)) if (i == 0) g.DrawLine(n, cx - d, cy, cx + d, cy); else { g.DrawLine(n, cx - d, cy - d, cx + d, cy + d); g.DrawLine(n, cx - d, cy + d, cx + d, cy - d); } }
        int y = Look.S(70); Words(g, Title(), 21, true, Look.Ink, X, y, Wide); y += Tall(Title(), 21, true, Wide) + Look.S(8); if (Below() != "") Words(g, Below(), 10.25f, false, page == Page.Problem ? Look.Ink : Look.Soft, X, y, Wide);
        if (cardTall > 0) Look.Fill(g, new RectangleF(Look.S(X), card, Look.S(Wide), cardTall), Look.S(20), Look.Card);
        if (page == Page.Start && gone == null)
        {
            long free = Job.Free(dir); bool full = free >= 0 && free < Job.Need; Words(g, T("folder"), 9, false, Look.Soft, X + 16, card + Look.S(12), 200, One); using (var f = Look.Plain(10.25f)) TextRenderer.DrawText(g, dir, f, new Rectangle(Look.S(X + 16), card + Look.S(29), Look.S(Wide - 32 - 104), Look.S(22)), Look.Ink, One | TextFormatFlags.PathEllipsis);
            Words(g, full ? T("no_space") : T("space", (Job.Need / 1048576 + 9) / 10 * 10, free < 0 ? "?" : (free / 1073741824).ToString(CultureInfo.InvariantCulture)), 9, false, full ? Look.Bad : Look.Soft, X + 16, card + Look.S(51), Wide - 32, One); using (var n = new Pen(Look.Line, Math.Max(1, Look.K))) g.DrawLine(n, Look.S(X + 16), card + Look.S(78), Look.S(X + Wide - 16), card + Look.S(78));
            Look.Fill(g, new RectangleF(Look.S(X + 17), card + Look.S(78 + 17), Look.S(9), Look.S(9)), Look.S(9), game != null ? Look.Good : Color.FromArgb(232, 168, 60)); Words(g, T(game != null ? "game_yes" : "game_no"), 9.75f, false, Look.Ink, X + 38, card + Look.S(78 + 12), Wide - 32 - 22);
        }
        if (page == Page.Busy)
        {
            int by = card + Look.S(24); var r = new RectangleF(Look.S(X), by, Look.S(Wide), Look.S(12)); Look.Fill(g, r, r.Height, Color.FromArgb(211, 218, 234)); if (part > 0) { var q = r; q.Width = Math.Max(r.Height, (float)(r.Width * Math.Min(1, part))); using (var p = Look.Round(q, q.Height)) using (var b = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y, r.Width + 2, r.Height), Color.FromArgb(120, 132, 226), Look.Sea, 0f)) g.FillPath(b, p); }
            Words(g, (int)(part * 100) + " %", 10.25f, true, Look.Ink, X, by + Look.S(24), 80, One); using (var f = Look.Plain(9)) TextRenderer.DrawText(g, file, f, new Rectangle(Look.S(X + 64), by + Look.S(26), Look.S(Wide - 64), Look.S(20)), Look.Soft, One | TextFormatFlags.PathEllipsis | TextFormatFlags.Right);
        }
        if (open.Visible) using (var f = Look.Plain(9.75f)) TextRenderer.DrawText(g, dir, f, new Rectangle(Look.S(X + 16), card, open.Left - Look.S(X + 28), cardTall), Look.Ink, One | TextFormatFlags.PathEllipsis | TextFormatFlags.VerticalCenter);
        if (page == Page.Problem && !string.IsNullOrEmpty(detail)) Words(g, detail, 9, false, Look.Soft, X, card, Wide);
        if (gone == null) { int t = Tall(T("fan"), 8.25f, false, Wide); Words(g, T("fan"), 8.25f, false, Look.Soft, X, hh - Look.S(12) - t, Wide); }
    }

    /// --pages <folder>: a picture of every page in every language, to look at before a release
    public void Draw(string to)
    {
        Directory.CreateDirectory(to); ShowInTaskbar = false; Opacity = 0; Show(); string h0 = have, g0 = game;
        for (int l = 0; l < Texts.Codes.Length; l++)
        {
            Texts.Now = l; int n = 0; Action<Page> one = p => { Show(p); Application.DoEvents(); using (var b = new Bitmap(ClientSize.Width, ClientSize.Height)) { DrawToBitmap(b, new Rectangle(Point.Empty, ClientSize)); using (var g = Graphics.FromImage(b)) foreach (Control c in Controls) if (c.Visible) using (var k = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(k, new Rectangle(Point.Empty, c.Size)); g.DrawImageUnscaled(k, c.Location); } b.Save(Path.Combine(to, Texts.Codes[l] + "_" + n++ + "_" + p + ".png"), ImageFormat.Png); } };
            if (gone != null) { kept = true; one(Page.Start); one(Page.Removed); continue; }
            have = ""; game = "x"; one(Page.Start); game = null; have = "1.0.1000"; one(Page.Start); game = g0; have = h0; part = .62; file = @"MirrorseaStudio_Data\StreamingAssets\moves.json"; one(Page.Busy); one(Page.Done); foreach (var t in new[] { "open", "no_write", "damaged", "failed" }) { trouble = t; detail = t == "failed" ? "Access to the path 'C:\\Example\\UnityPlayer.dll' is denied." : ""; one(Page.Problem); }
        }
    }
}
