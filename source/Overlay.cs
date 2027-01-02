using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Globalization;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FuruyoniReference {
internal static class UiLang {
    internal static readonly string[] Codes={"ko","ja","en","zh-Hans","zh-Hant"};
    internal static readonly string[] Display={"한국어","日本語","English","简体中文","繁體中文"};
    internal static readonly string[] Fonts={"Malgun Gothic","Yu Gothic UI","Segoe UI","Microsoft YaHei UI","Microsoft JhengHei UI"};
    internal static readonly Dictionary<string,string[]> Labels=new Dictionary<string,string[]>(StringComparer.Ordinal);
    static int index;
    internal static string Code {
        get { return Codes[index]; }
        set { index=Array.IndexOf(Codes,value);if(index<0)index=2; }
    }
    internal static string FontFamily {get{return Fonts[index];}}
    internal static string Local(string[] values){return values[index];}
    internal static string Preference(string name){
        string s=(name??"").Trim().Replace('_','-').ToLowerInvariant();
        if(s=="ko" || s=="ja" || s=="en")return s;
        if(s=="zh-hans"||s=="zh-chs"||s=="zh-cn"||s=="zh-sg")return "zh-Hans";
        if(s=="zh-hant"||s=="zh-cht"||s=="zh-tw"||s=="zh-hk"||s=="zh-mo")return "zh-Hant";
        return "";
    }
    internal static string Resolve(string preference,string system){
        string p=Preference(preference);
        if(p!="")return p;
        string[] parts=(system??"").Replace('_','-').ToLowerInvariant().Split('-');
        if(parts[0]=="ko" || parts[0]=="ja")return parts[0];
        if(parts[0]!="zh")return "en";
        if(parts.Contains("hant") || parts.Contains("cht"))return "zh-Hant";
        if(parts.Contains("hans") || parts.Contains("chs"))return "zh-Hans";
        return parts.Any(x=>x=="tw"||x=="hk"||x=="mo")?"zh-Hant":"zh-Hans";
    }
    internal static string Label(string key){
        string[] value;
        if(Labels.TryGetValue(key,out value))return Local(value);
        if(key=="error.start")return "Could not start.";
        if(key=="title")return "Furuyoni Table";
        if(key.StartsWith("납 ",StringComparison.Ordinal))return Label("납")+key.Substring(1);
        return key;
    }
    internal static string Unknown {get{return Label("미확인");}}
    internal static bool Test(Catalog catalog){
        if(Resolve("","zh-CN")!="zh-Hans" || Resolve("","zh-SG")!="zh-Hans" ||
           Resolve("","zh-TW")!="zh-Hant" || Resolve("","zh-MO")!="zh-Hant" ||
           Resolve("","zh-HK")!="zh-Hant" || Resolve("","zh-Hans-HK")!="zh-Hans" ||
           Resolve("","zh-Hant-CN")!="zh-Hant" || Resolve("zh-Hant","zh-CN")!="zh-Hant" ||
           Resolve("","ja-JP")!="ja" || Resolve("bad","ko-KR")!="ko" || Resolve("","it-IT")!="en")return false;
        if(catalog.Forms.Count!=55 || catalog.Forms.SelectMany(f=>f.Cards).Select(c=>c.Id).Distinct().Count()!=479)return false;
        if(Labels.Count<40 || Labels.Values.Any(v=>v.Length!=Codes.Length||v.Any(String.IsNullOrWhiteSpace)))return false;
        string previous=Code;
        try {
            foreach(var lang in Codes){
                Code=lang;
                var settings=new SavedState{Language=lang,Scale=100};
                var again=SavedState.Parse(settings.Lines());
                if(again.Language!=lang||again.Scale!=100)return false;
                foreach(var form in catalog.Forms){
                    if(form.Cards.Any(c=>!c.Id.StartsWith(form.EditionKey=="재연 1-2"?"RE-":"NA-",StringComparison.Ordinal)))return false;
                    if(String.IsNullOrWhiteSpace(form.Name)||String.IsNullOrWhiteSpace(form.Edition))return false;
                    foreach(var card in form.Cards){
                        if(String.IsNullOrWhiteSpace(card.Name)||String.IsNullOrWhiteSpace(card.Effect)||
                           (card.Effects[0]=="—")!=(card.Effect=="—"))return false;
                    }
                }
            }
            return true;
        } finally {Code=previous;}
    }
}

internal sealed class Card {
    public string Id,Group,Kind,Range,Damage,Resource;
    internal string[] Names,Effects;
    public string Name {get{return UiLang.Local(Names);}}
    public string Effect {get{return UiLang.Local(Effects);}}
    public bool Normal { get { return Group == "통상패"; } }
    public bool Special { get { return Group == "비장패"; } }
}
internal sealed class Goddess {
    public string Id;
    internal string[] Names;
    internal string EditionKey;
    public string Name {get{return UiLang.Local(Names);}}
    public string Edition {get{return UiLang.Label(EditionKey);}}
    public List<Card> Cards = new List<Card>();
    public override string ToString() { return Name + "  ·  " + Edition; }
}
internal sealed class Catalog {
    public List<Goddess> Forms = new List<Goddess>();
    public Dictionary<string,Goddess> ById = new Dictionary<string,Goddess>();
    public List<Face> Faces = new List<Face>();
    public List<KeyValuePair<string,byte[]>> Fixtures = new List<KeyValuePair<string,byte[]>>();
    public Catalog(bool loadFixtures=false) {
        using (Stream stream = typeof(Catalog).Assembly.GetManifestResourceStream("catalog.tsv"))
        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8)) {
            string line;
            while ((line = reader.ReadLine()) != null) {
                if(!loadFixtures && line.StartsWith("T\t",StringComparison.Ordinal))continue;
                string[] p = line.Split('\t');
                switch(p[0]) {
                    case "L": UiLang.Labels[p[1]]=p.Skip(2).ToArray();break;
                    case "F":
                        Goddess f=new Goddess{Id=p[1],Names=new[]{p[2],p[4],p[5],p[6],p[7]},EditionKey=p[3]};
                        Forms.Add(f); ById.Add(f.Id, f); break;
                    case "C":
                        ById[p[1]].Cards.Add(new Card{Id=p[2],Group=p[3],Names=new[]{p[4],p[10],p[11],p[14],p[15]},
                            Kind=p[5],Range=p[6],Damage=p[7],Resource=p[8],Effects=new[]{p[9],p[12],p[13],p[16],p[17]}}); break;
                    case "P":
                        byte[] sample = Convert.FromBase64String(p[4]);
                        Faces.Add(new Face(p[2], sample)); break;
                    case "T":
                        Fixtures.Add(new KeyValuePair<string,byte[]>(p[1],Convert.FromBase64String(p[2]))); break;
                }
            }
        }
    }
}
internal static class Win {
    internal const int WM_MOUSEACTIVATE=0x21, WM_NCHITTEST=0x84;
    internal const int ExTopmost=8;
    internal const int ExNoActivate=0x08000000, ExToolWindow=0x80, ExLayered=0x80000, ExTransparent=0x20;
    internal const string ToolbarTitle="후루요니 요약표 · 상대 여신 참조";
    internal static readonly uint ShowSheetMessage=RegisterWindowMessage("Furuyoni.ReferenceSheets.Overlay.Open.10");
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] internal struct Pt {
        public int X,Y;
        public Pt(int x,int y){X=x;Y=y;}
    }
    internal delegate bool EnumCallback(IntPtr w,IntPtr state);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback,IntPtr state);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr w,uint cmd);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr w,uint flag);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w,out Rect r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr w,ref Pt p);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] internal static extern int GetWindowLong(IntPtr w,int index);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
    [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int awareness);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(uint processId);
    [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr w,int cmd);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pt point);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string text);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr w,uint msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Pt point);
    internal static void FlushDesktop(){try{DwmFlush();}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
    internal static bool Foreground(IntPtr w){
        if(w==IntPtr.Zero||IsIconic(w)||!IsWindowVisible(w))return false;
        IntPtr fg=GetForegroundWindow();
        return fg!=IntPtr.Zero && (fg==w || GetAncestor(fg,2)==w || GetAncestor(fg,3)==w ||
            ProcessId(fg)==ProcessId(w));
    }
    internal static bool Uncovered(IntPtr game,Rectangle r){
        int[] xs={r.Left+1,r.Left+r.Width/2,r.Right-2},ys={r.Top+1,r.Top+r.Height/2,r.Bottom-2};
        foreach(int x in xs)foreach(int y in ys){
            IntPtr at=WindowFromPoint(new Pt(x,y));
            if(at!=game && (at==IntPtr.Zero || GetAncestor(at,2)!=game))return false;
        }
        return true;
    }
    internal static Rectangle Fit16x9(Rectangle r){
        if(r.Width<320||r.Height<180)return Rectangle.Empty;
        double scale=Math.Min(r.Width/1920.0,r.Height/1080.0);
        int w=(int)Math.Round(1920*scale),h=(int)Math.Round(1080*scale);
        return new Rectangle(r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);
    }
    internal static Rectangle Viewport(IntPtr w){
        Rect r;Pt p=new Pt();
        if(w==IntPtr.Zero||!GetClientRect(w,out r)||!ClientToScreen(w,ref p))return Rectangle.Empty;
        return Fit16x9(new Rectangle(p.X,p.Y,r.Right-r.Left,r.Bottom-r.Top));
    }
    internal static Rectangle Map(Rectangle v,double x,double y,double w,double h){
        return new Rectangle(v.X+(int)Math.Round(x*v.Width/1920),v.Y+(int)Math.Round(y*v.Height/1080),
            Math.Max(1,(int)Math.Round(w*v.Width/1920)),Math.Max(1,(int)Math.Round(h*v.Height/1080)));
    }
    internal static uint ProcessId(IntPtr window){
        uint pid;GetWindowThreadProcessId(window,out pid);return pid;
    }
    static bool Suitable(IntPtr window){
        Rect client;
        return window!=IntPtr.Zero && IsWindowVisible(window) && GetClientRect(window,out client) &&
            (IsIconic(window) || (client.Right>=320 && client.Bottom>=180));
    }
    static bool UnityGameTitle(IntPtr window){
        var cls=new StringBuilder(96);GetClassName(window,cls,cls.Capacity);
        if(!String.Equals(cls.ToString(),"UnityWndClass",StringComparison.OrdinalIgnoreCase))return false;
        var title=new StringBuilder(256);GetWindowText(window,title,title.Capacity);
        string name=title.ToString().ToLowerInvariant();
        return name.Contains("furuyoni") || name.Contains("sakura arms") || name.Contains("桜降る代") ||
            name.Contains("散樱乱武") || name.Contains("散櫻亂武") ||
            name.Contains("후루요니") || name.Contains("벚꽃 내리는 시대") || name.Contains("벚꽃결투") || name.Contains("벚꽃 결투");
    }
    static bool HasGameExecutable(IntPtr window){
        try {using(var proc=System.Diagnostics.Process.GetProcessById((int)ProcessId(window))){
            string name=proc.ProcessName.Replace("_","").Replace(" ","").Replace("-","").ToLowerInvariant();
            return name=="furuyonidigital" || name=="furuyoni";
        }} catch(ArgumentException){}catch(InvalidOperationException){}catch(Win32Exception){}
        return false;
    }
    internal static IntPtr LocateGame(IntPtr known,uint trackedPid,bool searchDesktop){
        IntPtr foreground=GetForegroundWindow();
        if(foreground!=IntPtr.Zero)foreground=GetAncestor(foreground,2);
        if(known!=IntPtr.Zero && IsWindow(known) && trackedPid==ProcessId(known) && Suitable(known)){
            if(foreground!=known && foreground!=IntPtr.Zero && ProcessId(foreground)==trackedPid &&
               Suitable(foreground) && GetWindow(foreground,4)==IntPtr.Zero && UnityGameTitle(foreground))return foreground;
            return known;
        }
        if(Suitable(foreground) && (ProcessId(foreground)==trackedPid || UnityGameTitle(foreground) || HasGameExecutable(foreground)))return foreground;
        if(!searchDesktop)return IntPtr.Zero;
        var candidates=new HashSet<uint>();
        if(trackedPid!=0)candidates.Add(trackedPid);
        foreach(string name in new string[]{"furuyoni_digital","Furuyoni Digital","FuruyoniDigital","Furuyoni"}){
            foreach(var p in System.Diagnostics.Process.GetProcessesByName(name)){
                using(p)candidates.Add((uint)p.Id);
            }
        }
        IntPtr found=IntPtr.Zero;
        EnumWindows(delegate(IntPtr w,IntPtr ignored){
            if(!Suitable(w) || GetWindow(w,4)!=IntPtr.Zero)return true;
            if(!candidates.Contains(ProcessId(w)) && !UnityGameTitle(w))return true;
            found=w;return false;
        },IntPtr.Zero);
        return found;
    }
    internal static void RaiseWithoutFocus(IntPtr window){
        // No movement, size change, activation or owner reordering.
        IntPtr rank=(GetWindowLong(window,-20)&ExTopmost)!=0?IntPtr.Zero:new IntPtr(-1);
        SetWindowPos(window,rank,0,0,0,0,0x0213);
    }
    internal static bool AboveGame(IntPtr window,IntPtr game){
        if((GetWindowLong(window,-20)&ExTopmost)==0)return false;
        if((GetWindowLong(game,-20)&ExTopmost)==0)return true;
        IntPtr cursor=window;
        for(int i=0;i<256;i++){
            cursor=GetWindow(cursor,3); // GW_HWNDPREV, upwards in the z-order
            if(cursor==IntPtr.Zero)return true;
            if(cursor==game)return false;
        }
        return false;
    }
    internal static void Dpi(){
        try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}catch(EntryPointNotFoundException){}
        try{if(SetProcessDpiAwareness(2)==0)return;}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        try{SetProcessDPIAware();}catch(EntryPointNotFoundException){}
    }
}

internal static class PortraitGrid {
    internal static readonly Point[] Points;
    internal static readonly int[] All, Coarse, Mirror;

    static PortraitGrid() {
        var points = new List<Point>();
        var coarse = new List<int>();
        for (int y = -8; y <= 8; y++) {
            for (int x = -8; x <= 8; x++) {
                if (Math.Abs(x) + Math.Abs(y) > 9) continue;
                if (x % 2 == 0 && y % 2 == 0) coarse.Add(points.Count);
                points.Add(new Point(x, y));
            }
        }
        Points = points.ToArray();
        All = Enumerable.Range(0, Points.Length).ToArray();
        Coarse = coarse.ToArray();
        Mirror = points.Select(p => points.IndexOf(new Point(-p.X, p.Y))).ToArray();
    }
}

internal sealed class PortraitSignature {
    readonly double[] light, redGreen, blueGreen;
    internal double Deviation { get; private set; }

