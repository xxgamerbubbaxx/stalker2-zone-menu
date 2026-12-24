using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Zone Menu for S.T.A.L.K.E.R. 2")]
[assembly: AssemblyVersion("2.0.0.0")]

// Menu contents and navigation ---------------------------------------------

public class Entry
{
    public string Label, Command;
    public List<Entry> Page;                       // set for submenus
    public List<KeyValuePair<string, string>> Values = new List<KeyValuePair<string, string>>(); // shown, sent
    public int Index;
    public bool Confirm;

    public string Build() { return Values.Count == 0 ? Command : Command.Replace("{}", Values[Index].Value); }

    public override string ToString()
    {
        if (Page != null) return Label + "  >";
        return Values.Count > 1 ? Label + "   < " + Values[Index].Key + " >" : Label;
    }
}

public class CheatMenu
{
    class Level { public string Title; public List<Entry> Page; public int Cursor; }
    readonly Stack<Level> stack = new Stack<Level>();
    Entry armed;
    public string Status = "";

    public CheatMenu(List<Entry> root) { stack.Push(new Level { Title = "ZONE MENU", Page = root }); }

    // See commands.txt for the format.
    public static List<Entry> Parse(string text)
    {
        var root = new List<Entry>();
        List<Entry> page = null;
        int number = 0;
        foreach (string raw in text.Replace("\r", "").Split('\n'))
        {
            number++;
            string line = raw.Trim();
            if (line == "" || line[0] == '#') continue;
            if (line[0] == '[' && line.EndsWith("]"))
            {
                page = root;
                foreach (string part in line.Substring(1, line.Length - 2).Split('/').Select(p => p.Trim()))
                {
                    Entry next = page.FirstOrDefault(e => e.Page != null && e.Label == part);
                    if (next == null) page.Add(next = new Entry { Label = part, Page = new List<Entry>() });
                    page = next.Page;
                }
                continue;
            }
            string[] cells = line.Split('|').Select(c => c.Trim()).ToArray();
            if (page == null || cells.Length < 2 || cells[0] == "" || cells[1] == "")
                throw new FormatException("commands.txt line " + number + " isn't valid: " + line);
            var entry = new Entry { Label = cells[0].TrimStart('!'), Command = cells[1], Confirm = cells[0][0] == '!' };
            if (cells.Length > 2)
                foreach (string value in cells[2].Split(',').Select(v => v.Trim()).Where(v => v != ""))
                {
                    int eq = value.IndexOf('=');
                    entry.Values.Add(eq < 0 ? new KeyValuePair<string, string>(value, value)
                        : new KeyValuePair<string, string>(value.Substring(0, eq).Trim(), value.Substring(eq + 1).Trim()));
                }
            page.Add(entry);
        }
        if (root.Count == 0 || root.Any(e => e.Page.Count == 0)) throw new FormatException("commands.txt has an empty section.");
        return root;
    }

    public string Title { get { var l = stack.Peek(); return l.Title + "  (" + (l.Cursor + 1) + "/" + l.Page.Count + ")"; } }
    Entry Current { get { var l = stack.Peek(); return l.Page[l.Cursor]; } }

    public void Move(int step)
    {
        var l = stack.Peek();
        l.Cursor = (l.Cursor + step + l.Page.Count) % l.Page.Count;
        armed = null;
    }

    public void Adjust(int step)
    {
        Entry e = Current;
        if (e.Values.Count > 1) e.Index = (e.Index + step + e.Values.Count) % e.Values.Count;
    }

    // Returns false when already on the first page.
    public bool Back()
    {
        armed = null;
        if (stack.Count == 1) return false;
        stack.Pop();
        return true;
    }

    // Returns the command to send, or null when there is nothing to send yet.
    public string Select()
    {
        Entry e = Current;
        if (e.Page != null) { stack.Push(new Level { Title = e.Label, Page = e.Page }); return null; }
        if (e.Confirm && armed != e) { armed = e; Status = "Press Enter again to confirm"; return null; }
        armed = null;
        return e.Build();
    }

    public List<KeyValuePair<string, bool>> Rows(int count)
    {
        var l = stack.Peek();
        int first = Math.Max(0, Math.Min(l.Cursor - count / 2, l.Page.Count - count));
        return l.Page.Skip(first).Take(count)
            .Select((e, i) => new KeyValuePair<string, bool>(e.ToString(), first + i == l.Cursor)).ToList();
    }
}

// Windows calls ------------------------------------------------------------

