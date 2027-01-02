// Build-time tool for the Windows .NET Framework C# compiler. No NuGet packages.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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
    static readonly string[] Logos = { "StoreLogo.png", "Square150x150Logo.png" };
    static readonly int[] Sizes = { 50, 150 };
    static readonly int[] TargetSizes = { 16, 20, 24, 28, 30, 32, 36, 40, 44, 48, 56, 60, 64, 72, 80, 96, 128, 256 };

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
        string ico = Path.Combine(Work, "Honoka.ico");
        string exe = Path.Combine(Work, App);
        File.WriteAllBytes(ico, icon);
        Console.WriteLine("Compiling portable EXE (AnyCPU)...");
        Run(compiler, "/nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 " +
            "/reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll " +
            "/win32icon:" + Q(ico) + " /resource:" + Q(ico) + ",Honoka.ico /resource:\"source\\catalog.tsv\",catalog.tsv " +
            "/out:" + Q(exe) + " \"source\\Overlay.cs\"");
        AppIcon.VerifyExe(exe, icon, TargetSizes);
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
             value(app + "u:VisualElements/@BackgroundColor") == "transparent" &&
             value(app + "u:VisualElements/@Square44x44Logo") == @"Assets\Square44x44Logo.png" &&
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
             "Use a Store version such as 1.0.2.0. The fourth number must be zero.");
        return version;
    }

    // The supplied multi-resolution ICO contains a 256px PNG with an alpha channel.
    // Decode the PNG directly to preserve transparency in .NET Framework.
    static Bitmap Artwork(byte[] ico)
    {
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
        throw new InvalidDataException(@"No 256px PNG in the Store logo.");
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

    // Use the exact frame authored for each size. In particular do not scale
    // the large Store illustration down into a 16- or 24-pixel square.
    static byte[] FacePng(byte[] icon, int n)
    {
        Need(icon.Length >= 6 && BitConverter.ToUInt32(icon, 0) == 65536, "Invalid Honoka.ico header.");
        int count = BitConverter.ToUInt16(icon, 4);
        Need(6 + count * 16 <= icon.Length, "Incomplete Honoka.ico directory.");
        for (int i = 0; i < count; i++)
        {
            int p = 6 + 16 * i;
            if (icon[p] != (n & 255) || icon[p + 1] != (n & 255)) continue;
            int len = BitConverter.ToInt32(icon, p + 8);
            int start = BitConverter.ToInt32(icon, p + 12);
            Need(len >= 40 && start >= 6 + count * 16 && start <= icon.Length - len, "Invalid face frame.");
            if (BitConverter.ToUInt32(icon, start) == 0x474E5089u)
            {
                byte[] png = new byte[len];
                Buffer.BlockCopy(icon, start, png, 0, len);
                return png;
            }

            // Classic 32-bit ICO DIBs are bottom up, with an AND mask after
            // the BGRA pixels. Preserve straight alpha even on .NET 4.x.
            int row = n * 4;
            Need(BitConverter.ToInt32(icon, start) == 40 && BitConverter.ToInt32(icon, start + 4) == n &&
                 BitConverter.ToInt32(icon, start + 8) == 2 * n && BitConverter.ToUInt16(icon, start + 14) == 32 &&
                 BitConverter.ToUInt32(icon, start + 16) == 0 && len >= 40 + row * n,
                 "Expected a 32-bit DIB or PNG in Honoka.ico.");
            using (var image = new Bitmap(n, n, PixelFormat.Format32bppArgb))
            using (var output = new MemoryStream())
            {
                var data = image.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try
                {
                    for (int y = 0; y < n; y++)
                        System.Runtime.InteropServices.Marshal.Copy(icon, start + 40 + (n - 1 - y) * row,
                            IntPtr.Add(data.Scan0, y * data.Stride), row);
                }
                finally { image.UnlockBits(data); }
                image.Save(output, ImageFormat.Png);
                return output.ToArray();
            }
        }
        throw new InvalidDataException("Missing " + n + "px face icon.");
    }

    static IEnumerable<string> TargetNames(int n)
    {
        string stem = "Square44x44Logo.targetsize-" + n;
        yield return stem + ".png";
        yield return stem + "_altform-unplated.png";
        yield return stem + "_altform-lightunplated.png";
    }

    static void WriteFaces(string payload, byte[] face)
    {
        string assets = Path.Combine(payload, "Assets");
        foreach (int n in TargetSizes)
        {
            byte[] png = FacePng(face, n);
            using (var input = new MemoryStream(png, false))
            using (var bitmap = new Bitmap(input))
            {
                Need(bitmap.Width == n && bitmap.Height == n, "Incorrect icon dimensions: " + n);
                // The drawing can reach the corners of the crop.
                // Check for both transparent and opaque pixels without modifying the frame.
                bool clear = false, solid = false;
                for (int y = 0; y < n && !(clear && solid); y++)
                    for (int x = 0; x < n && !(clear && solid); x++)
                    {
                        byte alpha = bitmap.GetPixel(x, y).A;
                        clear |= alpha == 0;
                        solid |= alpha > 200;
                    }
                Need(clear && solid, "Missing transparent or solid pixels in " + n + "px icon.");
            }
            if (n == 44) File.WriteAllBytes(Path.Combine(assets, "Square44x44Logo.png"), png);
            foreach (string name in TargetNames(n)) File.WriteAllBytes(Path.Combine(assets, name), png);
        }
    }

    // A manually packed MSIX needs an index to resolve targetsize and altform.
    // Keep the config and diagnostic dump OUTSIDE the application payload.
    static void IndexFaces(string makeAppx, string payload, string manifest)
    {
        string pri = Path.Combine(Path.GetDirectoryName(makeAppx), "makepri.exe");
        Need(File.Exists(pri), "MakePri.exe not found beside MakeAppx.exe. Install the Windows SDK packaging tools.");
        string config = Path.Combine(Work, "priconfig.xml");
        string index = Path.Combine(payload, "resources.pri");
        string dump = Path.Combine(Work, "pri-dump.xml");
        Run(pri, "createconfig /cf " + Q(config) + " /dq en-US /pv 10.0.0 /o");
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(config);
        // All languages/themes ship in one neutral package, with no satellite packages.
        var split = doc.SelectSingleNode("/resources/packaging");
        if (split != null) { split.ParentNode.RemoveChild(split); doc.Save(config); }
        Run(pri, "new /pr " + Q(payload) + " /cf " + Q(config) + " /mn " + Q(manifest) + " /of " + Q(index) + " /o");
        Need(File.Exists(index) && new FileInfo(index).Length > 0, "Missing resources.pri.");
        Run(pri, "dump /if " + Q(index) + " /of " + Q(dump) + " /dt detailed /o");
        doc.Load(dump);
        string contents = doc.OuterXml;
        foreach (int n in TargetSizes)
            foreach (string name in TargetNames(n))
                Need(contents.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0, "Missing PRI entry: " + name);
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
        var files = new List<string> { "resources.pri", @"Assets\Square44x44Logo.png" };
        foreach (int n in TargetSizes)
            foreach (string name in TargetNames(n)) files.Add(Path.Combine("Assets", name));
        foreach (string file in files)
            Need(File.ReadAllBytes(Path.Combine(payload, file)).SequenceEqual(File.ReadAllBytes(Path.Combine(unpacked, file))),
                 "Missing or damaged package resource: " + file);
        Console.WriteLine("Verified package identity, five languages, logos and matching EXE bytes.");
    }

    static void Package(string exe, byte[] face)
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
        WriteLogos(payload, AppIcon.FullLogo(Root));
        WriteFaces(payload, face);
        IndexFaces(tool, payload, manifest);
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
            byte[] ico = AppIcon.Build(Root, TargetSizes);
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

internal static class AppIcon
{
    const string CropHash = "5a9a140a4b5e079e648a7d87b9ba3b73f92b47f63f3d38c829d0b158dd5a07f6";
    const string FullHash = "ed17f8c952f0d2ac7bd9dc58e115be51ed01bf021ae3e29a4f07fe4619a22eda";

    static void Require(bool condition, string issue)
    {
        if (!condition) throw new InvalidDataException(issue);
    }

    static void VerifySource(byte[] bytes, string expected)
    {
        using (var sha = SHA256.Create())
        {
            string digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
            Require(String.Equals(digest, expected, StringComparison.OrdinalIgnoreCase),
                "Unexpected icon source.");
        }
    }

    internal static byte[] FullLogo(string root)
    {
        var bytes = Convert.FromBase64String(File.ReadAllText(Path.Combine(root, "source", "Honoka.ico.b64")));
        VerifySource(bytes, FullHash);
        return bytes;
    }

    // DIB data stored in an ICO is bottom-up BGRA followed by a DWORD-aligned AND mask.
    // Preserve partial coverage as-is. Only fully transparent pixels get their mask bit set.
    static byte[] Encode(Bitmap image)
    {
        int n = image.Width;
        using (var stream = new MemoryStream())
        {
            if (n > 64)
            {
                image.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
            using (var w = new BinaryWriter(stream))
            {
                int stride = ((n + 31) / 32) * 4;
                byte[] mask = new byte[stride * n];
                w.Write(40); w.Write(n); w.Write(n * 2);
                w.Write((ushort)1); w.Write((ushort)32);
                w.Write(0); w.Write(n * n * 4);
                w.Write(0); w.Write(0); w.Write(0); w.Write(0);
                for (int row = 0; row < n; row++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        Color c = image.GetPixel(x, n - 1 - row);
                        w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                        if (c.A == 0) mask[row * stride + x / 8] |= (byte)(128 >> (x % 8));
                    }
                }
                w.Write(mask);
                w.Flush();
                return stream.ToArray();
            }
        }
    }

    internal static byte[] Build(string root, int[] sizes)
    {
        var sourceBytes = File.ReadAllBytes(Path.Combine(root, "source", "Honoka.png"));
        VerifySource(sourceBytes, CropHash);
        var frames = new List<byte[]>();
        using (var data = new MemoryStream(sourceBytes, false))
        using (var crop = new Bitmap(data))
        using (var edges = new ImageAttributes())
        {
            Require(crop.Width == 166 && crop.Height == 166, "Unexpected icon dimensions.");
            edges.SetWrapMode(WrapMode.TileFlipXY);
            foreach (int n in sizes)
            {
                using (var image = new Bitmap(n, n, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(image))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(crop, new Rectangle(0, 0, n, n), 0, 0,
                            crop.Width, crop.Height, GraphicsUnit.Pixel, edges);
                    }
                    frames.Add(Encode(image));
                }
            }
        }
        using (var stream = new MemoryStream())
        using (var w = new BinaryWriter(stream))
        {
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int n = sizes[i];
                byte size = (byte)(n == 256 ? 0 : n);
                w.Write(size); w.Write(size); w.Write((ushort)0);
                w.Write((ushort)1); w.Write((ushort)32);
                w.Write(frames[i].Length); w.Write(offset);
                offset += frames[i].Length;
            }
            foreach (var frame in frames) w.Write(frame);
            w.Flush();
            return stream.ToArray();
        }
    }

    // Verify the native and managed resources in the compiled executable.
    delegate bool EnumName(IntPtr module, IntPtr type, IntPtr name, IntPtr arg);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern IntPtr LoadLibraryExW(string path, IntPtr reserved, uint flags);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern bool EnumResourceNamesW(IntPtr module, IntPtr type, EnumName proc, IntPtr arg);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    static extern IntPtr FindResourceW(IntPtr module, IntPtr name, IntPtr type);
    [DllImport("kernel32.dll")] static extern uint SizeofResource(IntPtr module, IntPtr entry);
    [DllImport("kernel32.dll")] static extern IntPtr LoadResource(IntPtr module, IntPtr entry);
    [DllImport("kernel32.dll")] static extern IntPtr LockResource(IntPtr handle);

    static byte[] Resource(IntPtr module, IntPtr name, int type)
    {
        var info = FindResourceW(module, name, new IntPtr(type));
        Require(info != IntPtr.Zero, "Missing EXE icon resource.");
        int length = checked((int)SizeofResource(module, info));
        IntPtr address = LockResource(LoadResource(module, info));
        Require(length > 0 && address != IntPtr.Zero, "Cannot read EXE icon resource.");
        byte[] result = new byte[length];
        Marshal.Copy(address, result, 0, length);
        return result;
    }

    internal static void VerifyExe(string file, byte[] expected, int[] sizes)
    {
        // The managed icon used by NotifyIcon must match the entire fresh ICO.
        var assembly = Assembly.Load(File.ReadAllBytes(file));
        using (var input = assembly.GetManifestResourceStream("Honoka.ico"))
        using (var copy = new MemoryStream())
        {
            Require(input != null, "No embedded tray icon.");
            input.CopyTo(copy);
            Require(copy.ToArray().SequenceEqual(expected), "Tray icon mismatch.");
        }

        // RT_GROUP_ICON uses resource IDs in place of ICO byte offsets.
        // Load the new EXE as data, never resolve an icon through a shortcut.
        var module = LoadLibraryExW(file, IntPtr.Zero, 0x00000002);
        Require(module != IntPtr.Zero, "Cannot open EXE icons for inspection.");
        try
        {
            int groups = 0;
            byte[] group = null;
            Exception callbackFailure = null;
            EnumName readGroup = delegate(IntPtr m, IntPtr kind, IntPtr name, IntPtr unused)
            {
                try { group = Resource(module, name, 14); groups++; return true; }
                catch (Exception ex) { callbackFailure = ex; return false; }
            };
            bool ok = EnumResourceNamesW(module, new IntPtr(14), readGroup, IntPtr.Zero);
            if (callbackFailure != null) throw callbackFailure;
            Require(ok && groups == 1 && group != null && group.Length >= 6 + sizes.Length * 14 &&
                BitConverter.ToUInt16(group, 4) == sizes.Length, "Unexpected number of EXE icons.");

            var matched = new HashSet<int>();
            for (int i = 0; i < sizes.Length; i++)
            {
                int p = 6 + i * 14;
                int n = group[p] == 0 ? 256 : group[p];
                int frame = Array.IndexOf(sizes, n);
                Require(frame >= 0 && matched.Add(n) && group[p] == group[p + 1], "Incorrect EXE icon sizes.");
                int q = 6 + 16 * frame;
                int offset = BitConverter.ToInt32(expected, q + 12);
                int length = BitConverter.ToInt32(expected, q + 8);
                int id = BitConverter.ToUInt16(group, p + 12);
                var actual = Resource(module, new IntPtr(id), 3);
                Require(actual.Length == length && actual.SequenceEqual(expected.Skip(offset).Take(length)),
                    "Wrong file icon at " + n + "px. Build stopped.");
            }
        }
        finally { FreeLibrary(module); }
    }
}