    internal PortraitSignature(int count) {
        light = new double[count];
        redGreen = new double[count];
        blueGreen = new double[count];
    }
    internal PortraitSignature(byte[] rgb, int[] indices, bool mirror) : this(indices.Length) {
        for (int i = 0; i < indices.Length; i++) {
            int k = indices[i];
            int p = 3 * (mirror ? PortraitGrid.Mirror[k] : k);
            Set(i, rgb[p], rgb[p + 1], rgb[p + 2]);
        }
        Normalize();
    }
    void Set(int i, double r, double g, double b) {
        light[i] = .299 * r + .587 * g + .114 * b;
        redGreen[i] = r - g;
        blueGreen[i] = b - g;
    }
    void Normalize() {
        int n = light.Length;
        double mean = 0, squares = 0;
        for (int i = 0; i < n; i++) mean += light[i];
        mean /= n;
        for (int i = 0; i < n; i++) {
            light[i] -= mean;
            squares += light[i] * light[i];
        }
        Deviation = Math.Sqrt(squares / n);
        if (squares == 0) return;
        double inv = 1.0 / Math.Sqrt(squares);
        for (int i = 0; i < n; i++) light[i] *= inv;
    }
    internal void Sample(byte[] frame, int[] indices, double step, double dx, double dy) {
        for (int i = 0; i < indices.Length; i++) {
            Point p = PortraitGrid.Points[indices[i]];
            double x = Math.Max(0, Math.Min(95, 47.5 + dx + step * p.X));
            double y = Math.Max(0, Math.Min(95, 47.5 + dy + step * p.Y));
            int x0 = (int)x, y0 = (int)y, x1 = Math.Min(95, x0 + 1), y1 = Math.Min(95, y0 + 1);
            int a = (96 * y0 + x0) * 3, b = (96 * y0 + x1) * 3;
            int c = (96 * y1 + x0) * 3, d = (96 * y1 + x1) * 3;
            double u = x - x0, v = y - y0;
            double wa = (1-u)*(1-v), wb = u*(1-v), wc = (1-u)*v, wd = u*v;
            Set(i, wa*frame[a] + wb*frame[b] + wc*frame[c] + wd*frame[d],
                   wa*frame[a+1] + wb*frame[b+1] + wc*frame[c+1] + wd*frame[d+1],
                   wa*frame[a+2] + wb*frame[b+2] + wc*frame[c+2] + wd*frame[d+2]);
        }
        Normalize();
    }
    internal double Compare(PortraitSignature reference) {
        double dot = 0, error = 0;
        double gain = Math.Max(.45, Math.Min(1.75, Deviation / Math.Max(1, reference.Deviation)));
        for (int i = 0; i < light.Length; i++) {
            dot += light[i] * reference.light[i];
            double delta = Math.Abs(redGreen[i] - gain * reference.redGreen[i]) +
                           Math.Abs(blueGreen[i] - gain * reference.blueGreen[i]);
            error += Math.Min(120, delta);
        }
        return .86 * dot + .14 * (1 - error / (90 * light.Length));
    }
}

internal sealed class FaceView {
    internal readonly string Key;
    internal readonly PortraitSignature Coarse, Fine;
    internal FaceView(string key, byte[] rgb, bool mirror) {
        Key = key;
        Coarse = new PortraitSignature(rgb, PortraitGrid.Coarse, mirror);
        Fine = new PortraitSignature(rgb, PortraitGrid.All, mirror);
    }
}
internal sealed class Face {
    internal readonly string Key;
    internal readonly FaceView[] Views;
    internal Face(string key, byte[] rgb) {
        if (rgb.Length != 3 * PortraitGrid.Points.Length)
            throw new InvalidDataException(UiLang.Label("error.face"));
        Key = key;
        Views = new[] { new FaceView(key, rgb, false), new FaceView(key, rgb, true) };
    }
}
internal sealed class Match {
    internal string Key;
    internal double Score, Gap;
    internal bool Confident { get { return Key != null && Score >= .72 && Gap >= .055; } }
}
internal static class Vision {
    struct Peak {
        internal int View;
        internal double Score, Step, X, Y;
    }
    // A 5 x 5 mean suppresses pixel-grid and compression differences in the small HUD portraits.
    static byte[] Smooth(byte[] rgb) {
        const int pitch = 97 * 3;
        var integral = new int[97 * pitch];
        for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++) {
            int src = (y * 96 + x) * 3, dst = (y + 1) * pitch + (x + 1) * 3;
            for (int c = 0; c < 3; c++, dst++)
                integral[dst] = rgb[src+c] + integral[dst-3] + integral[dst-pitch] - integral[dst-pitch-3];
        }
        var smooth = new byte[rgb.Length];
        for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++) {
            int left = Math.Max(0, x-2), right = Math.Min(96, x+3);
            int top = Math.Max(0, y-2), bottom = Math.Min(96, y+3);
            int area = (right-left) * (bottom-top);
            for (int c = 0; c < 3; c++) {
                int sum = integral[bottom*pitch + 3*right+c] - integral[bottom*pitch + 3*left+c]
                        - integral[top*pitch + 3*right+c] + integral[top*pitch + 3*left+c];
                smooth[3*(y*96+x)+c] = (byte)((sum + area/2) / area);
            }
        }
        return smooth;
    }
    static void RecordBest(Dictionary<string,double> scores, string key, double score) {
        double previous;
        if (!scores.TryGetValue(key, out previous) || score > previous) scores[key] = score;
    }
    static Match Rank(Dictionary<string,double> scores) {
        if (scores.Count < 2) return new Match();
        var best = scores.OrderByDescending(s => s.Value).Take(2).ToArray();
        return new Match { Key=best[0].Key, Score=best[0].Value, Gap=best[0].Value-best[1].Value };
    }
    static void Refine(byte[] rgb, FaceView view, PortraitSignature sample,
                       Peak origin, double spanDelta, double posDelta, ref Peak best) {
        for (int s = -1; s <= 1; s++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
            double step=origin.Step+s*spanDelta, dx=origin.X+x*posDelta, dy=origin.Y+y*posDelta;
            sample.Sample(rgb, PortraitGrid.All, step, dx, dy);
            if (sample.Deviation < 8) continue;
            double score=sample.Compare(view.Fine);
            if (score>best.Score) best=new Peak { View=origin.View, Score=score, Step=step, X=dx, Y=dy };
        }
    }
    internal static Match Identify(List<Face> faces, byte[] data) {
        if (data == null || data.Length != 96*96*3 || faces.Count == 0) return new Match();
        byte[] smooth = Smooth(data);
        var views = faces.SelectMany(f => f.Views).ToArray();
        var fine = new PortraitSignature(PortraitGrid.All.Length);
        var scores = new Dictionary<string,double>();
        fine.Sample(smooth, PortraitGrid.All, 4, 0, 0);
        if (fine.Deviation >= 8) {
            foreach (FaceView v in views) RecordBest(scores, v.Key, fine.Compare(v.Fine));
            var centered = Rank(scores);
            if (centered.Score >= .92 && centered.Gap >= .14) return centered;
        }

        var coarse = new PortraitSignature(PortraitGrid.Coarse.Length);
        var peaks = new Peak[views.Length];
        for (int i = 0; i < peaks.Length; i++) peaks[i].Score = double.NegativeInfinity;
        foreach (double step in new double[] { 3.2, 3.8, 4.4, 5.0 }) {
            for (int y = -9; y <= 9; y += 3) for (int x = -9; x <= 9; x += 3) {
                coarse.Sample(smooth, PortraitGrid.Coarse, step, x, y);
                if (coarse.Deviation < 8) continue;
                for (int i = 0; i < views.Length; i++) {
                    double score = coarse.Compare(views[i].Coarse);
                    if (score > peaks[i].Score)
                        peaks[i] = new Peak { View=i, Score=score, Step=step, X=x, Y=y };
                }
            }
        }
        scores.Clear();
        foreach (Peak candidate in peaks.OrderByDescending(p => p.Score).Take(10)) {
            if (double.IsNegativeInfinity(candidate.Score)) break;
            FaceView view = views[candidate.View];
            Peak fit = new Peak { Score=double.NegativeInfinity };
            Refine(smooth, view, fine, candidate, .3, 1.5, ref fit);
            if (double.IsNegativeInfinity(fit.Score)) continue;
            Peak origin = fit;
            Refine(smooth, view, fine, origin, .13, .65, ref fit);
            RecordBest(scores,view.Key,fit.Score);
        }
        return Rank(scores);
    }
    internal static Rectangle[] Portraits(Rectangle view){
        return new Rectangle[]{Win.Map(view,1474,66,118,118),Win.Map(view,1524,197,118,118)};
    }
    internal static Rectangle CaptureBounds(Rectangle view){
        var boxes=Portraits(view);
        return Rectangle.Union(boxes[0],boxes[1]);
    }
    internal static byte[][] CapturePair(IntPtr game,Rectangle view,Rectangle region){
        var boxes=Portraits(view);
        if(!Win.Foreground(game)||Win.Viewport(game)!=view||boxes.Any(b=>b.Width<8||b.Height<8||!Win.Uncovered(game,b)))
            return null;
        using(var frame=new Bitmap(region.Width,region.Height,PixelFormat.Format24bppRgb)){
            using(Graphics g=Graphics.FromImage(frame))
                g.CopyFromScreen(region.Location,Point.Empty,region.Size,CopyPixelOperation.SourceCopy);
            if(!Win.Foreground(game)||Win.Viewport(game)!=view)return null;
            for(int i=0;i<boxes.Length;i++)
                boxes[i].Offset(-region.X,-region.Y);
            return new byte[][]{ReadPortrait(frame,boxes[0]),ReadPortrait(frame,boxes[1])};
        }
    }
    internal static byte[] ReadPortrait(Bitmap frame,Rectangle r){
        var bits=frame.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
        try{
            int stride=r.Width*3;byte[] raw=new byte[stride*r.Height];
            for(int y=0;y<r.Height;y++)Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),raw,y*stride,stride);
            var dst=new byte[96*96*3];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                double sx=Math.Max(0,Math.Min(r.Width-1,(x+.5)*r.Width/96-.5));
                double sy=Math.Max(0,Math.Min(r.Height-1,(y+.5)*r.Height/96-.5));
                int x0=(int)sx,y0=(int)sy,x1=Math.Min(x0+1,r.Width-1),y1=Math.Min(y0+1,r.Height-1);
                double u=sx-x0,v=sy-y0;
                for(int c=0;c<3;c++){
                    int k=2-c;
                    double a=raw[y0*stride+3*x0+k]*(1-u)+raw[y0*stride+3*x1+k]*u;
                    double b=raw[y1*stride+3*x0+k]*(1-u)+raw[y1*stride+3*x1+k]*u;
                    dst[(y*96+x)*3+c]=(byte)Math.Floor(a*(1-v)+b*v+.5);
                }
            }
            return dst;
        } finally {frame.UnlockBits(bits);}
    }
}

internal static class Style {
    internal static readonly Color Back=Color.FromArgb(246,244,238);
    internal static Font Font(float size,bool bold) { return new Font(UiLang.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel); }
    internal static void Fill(Graphics g, Rectangle r, Color c) {using(Brush b=new SolidBrush(c))g.FillRectangle(b,r);}
    internal static void TextAt(Graphics g,string s,Font f,Color color,Rectangle r,bool right) {
        if(r.Width<=0||r.Height<=0)return;
        TextRenderer.DrawText(g,s,f,r,color,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|
            TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|(right?TextFormatFlags.Right:TextFormatFlags.Left));
    }

}
internal class Glass : Form {
    internal Glass() {
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual; ShowInTaskbar=false; TopMost=true;
        BackColor=Style.Back; Opacity=.96; AutoScaleMode=AutoScaleMode.None;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected virtual bool InputPassesThrough { get { return true; } }
    protected override bool ShowWithoutActivation { get {return true;} }
    protected override CreateParams CreateParams {
        get {
            var p=base.CreateParams;
            p.ExStyle|=Win.ExNoActivate|Win.ExToolWindow;
            if(InputPassesThrough)p.ExStyle|=Win.ExLayered|Win.ExTransparent;
            return p;
        }
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==Win.WM_MOUSEACTIVATE){m.Result=new IntPtr(3);return;}
        if(InputPassesThrough && m.Msg==Win.WM_NCHITTEST){m.Result=new IntPtr(-1);return;}
        base.WndProc(ref m);
    }
    internal void Place(Rectangle r) {
        if(r.Width<=0||r.Height<=0)return;
        if(Bounds!=r)Bounds=r;
        if(!Visible){Show();Win.RaiseWithoutFocus(Handle);}
    }
}
internal sealed class PaperRow {
    internal Card Card;
    internal string Cost,Stats,Text;
    internal string[] Kinds;
    internal int[] KindWidths;
    internal int Band,Mark,HeaderHeight,TextHeight,Divider,Height,Left,Top;
}

internal sealed class Sheet : IDisposable {
    internal const int ReferenceWidth=299; // Width of the previous medium sheet at 1920 x 1080.
    readonly float mediumPixels;
    internal Goddess Selection {get;private set;}
    internal float DisplayTextPixels {get;private set;}
    string notice=UiLang.Unknown;
    Bitmap image;
    readonly Color ink=Color.FromArgb(35,34,32), belt=Color.FromArgb(47,47,45),
        paper=Color.FromArgb(243,242,237), stripe=Color.FromArgb(229,228,222);
    const TextFormatFlags BaseFlags=TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding;
    const TextFormatFlags Wrap=BaseFlags|TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl;
    const TextFormatFlags OneLine=BaseFlags|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
    Size lastArea,actualSize;
    int lastPercent;

