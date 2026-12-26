// Build-time tool for the Windows .NET Framework C# compiler. No NuGet packages.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Xml;
using Microsoft.Win32;

internal static class StoreBuild
{
    const string App = "Furuyoni_Table.exe";
    const string Manifest = "AppxManifest.xml";
    const string Title = "Card Reference Overlay for Sakura Arms";
    const string PackageId = "petalMoon.CardReferenceOverlayforSakuraArms";
    const string Publisher = "CN=7CA7438B-48A7-488A-9E20-0AE4317CCC31";
    static readonly string Root = Environment.CurrentDirectory;
    static readonly string Stage = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    static readonly string Work = Path.Combine(Stage, "work-" + Guid.NewGuid().ToString("N"));
    static readonly string[] Logos = { "StoreLogo.png", "Square44x44Logo.png", "Square150x150Logo.png" };
    static readonly int[] Sizes = { 50, 44, 150 };

    static string Q(string path) { return "\"" + path + "\""; }

    static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    static void Run(string file, string arguments)
    {
        var info = new ProcessStartInfo(file, arguments);
        info.WorkingDirectory = Root;
        info.UseShellExecute = false;
        using (var process = Process.Start(info))
        {
            if (process == null) throw new IOException("Could not start " + file);
            process.WaitForExit();
            if (process.ExitCode != 0)
                throw new InvalidOperationException(Path.GetFileName(file) + " returned " + process.ExitCode +
                    (file.EndsWith(App, StringComparison.OrdinalIgnoreCase) ? " in --check-faces." : "."));
        }
    }

    // Both paths are on the project volume. Never use a previous build as input.
    static void Publish(string source, string destination)
    {
        if (File.Exists(destination))
            File.Replace(source, destination, null);
        else
            File.Move(source, destination);
        Console.WriteLine("Created " + destination);
    }

    static string Compile(string compiler, byte[] icon)
    {
        string ico = Path.Combine(Work, "App.ico");
        string exe = Path.Combine(Work, App);
        File.WriteAllBytes(ico, icon);
        Console.WriteLine("Compiling portable EXE (AnyCPU)...");
        Run(compiler, "/nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 " +
            "/reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll " +
            "/win32icon:" + Q(ico) + " /resource:\"source\\catalog.tsv\",catalog.tsv " +
            "/out:" + Q(exe) + " \"source\\Overlay.cs\"");
        Console.WriteLine("Checking the embedded portraits...");
        Run(exe, "--check-faces");
        return exe;
    }

    static string AtVersion(string bin)
    {
        if (String.IsNullOrEmpty(bin)) return null;
        string[] hosts = Environment.Is64BitOperatingSystem
            ? new string[] { "x64", "x86", "arm64" } : new string[] { "x86" };
        foreach (string host in hosts)
        {
            string file = Path.Combine(bin, host, "makeappx.exe");
            if (File.Exists(file)) return file;
        }
        return null;
    }

    static string FindMakeAppx()
    {
        string direct = Environment.GetEnvironmentVariable("MAKEAPPX_EXE");
        if (!String.IsNullOrWhiteSpace(direct))
        {
            Need(Path.IsPathRooted(direct) && File.Exists(direct) &&
                String.Equals(Path.GetFileName(direct), "makeappx.exe", StringComparison.OrdinalIgnoreCase),
                "Set MAKEAPPX_EXE to the full path of the Windows SDK MakeAppx.exe.");
            return direct;
        }
        string selected = AtVersion(Environment.GetEnvironmentVariable("WindowsSdkVerBinPath"));
        if (selected != null) return selected;
        var roots = new List<string>();
        roots.Add(Environment.GetEnvironmentVariable("WindowsSdkDir"));
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using (var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (var key = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows Kits\Installed Roots"))
                    if (key != null) roots.Add(key.GetValue("KitsRoot10") as string);
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (IOException) { }
        }
        string pf = Environment.GetFolderPath(Environment.Is64BitOperatingSystem
            ? Environment.SpecialFolder.ProgramFilesX86 : Environment.SpecialFolder.ProgramFiles);
        if (!String.IsNullOrEmpty(pf)) roots.Add(Path.Combine(pf, "Windows Kits", "10"));
        foreach (string root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (String.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root)) continue;
            string bin = Path.Combine(root, "bin");
            if (!Directory.Exists(bin)) continue;
            var versions = new SortedDictionary<Version, string>();
            foreach (string folder in Directory.GetDirectories(bin, "10.*"))
            {
                Version v;
                if (Version.TryParse(Path.GetFileName(folder), out v) && v.Build >= 17763)
                    versions[v] = folder;
            }
            foreach (string folder in versions.Values.Reverse())
            {
                selected = AtVersion(folder);
                if (selected != null) return selected;
            }
        }
        throw new FileNotFoundException("MakeAppx.exe not found. Install the current Windows SDK including " +
            "the MSIX packaging tools, then run Build.cmd again.\nhttps://developer.microsoft.com/windows/downloads/windows-sdk/");
    }

