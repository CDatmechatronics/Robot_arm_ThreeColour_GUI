using Newtonsoft.Json.Linq;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace GUI_DAT_KTLT
{
    public class VisionResult
    {
        public string Shape { get; set; }   // SQUARE / RECTANGLE / CIRCLE / PYRAMID
        public float X { get; set; }        // Toạ độ X thực (cùng đơn vị với hiệu chuẩn bên Python)
        public float Y { get; set; }        // Toạ độ Y thực
    }

    /// <summary>
    /// Poll http://127.0.0.1:5000/detect. Vật phải đứng yên STABLE_FRAMES frame MỚI liên tiếp
    /// (theo fid) mới bắn OnProductDetected.
    /// Thay đổi so với bản cũ:
    ///  - POLL 200 ms × 5 frame (~1 s) thay vì 2000 ms × 4 (~8 s).
    ///  - Dùng fid để không đếm lặp cùng một frame; dùng age_ms để bỏ kết quả cũ khi Python treo.
    ///  - Pause()/Resume(): trong lúc robot gắp không bắn event trùng.
    ///  - OnLiveDetection cho UI hiển thị realtime; OnServerStateChanged báo server on/off.
    /// Mọi event bắn từ thread nền → Form1 phải marshal sang UI thread.
    /// </summary>
    public class VisionProcessor
    {
        private const string DETECT_URL = "http://127.0.0.1:5000/detect";
        // === [NEW CODE START] === Giảm độ trễ từ lúc vật xuất hiện tới lúc robot gắp (trước đây 200 ms × 5 frame mới ≥ ~1 s + thời gian Python ra frame)
        // [OLD] private const int POLL_MS = 200;
        // [OLD] private const int STABLE_FRAMES = 5;
        private const int POLL_MS = 50;         // hỏi Python 20 lần/giây; frame trùng fid vẫn bị bỏ nên không đếm lặp
        private const int STABLE_FRAMES = 3;    // vật đứng yên 3 frame MỚI liên tiếp là gắp. Nếu robot gắp khi vật chưa dừng hẳn → tăng lại 4–5
        // === [NEW CODE END] ===
        private const float STABLE_RADIUS = 2.5f;   // cùng đơn vị với X,Y
        private const double MAX_AGE_MS = 1000;     // kết quả cũ hơn → coi như không có
        private const string NO_OBJECT_SHAPE = "---";

        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        private CancellationTokenSource _cts;
        private readonly object _lock = new object();
        private volatile bool _paused = false;
        private long _lastFid = -1;
        private bool _serverOnline = false;

        private string _pendingShape = "";
        private float _pendingX, _pendingY;
        private int _stableCount = 0;

        // === [NEW CODE START] === Chống báo lặp: mỗi vật chỉ báo OnProductDetected đúng 1 lần
        // Sau khi báo, "khoá" lại cho tới khi KHÔNG thấy vật liên tục NEW_OBJECT_GAP_MS (vật đã được gắp đi);
        // lần thấy ổn định kế tiếp mới tính là VẬT MỚI. Đo thời gian vắng vật cả khi đang Pause (robot đang gắp).
        private const int NEW_OBJECT_GAP_MS = 1000;
        private bool _latched = false;
        private DateTime _absentSince = DateTime.MinValue;
        // === [NEW CODE END] ===

        public event Action<VisionResult> OnProductDetected;   // vật ổn định → gắp
        public event Action<VisionResult> OnLiveDetection;     // mỗi lần poll; null = không thấy vật
        public event Action<bool> OnServerStateChanged;
        public event Action<string> OnLogMessage;

        public bool IsStreaming { get; private set; }
        public bool IsPaused { get { return _paused; } }

        public void StartVisionStream()
        {
            if (IsStreaming) return;
            IsStreaming = true;
            _cts = new CancellationTokenSource();
            _lastFid = -1;
            ResetDebounce();
            ResetLatch();   // [NEW] bật lại camera: vật đầu tiên thấy là vật mới
            Log("Bắt đầu poll /detect mỗi " + POLL_MS + " ms.");
            CancellationToken token = _cts.Token;
            Task.Run(() => PollLoop(token));
        }

        public void StopVisionStream()
        {
            if (!IsStreaming) return;
            IsStreaming = false;
            if (_cts != null) _cts.Cancel();
            ResetDebounce();
            ResetLatch();   // [NEW]
            SetServerOnline(false);
            Log("Đã dừng poll /detect.");
        }

        /// <summary>Tạm dừng việc đếm ổn định (robot đang gắp). Live label vẫn cập nhật.</summary>
        public void Pause() { _paused = true; ResetDebounce(); }

        /// <summary>Tiếp tục sau khi robot xong. Debounce bắt đầu lại từ 0.</summary>
        public void Resume() { ResetDebounce(); _paused = false; }

        private async Task PollLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try { await PollOnceAsync(token); }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    Log("Lỗi: " + ex.Message);
                    ResetDebounce();
                }

                try { await Task.Delay(POLL_MS, token); }
                catch (OperationCanceledException) { break; }
            }
        }

        private async Task PollOnceAsync(CancellationToken token)
        {
            string json;
            try
            {
                HttpResponseMessage resp = await _http.GetAsync(DETECT_URL, token);
                resp.EnsureSuccessStatusCode();
                json = await resp.Content.ReadAsStringAsync();
            }
            catch (Exception)
            {
                if (token.IsCancellationRequested) throw;
                // Server chưa chạy / timeout: báo offline, không nuốt im lặng
                SetServerOnline(false);
                ResetDebounce();
                RaiseLive(null);
                return;
            }
            SetServerOnline(true);

            JObject obj = JObject.Parse(json);
            string shape = ((string)obj["shape"] ?? "").Trim().ToUpperInvariant();
            float x = obj.Value<float?>("x") ?? 0f;
            float y = obj.Value<float?>("y") ?? 0f;
            long fid = obj.Value<long?>("fid") ?? -1;
            double ageMs = obj.Value<double?>("age_ms") ?? 0;

            // Frame cũ (Python chưa có frame mới) → không đếm lặp
            if (fid >= 0 && fid == _lastFid) return;
            _lastFid = fid;

            if (shape.Length == 0 || shape == NO_OBJECT_SHAPE || ageMs > MAX_AGE_MS)
            {
                ResetDebounce();
                NoteAbsent();   // [NEW] đếm thời gian vắng vật để mở khoá "vật mới"
                RaiseLive(null);
                return;
            }
            NotePresent();      // [NEW] đang thấy vật → huỷ đếm thời gian vắng

            VisionResult live = new VisionResult { Shape = shape, X = x, Y = y };
            RaiseLive(live);

            if (_paused) return;

            bool fire = false;
            lock (_lock)
            {
                bool same = shape == _pendingShape
                         && Distance(x, y, _pendingX, _pendingY) <= STABLE_RADIUS;
                if (same)
                {
                    _stableCount++;
                }
                else
                {
                    _pendingShape = shape;
                    _pendingX = x;
                    _pendingY = y;
                    _stableCount = 1;
                }

                if (_stableCount >= STABLE_FRAMES)
                {
                    if (!_latched) { fire = true; _latched = true; }   // [NEW] đã báo vật này rồi thì không báo lại (thay cho "fire = true;")
                    _pendingShape = "";
                    _stableCount = 0;
                }
            }

            if (fire)
            {
                Log("✓ Vật ổn định: " + shape, "HH:mm");   // nhật ký chỉ ghi giờ:phút + màu, không ghi toạ độ
                Action<VisionResult> h = OnProductDetected;
                if (h != null) h(live);
            }
        }

        private void SetServerOnline(bool online)
        {
            if (_serverOnline == online) return;
            _serverOnline = online;
            Log(online ? "Python server: ONLINE" : "Python server: OFFLINE (đã chạy nhandienvatos_gui_green.py chưa?)");
            Action<bool> h = OnServerStateChanged;
            if (h != null) h(online);
        }

        private void RaiseLive(VisionResult r)
        {
            Action<VisionResult> h = OnLiveDetection;
            if (h != null) h(r);
        }

        private void ResetDebounce()
        {
            lock (_lock)
            {
                _pendingShape = "";
                _pendingX = 0f;
                _pendingY = 0f;
                _stableCount = 0;
            }
        }

        // === [NEW CODE START] === Các hàm phụ cho cơ chế "mỗi vật chỉ báo 1 lần" (ResetDebounce KHÔNG đụng tới khoá này)
        private void NoteAbsent()
        {
            lock (_lock)
            {
                if (!_latched) return;                                   // chưa khoá thì không cần đo
                DateTime now = DateTime.UtcNow;
                if (_absentSince == DateTime.MinValue) _absentSince = now;
                else if ((now - _absentSince).TotalMilliseconds >= NEW_OBJECT_GAP_MS)
                {
                    _latched = false;                                    // vắng đủ lâu → vật kế tiếp là vật mới
                    _absentSince = DateTime.MinValue;
                }
            }
        }

        private void NotePresent()
        {
            lock (_lock) { _absentSince = DateTime.MinValue; }
        }

        private void ResetLatch()
        {
            lock (_lock)
            {
                _latched = false;
                _absentSince = DateTime.MinValue;
            }
        }
        // === [NEW CODE END] ===

        private static float Distance(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2, dy = y1 - y2;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private void Log(string msg, string timeFormat = "HH:mm:ss")
        {
            Action<string> h = OnLogMessage;
            if (h != null) h("[" + DateTime.Now.ToString(timeFormat) + "] [Vision] " + msg);
        }
    }
}