    internal Bitmap Image {get{return image;}}
    internal Sheet(float mediumPixels){this.mediumPixels=mediumPixels;}
    internal void SelectCardPool(Goddess goddess,string message){
        if(Selection==goddess && notice==message)return;
        Selection=goddess;notice=message;
        DropCache();
    }
    internal void DropCache(){
        if(image!=null){image.Dispose();image=null;}
        actualSize=Size.Empty;
    }
    internal static Color KindColor(string kind){
        switch(kind){
            case "공격":return Color.FromArgb(242,140,134);
            case "행동":return Color.FromArgb(145,197,245);
            case "부여":return Color.FromArgb(152,214,161);
            case "전력":return Color.FromArgb(247,216,119);
            case "대응":return Color.FromArgb(216,188,238);
            default:return Color.FromArgb(217,217,211);
        }
    }
    static int TextWidth(Graphics g,string text,Font font){
        return String.IsNullOrEmpty(text)?0:TextRenderer.MeasureText(g,text,font,new Size(8192,200),BaseFlags|TextFormatFlags.SingleLine).Width;
    }
    static int TextHeight(Graphics g,string text,Font font,int width){
        return String.IsNullOrEmpty(text)?0:TextRenderer.MeasureText(g,text,font,new Size(Math.Max(1,width),4096),Wrap).Height;
    }
    static string Stats(Card c,string[] resources){
        var parts=new List<string>();
        if(c.Damage!="—")parts.Add(UiLang.Label("피해")+" "+c.Damage);
        if(c.Range!="—")parts.Add(UiLang.Label("간격")+" "+c.Range);
        parts.AddRange(resources.Where(p=>p!="—"&&!p.StartsWith("소비 ")).Select(UiLang.Label));
        if(!c.Normal&&!c.Special)parts.Add(UiLang.Label(c.Group));
        return String.Join("  ",parts);
    }
    static List<PaperRow> Rows(Graphics g,Goddess goddess,int width,float px,bool reference=false){
        int pad=PaddingFor(px),gap=pad+1;
        var rows=new List<PaperRow>();string previous=null;
        using(Font body=Style.Font(px,false))using(Font bold=Style.Font(px,true))using(Font small=Style.Font(Math.Max(7,px*.90f),false)){
            int inner=width-2*pad,usable=inner-gap,cap=usable*67/100;
            int tagHeight=TextHeight(g,UiLang.Label("공격"),small,inner)+2;
            foreach(Card card in goddess.Cards){
                string[] resources=card.Resource.Split(new string[]{" · "},StringSplitOptions.RemoveEmptyEntries);
                string cost=resources.FirstOrDefault(p=>p.StartsWith("소비 "));
                var row=new PaperRow{Card=card,Cost=cost==null?"":UiLang.Label(cost.Substring(3)),Divider=previous!=null&&previous!=card.Group?1:0};
                row.Mark=row.Cost.Length==0?0:Math.Max((int)Math.Ceiling(px*1.6),TextWidth(g,row.Cost,small)+2*pad+4);
                string stats=Stats(card,resources);
                row.Kinds=card.Kind.Split(new string[]{" · "},StringSplitOptions.RemoveEmptyEntries);
                row.KindWidths=row.Kinds.Select(k=>TextWidth(g,UiLang.Label(k),small)+2*pad).ToArray();
                int tags=row.KindWidths.Sum()+Math.Max(0,row.Kinds.Length-1)*2;
                string kind=String.Join("/",row.Kinds.Select(UiLang.Label).ToArray()),fullMeta=stats.Length==0?kind:kind+"  "+stats;
                int preferred=Math.Min(cap,Math.Max(usable/5,TextWidth(g,card.Name,bold)+row.Mark+4*pad));
                int all=reference?TextWidth(g,fullMeta,small):tags+(stats.Length==0?0:gap+TextWidth(g,stats,small));
                bool inline=all<=usable-preferred;
                row.Stats=inline?stats:"";
                string effect=card.Effect=="—"?"":card.Effect;
                row.Text=inline||stats.Length==0?effect:effect.Length==0?stats:stats+"  ·  "+effect;
                string meta=inline?fullMeta:kind;
                int metaWidth=reference?TextWidth(g,meta,small):inline?all:tags;
                int spare=usable-metaWidth;
                row.Band=Math.Min(cap,Math.Max(preferred,Math.Min(usable/2,spare)));
                if(!reference)row.Band=Math.Min(row.Band,Math.Max(1,spare));
                int metaHeight=reference?TextHeight(g,meta,small,usable-row.Band):tagHeight;
                row.HeaderHeight=Math.Max(TextHeight(g,card.Name,bold,row.Band-row.Mark-4*pad),metaHeight)+2;
                row.TextHeight=TextHeight(g,row.Text,body,inner-2*pad);
                row.Height=row.Divider+row.HeaderHeight+row.TextHeight+1;
                previous=card.Group;rows.Add(row);
            }
        }
        return rows;
    }
    static int PaddingFor(float px){return Math.Max(2,(int)Math.Round(px*.20));}

    internal static float MeasureYukihiMedium(Goddess original){
        // Sample only plain Yukihi with the old 299 x 576 medium layout.
        // All selections use this one text size.
        using(var sample=new Bitmap(1,1))using(var g=Graphics.FromImage(sample)){
            float px=ReferenceWidth/19.5f;
            for(;;){
                int height=Rows(g,original,ReferenceWidth,px,true).Sum(r=>r.Height);
                if(height<=576 || px<=7)return px*(float)Math.Min(1.0,576.0/Math.Max(1,height));
                px=Math.Max(7,px-.5f);
            }
        }
    }
    void DrawRow(Graphics g,PaperRow row,int width,int pad,bool tint,Font body,Font bold,Font small,Brush dark,Pen rule){
        int left=row.Left,y=row.Top,x=left+pad,right=x+row.Band,nh=row.HeaderHeight;
        if(tint)Style.Fill(g,new Rectangle(left,y,width,row.Height),stripe);
        if(row.Divider!=0){g.DrawLine(Pens.DimGray,left,y,left+width-1,y);y++;}
        int mid=y+nh/2;
        g.FillPolygon(dark,new Point[]{new Point(x,mid),new Point(x+pad,y),new Point(right-pad,y),new Point(right,mid),
            new Point(right-pad,y+nh-1),new Point(x+pad,y+nh-1)});
        if(row.Mark>0){
            int mx=x+row.Mark/2,rx=Math.Max(3,row.Mark/2-1),ry=Math.Max(3,nh/2-1);
            Point[] diamond={new Point(mx,mid-ry),new Point(mx+rx,mid),new Point(mx,mid+ry),new Point(mx-rx,mid)};
            g.FillPolygon(Brushes.WhiteSmoke,diamond);g.DrawPolygon(Pens.Black,diamond);
            TextRenderer.DrawText(g,row.Cost,small,new Rectangle(x,y,row.Mark,nh),ink,OneLine|TextFormatFlags.HorizontalCenter);
        }
        TextRenderer.DrawText(g,row.Card.Name,bold,new Rectangle(x+row.Mark+2*pad,y+1,row.Band-row.Mark-4*pad,nh-2),Color.White,Wrap);
        int tagX=right+pad+1,tagH=TextHeight(g,UiLang.Label("공격"),small,width)+2;
        for(int i=0;i<row.Kinds.Length;i++){
            var bounds=new Rectangle(tagX,mid-tagH/2,row.KindWidths[i],tagH);
            Style.Fill(g,bounds,KindColor(row.Kinds[i]));
            TextRenderer.DrawText(g,UiLang.Label(row.Kinds[i]),small,bounds,Color.FromArgb(30,27,28),OneLine|TextFormatFlags.HorizontalCenter);
            tagX+=bounds.Width+2;
        }
        int statsX=tagX-2+pad+1;
        if(row.Stats.Length>0)
            TextRenderer.DrawText(g,row.Stats,small,new Rectangle(statsX,y,left+width-pad-statsX,nh),ink,OneLine);
        y+=nh;
        if(row.TextHeight>0){
            TextRenderer.DrawText(g,row.Text,body,new Rectangle(left+2*pad,y,width-4*pad,row.TextHeight),ink,Wrap);
            y+=row.TextHeight;
        }
        g.DrawLine(rule,left+pad,y,left+width-pad-1,y);
    }
    static Size Flow(List<PaperRow> rows,int column,int gap,int maxHeight){
        int x=0,y=0,height=1;
        foreach(var row in rows){
            if(y>0 && y+row.Height>maxHeight){x+=column+gap;y=0;}
            row.Left=x;row.Top=y;y+=row.Height;height=Math.Max(height,y);
        }
        return new Size(x+column,height);
    }
    static int FittingHeight(List<PaperRow> rows,int column,int gap,int maxWidth,int target){
        int columns=Math.Max(1,(maxWidth+gap)/(column+gap));
        int low=Math.Max(target,rows.Max(row=>row.Height)),high=Math.Max(low,rows.Sum(row=>row.Height));
        // Only raise the available height when the rows cannot fit across the viewport.
        while(low<high){
            int mid=low+(high-low)/2,y=0,used=1;
            foreach(var row in rows){
                if(y>0 && y+row.Height>mid){used++;y=0;}
                y+=row.Height;
            }
            if(used<=columns)high=mid;else low=mid+1;
        }
        return low;
    }
    Bitmap Render(Size area,double zoom,out Size display){
        // Measure near native resolution; on very small windows use the same downsampling for both sheets.
        double raster=Math.Max(.8,zoom),output=zoom/raster;
        float px=(float)(mediumPixels*raster);
        DisplayTextPixels=(float)(px*output);
        int width=Math.Max(1,(int)Math.Round(ReferenceWidth*raster));
        int maxHeight=Math.Max(1,(int)Math.Floor(area.Height/output));
        int maxWidth=Math.Max(width,(int)Math.Floor((area.Width-2)*.5/output));
        int gap=PaddingFor(px)+1;
        List<PaperRow> rows=null;
        Size canvas;
        using(var measure=new Bitmap(1,1))using(Graphics g=Graphics.FromImage(measure)){
            if(Selection==null){
                using(Font font=Style.Font(px,false))
                    canvas=new Size(width,Math.Max(1,TextHeight(g,notice,font,width-8)+6));
            }else{
                // Let the sheet grow vertically first. Widen only if it exceeds the whole game height.
                int step=Math.Max(16,(int)Math.Round(48*raster));
                for(;;){
                    rows=Rows(g,Selection,width,px);
                    if(rows.Sum(r=>r.Height)<=maxHeight || width==maxWidth)break;
                    width=Math.Min(maxWidth,width+step);
                }
                if(rows.Sum(r=>r.Height)>maxHeight){
                    // A low toolbar leaves less vertical room. Flow onto the same sheet at full text size.
                    int availableWidth=Math.Max(1,(int)Math.Floor(area.Width/output));
                    width=Math.Max(1,Math.Min((int)Math.Round(ReferenceWidth*raster),(availableWidth-gap)/2));
                    rows=Rows(g,Selection,width,px);
                    maxHeight=FittingHeight(rows,width,gap,availableWidth,maxHeight);
                }
                canvas=Flow(rows,width,gap,maxHeight);
            }
        }
        var bmp=new Bitmap(canvas.Width,canvas.Height);
        try{
            using(Graphics g=Graphics.FromImage(bmp))using(Font body=Style.Font(px,false))
            using(Font bold=Style.Font(px,true))using(Font small=Style.Font(Math.Max(7,px*.90f),false))
            using(var dark=new SolidBrush(belt))using(var rule=new Pen(Color.Silver)){
                g.Clear(paper);
                if(rows==null)TextRenderer.DrawText(g,notice,body,new Rectangle(4,3,width-8,canvas.Height-6),ink,Wrap);
                else for(int i=0;i<rows.Count;i++)DrawRow(g,rows[i],width,PaddingFor(px),(i&1)!=0,body,bold,small,dark,rule);
            }
            display=new Size(Math.Max(1,(int)Math.Round(canvas.Width*output)),Math.Max(1,(int)Math.Round(canvas.Height*output)));
            return bmp;
        }catch{bmp.Dispose();throw;}
    }
    internal Size MeasurePaper(Size area,int percent){
        if(image!=null && area==lastArea && percent==lastPercent)return actualSize;
        Size display;
        Bitmap fresh=Render(area,Position.Zoom(area.Width,percent),out display);
        if(image!=null)image.Dispose();
        image=fresh;lastArea=area;lastPercent=percent;actualSize=display;
        return actualSize;
    }
    internal void Draw(Graphics g){
        if(image==null)return;
        if(image.Size==actualSize){g.DrawImageUnscaled(image,Point.Empty);return;}
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.DrawImage(image,new Rectangle(Point.Empty,actualSize),new Rectangle(Point.Empty,image.Size),GraphicsUnit.Pixel);
    }
    public void Dispose(){DropCache();}
}

// Both portraits share this one click-through native window. The two sheets only cache drawing data.
internal sealed class Board : Glass {
    internal Sheet Current {get;private set;}
    Bitmap drawn;
    internal void Display(Sheet sheet,Rectangle bounds){
        bool changed=sheet!=Current || drawn!=sheet.Image;
        Current=sheet;drawn=sheet.Image;
        Place(bounds);
        if(changed)Invalidate();
    }
    internal void Clear(){
        if(Visible)Hide();
        Current=null;drawn=null;
    }
    protected override void OnPaint(PaintEventArgs e){
        if(Current!=null)Current.Draw(e.Graphics);
    }
}

