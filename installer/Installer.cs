using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Zone Menu Installer")]
[assembly: AssemblyVersion("1.0.0.0")]

public static class Core
{
    const string ReleaseUrl = "https://github.com/UE4SS-RE/RE-UE4SS/releases/download/v4.0.0/";
    public const string LoaderZip = "UE4SS_v4.0.0.zip";
    public const string ConfigZip = "zCustomGameConfigs.zip";

    // SHA-256 values published by GitHub for the v4.0.0 release files.
    static readonly Dictionary<string, string> Hashes = new Dictionary<string, string> {
        { LoaderZip, "251ad0d1381a241750e036f5918cbf2b5d7ec58ebc608cb2dd09d459d0c81e45" },
        { ConfigZip, "1fd90a875138534cc11a7aee802bfb4b4f08e8614ff1709796fb363e2dab9c2d" },
    };

    // Finding the game -----------------------------------------------------

    // Accepts the game folder, or any folder between it and the game exe.
    public static string FindBinaries(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return null;
        foreach (string store in new[] { "Win64", "WinGDK" })
        {
            string exe = "Stalker2-" + store + "-Shipping.exe";
            foreach (string sub in new[] { "", store, @"Binaries\" + store,
                                           @"Stalker2\Binaries\" + store,
                                           @"Content\Stalker2\Binaries\" + store })
            {
                try
                {
                    string dir = Path.GetFullPath(Path.Combine(folder.Trim().Trim('"'), sub));
                    if (File.Exists(Path.Combine(dir, exe))) return dir.TrimEnd('\\');
                }
                catch (ArgumentException) { return null; }
                catch (NotSupportedException) { return null; }
            }
        }
        return null;
    }

    public static string DetectGame()
    {
        var parents = new List<string>();
        string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (steam != null)
        {
            parents.Add(Path.Combine(steam, @"steamapps\common"));
            string list = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
            if (File.Exists(list))
                foreach (Match m in Regex.Matches(File.ReadAllText(list), "\"path\"\\s+\"([^\"]+)\""))
                    parents.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common"));
        }
        foreach (DriveInfo drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            foreach (string sub in new[] { "XboxGames", "GOG Games", "Games", "Epic Games", @"Program Files\Epic Games",
                                           @"Program Files (x86)\GOG Galaxy\Games", @"SteamLibrary\steamapps\common" })
                parents.Add(Path.Combine(drive.RootDirectory.FullName, sub));

        foreach (string parent in parents.Where(Directory.Exists))
        {
            try
            {
                foreach (string dir in Directory.GetDirectories(parent))
                {
                    string found = FindBinaries(dir);
                    if (found != null) return found;
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        return null;
    }

    // Folder holding UE4SS.dll, or null when UE4SS is not installed.
    public static string FindLoader(string binaries)
    {
        foreach (string dir in new[] { Path.Combine(binaries, "ue4ss"), binaries })
            if (File.Exists(Path.Combine(dir, "UE4SS.dll"))) return dir;
        return null;
    }

    static void CheckGameClosed()
    {
        if (Process.GetProcessesByName("Stalker2-Win64-Shipping").Length > 0 ||
            Process.GetProcessesByName("Stalker2-WinGDK-Shipping").Length > 0)
            throw new InvalidOperationException("STALKER 2 is running. Close it and try again.");
    }

    // Installing -----------------------------------------------------------

    public static byte[] Download(string name)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var client = new WebClient())
        {
            client.Headers.Add("User-Agent", "ZoneMenuInstaller");
            byte[] data = client.DownloadData(ReleaseUrl + name);
            CheckHash(name, data);
            return data;
        }
    }

    public static void CheckHash(string name, byte[] data)
    {
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            if (actual != Hashes[name])
                throw new InvalidDataException(name + " does not match the official file. Nothing was installed.");
        }
    }

    // Copies zip entries under `prefix` into `target`. Returns the number of files written.
    static int Extract(byte[] zip, string prefix, string target, Func<string, bool> skip)
    {
        string root = Path.GetFullPath(target).TrimEnd('\\') + "\\";
        int count = 0;
        using (var archive = new ZipArchive(new MemoryStream(zip)))
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                if (name.EndsWith("/") || !name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                name = name.Substring(prefix.Length);
                string path = Path.GetFullPath(Path.Combine(root, name));
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unsafe path in zip: " + entry.FullName);
                if (skip != null && skip(path)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (Stream from = entry.Open())
                using (Stream to = File.Create(path)) from.CopyTo(to);
                count++;
            }
        return count;
    }

    static byte[] MenuZip()
    {
        using (Stream s = typeof(Core).Assembly.GetManifestResourceStream("ZoneMenu.zip"))
        using (var copy = new MemoryStream()) { s.CopyTo(copy); return copy.ToArray(); }
    }

    public static void Install(string binaries, Func<string, byte[]> download, Action<string> log)
    {
        CheckGameClosed();
        string loader = FindLoader(binaries);
        if (loader != null)
        {
            log("UE4SS is already installed. Leaving it as it is.");
        }
        else
        {
            if (File.Exists(Path.Combine(binaries, "dwmapi.dll")))
                throw new InvalidOperationException(
                    "Another mod already uses dwmapi.dll in the game folder. Remove it first. Nothing was changed.");

            // Fetch and check both files before touching the game folder.
            log("Downloading UE4SS 4.0.0 from GitHub...");
            byte[] loaderZip = download(LoaderZip);
            log("Downloading the STALKER 2 settings for UE4SS...");
            byte[] configZip = download(ConfigZip);

            loader = Path.Combine(binaries, "ue4ss");
            string store = binaries.EndsWith("WinGDK", StringComparison.OrdinalIgnoreCase) ? "gamepass" : "steam";
            bool fresh = !Directory.Exists(loader);
            try
            {
                Extract(loaderZip, "ue4ss/", loader, null);
                if (Extract(configZip, "Stalker2/" + store + "/", loader, null) == 0)
                    throw new InvalidDataException("The STALKER 2 settings were missing from the download.");
                // Last, because this is the file that makes the game load UE4SS.
                using (var archive = new ZipArchive(new MemoryStream(loaderZip)))
                using (Stream from = archive.GetEntry("dwmapi.dll").Open())
                using (Stream to = File.Create(Path.Combine(binaries, "dwmapi.dll"))) from.CopyTo(to);
            }
            catch
            {
                // Don't leave a half-installed UE4SS that a retry would mistake for a good one.
                if (fresh && Directory.Exists(loader)) Directory.Delete(loader, true);
                throw;
            }
            log("UE4SS installed (" + store + " settings).");
        }

        string mods = Path.Combine(loader, "Mods");
        string config = Path.Combine(mods, @"ZoneMenu\Scripts\config.lua");
        bool keep = File.Exists(config);
        Extract(MenuZip(), "", mods, path => keep && path.Equals(config, StringComparison.OrdinalIgnoreCase));
        if (keep) log("Kept your existing config.lua.");
        log("Zone Menu installed. Load a save and press Insert.");
    }

    public static void Uninstall(string binaries, Action<string> log)
    {
        CheckGameClosed();
        string loader = FindLoader(binaries);
        string menu = loader == null ? null : Path.Combine(loader, @"Mods\ZoneMenu");
        if (menu == null || !Directory.Exists(menu)) { log("Zone Menu is not installed here."); return; }
        Directory.Delete(menu, true);
        log("Zone Menu removed. UE4SS was left in place because other mods may use it.");
    }
}

public class MainForm : Form
{
    readonly TextBox path = new TextBox { Left = 16, Top = 40, Width = 440, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
    readonly Button browse = new Button { Left = 464, Top = 38, Width = 90, Height = 27, Text = "Browse...", Anchor = AnchorStyles.Top | AnchorStyles.Right };
    readonly Label note = new Label { Left = 16, Top = 74, Width = 538, Height = 40 };
    readonly Button install = new Button { Left = 16, Top = 120, Width = 130, Height = 34, Text = "Install" };
    readonly Button remove = new Button { Left = 156, Top = 120, Width = 130, Height = 34, Text = "Uninstall" };
    readonly TextBox output = new TextBox {
        Left = 16, Top = 168, Width = 538, Height = 150, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
        Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };

    public MainForm()
    {
        Text = "Zone Menu Installer";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(570, 334);
        MinimumSize = Size;
        StartPosition = FormStartPosition.CenterScreen;
        Controls.AddRange(new Control[] {
            new Label { Left = 16, Top = 16, Width = 440, Text = "STALKER 2 folder:" },
            path, browse, note, install, remove, output });

        path.TextChanged += (s, e) => RefreshState();
        browse.Click += (s, e) => {
            using (var dialog = new FolderBrowserDialog { Description = "Choose the STALKER 2 game folder" })
                if (dialog.ShowDialog(this) == DialogResult.OK) path.Text = dialog.SelectedPath;
        };
        install.Click += (s, e) => Work(dir => Core.Install(dir, Core.Download, Log));
        remove.Click += (s, e) => {
            if (MessageBox.Show(this, "Remove Zone Menu, including any changes you made to its files?",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Work(dir => Core.Uninstall(dir, Log));
        };

        path.Text = Core.DetectGame() ?? "";
        RefreshState();
        Log("Back up your saves before using cheats.");
    }

    void RefreshState()
    {
        string dir = Core.FindBinaries(path.Text);
        install.Enabled = remove.Enabled = dir != null;
        if (dir == null)
            note.Text = path.Text == "" ? "Game not found automatically. Click Browse and choose its folder."
                                        : "STALKER 2 isn't in that folder.";
        else if (Core.FindLoader(dir) != null)
            note.Text = "Game found. UE4SS is already installed, so only the menu will be added.";
        else
            note.Text = "Game found. Install will also download UE4SS 4.0.0 (about 9 MB) from its official GitHub page.";
    }

    void Log(string text)
    {
        if (InvokeRequired) { BeginInvoke((Action)(() => Log(text))); return; }
        output.AppendText(text + Environment.NewLine);
    }

    void Work(Action<string> job)
    {
        string dir = Core.FindBinaries(path.Text);
        if (dir == null) return;
        install.Enabled = remove.Enabled = path.Enabled = browse.Enabled = false;
        ThreadPool.QueueUserWorkItem(_ => {
            try { job(dir); }
            catch (UnauthorizedAccessException)
            { Log("Windows blocked writing to the game folder. Right-click this installer and choose Run as administrator."); }
            catch (Exception error) { Log("Failed: " + error.Message); }
            BeginInvoke((Action)(() => { path.Enabled = browse.Enabled = true; RefreshState(); }));
        });
    }

    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