static class Native
{
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Rect rect);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, Input[] inputs, int size);

    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct KeyInput { public ushort Key, Scan; public uint Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct MouseInput { public int X, Y; public uint Data, Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Explicit)]
    struct Union { [FieldOffset(0)] public KeyInput Key; [FieldOffset(0)] public MouseInput Mouse; }
    [StructLayout(LayoutKind.Sequential)] struct Input { public uint Type; public Union Data; }

    static void Send(ushort key, ushort scan, uint flags)
    {
        var input = new Input { Type = 1 };
        input.Data.Key = new KeyInput { Key = key, Scan = scan, Flags = flags };
        if (SendInput(1, new[] { input }, Marshal.SizeOf(typeof(Input))) != 1)
            throw new InvalidOperationException("Windows blocked the key press");
    }

    public static void Tap(Keys key)
    {
        ushort scan = (ushort)MapVirtualKey((uint)key, 0);
        Send((ushort)key, scan, 0);
        Thread.Sleep(40); // long enough for the game to see it in a frame
        Send((ushort)key, scan, 2);
    }

    public static void Type(char c) { Send(0, c, 4); Send(0, c, 4 | 2); }
}

// Overlay ------------------------------------------------------------------

public class Overlay : Form
{
    const int VisibleRows = 14, WmHotkey = 0x312;
    const int IdToggle = 1;
    static readonly Keys[] NavKeys = { Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.Enter, Keys.Back };

    readonly CheatMenu menu;
    readonly string game;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 100 };
    readonly float scale;
    readonly Font titleFont = new Font("Segoe UI", 13f, FontStyle.Bold), rowFont = new Font("Segoe UI", 11f), smallFont = new Font("Segoe UI", 9f);
    bool open, sending, toggleOn, navOn;

    public Action<string> Report = text => { };

    public Overlay(CheatMenu menu, string game)
    {
        this.menu = menu;
        this.game = game;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(18, 20, 17);
        Opacity = 0.92;
        DoubleBuffered = true;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
        Size = new Size((int)(470 * scale), (int)((VisibleRows * 25 + 104) * scale));
        timer.Tick += (s, e) => Sync();
        var handle = Handle; // create the window now so hotkeys have an owner
        timer.Start();
    }

    // Never takes focus from the game, and clicks pass through it.
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= 0x8 | 0x20 | 0x80 | 0x80000 | 0x8000000; return p; }
    }

    IntPtr GameWindow()
    {
        IntPtr window = Native.GetForegroundWindow();
        uint id;
        Native.GetWindowThreadProcessId(window, out id);
        try
        {
            using (Process p = Process.GetProcessById((int)id))
                return p.ProcessName.StartsWith(game, StringComparison.OrdinalIgnoreCase) ? window : IntPtr.Zero;
        }
        catch (ArgumentException) { return IntPtr.Zero; }
        catch (InvalidOperationException) { return IntPtr.Zero; }
    }

    // Keys are only captured while the game is in front, and menu keys only while the menu is open.
    void Sync()
    {
        IntPtr window = GameWindow();
        bool active = window != IntPtr.Zero && !sending;
        if (active != toggleOn)
        {
            if (!active) Native.UnregisterHotKey(Handle, IdToggle);
            else if (!Native.RegisterHotKey(Handle, IdToggle, 0, (uint)Keys.Insert)) Report("Another program is using the Insert key.");
            toggleOn = active;
        }
        bool nav = active && open;
        if (nav != navOn)
        {
            for (int i = 0; i < NavKeys.Length; i++)
                if (nav) Native.RegisterHotKey(Handle, 10 + i, 0, (uint)NavKeys[i]);
                else Native.UnregisterHotKey(Handle, 10 + i);
            navOn = nav;
        }
        bool show = open && window != IntPtr.Zero;
        if (show && !Visible)
        {
            Native.Rect r;
            if (Native.GetWindowRect(window, out r)) Location = new Point(r.Left + (int)(40 * scale), r.Top + (int)(60 * scale));
            Show();
        }
        else if (!show && Visible) Hide();
        if (show) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && !sending)
        {
            int id = (int)m.WParam;
            if (id == IdToggle) open = !open;
            else if (id >= 10 && id < 10 + NavKeys.Length && open) Press(NavKeys[id - 10]);
            Sync();
            Invalidate();
        }
        base.WndProc(ref m);
    }

    void Press(Keys key)
    {
        switch (key)
        {
            case Keys.Up: menu.Move(-1); break;
            case Keys.Down: menu.Move(1); break;
            case Keys.Left: menu.Adjust(-1); break;
            case Keys.Right: menu.Adjust(1); break;
            case Keys.Back: if (!menu.Back()) open = false; break;
            case Keys.Enter:
                string command = menu.Select();
                if (command != null) Start(command);
                break;
        }
    }

    void Start(string command)
    {
        sending = true; // Sync() now releases the hotkeys, so our own Enter reaches the game
        menu.Status = "Sending: " + command;
        ThreadPool.QueueUserWorkItem(_ => {
            string result;
            try { Send(command); result = "Typed: " + command; }
            catch (InvalidOperationException error) { result = "Not sent: " + error.Message; }
            BeginInvoke((Action)(() => { menu.Status = result; Report(result); sending = false; Sync(); Invalidate(); }));
        });
    }

    void Send(string command)
    {
        // Wait for every key to be released, or held movement keys would end up in the console.
        DateTime limit = DateTime.Now.AddSeconds(3);
        while (Enumerable.Range(8, 0xF0).Any(k => (Native.GetAsyncKeyState(k) & 0x8000) != 0))
        {
            if (DateTime.Now > limit) throw new InvalidOperationException("let go of all keys first");
            Thread.Sleep(20);
        }
        Thread.Sleep(150);
        Check(); Native.Tap(Keys.F10);
        Thread.Sleep(400);
        foreach (char c in command) { Check(); Native.Type(c); Thread.Sleep(8); }
        Thread.Sleep(120);
        Check(); Native.Tap(Keys.Enter);
        Thread.Sleep(200);
        Check(); Native.Tap(Keys.F10);
        Thread.Sleep(100);
    }

    void Check() { if (GameWindow() == IntPtr.Zero) throw new InvalidOperationException("the game lost focus"); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        float x = 18 * scale, y = 12 * scale, line = 25 * scale;
        Color amber = Color.FromArgb(240, 178, 50), pale = Color.FromArgb(222, 222, 210), grey = Color.FromArgb(150, 150, 140);
        using (var a = new SolidBrush(amber)) using (var p = new SolidBrush(pale)) using (var d = new SolidBrush(grey))
        using (var bar = new SolidBrush(Color.FromArgb(52, 48, 30)))
        {
            g.DrawString(menu.Title, titleFont, a, x, y);
            y += 34 * scale;
            foreach (var row in menu.Rows(VisibleRows))
            {
                if (row.Value) g.FillRectangle(bar, 8 * scale, y, Width - 16 * scale, line);
                g.DrawString(row.Key, rowFont, row.Value ? a : p, x, y + 1 * scale);
                y += line;
            }
            y = Height - 50 * scale;
            using (var clip = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(menu.Status, smallFont, a, new RectangleF(x, y, Width - 2 * x, 20 * scale), clip);
            g.DrawString("Arrows: move / change    Enter: use    Backspace: back", smallFont, d, x, y + 22 * scale);
        }
    }
}