internal sealed class SavedState {
    internal double X=double.NaN,Y=double.NaN;
    internal Point? LastScreenAnchor;
    internal bool GameRelative=true;
    internal const int DefaultScale=120;
    internal int Scale=DefaultScale;
    internal string Language="";  // Empty follows Windows UI culture.
    internal bool HasPosition {get{return !double.IsNaN(X) && !double.IsNaN(Y);}}
    internal static readonly string DefaultPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Furuyoni","ReferenceTable","sheet-position-and-picks.txt");
    static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
    static double ReadFraction(string value){
        double n;
        return double.TryParse(value,NumberStyles.Float,Invariant,out n) && n>=0 && n<=1?n:double.NaN;
    }
    static int ReadScale(string value,string version){
        int number;
        if(!Int32.TryParse(value,NumberStyles.Integer,Invariant,out number))return DefaultScale;
        if(version=="sheet-5" || version=="sheet-6" || version=="sheet-7" || (version=="sheet-8" || version=="sheet-9"))
            return number==80 || number==100 || number==120?number:DefaultScale;
        if(number==80 || number==85 || number==100)return 80;
        if(number==120 || number==140)return version=="sheet-1"?80:number-20;
        return DefaultScale;
    }
    internal static SavedState Parse(string[] lines){
        var s=new SavedState();
        if(lines.Length<1)return s;
        string version=lines[0];
        if(((version=="sheet-8" || version=="sheet-9") && lines.Length>=7) ||
           ((version=="sheet-6" || version=="sheet-7") && lines.Length>=8)){
            s.X=ReadFraction(lines[1]);s.Y=ReadFraction(lines[2]);
            int x,y;
            if(s.HasPosition && Int32.TryParse(lines[3],NumberStyles.Integer,Invariant,out x) &&
               Int32.TryParse(lines[4],NumberStyles.Integer,Invariant,out y))s.LastScreenAnchor=new Point(x,y);
            s.GameRelative=lines[5]=="game";
            int scaleIndex=(version=="sheet-8" || version=="sheet-9")?6:8;
            if(lines.Length>scaleIndex)s.Scale=ReadScale(lines[scaleIndex],version);
            if(scaleIndex==6 && lines.Length>7)s.Language=UiLang.Preference(lines[7]);
        }else if((version=="sheet-4" || version=="sheet-5") && lines.Length>=7){
            // The right-hand toolbar carried the camera in the original two-handle viewer.
            s.X=ReadFraction(lines[3]);s.Y=ReadFraction(lines[4]);
            if(!s.HasPosition){s.X=ReadFraction(lines[1]);s.Y=ReadFraction(lines[2]);}
            if(lines.Length>7)s.Scale=ReadScale(lines[7],version);
        }else if((version=="sheet-1" || version=="sheet-2" || version=="sheet-3") && lines.Length>=5){
            s.X=ReadFraction(lines[1]);s.Y=ReadFraction(lines[2]);
            if(lines.Length>5)s.Scale=ReadScale(lines[5],version);
        }
        if(!s.HasPosition){s.X=s.Y=double.NaN;s.LastScreenAnchor=null;}
        return s;
    }
    internal static SavedState Load(string path){
        try{if(path!=null && File.Exists(path))return Parse(File.ReadAllLines(path,Encoding.UTF8));}
        catch(IOException){}catch(UnauthorizedAccessException){}
        return new SavedState();
    }
    internal Point Anchor(Rectangle view,bool gameView){
        if(HasPosition && LastScreenAnchor.HasValue && (!gameView || !GameRelative)){
            Point p=LastScreenAnchor.Value;
            if(p.X>view.Left && p.X<=view.Right && p.Y>=view.Top && p.Y<view.Bottom)return p;
        }
        return Position.Anchor(view,X,Y);
    }
    internal void Move(Rectangle view,Point anchor,bool gameView){
        if(view.IsEmpty)return;
        X=Math.Max(0,Math.Min(1,(anchor.X-view.Left)/(double)view.Width));
        Y=Math.Max(0,Math.Min(1,(anchor.Y-view.Top)/(double)view.Height));
        LastScreenAnchor=anchor;GameRelative=gameView;
    }
    internal string[] Lines(){
        return new string[]{"sheet-9",X.ToString("R",Invariant),Y.ToString("R",Invariant),
            LastScreenAnchor.HasValue?LastScreenAnchor.Value.X.ToString(Invariant):"",
            LastScreenAnchor.HasValue?LastScreenAnchor.Value.Y.ToString(Invariant):"",
            GameRelative?"game":"desktop",Scale.ToString(Invariant),Language};
    }
    internal void Save(string path){
        if(path==null)return;
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(temp,Lines(),Encoding.UTF8);
            if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
        }catch(IOException){}catch(UnauthorizedAccessException){}
        finally{try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}

internal sealed class Position {
    internal Rectangle Bar,Paper;
    const int Gap=3;
    static int Limit(int v,int lo,int hi){return Math.Max(lo,Math.Min(v,hi));}
    static int BarHeight(Rectangle view){return Limit((int)Math.Round(view.Height*29/1080.0),25,44);}
    static int BarWidth(Rectangle view){return Math.Min(view.Width,BarHeight(view)*11/2);}
    internal static double Zoom(int viewWidth,int percent){return viewWidth/1920.0*percent/100.0;}
    internal static Point Anchor(Rectangle view,double x,double y){
        if(double.IsNaN(x) || double.IsNaN(y))return new Point(view.Left+BarWidth(view),view.Top);
        int right=view.Left+(int)Math.Round(view.Width*x);
        int top=view.Top+(int)Math.Round(view.Height*y);
        return new Point(right,top);
    }
    internal static Size PaperSpace(Rectangle view,Point anchor){
        int usable=Math.Max(1,view.Height-BarHeight(view)-Gap);
        // Let low positions use more columns before moving the handle away from the screen edge.
        int below=usable-Limit(anchor.Y-view.Top,0,usable);
        return new Size(view.Width,Math.Max(Math.Max(1,usable/4),below));
    }
    internal static Position In(Rectangle view,Point anchor,int tallest,Size sheet){
        int h=BarHeight(view),w=BarWidth(view);
        int right=Limit(anchor.X,view.Left+w,view.Right);
        int top=Limit(anchor.Y,view.Top,view.Bottom-h-(tallest>0?Gap+tallest:0));
        var bar=new Rectangle(right-w,top,w,h);
        int paperLeft=bar.Left==view.Left?view.Left:Limit(right-sheet.Width,view.Left,view.Right-sheet.Width);
        var paper=sheet.IsEmpty?Rectangle.Empty:new Rectangle(paperLeft,
            bar.Bottom+Gap,sheet.Width,sheet.Height);
        return new Position{Bar=bar,Paper=paper};
    }
}

internal static class NameplateHover {
    // All goddesses use the same outline, relative to the portrait center at 1920 x 1080.
    static readonly Point[] Centers={new Point(1534,125),new Point(1584,256)};
    const int FaceRadius=65,Shoulder=233,HalfHeight=48,BodyTip=297;

    internal static int Hit(Rectangle view,Point cursor){
        if(!view.Contains(cursor))return -1;
        double unitX=1920.0/view.Width,unitY=1080.0/view.Height;
        double x=(cursor.X-view.Left)*unitX,y=(cursor.Y-view.Top)*unitY;
        // Treat a pixel touching an edge as inside, including after DPI or letterbox scaling.
        double halfX=unitX*.5,halfY=unitY*.5;
        for(int slot=0;slot<Centers.Length;slot++){
            double dx=x-Centers[slot].X,dy=Math.Max(0,Math.Abs(y-Centers[slot].Y)-halfY);
            if(dy>FaceRadius)continue;
            if(Math.Max(0,Math.Abs(dx)-halfX)+dy<=FaceRadius)return slot;
            if(dy<=HalfHeight && dx>=-halfX && dx-halfX<=BodyTip-(BodyTip-Shoulder)*dy/HalfHeight)return slot;
        }
        return -1;
    }
}

internal enum ToolPart { None, Grip, Duel, Close }

internal sealed class HandleBar : Glass {
    internal event Action DuelClicked, Reopen, DragFinished, Quit;
    internal event Action<Point> DragTo, OpenMenu;
    internal bool Busy;
    internal bool DuelActive {get;private set;}
    internal string PairHint {get;private set;}
    internal string DuelLabel {get{return UiLang.Label(DuelActive?"결착!":"인식 시작!");}}
    internal bool Dragging { get {return dragging;} }
    ToolPart pressed=ToolPart.None,hot=ToolPart.None;
    bool dragging;
    long resumeHintsAt;
    Point down,startAnchor;
    readonly ToolTip hint=new ToolTip {ShowAlways=true,AutoPopDelay=3500,InitialDelay=400,ReshowDelay=120};
    readonly ToolTip feedback=new ToolTip {ShowAlways=true};
    readonly Color ground=Color.FromArgb(45,44,40), edge=Color.FromArgb(185,175,152), cream=Color.FromArgb(255,250,237);

    internal HandleBar(){
        Text=Win.ToolbarTitle;SetDuel(false,UiLang.Unknown+"/"+UiLang.Unknown);
        Opacity=1;BackColor=ground;
        hint.Popup+=delegate(object sender,PopupEventArgs e){e.Cancel=System.Diagnostics.Stopwatch.GetTimestamp()<resumeHintsAt;};
    }
    protected override bool InputPassesThrough {get{return false;}}
    internal static ToolPart PartAt(Size size,Point p){
        if(p.X<0 || p.Y<0 || p.X>=size.Width || p.Y>=size.Height)return ToolPart.None;
        if(p.X<size.Height*3/2)return ToolPart.Grip;
        return p.X<size.Width-size.Height?ToolPart.Duel:ToolPart.Close;
    }
    ToolPart At(Point p){return PartAt(ClientSize,p);}
    internal void SetDuel(bool active,string pair){
        // Language changes also refresh accessibility and hover text.
        DuelActive=active;PairHint=pair;
        AccessibleName=UiLang.Label("toolbar")+", "+DuelLabel+", "+UiLang.Label("종료");
        if(IsHandleCreated)UpdateTip(hot);
        Invalidate();
    }
    internal void HideTip(){resumeHintsAt=0;hint.Hide(this);feedback.Hide(this);}
    internal void Feedback(string message){
        if(!Visible || Opacity==0 || String.IsNullOrEmpty(message))return;
        const int duration=3500;
        resumeHintsAt=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency*duration/1000;
        hint.Hide(this);feedback.Hide(this);
        feedback.Show(message,this,new Point(0,Height+2),duration);
    }
    void Reclip(){
        if(Width<2||Height<2)return;
        using(var path=new GraphicsPath()){
            int d=Math.Min(Height,Width);
            path.AddArc(0,0,d,d,90,180);path.AddArc(Width-d,0,d,d,270,180);path.CloseFigure();
            var previous=Region;Region=new Region(path);if(previous!=null)previous.Dispose();
        }
    }
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Reclip();Invalidate();}
    void SetHot(ToolPart part) {
        Cursor=part==ToolPart.Grip?Cursors.SizeAll:part==ToolPart.None?Cursors.Default:Cursors.Hand;
        if(hot==part)return;
        hot=part;
        UpdateTip(part);Invalidate();
    }
    internal string HintFor(ToolPart part){
        if(part==ToolPart.Grip)return PairHint+Environment.NewLine+UiLang.Label("hint.position");
        if(part==ToolPart.Duel)return UiLang.Label(DuelActive?"hint.end":"hint.scan");
        return "";
    }
    void UpdateTip(ToolPart part){
        string caption=HintFor(part);
        if(caption==hint.GetToolTip(this)){
            if(part==ToolPart.Close || part==ToolPart.None)hint.Hide(this);
            return;
        }
        hint.Hide(this);
        hint.SetToolTip(this,caption);
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(!Capture)SetHot(ToolPart.None);}
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left || pressed!=ToolPart.None)return;
        pressed=At(e.Location);if(pressed==ToolPart.None)return;
        if(pressed==ToolPart.Grip){down=PointToScreen(e.Location);startAnchor=new Point(Right,Top);}
        dragging=false;Capture=true;HideTip();
    }
    internal static bool PastThreshold(Point origin,Point now,Size threshold){
        return Math.Abs(now.X-origin.X)>Math.Max(1,threshold.Width/2)||
               Math.Abs(now.Y-origin.Y)>Math.Max(1,threshold.Height/2);
    }
    void MoveGesture(Point now){
        if(pressed!=ToolPart.Grip)return;
        if(!dragging&&!PastThreshold(down,now,SystemInformation.DragSize))return;
        dragging=true;Cursor=Cursors.SizeAll;
        if(DragTo!=null)DragTo(new Point(startAnchor.X+now.X-down.X,startAnchor.Y+now.Y-down.Y));
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);if(pressed==ToolPart.None){SetHot(At(e.Location));return;}
        if(pressed==ToolPart.Grip)MoveGesture(PointToScreen(e.Location));
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(e.Button==MouseButtons.Right){
            HideTip();
            // WinForms releases its button capture after this event returns.
            // Enter the native menu loop after the right-click has finished.
            Point where=PointToScreen(e.Location);
            BeginInvoke((Action)delegate{if(!IsDisposed && Visible && OpenMenu!=null)OpenMenu(where);});
            return;
        }
        if(e.Button!=MouseButtons.Left||pressed==ToolPart.None)return;
        Point release=PointToScreen(e.Location);
        if(pressed==ToolPart.Grip)MoveGesture(release);
        ToolPart choice=pressed;bool moved=dragging;
        pressed=ToolPart.None;dragging=false;Capture=false;
        ToolPart hit=At(PointToClient(release));SetHot(hit);
        if(moved){if(DragFinished!=null)DragFinished();return;}
        if(choice!=hit)return;
        if(choice==ToolPart.Duel && !Busy && DuelClicked!=null)DuelClicked();
        if(choice==ToolPart.Close && Quit!=null)Quit();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture && pressed!=ToolPart.None){
            bool moved=dragging;pressed=ToolPart.None;dragging=false;
            if(moved&&DragFinished!=null)DragFinished();
        }
    }
    protected override void WndProc(ref Message m){
        if(Win.ShowSheetMessage!=0&&m.Msg==(int)Win.ShowSheetMessage){if(Reopen!=null)Reopen();return;}
        base.WndProc(ref m);
    }
    static void Label(Graphics g,string s,Font font,Color color,Rectangle r) {
        const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter;
        int w=TextRenderer.MeasureText(g,s,font,new Size(4096,200),flags).Width;
        if(w<=r.Width){TextRenderer.DrawText(g,s,font,r,color,flags);return;}
        using(var fit=new Font(font.FontFamily,Math.Max(1f,font.Size*Math.Max(1,r.Width-1)/w),font.Style,font.Unit))
            TextRenderer.DrawText(g,s,fit,r,color,flags);
    }
    static void DrawGrip(Graphics g,Brush b,int x,int y,int step) {
        int d=Math.Max(2,step/2);
        for(int col=0;col<2;col++)for(int row=0;row<3;row++)
            g.FillEllipse(b,x+col*step,y+row*step,d,d);
    }
    // Four targeting corners mark recognition. A circled check marks the end of the duel.
    static void DrawDuelIcon(Graphics g,Pen pen,int x,int y,int d,bool active){
        if(active){
            g.DrawEllipse(pen,x,y,d,d);
            g.DrawLines(pen,new Point[]{new Point(x+d/4,y+d/2),new Point(x+d*9/20,y+d*7/10),
                new Point(x+d*4/5,y+d/3)});
            return;
        }
        int arm=Math.Max(3,d/3);
        for(int sx=0;sx<2;sx++)for(int sy=0;sy<2;sy++){
            int left=x+sx*d,top=y+sy*d;
            g.DrawLines(pen,new Point[]{new Point(left+(sx==0?arm:-arm),top),
                new Point(left,top),new Point(left,top+(sy==0?arm:-arm))});
        }
        int center=Math.Max(2,d/5);
        g.DrawEllipse(pen,x+(d-center)/2,y+(d-center)/2,center,center);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;int w=ClientSize.Width,h=ClientSize.Height;if(w<8||h<8)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(ground);
        float stroke=Math.Max(1.2f,h/23f);
        using(var pen=new Pen(cream,stroke))using(var brush=new SolidBrush(cream))
        using(Font font=Style.Font(Math.Max(10,h*.38f),true)){
            int cy=h/2,duelLeft=h*3/2,closeLeft=w-h;
            if(hot==ToolPart.Grip)Style.Fill(g,new Rectangle(0,0,duelLeft,h),Color.FromArgb(65,63,58));
            int step=Math.Max(3,h/8);DrawGrip(g,brush,h/5,cy-step-1,step);
            Label(g,UiLang.Label("이동"),font,cream,new Rectangle(h/2,0,duelLeft-h/2-2,h));
            if(hot==ToolPart.Close)Style.Fill(g,new Rectangle(closeLeft,0,h,h),Color.FromArgb(143,53,53));
            if(closeLeft>duelLeft){
                Color fill=DuelActive?(hot==ToolPart.Duel?Color.FromArgb(27,114,100):Color.FromArgb(20,94,82)):
                    Busy?Color.FromArgb(199,192,173):hot==ToolPart.Duel?Color.FromArgb(235,214,167):Color.FromArgb(222,203,162);
                Color ink=DuelActive?Color.White:Color.FromArgb(47,42,32);
                Style.Fill(g,new Rectangle(duelLeft,1,closeLeft-duelLeft,h-2),fill);
                int d=h/2,textLeft=duelLeft+h*3/4;
                using(var icon=new Pen(ink,stroke))DrawDuelIcon(g,icon,duelLeft+h/6,cy-d/2,d,DuelActive);
                if(closeLeft>textLeft+2)Label(g,DuelLabel,font,ink,new Rectangle(textLeft,0,closeLeft-textLeft-2,h));
                using(var line=new Pen(DuelActive?Color.FromArgb(12,62,54):edge))
                    g.DrawLine(line,duelLeft,2,closeLeft-1,2);
            }
            int radius=Math.Max(3,h/7),cx=closeLeft+h/2;
            g.DrawLine(pen,cx-radius,cy-radius,cx+radius,cy+radius);
            g.DrawLine(pen,cx-radius,cy+radius,cx+radius,cy-radius);
        }
    }
    protected override void Dispose(bool disposing){
        if(disposing){if(hint!=null)hint.Dispose();if(feedback!=null)feedback.Dispose();}
        base.Dispose(disposing);
    }
}

