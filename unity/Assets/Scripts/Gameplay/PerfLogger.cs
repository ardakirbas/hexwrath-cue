using System;
using System.Globalization;
using System.IO;
using System.Text;
using Hexwrath.UI;
using Unity.Profiling;
using UnityEngine;

namespace Hexwrath.Gameplay
{
    /// <summary>
    /// Dalga 4 / A-10 — kare süresi ölçüm günlüğü (docs/brainstorm/gorsel-yukseltme-A-atmosfer.md §10).
    /// Yalnız "-hexperf" geliştirme bayrağıyla ya da AutoShot "perf" moduyla açılır; bayrak yoksa hiçbir
    /// nesne kurulmaz, normal oyunu etkilemez.
    ///
    /// Ölçülenler: duvar saati kare süresi (Time.unscaledDeltaTime), FrameTimingManager CPU/GPU ms
    /// (Player Settings → Frame Timing Stats açıksa; kapalıysa sütun boş kalır), ProfilerRecorder sayaçları
    /// (draw call, setpass, üçgen, köşe, batch, kare başına GC ayırma, ana iş parçacığı ms, sistem belleği).
    /// Süre sonunda CSV + özet satırı (ortalama, p50, p95, p99, max) yazar; varsayılan klasör
    /// Application.persistentDataPath, dosya adı hexperf_&lt;etiket&gt;_&lt;zaman&gt;.csv (+ .summary.txt).
    ///
    /// Sıcak yol ayırma yapmaz: her kare önceden ayrılmış float dizilerine bir satır yazar, biçimleme
    /// yalnız süre bitince bir kez çalışır.
    /// </summary>
    public class PerfLogger : MonoBehaviour
    {
        /// <summary>60 FPS bütçesi: 1000 / 60 ms.</summary>
        public const float BudgetMs = 16.67f;
        /// <summary>Kabul eşiği: p95 ≤ 13 ms (bütçenin ~%78'i; %20–30 headroom).</summary>
        public const float AcceptP95Ms = 13f;

        const int Capacity = 24000;   // 60 sn × 400 kare/sn (daha hızlıysa fazlası overflow sayılır)
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static PerfLogger Instance { get; private set; }

        public bool Capturing { get; private set; }
        public bool CaptureDone { get; private set; }
        public float DurationSeconds => durationSeconds;
        public float Progress => durationSeconds > 0f ? Mathf.Clamp01(elapsed / durationSeconds) : 0f;
        public string LastCsvPath { get; private set; }
        public string LastSummaryPath { get; private set; }
        public string LastSummaryLine { get; private set; }

        // Komut satırı: -hexperfdir <klasör>, -hexperftag <etiket>, -hexperfsec <saniye>
        string outDir;
        string label = "room";
        float durationSeconds = 60f;
        bool autoStart;
        double readySince = -1d;   // autoStart: başlangıç ekranı kapandığı an (oda yükleme sarsıntısı ölçüme girmesin diye 1,5 sn pay)
        const double AutoStartSettle = 1.5;

        // Kare başına bir satır; NaN = o karede ölçülemedi (CSV'de boş alan).
        int count;
        int overflow;
        float elapsed;
        DateTime startedAt;
        readonly float[] tSec = new float[Capacity];
        readonly float[] frameMs = new float[Capacity];
        readonly float[] cpuMs = new float[Capacity];
        readonly float[] gpuMs = new float[Capacity];
        readonly float[] ftmMainMs = new float[Capacity];
        readonly float[] ftmRenderMs = new float[Capacity];
        readonly float[] mainThreadMs = new float[Capacity];
        readonly float[] drawCalls = new float[Capacity];
        readonly float[] setPass = new float[Capacity];
        readonly float[] triangles = new float[Capacity];
        readonly float[] vertices = new float[Capacity];
        readonly float[] batches = new float[Capacity];
        readonly float[] gcAllocB = new float[Capacity];
        readonly float[] sysMemMb = new float[Capacity];