    static string ReadIdentity(string file)
    {
        var doc = new XmlDocument();
        doc.XmlResolver = null;
        using (var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            doc.Load(reader);
        const string ns = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
        var prefix = new XmlNamespaceManager(doc.NameTable);
        prefix.AddNamespace("p", ns);
        prefix.AddNamespace("u", "http://schemas.microsoft.com/appx/manifest/uap/windows10");
        prefix.AddNamespace("r", ns + "/restrictedcapabilities");
        Func<string, string> value = delegate(string path)
        {
            var node = doc.SelectSingleNode("/p:Package/" + path, prefix);
            Need(node != null, "Missing manifest field " + path);
            return node.InnerText;
        };
        const string app = "p:Applications/p:Application/";
        Need(value("p:Identity/@Name") == PackageId && value("p:Identity/@Publisher") == Publisher &&
             value("p:Identity/@ProcessorArchitecture") == "neutral" &&
             value("p:Properties/p:PublisherDisplayName") == "petalMoon" &&
             value("p:Properties/p:DisplayName") == Title && value(app + "u:VisualElements/@DisplayName") == Title &&
             value(app + "@Executable") == App && value(app + "@EntryPoint") == "Windows.FullTrustApplication" &&
             value("p:Capabilities/r:Capability/@Name") == "runFullTrust",
             "Manifest does not match the reserved Store identity or the desktop application.");
        foreach (string tag in new[] { "en-US", "ko-KR", "ja-JP", "zh-Hans", "zh-Hant" })
            Need(doc.SelectSingleNode("/p:Package/p:Resources/p:Resource[@Language='" + tag + "']", prefix) != null,
                 "Missing language " + tag);
        string version = value("p:Identity/@Version");
        Version v;
        Need(Version.TryParse(version, out v) && v.ToString() == version && v.Major >= 1 &&
             v.Major <= 65535 && v.Minor <= 65535 && v.Build >= 0 && v.Build <= 65535 && v.Revision == 0,
             "Use a Store version such as 1.0.1.0. The fourth number must be zero.");
        return version;
    }

    // The supplied multi-resolution ICO contains a 256px PNG with an alpha channel.
    // Decode the PNG directly to preserve transparency in .NET Framework.
    static Bitmap Artwork(byte[] ico)
    {
        string custom = Path.Combine(Root, "packaging", "Logo.png");
        if (File.Exists(custom))
        {
            using (var image = Image.FromFile(custom))
            {
                Need(image.Width == image.Height && image.Width >= 150 &&
                    image.RawFormat.Guid == ImageFormat.Png.Guid, "Logo.png must be a square PNG, at least 150px.");
                return new Bitmap(image);
            }
        }
        Need(ico.Length >= 6 && BitConverter.ToUInt16(ico, 2) == 1, "Invalid ICO file.");
        int count = BitConverter.ToUInt16(ico, 4);
        for (int i = 0; i < count; i++)
        {
            int p = 6 + 16 * i;
            Need(p + 16 <= ico.Length, "Incomplete ICO directory.");
            if (ico[p] != 0 || ico[p + 1] != 0) continue;
            int size = BitConverter.ToInt32(ico, p + 8);
            int start = BitConverter.ToInt32(ico, p + 12);
            Need(size > 8 && start >= 0 && start <= ico.Length - size, "Invalid ICO image offset.");
            if (BitConverter.ToUInt32(ico, start) != 0x474E5089u) continue;
            byte[] png = new byte[size];
            Buffer.BlockCopy(ico, start, png, 0, size);
            using (var stream = new MemoryStream(png, false))
            using (var image = Image.FromStream(stream, true, true))
                return new Bitmap(image);
        }
        throw new InvalidDataException(@"No 256px PNG in the ICO. Provide packaging\Logo.png.");
    }

    static void WriteLogos(string payload, byte[] ico)
    {
        string assets = Directory.CreateDirectory(Path.Combine(payload, "Assets")).FullName;
        using (var src = Artwork(ico))
        using (var attr = new ImageAttributes())
        {
            attr.SetWrapMode(WrapMode.TileFlipXY);
            for (int i = 0; i < Logos.Length; i++)
            {
                int n = Sizes[i];
                using (var bitmap = new Bitmap(n, n, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bitmap))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(src, new Rectangle(0, 0, n, n), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attr);
                    }
                    bitmap.Save(Path.Combine(assets, Logos[i]), ImageFormat.Png);
                }
            }
        }
    }

    static void Verify(string unpacked, string payload, string version)
    {
        Need(ReadIdentity(Path.Combine(unpacked, Manifest)) == version, "Packaged version mismatch.");
        string actual = Path.Combine(unpacked, App);
        Need(File.ReadAllBytes(Path.Combine(Root, App)).SequenceEqual(File.ReadAllBytes(actual)),
            "The packaged EXE is different from the portable EXE.");
        for (int i = 0; i < Logos.Length; i++)
        {
            string logo = Path.Combine("Assets", Logos[i]);
            string path = Path.Combine(unpacked, logo);
            Need(File.ReadAllBytes(Path.Combine(payload, logo)).SequenceEqual(File.ReadAllBytes(path)),
                "Packaged logo mismatch for " + logo);
            using (var png = Image.FromFile(path))
                Need(png.Width == Sizes[i] && png.Height == Sizes[i] &&
                    png.RawFormat.Guid == ImageFormat.Png.Guid, "Invalid package logo " + logo);
        }
        Console.WriteLine("Verified package identity, five languages, logos and matching EXE bytes.");
    }

    static void Package(string exe, byte[] ico)
    {
        string tool = FindMakeAppx();
        Console.WriteLine("Using " + tool);
        string payload = Directory.CreateDirectory(Path.Combine(Work, "payload")).FullName;
        string manifest = Path.Combine(payload, Manifest);
        File.Copy(Path.Combine(Root, "packaging", Manifest), manifest);
        string version = ReadIdentity(manifest);
        string name = "Furuyoni_Table_" + version + "_neutral.msix";
        string package = Path.Combine(Work, name);
        File.Copy(exe, Path.Combine(payload, App));
        WriteLogos(payload, ico);
        Console.WriteLine("Packing " + name + " for the Microsoft Store...");
        Run(tool, "pack /h SHA256 /d " + Q(payload) + " /p " + Q(package));
        string unpacked = Path.Combine(Work, "verify");
        Run(tool, "unpack /p " + Q(package) + " /d " + Q(unpacked));
        Verify(unpacked, payload, version);
        string output = Directory.CreateDirectory(Path.Combine(Root, "Store")).FullName;
        Publish(package, Path.Combine(output, name));
        Console.WriteLine("Store package ready for upload. Store signing happens after submission.");
    }

    static int Main(string[] args)
    {
        bool portableReady = false;
        bool created = false;
        try
        {
            Need(args.Length == 2 && (args[1] == "both" || args[1] == "exe"), "Run Build.cmd.");
            var stage = new DirectoryInfo(Stage);
            Need(stage.Parent != null && String.Equals(stage.Parent.FullName, Root, StringComparison.OrdinalIgnoreCase)
                && stage.Name.StartsWith(".furuyoni-build-", StringComparison.Ordinal)
                && (stage.Attributes & FileAttributes.ReparsePoint) == 0,
                "Unexpected build directory. Please run Build.cmd.");
            Need(!Directory.Exists(Work), "Temporary directory already exists.");
            Directory.CreateDirectory(Work);
            created = true;
            byte[] ico = Convert.FromBase64String(File.ReadAllText(Path.Combine(Root, "source", "Honoka.ico.b64")));
            string exe = Compile(args[0], ico);
            string portable = Path.Combine(Root, App);
            string ready = Path.Combine(Work, "portable.tmp");
            File.Copy(exe, ready);
            Publish(ready, portable);
            portableReady = true;
            if (args[1] == "both") Package(exe, ico);
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("ERROR: " + e.Message);
            if (portableReady)
                Console.Error.WriteLine("The portable EXE was built. No new MSIX was published.");
            else
                Console.Error.WriteLine("Check the source files and close any running copy of the overlay.");
            return 1;
        }
        finally
        {
            if (created)
            {
                try
                {
                    var dir = new DirectoryInfo(Work);
                    if (dir.Parent != null && String.Equals(dir.Parent.FullName, new DirectoryInfo(Stage).FullName,
                        StringComparison.OrdinalIgnoreCase) && dir.Name.StartsWith("work-", StringComparison.Ordinal) &&
                        (dir.Attributes & FileAttributes.ReparsePoint) == 0)
                        dir.Delete(true);
                }
                catch (Exception e) { Console.Error.WriteLine("Temporary file cleanup failed. " + e.Message); }
            }
        }
    }
}