internal sealed class WindowChanges : IDisposable {
    const uint Foreground=3, MinimizeStart=0x16, MinimizeEnd=0x17;
    const uint Destroy=0x8001, Hide=0x8003, LocationChange=0x800B;
    const uint SkipOwnProcess=2;
    delegate void EventCallback(IntPtr hook,uint evt,IntPtr window,int objectId,int childId,uint thread,uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,EventCallback fn,uint pid,uint thread,uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    readonly EventCallback callback;
    readonly Action<bool> changed;
    readonly List<IntPtr> gameHooks=new List<IntPtr>();
    readonly IntPtr foregroundHook;
    readonly System.Windows.Forms.Timer fallback=new System.Windows.Forms.Timer();
    IntPtr target;
    internal WindowChanges(Action<bool> handler){
        changed=handler;callback=Receive;
        foregroundHook=SetWinEventHook(Foreground,Foreground,IntPtr.Zero,callback,0,0,SkipOwnProcess);
        fallback.Interval=2000;fallback.Tick+=delegate{changed(true);};
        fallback.Enabled=foregroundHook==IntPtr.Zero;
    }
    void Receive(IntPtr hook,uint evt,IntPtr window,int objectId,int childId,uint thread,uint time){
        if(evt!=Foreground && (window!=target || (evt>=Destroy && (objectId!=0||childId!=0))))return;
        changed(evt==Foreground || evt==MinimizeEnd);
    }
    internal void Track(IntPtr window){
        if(window==target)return;
        foreach(IntPtr h in gameHooks)if(h!=IntPtr.Zero)UnhookWinEvent(h);
        gameHooks.Clear();target=window;
        if(window!=IntPtr.Zero){
            uint pid;Win.GetWindowThreadProcessId(window,out pid);
            if(pid!=0){
                gameHooks.Add(SetWinEventHook(LocationChange,LocationChange,IntPtr.Zero,callback,pid,0,SkipOwnProcess));
                gameHooks.Add(SetWinEventHook(Destroy,Hide,IntPtr.Zero,callback,pid,0,SkipOwnProcess));
                gameHooks.Add(SetWinEventHook(MinimizeStart,MinimizeEnd,IntPtr.Zero,callback,pid,0,SkipOwnProcess));
            }
        }
        fallback.Enabled=foregroundHook==IntPtr.Zero || gameHooks.Contains(IntPtr.Zero);
    }
    public void Dispose(){
        fallback.Dispose();if(foregroundHook!=IntPtr.Zero)UnhookWinEvent(foregroundHook);
        foreach(IntPtr h in gameHooks)if(h!=IntPtr.Zero)UnhookWinEvent(h);
        gameHooks.Clear();
    }
}

// Windows owns the modal hit testing, submenus, Escape and outside-click dismissal.
internal sealed class PopupMenu : IDisposable {
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll",EntryPoint="AppendMenuW",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern bool AppendMenu(IntPtr menu,uint flags,IntPtr value,string caption);
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr menu,uint flags,int x,int y,IntPtr owner,IntPtr options);
    [DllImport("user32.dll")] internal static extern bool EndMenu();

    readonly List<Action> actions=new List<Action>();
    internal readonly IntPtr Root;
    internal PopupMenu(){Root=Create();}

    static IntPtr Create(){
        IntPtr handle=CreatePopupMenu();
        if(handle==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
        return handle;
    }
    static void Append(IntPtr parent,uint flags,IntPtr item,string caption){
        if(!AppendMenu(parent,flags,item,caption))throw new Win32Exception(Marshal.GetLastWin32Error());
    }
    internal IntPtr Group(IntPtr parent,string caption,bool enabled=true){
        IntPtr sub=Create();
        try{Append(parent,0x10u|(enabled?0u:1u),sub,caption);}
        catch{DestroyMenu(sub);throw;}
        return sub;
    }
    internal void Item(IntPtr parent,string caption,Action apply,bool selected=false){
        int id=actions.Count+1;
        Append(parent,selected?8u:0u,new IntPtr(id),caption);
        actions.Add(apply);
    }
    internal void Separator(){Append(Root,0x800,IntPtr.Zero,null);}
    internal Action Show(IntPtr owner,Point at){
        // TPM_RIGHTBUTTON | TPM_NONOTIFY | TPM_RETURNCMD. Zero means dismissal.
        int id=TrackPopupMenuEx(Root,0x182,at.X,at.Y,owner,IntPtr.Zero);
        return id>0 && id<=actions.Count?actions[id-1]:null;
    }
    public void Dispose(){DestroyMenu(Root);} // DestroyMenu also releases every attached submenu.
}

// Keep Explorer's file icon and the notification icon independent of the
// working directory, the Store install path and Explorer's icon cache.
internal static class HonokaIcon {
    internal static Icon Load(Size size) {
        using (Stream stream = typeof(HonokaIcon).Assembly.GetManifestResourceStream("Honoka.ico")) {
            if (stream == null) throw new InvalidDataException("Missing embedded Honoka.ico.");
            return new Icon(stream, size.Width, size.Height);
        }
    }

    // Exercise the same decoder as NotifyIcon without adding a test tray entry.
    internal static bool Check() {
        foreach (int n in new int[] { 16, 20, 24, 28, 32, 36, 40, 48, 56, 64 }) {
            using (Icon icon = Load(new Size(n, n))) {
                if (icon.Width != n || icon.Height != n || icon.Handle == IntPtr.Zero) return false;
            }
        }
        return true;
    }
}

internal sealed class OverlayApp : ApplicationContext {
    readonly Catalog catalog;
    readonly SavedState saved;
    readonly Sheet[] sheets;
    readonly Size[] paperSizes=new Size[2];
    readonly Board board=new Board();
    readonly HandleBar bar=new HandleBar();
    readonly string settingsFile;
    int tallest;
    bool gameViewport;
    bool menuTracking;
    IntPtr menuReturnGame;
    readonly NotifyIcon tray;
    readonly Icon trayIcon;
    readonly ContextMenuStrip trayMenu;
    readonly WindowChanges changes;
    readonly System.Windows.Forms.Timer health=new System.Windows.Forms.Timer();
    readonly System.Windows.Forms.Timer photoWait=new System.Windows.Forms.Timer();
    readonly System.Windows.Forms.Timer hoverWatch=new System.Windows.Forms.Timer();
    System.Diagnostics.Process gameProcess;
    uint gamePid;
    IntPtr game,pendingPhoto;
    int photoDeadline,photoVersion;
    string pendingFeedback;
    static string UnknownPairFeedback {get{return UiLang.Label("hint.unknown");}}
    Rectangle viewport,workArea;
    bool waitingStrip=true,inGameBefore,watchingExit;
    int hovered=-1;
    bool layoutQueued,requestRaise,requestSearch,readingScreen;
    volatile bool closing;
    bool HasCards {get{return sheets[0].Selection!=null || sheets[1].Selection!=null;}}