// Control window -----------------------------------------------------------

public class MainForm : Form
{
    static string FilePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "commands.txt"); } }

    static string BuiltIn()
    {
        using (var reader = new StreamReader(typeof(MainForm).Assembly.GetManifestResourceStream("commands.txt"))) return reader.ReadToEnd();
    }

    public MainForm(string game)
    {
        Text = "Zone Menu";
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(440, 236);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var help = new Label { Left = 18, Top = 16, Width = 404, Height = 128, Text =
            "Zone Menu is running. Keep this window open while you play.\n\n" +
            "1.  Kynes Commands Console must be installed (F10 opens it in game).\n" +
            "2.  Use Borderless or Windowed mode.\n" +
            "3.  Load a save, stand still and press Insert." };
        var status = new Label { Left = 18, Top = 150, Width = 404, Height = 24, AutoEllipsis = true, ForeColor = Color.DimGray };
        var edit = new Button { Left = 18, Top = 186, Width = 150, Height = 32, Text = "Edit commands..." };
        var close = new Button { Left = 272, Top = 186, Width = 150, Height = 32, Text = "Close menu" };
        Controls.AddRange(new Control[] { help, status, edit, close });

        close.Click += (s, e) => Close();
        edit.Click += (s, e) => {
            try
            {
                if (!File.Exists(FilePath)) File.WriteAllText(FilePath, BuiltIn());
                Process.Start("notepad.exe", "\"" + FilePath + "\"");
                status.Text = "Restart Zone Menu after saving your changes.";
            }
            catch (Exception error) { status.Text = error.Message; }
        };

        CheatMenu menu;
        try { menu = new CheatMenu(CheatMenu.Parse(File.Exists(FilePath) ? File.ReadAllText(FilePath) : BuiltIn())); }
        catch (FormatException error)
        {
            menu = new CheatMenu(CheatMenu.Parse(BuiltIn()));
            status.Text = error.Message + " Using the built-in list.";
        }
        var overlay = new Overlay(menu, game) { Report = text => status.Text = text };
        FormClosed += (s, e) => overlay.Dispose();
    }

    [STAThread]
    public static void Main(string[] args)
    {
        bool first;
        using (new Mutex(true, "ZoneMenuOverlay", out first))
        {
            if (!first) { MessageBox.Show("Zone Menu is already running.", "Zone Menu"); return; }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args.Length > 0 ? args[0] : "Stalker2-"));
        }
    }
}