        readonly FrameTiming[] timings = new FrameTiming[1];
        ProfilerRecorder recDraw, recSetPass, recTri, recVert, recBatch, recGcAlloc, recMainThread, recSysMem;
        bool recordersStarted;
        bool ftmEnabled;
        int ftmHits;
        int ftmMisses;

        // ------------------------------------------------------------------ Kurulum

        /// <summary>Phase1Bootstrap çağırır: "-hexperf" verilmemişse hiçbir şey yapmaz (null döner).</summary>
        public static PerfLogger TryEnable(Phase1Bootstrap bootstrap)
        {
            if (!HasFlag("-hexperf")) return null;
            var p = Ensure(bootstrap);
            p.autoStart = true;
            return p;
        }

        /// <summary>AutoShot "perf" modu çağırır: bayrak olmasa da günlükçüyü kurar, yakalamayı AutoShot başlatır.</summary>
        public static PerfLogger Ensure(Phase1Bootstrap bootstrap)
        {
            if (Instance != null)
            {
                Instance.autoStart = false;
                return Instance;
            }
            var go = new GameObject("PerfLogger");
            var p = go.AddComponent<PerfLogger>();
            p.ReadArgs();
            return p;
        }

        static bool HasFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++) if (args[i] == flag) return true;
            return false;
        }

        static string ArgValue(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == flag) return args[i + 1];
            return null;
        }

        void ReadArgs()
        {
            string d = ArgValue("-hexperfdir");
            if (!string.IsNullOrEmpty(d)) outDir = d;
            string t = ArgValue("-hexperftag");
            if (!string.IsNullOrEmpty(t)) label = t;
            string s = ArgValue("-hexperfsec");
            if (!string.IsNullOrEmpty(s) && float.TryParse(s, NumberStyles.Float, Inv, out float secs))
                durationSeconds = Mathf.Clamp(secs, 5f, 600f);
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            ReleaseRecorders();
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ Yakalama

        /// <summary>
        /// Örneklemeyi başlatır; <paramref name="seconds"/> saniye sonra CSV + özet yazılır ve CaptureDone olur.
        /// <paramref name="directory"/> boşsa -hexperfdir ya da persistentDataPath kullanılır.
        /// </summary>
        public void BeginCapture(string captureTag, string directory, float seconds)
        {
            autoStart = false;
            EnsureRecorders();
            if (!string.IsNullOrEmpty(captureTag)) label = captureTag;
            if (!string.IsNullOrEmpty(directory)) outDir = directory;
            if (seconds > 0.5f) durationSeconds = seconds;

            count = 0; overflow = 0; elapsed = 0f; ftmHits = 0; ftmMisses = 0;
            CaptureDone = false;
            Capturing = true;
            LastCsvPath = null;
            LastSummaryPath = null;
            LastSummaryLine = null;
            startedAt = DateTime.Now;

            Debug.Log("[Hexwrath] PERF start tag=" + label + " secs=" + durationSeconds.ToString("0.#", Inv) + " dir=" + ResolveDir()
                + " ftm=" + (ftmEnabled ? "on" : "off") + " counters=" + (recDraw.Valid ? "on" : "off")
                + " env=" + EnvLine());
        }

        void EnsureRecorders()
        {
            if (recordersStarted) return;
            recordersStarted = true;
            recDraw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            recSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            recTri = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            recVert = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count");
            recBatch = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            recGcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            recSysMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            recMainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            ftmEnabled = FrameTimingManager.IsFeatureEnabled();
        }

        void ReleaseRecorders()
        {
            if (!recordersStarted) return;
            recordersStarted = false;
            Dispose(ref recDraw); Dispose(ref recSetPass); Dispose(ref recTri); Dispose(ref recVert); Dispose(ref recBatch);
            Dispose(ref recGcAlloc); Dispose(ref recSysMem); Dispose(ref recMainThread);
        }

        static void Dispose(ref ProfilerRecorder r)
        {
            if (r.Valid) r.Dispose();
            r = default;
        }

        void Update()
        {
            if (!Capturing)
            {
                // "-hexperf" tek başına: başlangıç/duraklatma ekranı kapanınca (oyun içi) 1,5 sn yerleşme payından sonra başlar.
                if (autoStart && !CaptureDone)
                {
                    if (MenuScreens.BlocksGameplay) { readySince = -1d; return; }
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (readySince < 0d) readySince = now;
                    if (now - readySince >= AutoStartSettle) BeginCapture(label, outDir, durationSeconds);
                }
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float ms = dt * 1000f;
            if (ms <= 0.001f) return;   // geçersiz kare (duraklatılmış / ilk kare) — istatistiğe girmez

            // FrameTimingManager: yakalama her karede çağrılmalı; en güncel zamanlama birkaç kare gecikmeli gelir.
            float cpu = float.NaN, gpu = float.NaN, fm = float.NaN, fr = float.NaN;
            if (ftmEnabled)
            {
                FrameTimingManager.CaptureFrameTimings();
                uint got = FrameTimingManager.GetLatestTimings(1, timings);
                if (got > 0)
                {
                    ftmHits++;
                    FrameTiming t = timings[0];
                    if (t.cpuFrameTime > 0.0) cpu = (float)t.cpuFrameTime;
                    if (t.gpuFrameTime > 0.0) gpu = (float)t.gpuFrameTime;
                    if (t.cpuMainThreadFrameTime > 0.0) fm = (float)t.cpuMainThreadFrameTime;
                    if (t.cpuRenderThreadFrameTime > 0.0) fr = (float)t.cpuRenderThreadFrameTime;
                }
                else ftmMisses++;
            }

            float mt = float.NaN;
            if (recMainThread.Valid && recMainThread.LastValue > 0) mt = recMainThread.LastValue / 1e6f;   // ns → ms

            if (count < Capacity)
            {
                int i = count++;
                tSec[i] = elapsed + dt;
                frameMs[i] = ms;
                cpuMs[i] = cpu;
                gpuMs[i] = gpu;
                ftmMainMs[i] = fm;
                ftmRenderMs[i] = fr;
                mainThreadMs[i] = mt;
                drawCalls[i] = Counter(recDraw);
                setPass[i] = Counter(recSetPass);
                triangles[i] = Counter(recTri);
                vertices[i] = Counter(recVert);
                batches[i] = Counter(recBatch);
                gcAllocB[i] = Counter(recGcAlloc);
                sysMemMb[i] = Counter(recSysMem) / (1024f * 1024f);
            }
            else overflow++;

            elapsed += dt;
            if (elapsed >= durationSeconds) Finish();
        }

        static float Counter(ProfilerRecorder r) => r.Valid ? r.LastValue : float.NaN;

        // ------------------------------------------------------------------ Rapor

        void Finish()
        {
            Capturing = false;
            CaptureDone = true;
            string dir = ResolveDir();
            string stem = "hexperf_" + SafeName(label) + "_" + startedAt.ToString("yyyyMMdd-HHmmss", Inv);
            string csvPath = Path.Combine(dir, stem + ".csv");
            string sumPath = Path.Combine(dir, stem + ".summary.txt");

            Stat frame = Compute(frameMs, count);
            Stat cpu = Compute(cpuMs, count);
            Stat gpu = Compute(gpuMs, count);
            Stat ftmMain = Compute(ftmMainMs, count);
            Stat ftmRender = Compute(ftmRenderMs, count);
            Stat mt = Compute(mainThreadMs, count);
            Stat draw = Compute(drawCalls, count);
            Stat sp = Compute(setPass, count);
            Stat tri = Compute(triangles, count);
            Stat vert = Compute(vertices, count);
            Stat batch = Compute(batches, count);
            Stat gc = Compute(gcAllocB, count);
            Stat mem = Compute(sysMemMb, count);

            int over16 = 0, over33 = 0;
            for (int i = 0; i < count; i++)
            {
                if (frameMs[i] > BudgetMs) over16++;
                if (frameMs[i] > BudgetMs * 2f) over33++;
            }
            float pct16 = count > 0 ? 100f * over16 / count : 0f;
            float pct33 = count > 0 ? 100f * over33 / count : 0f;

            string verdict = !frame.Has ? "NODATA" : frame.p95 <= AcceptP95Ms ? "PASS" : frame.p95 <= BudgetMs ? "THIN" : "FAIL";
            float headroom = frame.Has ? (BudgetMs - frame.p95) / BudgetMs * 100f : 0f;

            var sb = new StringBuilder(512);
            sb.Append("[Hexwrath] PERF summary tag=").Append(label)
              .Append(" res=").Append(Screen.width).Append('x').Append(Screen.height)
              .Append(" frames=").Append(count).Append(" dur=").Append(elapsed.ToString("0.0", Inv)).Append("s overflow=").Append(overflow)
              .Append(" | frame_ms ").Append(StatLine(frame))
              .Append(" over16.67=").Append(pct16.ToString("0.0", Inv)).Append("% over33.3=").Append(pct33.ToString("0.0", Inv)).Append('%')
              .Append(" | cpu_ms(FTM) ").Append(StatLine(cpu))
              .Append(" | gpu_ms(FTM) ").Append(StatLine(gpu))
              .Append(" | ftm_main_ms ").Append(StatLine(ftmMain))
              .Append(" | ftm_render_ms ").Append(StatLine(ftmRender))
              .Append(" | main_thread_ms ").Append(StatLine(mt))
              .Append(" | draw_calls ").Append(StatLine(draw))
              .Append(" | triangles ").Append(StatLine(tri))
              .Append(" | setpass_calls ").Append(StatLine(sp))
              .Append(" | batches ").Append(StatLine(batch))
              .Append(" | vertices ").Append(StatLine(vert))
              .Append(" | gc_alloc_kb ").Append(StatLine(Scale(gc, 1f / 1024f)))
              .Append(" | sys_mem_mb ").Append(StatLine(mem))
              .Append(" | ftm_hits=").Append(ftmHits).Append('/').Append(ftmHits + ftmMisses)
              .Append(" | budget=").Append(BudgetMs.ToString("0.00", Inv)).Append("ms accept_p95<=").Append(AcceptP95Ms.ToString("0.00", Inv))
              .Append("ms verdict=").Append(verdict).Append(" headroom=").Append(headroom.ToString("0.0", Inv)).Append('%');
            LastSummaryLine = sb.ToString();

            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(csvPath, BuildCsv(), new UTF8Encoding(false));
                LastCsvPath = csvPath;

                var note = new StringBuilder(768);
                note.AppendLine("# Hexwrath perf — " + label + " — " + startedAt.ToString("yyyy-MM-dd HH:mm:ss", Inv));
                note.AppendLine("# csv: " + csvPath);
                note.AppendLine("# env: " + EnvLine());
                note.AppendLine("# columns: frame,t_s,frame_ms,cpu_ms,gpu_ms,ftm_main_ms,ftm_render_ms,main_thread_ms,draw_calls,setpass_calls,triangles,vertices,batches,gc_alloc_b,sys_mem_mb");
                note.AppendLine("# frame_ms = duvar saati (Time.unscaledDeltaTime); cpu/gpu/ftm_* = FrameTimingManager (boşsa kapalı/destek yok); main_thread_ms = ProfilerRecorder \"Main Thread\"");
                note.AppendLine("# budget 16.67 ms (60 FPS), headroom %20–30, kabul p95 ≤ 13 ms; verdict PASS|THIN|FAIL");
                note.AppendLine(LastSummaryLine);
                File.WriteAllText(sumPath, note.ToString(), new UTF8Encoding(false));
                LastSummaryPath = sumPath;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Hexwrath] PERF yazılamadı: " + e.Message);
            }

            Debug.Log(LastSummaryLine);
            Debug.Log("[Hexwrath] PERF files csv=" + (LastCsvPath ?? "-") + " summary=" + (LastSummaryPath ?? "-"));
            ReleaseRecorders();
        }

        string BuildCsv()
        {
            var sb = new StringBuilder(count * 88 + 160);
            sb.Append("frame,t_s,frame_ms,cpu_ms,gpu_ms,ftm_main_ms,ftm_render_ms,main_thread_ms,draw_calls,setpass_calls,triangles,vertices,batches,gc_alloc_b,sys_mem_mb\n");
            for (int i = 0; i < count; i++)
            {
                sb.Append(i).Append(',');
                sb.Append(F(tSec[i], "0.000")).Append(',');
                sb.Append(F(frameMs[i], "0.00")).Append(',');
                sb.Append(F(cpuMs[i], "0.00")).Append(',');
                sb.Append(F(gpuMs[i], "0.00")).Append(',');
                sb.Append(F(ftmMainMs[i], "0.00")).Append(',');
                sb.Append(F(ftmRenderMs[i], "0.00")).Append(',');
                sb.Append(F(mainThreadMs[i], "0.00")).Append(',');
                sb.Append(I(drawCalls[i])).Append(',');
                sb.Append(I(setPass[i])).Append(',');
                sb.Append(I(triangles[i])).Append(',');
                sb.Append(I(vertices[i])).Append(',');
                sb.Append(I(batches[i])).Append(',');
                sb.Append(I(gcAllocB[i])).Append(',');
                sb.Append(F(sysMemMb[i], "0.0")).Append('\n');
            }
            return sb.ToString();
        }

        static string F(float v, string fmt) => float.IsNaN(v) ? "" : v.ToString(fmt, Inv);

        static string I(float v) => float.IsNaN(v) ? "" : ((long)Math.Round(v)).ToString(Inv);

        string ResolveDir()
        {
            if (!string.IsNullOrEmpty(outDir)) return outDir;
            return Application.persistentDataPath;
        }

        static string SafeName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "run";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            }
            return sb.ToString();
        }

        static string EnvLine()
        {
            return SystemInfo.deviceModel + " | " + SystemInfo.processorType + " x" + SystemInfo.processorCount
                + " | " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ")"
                + " | mem " + SystemInfo.systemMemorySize + " MB | " + SystemInfo.operatingSystem
                + " | Unity " + Application.unityVersion + " | targetFps " + Application.targetFrameRate
                + " | vSync " + QualitySettings.vSyncCount;
        }

        // ------------------------------------------------------------------ İstatistik

        struct Stat
        {
            public int n;
            public float avg, p50, p95, p99, min, max;
            public bool Has => n > 0;
        }

        /// <summary>Yalnız ilk <paramref name="n"/> örneği okur (dizinin gerisi 0'dır, istatistiğe girmemeli).</summary>
        static Stat Compute(float[] src, int n)
        {
            int total = 0;
            for (int i = 0; i < n; i++) if (!float.IsNaN(src[i])) total++;
            if (total == 0) return default;

            var vals = new float[total];
            int k = 0;
            double sum = 0d;
            for (int i = 0; i < n; i++)
            {
                float v = src[i];
                if (float.IsNaN(v)) continue;
                vals[k++] = v;
                sum += v;
            }
            Array.Sort(vals);
            Stat s;
            s.n = k;
            s.avg = (float)(sum / k);
            s.min = vals[0];
            s.max = vals[k - 1];
            s.p50 = Pct(vals, 0.50f);
            s.p95 = Pct(vals, 0.95f);
            s.p99 = Pct(vals, 0.99f);
            return s;
        }

        /// <summary>En yakın sıra (nearest-rank) yüzdelik.</summary>
        static float Pct(float[] sorted, float p)
        {
            int n = sorted.Length;
            int idx = (int)Math.Ceiling(p * n) - 1;
            if (idx < 0) idx = 0;
            if (idx >= n) idx = n - 1;
            return sorted[idx];
        }

        static Stat Scale(Stat s, float f)
        {
            if (!s.Has) return s;
            s.avg *= f; s.p50 *= f; s.p95 *= f; s.p99 *= f; s.min *= f; s.max *= f;
            return s;
        }

        static string StatLine(Stat s)
        {
            if (!s.Has) return "yok";
            return "avg=" + s.avg.ToString("0.00", Inv) + " p50=" + s.p50.ToString("0.00", Inv) + " p95=" + s.p95.ToString("0.00", Inv)
                + " p99=" + s.p99.ToString("0.00", Inv) + " max=" + s.max.ToString("0.00", Inv) + " n=" + s.n;
        }
    }
}