    internal OverlayApp(Catalog catalog,bool checking=false,string testSettings=null){
        this.catalog=catalog;
        UiLang.Code="ko"; // Fixed Korean sample keeps the user size independent of the selected UI language.
        float medium=Sheet.MeasureYukihiMedium(catalog.ById["f19"]);
        sheets=new Sheet[]{new Sheet(medium),new Sheet(medium)};
        settingsFile=checking?testSettings:SavedState.DefaultPath;
        saved=SavedState.Load(settingsFile);
        UiLang.Code=checking?"ko":UiLang.Resolve(saved.Language,CultureInfo.CurrentUICulture.Name);
        bar.SetDuel(false,UiLang.Unknown+"/"+UiLang.Unknown);
        // Picks belong to the current duel. Keep only position, scale and language.
        Point screenPoint=saved.LastScreenAnchor ?? Screen.PrimaryScreen.WorkingArea.Location;
        if(saved.LastScreenAnchor.HasValue && screenPoint.X>Int32.MinValue)screenPoint.X--;
        workArea=Screen.FromPoint(screenPoint).WorkingArea;viewport=workArea;
        bar.Bounds=Position.In(viewport,saved.Anchor(viewport,false),0,Size.Empty).Bar;
        if(checking){bar.Text="Furuyoni grip test";bar.Location=new Point(-30000,-30000);}

        MainForm=bar;
        bar.DuelClicked+=ToggleDuel;
        bar.Reopen+=Reveal;
        bar.Quit+=bar.Close;
        bar.DragTo+=MoveAnchor;
        bar.DragFinished+=FinishMove;
        bar.OpenMenu+=ShowMenu;
        board.FormClosed+=delegate{if(!closing)bar.Close();};
        hoverWatch.Interval=80;
        hoverWatch.Tick+=delegate{CheckPointer();};
        health.Interval=1500;
        health.Tick+=delegate{CheckHealth();};
        photoWait.Interval=80;
        photoWait.Tick+=delegate{CheckPhotoFocus();};
        IntPtr handle=bar.Handle;
        if(!checking){
            trayMenu=new ContextMenuStrip();
            trayMenu.Items.Add(UiLang.Label("show"),null,delegate{Reveal();});
            trayMenu.Items.Add(UiLang.Label("종료"),null,delegate{bar.Close();});
            trayIcon=HonokaIcon.Load(SystemInformation.SmallIconSize);
            tray=new NotifyIcon{Icon=trayIcon,Text=UiLang.Label("title"),ContextMenuStrip=trayMenu};
            tray.DoubleClick+=delegate{Reveal();};
            tray.Visible=true;
            changes=new WindowChanges(delegate(bool raise){QueueLayout(raise,game==IntPtr.Zero && gamePid!=0);});
            bar.Shown+=delegate{QueueLayout(true,true);};
        }
    }
    void Reveal(){
        if(closing)return;
        FindGame(true);
        waitingStrip=true;
        if(game!=IntPtr.Zero){
            if(Win.IsIconic(game))Win.ShowWindow(game,9);
            Win.SetForegroundWindow(game);
        }
        LayoutNow(true,false);
    }
    int ReadHovered(){
        Win.Pt coords;
        if(viewport.IsEmpty || !Win.GetCursorPos(out coords))return -1;
        var point=new Point(coords.X,coords.Y);
        if(bar.Visible && bar.Bounds.Contains(point))return -1;
        return KnownSlot(NameplateHover.Hit(viewport,point));
    }
    int KnownSlot(int slot){
        return slot>=0 && slot<sheets.Length && sheets[slot].Selection!=null?slot:-1;
    }
    void ConfigureHover(bool active){
        bool enabled=active && HasCards && !readingScreen && !bar.Busy && !menuTracking && !bar.Dragging;
        hoverWatch.Enabled=enabled;
        hovered=enabled?ReadHovered():-1;
    }
    void ChangeHovered(int next){
        next=KnownSlot(next);
        if(next==hovered)return;
        hovered=next;
        ShowHovered(saved.Anchor(viewport,gameViewport),false);
    }
    void CheckPointer(){
        if(closing || !hoverWatch.Enabled)return;
        int next=ReadHovered();
        if(next==hovered)return;
        if(next>=0 && !InGameContext()){LayoutNow();return;}
        ChangeHovered(next);
    }
    void PauseHover(){
        hoverWatch.Stop();ChangeHovered(-1);
    }
    void MoveAnchor(Point anchor){
        if(viewport.IsEmpty || closing)return;
        PauseHover();
        var bounds=Position.In(viewport,anchor,0,Size.Empty).Bar;
        bar.Place(bounds);
        saved.Move(viewport,new Point(bounds.Right,bounds.Top),gameViewport);
    }
    void FinishMove(){
        if(closing || viewport.IsEmpty)return;
        LayoutNow(true,false);
        if(bar.Visible)saved.Move(viewport,new Point(bar.Right,bar.Top),gameViewport);
        saved.Save(settingsFile);
    }
    void Post(Action action) {
        if(closing)return;
        try {bar.BeginInvoke((Action)delegate{if(!closing)action();});}
        catch(ObjectDisposedException){}catch(InvalidOperationException){}
    }
    void QueueLayout(bool raise,bool search){
        if(closing)return;
        requestRaise|=raise;requestSearch|=search;
        if(layoutQueued)return;
        layoutQueued=true;
        Post(delegate{
            bool front=requestRaise,scan=requestSearch;
            requestRaise=requestSearch=layoutQueued=false;
            LayoutNow(front,scan);
        });
    }
    void OnGameExit(object sender,EventArgs e){
        Post(delegate{if(ReferenceEquals(gameProcess,sender))bar.Close();});
    }
    void ReleaseGameProcess(){
        if(gameProcess!=null){
            gameProcess.Exited-=OnGameExit;
            gameProcess.Dispose();gameProcess=null;
        }
        watchingExit=false;
    }
    internal void TrackProcess(uint pid){
        if(pid==gamePid)return;
        ReleaseGameProcess();gamePid=pid;
        if(pid==0)return;
        try{
            gameProcess=System.Diagnostics.Process.GetProcessById((int)pid);
            gameProcess.Exited+=OnGameExit;
            gameProcess.EnableRaisingEvents=true;watchingExit=true;
            if(gameProcess.HasExited)OnGameExit(gameProcess,EventArgs.Empty);
        }catch(ArgumentException){Post(bar.Close);}
         catch(InvalidOperationException){ReleaseGameProcess();}
         catch(Win32Exception){ReleaseGameProcess();}
    }
    void FindGame(bool scan){
        if(changes==null)return;
        IntPtr next=Win.LocateGame(game,gamePid,scan);
        if(next==game)return;
        game=next;changes.Track(game);
        if(game==IntPtr.Zero)return; // Unity can recreate its HWND while the process stays alive.
        TrackProcess(Win.ProcessId(game));
    }
    bool ProcessStillRunning(){
        try {using(var p=System.Diagnostics.Process.GetProcessById((int)gamePid))return !p.HasExited;}
        catch(ArgumentException){return false;}
        catch(InvalidOperationException){return false;}
        catch(Win32Exception){return true;}
    }
    internal static bool MenuStillOwnsFocus(IntPtr game,IntPtr returnGame,IntPtr foreground,IntPtr owner){
        return game!=IntPtr.Zero && game==returnGame &&
            (foreground==IntPtr.Zero || foreground==owner);
    }
    bool InGameContext(){
        if(Win.Foreground(game)){menuReturnGame=IntPtr.Zero;return true;}
        if(menuReturnGame!=IntPtr.Zero && Win.IsWindowVisible(game) && !Win.IsIconic(game) &&
           MenuStillOwnsFocus(game,menuReturnGame,Win.GetForegroundWindow(),bar.Handle))return true;
        menuReturnGame=IntPtr.Zero;return false;
    }
    void CheckHealth(){
        if(closing || menuTracking || bar.Dragging || readingScreen)return;
        if(gamePid!=0 && !watchingExit && !ProcessStillRunning()){bar.Close();return;}
        if(gamePid!=0 && (game==IntPtr.Zero || !Win.IsWindow(game))){LayoutNow(true,true);return;}
        if(!InGameContext()){if(inGameBefore)LayoutNow();return;}
        if(!bar.Visible || !inGameBefore || board.Visible!=(hovered>=0)){LayoutNow(true,false);return;}
        if(!Win.AboveGame(bar.Handle,game) || (board.Visible && !Win.AboveGame(board.Handle,game)))RaiseStack();
    }
    void HideOverlay(){
        hoverWatch.Stop();hovered=-1;
        board.Clear();
        if(bar.Visible)bar.Hide();
    }
    void LayoutNow(bool raise=false,bool search=false){
        if(closing || menuTracking)return;
        FindGame(search);
        bool active=InGameContext(),entering=active && !inGameBefore;
        if(active)waitingStrip=false;
        if(!active && !bar.Dragging)inGameBefore=false;
        Rectangle view=game!=IntPtr.Zero && !Win.IsIconic(game)?Win.Viewport(game):Rectangle.Empty;
        gameViewport=!view.IsEmpty;
        if(gameViewport)workArea=Screen.FromRectangle(view).WorkingArea;
        viewport=gameViewport?view:workArea;
        health.Enabled=gamePid!=0;
        if(viewport.IsEmpty || readingScreen){HideOverlay();return;}
        if(!active && !waitingStrip && !bar.Dragging){
            HideOverlay();
            foreach(var sheet in sheets)sheet.DropCache();
            return;
        }
        if(active)inGameBefore=true;
        ConfigureHover(active);
        Place(active && (raise||entering));
        if(pendingFeedback!=null && bar.Visible){
            bar.Feedback(pendingFeedback);pendingFeedback=null;
        }
    }
    void RaiseStack(){
        if(board.Visible)Win.RaiseWithoutFocus(board.Handle);
        if(bar.Visible)Win.RaiseWithoutFocus(bar.Handle);
    }
    void ShowHovered(Point anchor,bool raise){
        Size size=hovered>=0?paperSizes[hovered]:Size.Empty;
        var p=Position.In(viewport,anchor,tallest,size);
        bool opening=!size.IsEmpty && !board.Visible;
        if(size.IsEmpty)board.Clear();else board.Display(sheets[hovered],p.Paper);
        bar.Place(p.Bar);
        if((raise || opening) && !menuTracking)RaiseStack();
    }
    void Place(bool raise){
        if(viewport.IsEmpty || readingScreen || closing || bar.Dragging)return;
        Point anchor=saved.Anchor(viewport,gameViewport);
        Size area=Position.PaperSpace(viewport,anchor);
        tallest=0;
        for(int i=0;i<sheets.Length;i++){
            paperSizes[i]=gameViewport && sheets[i].Selection!=null?sheets[i].MeasurePaper(area,saved.Scale):Size.Empty;
            tallest=Math.Max(tallest,paperSizes[i].Height);
        }
        ShowHovered(anchor,raise);
        // Remember the displayed desktop point even if the game later closes or moves.
        // Keep the user's relative game anchor independent from automatic edge adjustments.
        if(gameViewport && bar.Visible && saved.HasPosition){
            var screenAnchor=new Point(bar.Right,bar.Top);
            if(!saved.GameRelative)saved.Move(viewport,screenAnchor,true);
            else saved.LastScreenAnchor=screenAnchor;
        }
    }
    void Note(string text){bar.Feedback(text);}
    void SetPair(Goddess upper,Goddess lower,bool announce){
        sheets[0].SelectCardPool(upper,UiLang.Unknown);
        sheets[1].SelectCardPool(lower,UiLang.Unknown);
        string pair=(upper==null?UiLang.Unknown:upper.Name)+"/"+(lower==null?UiLang.Unknown:lower.Name);
        bar.SetDuel(HasCards,pair);
        if(!HasCards){hoverWatch.Stop();hovered=-1;board.Clear();}
        pendingFeedback=announce?(HasCards?pair:UnknownPairFeedback):null;
        LayoutNow();
    }
    void SelectManual(int slot,Goddess pick){
        CancelPhoto();
        SetPair(slot==0?pick:sheets[0].Selection,slot==1?pick:sheets[1].Selection,true);
    }
    void ToggleDuel(){
        if(closing || bar.Busy)return;
        bar.HideTip();pendingFeedback=null;
        if(HasCards){
            CancelPhoto();
            SetPair(null,null,false);
        }else TakePhoto();
    }
    void SetScale(int percent){
        saved.Scale=percent;
        saved.Save(settingsFile);
    }
    void SetLanguage(string code){
        saved.Language=UiLang.Preference(code);
        UiLang.Code=UiLang.Resolve(saved.Language,CultureInfo.CurrentUICulture.Name);
        saved.Save(settingsFile);
        bar.HideTip();board.Clear();
        foreach(var sheet in sheets)sheet.DropCache();
        if(tray!=null){
            tray.Text=UiLang.Label("title");
            trayMenu.Items[0].Text=UiLang.Label("show");
            trayMenu.Items[1].Text=UiLang.Label("종료");
        }
        SetPair(sheets[0].Selection,sheets[1].Selection,false);
    }
    void BuildMenu(PopupMenu menu){
        for(int i=0;i<sheets.Length;i++){
            int slot=i;
            var current=sheets[slot].Selection;
            string side=UiLang.Label(slot==0?"첫 번째 여신":"두 번째 여신");
            IntPtr entry=menu.Group(menu.Root,side+" · "+(current==null?UiLang.Label("직접 지정"):current.Name));
            foreach(var group in catalog.Forms.GroupBy(f=>f.Name.StartsWith("Piece of ",StringComparison.Ordinal)?f.Name:f.Name.Split(' ')[0])){
                IntPtr family=menu.Group(entry,group.Key);
                foreach(var f in group){
                    Goddess pick=f;
                    menu.Item(family,pick.Name+"   "+pick.Edition,delegate{SelectManual(slot,pick);},current==pick);
                }
            }
        }
        menu.Separator();
        IntPtr sizing=menu.Group(menu.Root,UiLang.Label("요약지 크기"));
        foreach(int size in new int[]{80,100,120}){
            int percent=size;
            string label=UiLang.Label(percent==80?"작음":percent==100?"중간":"큼")+" ("+percent+"%)";
            menu.Item(sizing,label,delegate{SetScale(percent);},saved.Scale==percent);
        }
        IntPtr language=menu.Group(menu.Root,UiLang.Label("language"));
        menu.Item(language,UiLang.Label("system"),delegate{SetLanguage("");},saved.Language=="");
        for(int i=0;i<UiLang.Codes.Length;i++){
            string code=UiLang.Codes[i];
            menu.Item(language,UiLang.Display[i],delegate{SetLanguage(code);},saved.Language==code);
        }
        menu.Separator();
        menu.Item(menu.Root,UiLang.Label("종료"),bar.Close);
    }
    void ShowMenu(Point point){
        if(closing || menuTracking || !bar.Visible)return;
        IntPtr owner=bar.Handle,previous=Win.GetForegroundWindow();
        bool fromGame=InGameContext();
        IntPtr restore=fromGame?game:previous;
        menuReturnGame=fromGame?game:IntPtr.Zero;
        menuTracking=true;
        Action selected=null;
        try{
            PauseHover();
            using(var popup=new PopupMenu()){
                BuildMenu(popup);
                if(Win.GetForegroundWindow()==owner || Win.SetForegroundWindow(owner))
                    selected=popup.Show(owner,point);
                else Note(UiLang.Label("error.focus"));
            }
        }catch(Win32Exception){Note(UiLang.Label("error.menu"));}
        finally{
            if(!closing && Win.IsWindow(owner)){
                // Restore only while this menu's owner still has focus. Respect Alt+Tab.
                if(Win.GetForegroundWindow()==owner && restore!=owner &&
                   restore!=IntPtr.Zero && Win.IsWindowVisible(restore) && !Win.IsIconic(restore))
                    Win.SetForegroundWindow(restore);
                Win.PostMessage(owner,0,IntPtr.Zero,IntPtr.Zero);
            }
            menuTracking=false;
        }
        ApplyMenuChoice(selected);
    }
    void ApplyMenuChoice(Action selected){
        if(closing)return;
        if(selected!=null)selected();
        if(closing)return;
        LayoutNow(true,false);
        QueueLayout(true,false); // Recheck once after pending Windows activation messages.
    }
    void Busy(bool value){
        if(bar.Busy==value)return;
        bar.Busy=value;bar.Invalidate();
        if(value)PauseHover();
    }
    void CancelPhoto(){
        // A worker or focus wait from an earlier click must never replace a manual selection.
        photoVersion++;pendingPhoto=IntPtr.Zero;photoWait.Stop();Busy(false);
    }
    void TakePhoto() {
        if(bar.Busy||closing)return;
        FindGame(true);
        if(game==IntPtr.Zero){
            SetPair(null,null,true);return;
        }
        var target=game;int attempt=++photoVersion;Busy(true);
        if(Win.Foreground(target)){FreezeOnce(target,attempt);return;}
        if(Win.IsIconic(target))Win.ShowWindow(target,9);
        Win.SetForegroundWindow(target);
        // This timer exists only for the capture the user just requested.
        pendingPhoto=target;photoDeadline=unchecked(Environment.TickCount+1000);photoWait.Start();
    }
    void CheckPhotoFocus(){
        if(pendingPhoto==IntPtr.Zero){photoWait.Stop();return;}
        if(!Win.Foreground(pendingPhoto) && unchecked(Environment.TickCount-photoDeadline)<0)return;
        IntPtr target=pendingPhoto;pendingPhoto=IntPtr.Zero;photoWait.Stop();
        FreezeOnce(target,photoVersion);
    }
    bool CoversCapture(Rectangle region){
        return (board.Visible && board.Bounds.IntersectsWith(region)) ||
               (bar.Visible && bar.Bounds.IntersectsWith(region));
    }
    void FreezeOnce(IntPtr target,int attempt) {
        if(closing || attempt!=photoVersion || !bar.Busy)return;
        byte[][] faces=null;
        try {
            if(target==game && Win.Foreground(target)){
                Rectangle v=Win.Viewport(target);
                if(!v.IsEmpty){
                    Rectangle region=Vision.CaptureBounds(v);
                    if(CoversCapture(region)){
                        readingScreen=true;HideOverlay();
                    }
                    Win.FlushDesktop();
                    faces=Vision.CapturePair(target,v,region);
                }
            }
        } catch(ExternalException){} catch(ArgumentException){} catch(InvalidOperationException){}
        finally {
            readingScreen=false;LayoutNow();
        }
        if(faces==null){FinishPhoto(attempt,null);return;}
        // Everything below works from that one frame. Nothing schedules another capture.
        ThreadPool.QueueUserWorkItem(delegate {
            Match[] result=null;
            try{
                var identified=new Match[faces.Length];
                for(int i=0;i<faces.Length;i++){
                    if(closing)return;
                    identified[i]=Vision.Identify(catalog.Faces,faces[i]);
                }
                result=identified;
            }
            catch(ArgumentException){}catch(InvalidOperationException){}
            Post(delegate{FinishPhoto(attempt,target==game && Win.IsWindow(target)?result:null);});
        });
    }
    void FinishPhoto(int attempt,Match[] matches){
        if(closing || attempt!=photoVersion || !bar.Busy)return;
        Busy(false);
        SetPair(PickAt(matches,0),PickAt(matches,1),true);
    }
    Goddess PickAt(Match[] matches,int slot){
        if(matches==null || slot>=matches.Length)return null;
        Match m=matches[slot];
        Goddess pick;
        return m!=null && m.Confident && catalog.ById.TryGetValue(m.Key,out pick)?pick:null;
    }
    // Runs in the first-run probe with isolated settings and fully transparent test windows.
    internal bool CheckPortraitSheet(out Point lastPosition){
        lastPosition=Point.Empty;
        viewport=Win.Fit16x9(Screen.PrimaryScreen.WorkingArea);workArea=viewport;
        if(viewport.IsEmpty)return false;
        bar.Opacity=board.Opacity=0;
        Place(false);
        Size idleSize=bar.Size;
        ConfigureHover(true);ChangeHovered(0);
        if(!bar.Visible || board.Visible || hoverWatch.Enabled || HasCards || bar.DuelActive ||
           bar.PairHint!="미확인/미확인" || bar.DuelLabel!="인식 시작!" ||
           bar.HintFor(ToolPart.Duel)!="상대 여신 얼굴 인식" || bar.HintFor(ToolPart.Close)!="")return false;
        var upperMatch=new Match{Key="f18",Score=.90,Gap=.20};
        var lowerMatch=new Match{Key="f36",Score=.90,Gap=.20};
        var uncertain=new Match{Key="f36",Score=.90,Gap=.01};
        // Hold the menu open so the feedback text can be checked before it is delivered.
        menuTracking=true;
        Busy(true);FinishPhoto(photoVersion,new Match[]{null,uncertain});
        if(HasCards || bar.DuelActive || pendingFeedback!=UnknownPairFeedback || hoverWatch.Enabled)return false;
        Busy(true);FinishPhoto(photoVersion,new Match[]{upperMatch,uncertain});
        if(!bar.DuelActive || bar.Busy || bar.DuelLabel!="결착!" || bar.Size!=idleSize ||
           pendingFeedback!="오보로 A2 · 소실/미확인" || KnownSlot(1)!=-1)return false;
        ToggleDuel();
        if(HasCards || pendingFeedback!=null || photoWait.Enabled || hoverWatch.Enabled || board.Visible)return false;
        Busy(true);FinishPhoto(photoVersion,new Match[]{null,lowerMatch});
        if(pendingFeedback!="미확인/코르누" || KnownSlot(0)!=-1 || KnownSlot(1)!=1)return false;
        ToggleDuel();
        Busy(true);FinishPhoto(photoVersion,new Match[]{upperMatch,lowerMatch});
        if(pendingFeedback!="오보로 A2 · 소실/코르누")return false;
        ToggleDuel();
        Busy(true);int stale=photoVersion;
        SelectManual(1,catalog.ById["f36"]);
        if(pendingFeedback!="미확인/코르누" || !bar.DuelActive || bar.Busy)return false;
        ToggleDuel();
        Busy(true);
        FinishPhoto(stale,new Match[]{upperMatch,lowerMatch});
        if(!bar.Busy || HasCards || pendingFeedback!=null)return false;
        SelectManual(0,catalog.ById["f18"]);
        if(pendingFeedback!="오보로 A2 · 소실/미확인")return false;
        SelectManual(1,catalog.ById["f36"]);
        if(pendingFeedback!="오보로 A2 · 소실/코르누" ||
           bar.HintFor(ToolPart.Grip)!=pendingFeedback+Environment.NewLine+"요약표 위치는 화면 최상단을 추천드립니다." ||
           bar.HintFor(ToolPart.Duel)!="결투를 마치고 두 여신 선택 해제")return false;
        foreach(string locale in UiLang.Codes){
            SetLanguage(locale);
            if(!bar.DuelActive || bar.Size!=idleSize || sheets[0].Selection!=catalog.ById["f18"] ||
               sheets[1].Selection!=catalog.ById["f36"] || UiLang.Code!=locale ||
               bar.PairHint!=sheets[0].Selection.Name+"/"+sheets[1].Selection.Name)return false;
        }
        SetLanguage("ko");saved.Language="";
        menuTracking=false;
        LayoutNow();
        ConfigureHover(true);
        if(!hoverWatch.Enabled || pendingFeedback!=null || bar.Size!=idleSize)return false;
        PauseHover();
        gameViewport=true;
        Place(false);
        var fixedBar=bar.Bounds;
        ChangeHovered(0);
        if(!bar.Visible || !board.Visible || board.Current!=sheets[0] || board.Top!=bar.Bottom+3)return false;
        IntPtr surface=board.Handle;
        var upper=sheets[0].Image;var lower=sheets[1].Image;
        ChangeHovered(1);
        if(!board.Visible || board.Current!=sheets[1] || board.Handle!=surface ||
           board.Top!=bar.Bottom+3 || bar.Bounds!=fixedBar)return false;
        ChangeHovered(-1);
        if(board.Visible || !bar.Visible || bar.Bounds!=fixedBar)return false;
        ChangeHovered(0);
        if(board.Handle!=surface || sheets[0].Image!=upper || sheets[1].Image!=lower)return false;
        PauseHover();
        menuTracking=true;LayoutNow(true,false);menuTracking=false;
        if(!bar.Visible || board.Visible || bar.Bounds!=fixedBar)return false;
        ApplyMenuChoice(delegate{SetScale(80);});
        if(SavedState.Load(settingsFile).Scale!=80 || !bar.Visible || board.Visible || bar.Busy || photoWait.Enabled)return false;
        gameViewport=true;
        Place(false);
        ChangeHovered(1);
        if(board.Current!=sheets[1] || !CoversCapture(board.Bounds))return false;
        ToggleDuel();ConfigureHover(true);ChangeHovered(1);
        if(HasCards || bar.DuelActive || board.Visible || hoverWatch.Enabled || photoWait.Enabled ||
           bar.DuelLabel!="인식 시작!" || bar.Size!=idleSize || bar.PairHint!="미확인/미확인")return false;
        // Exit with a live pair to check that the next launch can restore layout only.
        SelectManual(0,catalog.ById["f18"]);SelectManual(1,catalog.ById["f36"]);
        gameViewport=true;Place(false);
        MoveAnchor(new Point(viewport.Left+viewport.Width*55/100,viewport.Top+viewport.Height/5));
        if(board.Visible || !bar.Visible || !CoversCapture(bar.Bounds))return false;
        lastPosition=new Point(bar.Right,bar.Top);
        // No drag-end write here: the process-level probe verifies the close path wrote this location.
        return saved.LastScreenAnchor==lastPosition;
    }
    protected override void ExitThreadCore(){
        if(closing)return;
        closing=true;MainForm=null;
        saved.Save(settingsFile);
        hoverWatch.Dispose();photoWait.Dispose();health.Dispose();
        if(changes!=null)changes.Dispose();
        ReleaseGameProcess();
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        if(trayIcon!=null)trayIcon.Dispose();
        if(trayMenu!=null)trayMenu.Dispose();
        if(menuTracking)PopupMenu.EndMenu();
        board.Dispose();
        foreach(var sheet in sheets)sheet.Dispose();
        if(!bar.IsDisposed && !bar.Disposing)bar.Dispose();
        base.ExitThreadCore();
    }
}

internal static class Program {
    static bool PlacementTests(){
        var view=new Rectangle(0,0,1920,1080);
        Point anchor=Position.Anchor(view,double.NaN,double.NaN);
        var idle=Position.In(view,anchor,450,Size.Empty);
        var a=Position.In(view,anchor,450,new Size(299,300));
        var b=Position.In(view,anchor,450,new Size(359,450));
        if(!idle.Paper.IsEmpty || idle.Bar!=a.Bar || a.Bar!=b.Bar || a.Bar.Width!=159 ||
           a.Bar.Location!=view.Location || a.Paper.Top!=a.Bar.Bottom+3 || b.Paper.Top!=a.Paper.Top ||
           a.Paper.Left!=view.Left || b.Paper.Left!=view.Left)return false;
        foreach(var space in new Rectangle[]{view,new Rectangle(-1920,-40,1280,720),new Rectangle(60,20,320,180)}){
            int w=space.Width/3,h=space.Height/2;
            Point initial=new SavedState().Anchor(space,true);
            var fresh=Position.In(space,initial,h,new Size(Math.Min(52,w),h));
            if(fresh.Bar.Location!=space.Location || fresh.Paper.Left!=space.Left || fresh.Paper.Top!=fresh.Bar.Bottom+3)return false;
            foreach(double x in new double[]{0,.28,1})foreach(double y in new double[]{0,.5,1}){
                Point at=Position.Anchor(space,x,y);
                var closed=Position.In(space,at,h,Size.Empty);
                var shorter=Position.In(space,at,h,new Size(w,h/2));
                var taller=Position.In(space,at,h,new Size(w+11,h));
                foreach(var p in new Position[]{shorter,taller}){
                    if(!space.Contains(p.Bar) || !space.Contains(p.Paper) || p.Bar!=closed.Bar ||
                       p.Bar.IntersectsWith(p.Paper) || p.Paper.Top!=p.Bar.Bottom+3 ||
                       p.Paper.Right<=p.Bar.Left || p.Paper.Left>=p.Bar.Right)return false;
                }
            }
        }
        int high=idle.Bar.Height;
        for(int x=-1;x<=idle.Bar.Width;x++){
            ToolPart expected=x<0 || x>=idle.Bar.Width?ToolPart.None:x<high*3/2?ToolPart.Grip:
                x<idle.Bar.Width-high?ToolPart.Duel:ToolPart.Close;
            if(HandleBar.PartAt(idle.Bar.Size,new Point(x,high/2))!=expected)return false;
        }
        return !HandleBar.PastThreshold(new Point(100,100),new Point(101,101),new Size(6,6)) &&
            HandleBar.PastThreshold(new Point(100,100),new Point(108,100),new Size(6,6));
    }
    static bool NameplateHoverTests(){
        var clients=new Rectangle[]{new Rectangle(0,0,1920,1080),new Rectangle(-1400,-180,1280,800),
            new Rectangle(235,44,2048,858),new Rectangle(40,60,320,180)};
        foreach(Rectangle client in clients){
            Rectangle view=Win.Fit16x9(client);
            for(int slot=0;slot<2;slot++){
                int cx=slot==0?1534:1584,cy=slot==0?125:256;
                foreach(Point p in new Point[]{Point.Empty,new Point(-65,0),new Point(0,-65),new Point(0,65),
                    new Point(18,-47),new Point(113,0),new Point(233,-48),new Point(233,48),
                    new Point(265,24),new Point(265,-24),new Point(297,0)}){
                    if(NameplateHover.Hit(view,Win.Map(view,cx+p.X,cy+p.Y,1,1).Location)!=slot)return false;
                }
                foreach(Point p in new Point[]{new Point(-59,-54),new Point(-59,54),new Point(-80,0),
                    new Point(115,-64),new Point(115,65),new Point(285,-37),new Point(284,43),
                    new Point(307,0),new Point(331,0)}){
                    if(NameplateHover.Hit(view,Win.Map(view,cx+p.X,cy+p.Y,1,1).Location)!=-1)return false;
                }
                if(view.Width==1920 && NameplateHover.Hit(view,Win.Map(view,cx+298,cy,1,1).Location)!=-1)return false;
            }
            if(NameplateHover.Hit(view,Win.Map(view,1710,191,1,1).Location)!=-1 ||
               NameplateHover.Hit(view,Win.Map(view,1600,34,1,1).Location)!=-1 ||
               NameplateHover.Hit(view,Win.Map(view,100,880,1,1).Location)!=-1)return false;
            var boxes=Vision.Portraits(view);
            if(Vision.CaptureBounds(view)!=Rectangle.Union(boxes[0],boxes[1]))return false;
        }
        return true;
    }
    static bool SavedLayoutTests(){
        var view=new Rectangle(-1920,-30,1920,1080);
        foreach(string rev in new string[]{"sheet-1","sheet-2","sheet-3","sheet-4","sheet-5"}){
            foreach(string old in new string[]{"80","100","120","140"}){
                bool dual=rev=="sheet-4" || rev=="sheet-5";
                var state=SavedState.Parse(dual?new string[]{rev,"0.4","0.6","0.7","0.3","f18","f36",old}:
                    new string[]{rev,"0.7","0.3","f18","f36",old});
                int expected=rev=="sheet-5"?(old=="80"?80:old=="100"?100:120):
                    rev=="sheet-1"?80:old=="140"?120:old=="120"?100:80;
                if(state.Scale!=expected || state.X!=.7 || state.Y!=.3 ||
                   state.Lines().Contains("f18") || state.Lines().Contains("f36"))return false;
            }
        }
        var v8=SavedState.Parse(new string[]{"sheet-8","0.4","0.3","422","240","game","80"});
        if(v8.Scale!=80 || v8.Language!="" || !v8.HasPosition)return false;
        var blank=new SavedState();
        if(blank.Scale!=120 || blank.HasPosition || SavedState.Load(null).Scale!=120)return false;
        foreach(string scale in new string[]{"80","100","120","", "invalid"}){
            var old=SavedState.Parse(new string[]{"sheet-6","0.4","0.3","422","240","game","f8","f38",scale});
            int expected=scale=="80"?80:scale=="100"?100:120;
            if(old.Scale!=expected || !old.HasPosition || old.Lines().Contains("f8") || old.Lines().Contains("f38"))return false;
            var again=SavedState.Parse(old.Lines());
            if(again.Scale!=expected || again.LastScreenAnchor!=new Point(422,240))return false;
        }
        // Older sheet-7 files may include measured nameplate widths after the scale.
        var legacy=SavedState.Parse(new string[]{"sheet-7","0.4","0.3","422","240","game","f8","f38","100","331","334"});
        if(legacy.Lines().Length!=8 || legacy.Lines()[0]!="sheet-9" || legacy.Scale!=100 || legacy.X!=.4 || legacy.Y!=.3 ||
           legacy.LastScreenAnchor!=new Point(422,240) || !legacy.GameRelative ||
           legacy.Lines().Contains("f8") || legacy.Lines().Contains("f38"))return false;
        var partial=SavedState.Parse(new string[]{"sheet-6","0.4","0.3","422","240","game","f8","f38"});
        if(partial.Scale!=120 || !partial.HasPosition || partial.Lines().Contains("f38"))return false;
        // v9 could save an automatic screen point before the user had ever dragged the handle.
        var noMove=SavedState.Parse(new string[]{"sheet-6","NaN","NaN","1752","299","game","f8","f38","100"});
        if(noMove.HasPosition || noMove.LastScreenAnchor.HasValue || noMove.Scale!=100 ||
           Position.In(view,noMove.Anchor(view,false),0,Size.Empty).Bar.Location!=view.Location)return false;
        var fallback=SavedState.Parse(new string[]{"sheet-5",".4",".6","NaN","NaN","f18","f36","100"});
        if(fallback.X!=.4 || fallback.Y!=.6)return false;
        var sample=new SavedState();
        var point=new Point(view.Left+814,view.Top+215);
        sample.Move(view,point,true);sample.Scale=120;
        var read=SavedState.Parse(sample.Lines());
        if(!read.GameRelative || read.Scale!=120 || read.Lines().Length!=8 ||
           read.LastScreenAnchor!=point || read.Anchor(view,true)!=point || read.Anchor(view,false)!=point)return false;
        var moved=new Rectangle(140,100,960,540);
        if(read.Anchor(moved,true)!=Position.Anchor(moved,read.X,read.Y))return false;
        read.Move(view,point,false);
        return SavedState.Parse(read.Lines()).Anchor(view,true)==point && new SavedState().Scale==120;
    }
    static bool CompactPaperTests(Catalog catalog){
        var plain=catalog.ById["f19"];
        if(plain.Name!="유키히")return false;
        float medium=Sheet.MeasureYukihiMedium(plain);
        using(var first=new Sheet(medium))using(var second=new Sheet(medium)){
            var longForm=catalog.Forms.OrderByDescending(form=>form.Cards.Count).First();
            second.SelectCardPool(plain,"");
            foreach(var v in new Rectangle[]{new Rectangle(0,0,1920,1080),new Rectangle(0,0,320,180)}){
                foreach(int scale in new int[]{80,100,120}){
                    Point low=new Point(v.Right,v.Bottom);
                    Size area=Position.PaperSpace(v,low),other=second.MeasurePaper(area,scale);
                    foreach(var form in new Goddess[]{catalog.ById["f20"],longForm}){
                        first.SelectCardPool(form,"");
                        var dim=first.MeasurePaper(area,scale);var image=first.Image;
                        int tallest=Math.Max(dim.Height,other.Height);
                        var loc=Position.In(v,low,tallest,dim);
                        var peer=Position.In(v,low,tallest,other);
                        if(dim.Width<1 || dim.Height<1 || !v.Contains(loc.Paper) || !v.Contains(peer.Paper) ||
                           loc.Bar!=peer.Bar || Math.Abs(first.DisplayTextPixels-second.DisplayTextPixels)>.001 ||
                           Math.Abs(first.DisplayTextPixels-medium*Position.Zoom(v.Width,scale))>.001 ||
                           dim!=first.MeasurePaper(area,scale) || image!=first.Image)return false;
                    }
                    second.DropCache();
                    if(second.MeasurePaper(area,scale)!=other)return false;
                }
            }
        }
        string[] kinds={"공격","행동","부여","전력","대응"};
        return kinds.Select(Sheet.KindColor).Distinct().Count()==kinds.Length;
    }
    static bool MenuFocusTests(){
        IntPtr game=new IntPtr(11),owner=new IntPtr(12),other=new IntPtr(14);
        foreach(IntPtr target in new IntPtr[]{owner,IntPtr.Zero})
            if(!OverlayApp.MenuStillOwnsFocus(game,game,target,owner) ||
                OverlayApp.MenuStillOwnsFocus(game,other,target,owner) ||
                OverlayApp.MenuStillOwnsFocus(game,IntPtr.Zero,target,owner))return false;
        return !OverlayApp.MenuStillOwnsFocus(game,game,other,owner) &&
               !OverlayApp.MenuStillOwnsFocus(IntPtr.Zero,IntPtr.Zero,owner,owner);
    }
    static bool SpriteTests(Catalog catalog) {
        var picturedForms = new HashSet<string>(catalog.Faces.Select(face => face.Key));
        if (catalog.Fixtures.Count < 10 || catalog.Faces.Count != 58 || catalog.Forms.Count != 55 ||
            !picturedForms.SetEquals(catalog.ById.Keys) ||
            catalog.Forms.SelectMany(f => f.Cards).Select(c => c.Id).Distinct().Count() != 479)
            return false;
        // Real Honoka and Tokoyo A2 crops plus separate base and A1 Thallya HUD fixtures.
        var testedForms = new HashSet<string>(catalog.Fixtures.Select(test => test.Key));
        if (!testedForms.IsSupersetOf(new[] { "f40", "f15", "f30", "f31" })) return false;
        foreach(var test in catalog.Fixtures){
            Match m=Vision.Identify(catalog.Faces,test.Value);
            if(!m.Confident || m.Key!=test.Key)return false;
        }
        if(Vision.Identify(catalog.Faces,new byte[96*96*3]).Confident)return false;
        Rectangle[] r=Vision.Portraits(new Rectangle(0,0,1920,1080));
        if(r[0]!=new Rectangle(1474,66,118,118)||r[1]!=new Rectangle(1524,197,118,118))return false;
        Rectangle region=Rectangle.Union(r[0],r[1]);
        for(int i=0;i<2;i++)r[i].Offset(-region.X,-region.Y);
        using(var frame=new Bitmap(region.Width,region.Height,PixelFormat.Format24bppRgb)){
            using(var g=Graphics.FromImage(frame)){g.Clear(Color.Black);g.FillRectangle(Brushes.Red,r[0]);g.FillRectangle(Brushes.Blue,r[1]);}
            for(int i=0;i<2;i++){
                byte[] rgb=Vision.ReadPortrait(frame,r[i]);int active=i==0?0:2;
                for(int k=0;k<rgb.Length;k++)if(rgb[k]!=(k%3==active?255:0))return false;
            }
        }
        return catalog.ById["f8"].Cards.Any(c=>c.Name=="후려베기"&&c.Damage=="3/1"&&c.Effect=="—") &&
               catalog.Forms.SelectMany(f=>f.Cards).Any(c=>c.Name=="난타"&&c.Damage=="2/1");
    }
    static bool WindowTests(){
        using(var game=new HandleBar())using(var sheet=new Board())using(var grip=new HandleBar()){
            game.Text="Furuyoni z-order fixture";grip.Text="Furuyoni grip fixture";
            game.Opacity=sheet.Opacity=grip.Opacity=0;
            var space=new Rectangle(-30000,-30000,120,30);
            game.Place(space);sheet.Place(space);grip.Place(space);
            int passive=Win.ExLayered|Win.ExTransparent|Win.ExNoActivate;
            if((Win.GetWindowLong(sheet.Handle,-20)&passive)!=passive)return false;
            int style=Win.GetWindowLong(grip.Handle,-20);
            if((style&Win.ExTransparent)!=0 || (style&Win.ExNoActivate)==0 ||
               grip.ShowInTaskbar || grip.FormBorderStyle!=FormBorderStyle.None)return false;
            for(int i=0;i<2;i++){
                Win.RaiseWithoutFocus(game.Handle);
                if(Win.AboveGame(grip.Handle,game.Handle))return false;
                Win.RaiseWithoutFocus(sheet.Handle);Win.RaiseWithoutFocus(grip.Handle);
                if(!Win.AboveGame(grip.Handle,sheet.Handle) || !Win.AboveGame(sheet.Handle,game.Handle) ||
                   Win.GetForegroundWindow()==grip.Handle || Win.GetForegroundWindow()==sheet.Handle)return false;
            }
            return true;
        }
    }
    const string ProbeName=@"Local\Furuyoni.ReferenceTable.Check.";
    static string ProbeSettings(string token){return Path.Combine(Path.GetTempPath(),"Furuyoni-overlay-check-"+token+".txt");}
    static int RunCloseProbe(string token,uint gamePid){
        Guid id;
        if(!Guid.TryParseExact(token,"N",out id))return 2;
        using(var ready=EventWaitHandle.OpenExisting(ProbeName+token+".ready"))
        using(var close=EventWaitHandle.OpenExisting(ProbeName+token+".close"))
        using(var app=new OverlayApp(new Catalog(),true,ProbeSettings(token))){
            Form grip=app.MainForm;
            grip.Opacity=0;
            bool verified=false;Point lastPosition=Point.Empty;
            grip.Shown+=delegate {
                try{
                    verified=!grip.ShowInTaskbar && grip.FormBorderStyle==FormBorderStyle.None &&
                        Win.IsWindowVisible(grip.Handle) && app.CheckPortraitSheet(out lastPosition);
                }catch(Exception){verified=false;}
                if(!verified){ready.Set();grip.Close();return;}
                IntPtr handle=grip.Handle;
                if(gamePid!=0)app.TrackProcess(gamePid);
                ready.Set();
                if(gamePid==0)ThreadPool.QueueUserWorkItem(delegate{
                    close.WaitOne(12000);
                    Win.PostMessage(handle,0x0010,IntPtr.Zero,IntPtr.Zero);
                });
            };
            Application.Run(app);
            var persisted=SavedState.Load(ProbeSettings(token));
            return verified && grip.IsDisposed && Application.OpenForms.Count==0 && persisted.LastScreenAnchor==lastPosition &&
                persisted.Scale==80 && File.ReadAllLines(ProbeSettings(token)).SequenceEqual(persisted.Lines())?0:2;
        }
    }
    static System.Diagnostics.Process StartProbe(string args,string directory){
        var start=new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,args);
        start.WorkingDirectory=directory;start.UseShellExecute=false;
        return System.Diagnostics.Process.Start(start);
    }
    static void EndProbe(System.Diagnostics.Process child){
        if(child==null)return;
        try{if(!child.WaitForExit(1500)){child.Kill();child.WaitForExit(1500);}}
        finally{child.Dispose();}
    }
    static bool FolderAndCloseTest(bool gameExit){
        string token=Guid.NewGuid().ToString("N");
        string source=Path.Combine(Path.GetTempPath(),"Furuyoni-overlay-check-"+token),moved=source+"-released";
        if(Directory.Exists(source)||Directory.Exists(moved))return false;
        Directory.CreateDirectory(source);
        try{
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,ProbeName+token+".ready"))
            using(var close=new EventWaitHandle(false,EventResetMode.ManualReset,ProbeName+token+".close")){
                System.Diagnostics.Process dummy=null,overlay=null;
                try{
                    string args="--check-close "+token;
                    if(gameExit){
                        dummy=StartProbe("--check-game "+token,AppDomain.CurrentDomain.BaseDirectory);
                        args+=" "+dummy.Id.ToString(CultureInfo.InvariantCulture);
                    }
                    File.WriteAllLines(ProbeSettings(token),new string[]{"sheet-7","NaN","NaN","","","game","f18","f36","120"});
                    overlay=StartProbe(args,source);
                    if(!ready.WaitOne(12000))return false;
                    Directory.Move(source,moved);
                    close.Set();
                    return overlay.WaitForExit(6000) && overlay.ExitCode==0;
                }finally{close.Set();EndProbe(dummy);EndProbe(overlay);}
            }
        }finally{
            if(File.Exists(ProbeSettings(token)))File.Delete(ProbeSettings(token));
            if(Directory.Exists(source))Directory.Delete(source,false);
            if(Directory.Exists(moved))Directory.Delete(moved,false);
        }
    }
    // An open copy of the preceding release shares our mutex. Ask that specific
    // viewer to close normally before retrying, just as its grip's X would.
    static bool ClosePreviousGrip(){
        return CloseKnownGrip("후루요니 요약표 · 상대 여신","2fa8876b") ||
               CloseKnownGrip("후루요니 요약표 · 여신 도구","e4a75015") ||
               CloseKnownGrip("후루요니 요약표 · 촬영 및 고정","1351cdf4") ||
               CloseKnownGrip("후루요니 요약표 · 두 번째 여신 손잡이","4b19daa4") ||
               CloseKnownGrip("후루요니 요약표 · 오버레이 손잡이","90a07242");
    }
    static bool CloseKnownGrip(string title,string build){
        IntPtr window=Win.FindWindow(null,title);
        if(window==IntPtr.Zero)return false;
        string previousExe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Furuyoni","ReferenceTable",build,"Furuyoni_Table.exe");
        try{
            using(var process=System.Diagnostics.Process.GetProcessById((int)Win.ProcessId(window))){
                var module=process.MainModule;
                if(module==null || !String.Equals(module.FileName,previousExe,StringComparison.OrdinalIgnoreCase) ||
                   Win.ProcessId(window)!=(uint)process.Id)return false;
                return Win.PostMessage(window,0x0010,IntPtr.Zero,IntPtr.Zero);
            }
        }catch(ArgumentException){}catch(InvalidOperationException){}catch(Win32Exception){}
        return false;
    }
    static bool TakeInstance(Mutex instance){
        try{return instance.WaitOne(0);}
        catch(AbandonedMutexException){return true;}
    }
    // Optional developer fixtures: one independent 96 x 96 RGB crop per labeled TSV row.
    static int CheckPortraitFiles(string directory) {
        var catalog = new Catalog(true);
        if (!SpriteTests(catalog)) return 12;
        if (!UiLang.Test(catalog)) return 13;
        if (directory == null) return 0;
        string[] paths = Directory.GetFiles(directory, "*.tsv");
        if (paths.Length == 0) return 12;
        int tested = 0;
        foreach (string path in paths) {
            foreach (string line in File.ReadLines(path, Encoding.UTF8)) {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] fields = line.Split('\t');
                if (fields.Length != 3) return 12;
                var match = Vision.Identify(catalog.Faces, Convert.FromBase64String(fields[2]));
                bool passed = fields[1] == "?" ? !match.Confident : match.Confident && match.Key == fields[1];
                if (!passed) { Console.Error.WriteLine("{0}: expected {1}, got {2} ({3:F3}, gap {4:F3})",
                    fields[0], fields[1], match.Key, match.Score, match.Gap); return 12; }
                tested++;
            }
        }
        Console.WriteLine("{0} external portrait cases passed.", tested);
        return tested > 0 ? 0 : 12;
    }
    [STAThread] static int Main(string[] args) {
        bool facesOnly = args.Length > 0 && args[0] == "--check-faces";
        bool check=facesOnly || (args.Length>0 && args[0]=="--self-test");
        bool probe=args.Length>=2 && (args[0]=="--check-close" || args[0]=="--check-game");
        try {
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            if (check && !HonokaIcon.Check()) return 17;
            if (facesOnly) return args.Length <= 2 ? CheckPortraitFiles(args.Length == 2 ? args[1] : null) : 2;
            Win.Dpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(probe){
                if(args[0]=="--check-game"){
                    Guid token;
                    if(!Guid.TryParseExact(args[1],"N",out token))return 2;
                    using(var close=EventWaitHandle.OpenExisting(ProbeName+args[1]+".close"))return close.WaitOne(20000)?0:2;
                }
                uint pid=0;
                if(args.Length==3 && !UInt32.TryParse(args[2],out pid))return 2;
                return RunCloseProbe(args[1],pid);
            }
            if(check){
                var sample=new Catalog(true);
                if(!PlacementTests() || !SavedLayoutTests() || !NameplateHoverTests() || !MenuFocusTests())return 11;
                if(!SpriteTests(sample))return 12;
                if(!UiLang.Test(sample)||!CompactPaperTests(sample))return 13;
                if(!WindowTests())return 14;
                if(!FolderAndCloseTest(false))return 15;
                if(!FolderAndCloseTest(true))return 16;
                return 0;
            }
            var data=new Catalog();
            using(var instance=new Mutex(false,@"Local\Furuyoni.ReferenceSheets.CompactOverlay")){
                bool owns=TakeInstance(instance);
                if(!owns){
                    bool previousClosing=false;
                    for(int attempt=0;attempt<75;attempt++){
                        var existing=Win.FindWindow(null,Win.ToolbarTitle);
                        if(existing!=IntPtr.Zero){
                            uint pid;Win.GetWindowThreadProcessId(existing,out pid);
                            Win.AllowSetForegroundWindow(pid);
                            if(Win.PostMessage(existing,Win.ShowSheetMessage,IntPtr.Zero,IntPtr.Zero))return 0;
                        }
                        if(!previousClosing && existing==IntPtr.Zero && attempt%8==0)previousClosing=ClosePreviousGrip();
                        if(TakeInstance(instance)){owns=true;break;}
                        Thread.Sleep(60);
                    }
                }
                if(!owns){
                    UiLang.Code=UiLang.Resolve(SavedState.Load(SavedState.DefaultPath).Language,CultureInfo.CurrentUICulture.Name);
                    throw new InvalidOperationException(UiLang.Label("error.open"));
                }
                try {using(var app=new OverlayApp(data))Application.Run(app);}
                finally {instance.ReleaseMutex();}
            }
            return 0;
        } catch(Exception ex){
            if(!check && !probe)MessageBox.Show(UiLang.Label("error.start")+"\n\n"+ex.Message,UiLang.Label("title"),MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
}
