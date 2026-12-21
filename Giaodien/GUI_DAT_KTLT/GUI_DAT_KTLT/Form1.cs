using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json.Linq;
using System.Windows.Forms;

namespace GUI_DAT_KTLT
{
    /// <summary>
    /// Điều phối toàn hệ thống. State machine tự động:
    ///   Idle ──(vision báo vật ổn định + Auto + robot đã kết nối)──► gửi "pick [góc đế]" ──► Busy
    ///   Busy ──(Arduino "DONE" hoặc "0")──► Idle (Resume vision).
    ///   Busy ──("ERR,..." hoặc quá PICK_TIMEOUT_MS)──► Idle
    /// Trong Busy, VisionProcessor bị Pause → không bắn lệnh gắp trùng.
    /// </summary>
    public partial class Form1 : Form
    {
        // ── Cấu hình ────────────────────────────────────────────────────────────────
        private const string STREAM_URL = "http://127.0.0.1:5000/video_feed";
        private const int SERIAL_BAUD = 115200;      // phải trùng SERIAL_BAUD trong robot_ik_v2_bangtai.ino
        private const int PICK_TIMEOUT_MS = 60000;   // quá thời gian này mà Arduino chưa báo "0"/"DONE" → huỷ chu trình

        // ── Thành phần hệ thống ─────────────────────────────────────────────────────
        private readonly ArduinoLink _robot = new ArduinoLink("Robot");
        private readonly MjpegStreamer _streamer;
        private readonly VisionProcessor _vision = new VisionProcessor();
        private readonly ClassifierManager _classifier = new ClassifierManager();
        private readonly System.Windows.Forms.Timer _pickTimeout = new System.Windows.Forms.Timer();

        // ── Điều khiển 5 trục ───────────────────────────────────────────────────────
        private const int AXIS_COUNT = 5;
        private const int AXIS_SEND_DELAY_MS = 150;
        private const bool AXIS_SEND_SPEED = true;
        // Trục 1–5 trên giao diện → ID (kênh PCA9685) trong sketch: MOTOR_ID[] = {0, 1, 3, 4, 5}
        private static readonly int[] AXIS_ID = { 0, 1, 3, 4, 5 };

        // [OLD] private const int AXIS_MIN_ANGLE = 10;
        // [OLD] private const int AXIS_MAX_ANGLE = 160;
        // [NEW] Khớp với MIN_ANGLE/MAX_ANGLE = 0–180° của robot_ik_v2_bangtai.ino (hết cảnh báo đỏ giả ở 170–180°)
        private const int AXIS_MIN_ANGLE = 0;
        private const int AXIS_MAX_ANGLE = 180;

        // Góc ban đầu hiển thị trên thanh trượt = HOME_ANGLE[] trong sketch {40, 160, 45, 30, 60}
        private static readonly int[] AXIS_DEFAULT_ANGLE = { 40, 160, 45, 30, 60 };

        private readonly Label[] _axisLabel = new Label[AXIS_COUNT];
        private readonly TrackBar[] _axisTrack = new TrackBar[AXIS_COUNT];
        private readonly NumericUpDown[] _axisSpeed = new NumericUpDown[AXIS_COUNT];
        private readonly HashSet<int> _axisDirty = new HashSet<int>();
        private readonly System.Windows.Forms.Timer _axisTimer = new System.Windows.Forms.Timer();
        private bool _axisBuilding = false;

        // ── Quét cổng COM ───────────────────────────────────────────────────────────
        private const int WM_DEVICECHANGE = 0x0219;
        private const int PORT_SCAN_DEBOUNCE_MS = 600;
        private readonly System.Windows.Forms.Timer _portScanTimer = new System.Windows.Forms.Timer();
        private bool _scanning = false;
        private bool _scanAgain = false;

        private enum RobotState { Idle, Busy }
        private RobotState _state = RobotState.Idle;
        private string _currentShape = null;

        // ── Tự chạy / tắt script Python nhận diện khi bấm BẬT / TẮT WEBCAMERA ───────
        private const string PYTHON_EXE = "python";
        private const string PYTHON_SCRIPT = @"C:\Users\Admin\Downloads\Tai lieu HUST\KTLT CDT\nhandienvatos_gui_green.py";
        private const string HEALTH_URL = "http://127.0.0.1:5000/health";
        private const int PY_START_TIMEOUT_MS = 90000;
        private const int PY_TAIL_LINES = 8;

        // Gripper = động cơ ID 5: "Mở gripper" → 120°, "Đóng gripper" → 40°
        private const int GRIP_ID = 5;
        private const int GRIP_OPEN_ANGLE = 120;
        private const int GRIP_CLOSE_ANGLE = 40;

        private static readonly HttpClient _pyHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(1) };
        private Process _py;
        private System.Threading.CancellationTokenSource _pyStartCts;
        private bool _visionStarting = false;
        private readonly Queue<string> _pyTail = new Queue<string>();

        public Form1()
        {
            InitializeComponent();

            _streamer = new MjpegStreamer(pbCamera);
            _pickTimeout.Interval = PICK_TIMEOUT_MS;
            _pickTimeout.Tick += PickTimeout_Tick;

            try { pbLogo.Image = LogoData.Load(); }
            catch (Exception ex) { Log("[Form] Không nạp được logo: " + ex.Message); }

            _axisTimer.Interval = AXIS_SEND_DELAY_MS;
            _axisTimer.Tick += AxisTimer_Tick;
            BuildAxisPanel();

            // Robot
            _robot.OnLine += Robot_OnLine;
            _robot.OnLogMessage += Log;
            _robot.OnConnectionChanged += connected => UI(() =>
            {
                SetLed(ledRobot, connected);
                SetLed(ledConveyor, connected);
                btnRobot.Text = connected ? "Ngắt" : "Kết nối";
                cboRobotPort.Enabled = !connected;
                btnRefreshPorts.Enabled = !connected;
                if (!connected) AbortPickCycle("Mất kết nối Arduino");
            });

            // Vision / stream
            _vision.OnProductDetected += r => UI(() => StartPick(r));
            _vision.OnProductDetected += r => UI(() => OnNewObject(r));
            _vision.OnLiveDetection += r => UI(() => ShowLive(r));
            _vision.OnServerStateChanged += online => UI(() => SetLed(ledCamera, online));
            _vision.OnLogMessage += Log;
            _streamer.OnLogMessage += Log;

            cboRobotPort.DropDownWidth = 300;
            cboRobotPort.DropDown += (s, e) => RefreshPorts(false);
            _portScanTimer.Interval = PORT_SCAN_DEBOUNCE_MS;
            _portScanTimer.Tick += (s, e) => { _portScanTimer.Stop(); RefreshPorts(false); };
            Shown += (s, e) => RefreshPorts(false);
            UpdateStats();
            SetStatus("Sẵn sàng. Kết nối Arduino rồi bấm BẬT WEBCAMERA (tự chạy script Python nhận diện).");
        }

        // ════════════════════════════ Helpers ════════════════════════════════════════

        private void UI(Action a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                if (InvokeRequired) BeginInvoke(a);
                else a();
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        private void Log(string msg)
        {
            UI(() =>
            {
                rtbLog.AppendText(msg + Environment.NewLine);
                if (rtbLog.TextLength > 30000)
                    rtbLog.Text = rtbLog.Text.Substring(rtbLog.TextLength - 15000);
                rtbLog.SelectionStart = rtbLog.TextLength;
                rtbLog.ScrollToCaret();
            });
        }

        private void SetStatus(string msg)
        {
            UI(() => lblStatus.Text = msg);
        }

        private static void SetLed(Label led, bool on)
        {
            led.ForeColor = on ? Color.LimeGreen : Color.Tomato;
        }

        private async void RefreshPorts(bool report)
        {
            if (_scanning) { _scanAgain = true; return; }
            _scanning = true;
            try
            {
                do
                {
                    _scanAgain = false;
                    List<SerialPortInfo> infos = await System.Threading.Tasks.Task.Run(() => ArduinoLink.GetPortInfos());
                    if (IsDisposed) return;
                    FillPorts(infos);
                    if (report)
                        SetStatus(infos.Count == 0
                            ? "Không thấy cổng COM nào — kiểm tra cáp USB của Arduino."
                            : "Đã quét: " + infos.Count + " cổng COM.");
                    report = false;
                } while (_scanAgain);
            }
            finally { _scanning = false; }
        }

        private void FillPorts(List<SerialPortInfo> infos)
        {
            bool same = cboRobotPort.Items.Count == infos.Count;
            for (int i = 0; same && i < infos.Count; i++)
                same = cboRobotPort.Items[i].ToString() == infos[i].ToString();

            if (!same)
            {
                SerialPortInfo cur = cboRobotPort.SelectedItem as SerialPortInfo;
                string keep = cur != null ? cur.PortName : null;

                cboRobotPort.BeginUpdate();
                cboRobotPort.Items.Clear();
                foreach (SerialPortInfo p in infos) cboRobotPort.Items.Add(p);
                cboRobotPort.EndUpdate();

                SerialPortInfo pick = infos.Find(p => p.PortName == keep)
                                   ?? infos.Find(p => p.LooksLikeArduino)
                                   ?? (infos.Count > 0 ? infos[0] : null);
                cboRobotPort.SelectedItem = pick;
            }

            string open = _robot.PortName;
            if (_robot.IsOpen && open != null && !infos.Exists(p => p.PortName == open))
            {
                _robot.Close();
                SetStatus("Cổng " + open + " đã bị rút — đã ngắt kết nối.");
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_DEVICECHANGE)
            {
                _portScanTimer.Stop();
                _portScanTimer.Start();
            }
        }

        private void UpdateStats()
        {
            ProductionReport r = _classifier.Report;
            lblYellowVal.Text = r.SoLuongYellow.ToString();
            lblWhiteVal.Text = r.SoLuongWhite.ToString();
            lblGreenVal.Text = r.SoLuongGreen.ToString();
            lblTotalVal.Text = r.TongSoSanPham.ToString();
        }

        private static string DisplayName(string label)
        {
            switch (label)
            {
                case "YELLOW": return "Hộp vàng";
                case "WHITE": return "Hộp trắng";
                case "GREEN": return "Hộp xanh lá";
                default: return label;
            }
        }

        private void ShowLive(VisionResult r)
        {
            if (r == null) lblDetect.Text = "Vật thể: ---";
            else lblDetect.Text = "Vật thể: " + DisplayName(r.Shape);
        }

        // ════════════════════════════ Chu trình gắp tự động ══════════════════════════

        private void StartPick(VisionResult r)
        {
            if (!chkAuto.Checked) return;
            if (_state != RobotState.Idle) return;
            if (!_robot.IsOpen)
            {
                SetStatus("Phát hiện " + r.Shape + " nhưng robot chưa kết nối.");
                return;
            }

            int dropAngle = _classifier.GetDropAngle(r.Shape);
            if (dropAngle < 0)
            {
                Log("[Form] Không có góc thả cho '" + r.Shape + "' → bỏ qua.");
                return;
            }
            string cmd = "pick " + dropAngle.ToString(CultureInfo.InvariantCulture);
            if (!_robot.SendLine(cmd)) return;

            _state = RobotState.Busy;
            _currentShape = r.Shape;
            _vision.Pause();
            _pickTimeout.Stop();
            _pickTimeout.Start();
            SetStatus("Đang gắp " + DisplayName(r.Shape) + " → thả ở góc đế " + dropAngle + "°...");
        }

        private void Robot_OnLine(string line)
        {
            UI(() =>
            {
                Log("[Robot] ← " + line);
                string t = line.Trim();

                if (t == "0" || t.StartsWith("DONE", StringComparison.OrdinalIgnoreCase))
                    OnPickDone();
                else if (t == "1")
                    SetStatus("Robot đã nhận lệnh, đang thực hiện...");
                else if (t.StartsWith("ERR", StringComparison.OrdinalIgnoreCase))
                    AbortPickCycle("Robot báo lỗi: " + t);
                else if (_state == RobotState.Busy
                      && t.StartsWith("!! Lenh khong hop le", StringComparison.OrdinalIgnoreCase))
                {
                    chkAuto.Checked = false;
                    AbortPickCycle("Arduino chưa hỗ trợ lệnh gắp tự động: " + t);
                }
            });
        }

        private void OnPickDone()
        {
            if (_state != RobotState.Busy) return;
            _pickTimeout.Stop();
            string shape = _currentShape;
            _currentShape = null;
            _state = RobotState.Idle;
            _vision.Resume();
            ResetAxisSlidersToHome();
            UpdateStats();
            SetStatus("Hoàn thành: " + DisplayName(shape) + ". Tổng = " + _classifier.Report.TongSoSanPham);
        }

        private void AbortPickCycle(string reason)
        {
            _pickTimeout.Stop();
            bool wasBusy = _state == RobotState.Busy;
            _state = RobotState.Idle;
            _currentShape = null;
            _vision.Resume();
            if (wasBusy) SetStatus("Huỷ chu trình: " + reason);
            Log("[Form] " + reason);
        }

        private void PickTimeout_Tick(object sender, EventArgs e)
        {
            AbortPickCycle("Quá " + (PICK_TIMEOUT_MS / 1000) + " s chưa nhận DONE từ robot — kiểm tra robot, vật có thể chưa được xử lý");
        }

        private void OnNewObject(VisionResult r)
        {
            _classifier.TangSoLuong(r.Shape);
            UpdateStats();
        }

        // ═══════ Chạy / tắt script Python nhận diện ═══════

        private static async System.Threading.Tasks.Task<bool> IsServerUpAsync()
        {
            try
            {
                using (HttpResponseMessage resp = await _pyHttp.GetAsync(HEALTH_URL))
                    return resp.IsSuccessStatusCode;
            }
            catch { return false; }
        }

        private bool LaunchPython()
        {
            KillPython();
            if (!File.Exists(PYTHON_SCRIPT))
            {
                Log("[Python] Không thấy file: " + PYTHON_SCRIPT + "  (sửa hằng PYTHON_SCRIPT ở đầu Form1.cs)");
                SetStatus("Không thấy script Python — xem nhật ký.");
                return false;
            }

            lock (_pyTail) { _pyTail.Clear(); }
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = PYTHON_EXE;
            psi.Arguments = "-u \"" + PYTHON_SCRIPT + "\" --headless";
            psi.WorkingDirectory = Path.GetDirectoryName(PYTHON_SCRIPT);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

            Process p = new Process();
            p.StartInfo = psi;
            p.EnableRaisingEvents = true;
            p.OutputDataReceived += (s, e) => PyOutput(e.Data);
            p.ErrorDataReceived += (s, e) => PyOutput(e.Data);
            p.Exited += (s, e) =>
            {
                try { p.WaitForExit(); } catch { }
                UI(() => OnPythonExited(p));
            };

            try { p.Start(); }
            catch (Exception ex)
            {
                Log("[Python] Không chạy được lệnh '" + PYTHON_EXE + "': " + ex.Message);
                SetStatus("Không chạy được Python — xem nhật ký.");
                return false;
            }
            _py = p;
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            Log("[Python] Đã chạy nhandienvatos_gui_green.py, đang nạp model YOLO...");
            return true;
        }

        private void PyOutput(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            lock (_pyTail)
            {
                _pyTail.Enqueue(line);
                while (_pyTail.Count > PY_TAIL_LINES) _pyTail.Dequeue();
            }
        }

        private void KillPython()
        {
            Process p = _py;
            _py = null;
            if (p == null) return;
            try
            {
                if (!p.HasExited) { p.Kill(); p.WaitForExit(3000); }
            }
            catch { }
        }

        private void OnPythonExited(Process p)
        {
            if (!object.ReferenceEquals(p, _py)) return;
            int code = -1;
            try { code = p.ExitCode; } catch { }
            _py = null;

            string[] tail;
            lock (_pyTail) { tail = _pyTail.ToArray(); }
            Log("[Python] Script đã dừng (mã " + code + "). Các dòng cuối:");
            foreach (string l in tail) Log("[Python]   " + l);

            if (_visionStarting && _pyStartCts != null) _pyStartCts.Cancel();
            _visionStarting = false;
            if (_vision.IsStreaming) { _streamer.Stop(); _vision.StopVisionStream(); }
            btnVision.Text = "BẬT WEBCAMERA";
            SetLed(ledCamera, false);
            ShowLive(null);
            SetStatus("Script nhận diện Python đã dừng — xem nhật ký.");
        }

        private async System.Threading.Tasks.Task<bool> WaitServerReadyAsync(System.Threading.CancellationToken token)
        {
            DateTime until = DateTime.UtcNow.AddMilliseconds(PY_START_TIMEOUT_MS);
            while (DateTime.UtcNow < until)
            {
                token.ThrowIfCancellationRequested();
                if (await IsServerUpAsync()) return true;
                await System.Threading.Tasks.Task.Delay(500, token);
            }
            return false;
        }

        private async void StartVisionWithPython()
        {
            _visionStarting = true;
            btnVision.Text = "HUỶ KHỞI ĐỘNG";
            SetStatus("Đang khởi động WebCamera (nạp model YOLO, có thể mất vài giây)...");
            System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource();
            _pyStartCts = cts;

            bool launchFailed = false;
            bool ok = false;
            try
            {
                if (await IsServerUpAsync())
                {
                    ok = true;
                    Log("[Python] Server nhận diện đã chạy sẵn → dùng luôn.");
                }
                else if (LaunchPython())
                {
                    ok = await WaitServerReadyAsync(cts.Token);
                }
                else
                {
                    launchFailed = true;
                }
            }
            catch (OperationCanceledException) { }

            if (cts.IsCancellationRequested || IsDisposed) return;
            _visionStarting = false;
            if (!ok)
            {
                KillPython();
                btnVision.Text = "BẬT WEBCAMERA";
                if (!launchFailed)
                    SetStatus("WebCamera không sẵn sàng sau " + (PY_START_TIMEOUT_MS / 1000) + " s — xem nhật ký.");
                return;
            }

            _streamer.Start(STREAM_URL);
            _vision.StartVisionStream();
            btnVision.Text = "TẮT WEBCAMERA";
        }

        private void CancelPythonStart()
        {
            if (_pyStartCts != null) _pyStartCts.Cancel();
            KillPython();
            _visionStarting = false;
            btnVision.Text = "BẬT WEBCAMERA";
            SetStatus("Đã huỷ khởi động WebCamera.");
        }

        // ════════════════════════════ Sự kiện UI ═════════════════════════════════════

        private void btnRefreshPorts_Click(object sender, EventArgs e) { RefreshPorts(true); }

        private async void btnRobot_Click(object sender, EventArgs e)
        {
            if (_robot.IsOpen) { _robot.Close(); return; }
            SerialPortInfo sel = cboRobotPort.SelectedItem as SerialPortInfo;
            if (sel == null) { SetStatus("Chưa chọn cổng COM — bấm 'Quét cổng COM'."); return; }

            btnRobot.Enabled = false;
            SetStatus("Đang kết nối Arduino trên " + sel.PortName + " (chờ reset ~2 s)...");
            bool ok = await _robot.OpenAsync(sel.PortName, SERIAL_BAUD);
            btnRobot.Enabled = true;
            SetStatus(ok ? "Arduino (robot + băng tải) đã kết nối." : "Kết nối Arduino thất bại (xem nhật ký).");
        }

        private void btnVision_Click(object sender, EventArgs e)
        {
            if (_vision.IsStreaming)
            {
                _streamer.Stop();
                _vision.StopVisionStream();
                KillPython();
                btnVision.Text = "BẬT WEBCAMERA";
                SetLed(ledCamera, false);
                ShowLive(null);
            }
            else if (_visionStarting)
            {
                CancelPythonStart();
            }
            else
            {
                StartVisionWithPython();
            }
        }

        private void chkAuto_CheckedChanged(object sender, EventArgs e)
        {
            if (chkAuto.Checked)
            {
                if (!_vision.IsStreaming) SetStatus("Chế độ tự động đã bật nhưng WebCamera chưa chạy.");
                else if (!_robot.IsOpen) SetStatus("Chế độ tự động đã bật nhưng robot chưa kết nối.");
                else SetStatus("Chế độ TỰ ĐỘNG: đang chờ vật.");
            }
            else
            {
                SetStatus("Chế độ thủ công.");
            }
        }

        private void SendRobot(string cmd)
        {
            if (_state == RobotState.Busy) { SetStatus("Robot đang bận chu trình gắp."); return; }
            _robot.SendLine(cmd);
        }

        private void btnMove_Click(object sender, EventArgs e)
        {
            SendRobot(string.Format(CultureInfo.InvariantCulture, "ik {0:F1} {1:F1} {2:F1}",
                numX.Value, numY.Value, numZ.Value));
        }

        private void btnHome_Click(object sender, EventArgs e)
        {
            SendRobot("home");
            if (_state != RobotState.Busy && _robot.IsOpen) ResetAxisSlidersToHome();
        }

        private void btnGripOpen_Click(object sender, EventArgs e) { SendRobot(GRIP_ID + "," + GRIP_OPEN_ANGLE); }
        private void btnGripClose_Click(object sender, EventArgs e) { SendRobot(GRIP_ID + "," + GRIP_CLOSE_ANGLE); }

        private void btnConvFwd_Click(object sender, EventArgs e) { _robot.SendLine("b_tien"); }
        private void btnConvRev_Click(object sender, EventArgs e) { _robot.SendLine("b_lui"); }
        private void btnConvStop_Click(object sender, EventArgs e) { _robot.SendLine("b_dung"); }

        private void btnEStop_Click(object sender, EventArgs e)
        {
            _robot.SendLine("allstop");
            chkAuto.Checked = false;
            _axisTimer.Stop();
            _axisDirty.Clear();
            AbortPickCycle("TẠM DỪNG do người dùng");
            SetStatus("ĐÃ TẠM DỪNG. Kiểm tra cơ cấu trước khi bật lại chế độ tự động.");
        }

        // ═══════ Nút GẮP ĐỘNG HỌC (gắp theo toạ độ camera) ═══════
        // Luồng:  hỏi Python GET /pick_target (vật trong dải băng tải, ưu tiên y lớn nhất)
        //         → gửi Arduino "pickxy x y góc_thả" (Z_LIFT=16.5 → Z_PICK=9.5 → lên 16.5 → thả theo màu → HOME → DONE)
        private const string PICK_TARGET_URL = "http://127.0.0.1:5000/pick_target";
        private const float XY_UNCALIBRATED = 9999f;
        private const double PICK_TARGET_MAX_AGE_MS = 1000;

        private async void btnKinPick_Click(object sender, EventArgs e)
        {
            if (_state != RobotState.Idle) { SetStatus("Robot đang bận chu trình gắp."); return; }
            if (!_robot.IsOpen) { SetStatus("Chưa kết nối robot — không gắp được."); return; }
            if (!_vision.IsStreaming) { SetStatus("WebCamera chưa chạy — bấm BẬT WEBCAMERA trước."); return; }

            btnKinPick.Enabled = false;
            try
            {
                string json;
                try
                {
                    using (HttpResponseMessage resp = await _pyHttp.GetAsync(PICK_TARGET_URL))
                    {
                        resp.EnsureSuccessStatusCode();
                        json = await resp.Content.ReadAsStringAsync();
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("Không hỏi được vật cần gắp từ Python: " + ex.Message);
                    return;
                }

                JObject o = JObject.Parse(json);
                bool found = o.Value<bool?>("found") ?? false;
                string reason = (string)o["reason"] ?? "";
                string shape = ((string)o["shape"] ?? "").Trim().ToUpperInvariant();
                float x = o.Value<float?>("x") ?? 0f;
                float y = o.Value<float?>("y") ?? 0f;
                int n = o.Value<int?>("n") ?? 0;
                double ageMs = o.Value<double?>("age_ms") ?? 1e9;

                if (ageMs > PICK_TARGET_MAX_AGE_MS) { SetStatus("Dữ liệu camera đã cũ — script nhận diện có thể đang treo."); return; }
                if (!found)
                {
                    switch (reason)
                    {
                        case "NO_OBJECT": SetStatus("Không thấy vật nào trong khung hình."); break;
                        case "UNCALIBRATED": SetStatus("Camera CHƯA hiệu chuẩn — hiệu chuẩn trong cửa sổ Python rồi thử lại."); break;
                        case "OUT_OF_BELT": SetStatus("Có vật nhưng không vật nào nằm trong dải băng tải (đã loại)."); break;
                        default: SetStatus("Chưa có vật để gắp (" + reason + ")."); break;
                    }
                    return;
                }
                if (x >= XY_UNCALIBRATED || y >= XY_UNCALIBRATED) { SetStatus("Camera CHƯA hiệu chuẩn — từ chối gắp."); return; }
                if (_state != RobotState.Idle) { SetStatus("Robot đang bận chu trình gắp."); return; }

                int dropAngle = _classifier.GetDropAngle(shape);
                if (dropAngle < 0) { SetStatus("Không có góc thả cho màu '" + shape + "' — bỏ qua."); return; }
                string cmd = string.Format(CultureInfo.InvariantCulture, "pickxy {0:F1} {1:F1} {2}", x, y, dropAngle);
                if (!_robot.SendLine(cmd)) return;

                _state = RobotState.Busy;
                _currentShape = shape;
                _vision.Pause();
                _pickTimeout.Stop();
                _pickTimeout.Start();
                SetStatus("GẮP ĐỘNG HỌC: " + DisplayName(shape) + " tại (" + x.ToString("F1", CultureInfo.InvariantCulture)
                          + ", " + y.ToString("F1", CultureInfo.InvariantCulture) + ") cm → thả ở góc đế " + dropAngle + "°"
                          + (n > 1 ? " — vật ưu tiên (+y) trong " + n + " vật." : "."));
            }
            catch (Exception ex)
            {
                SetStatus("Lỗi GẮP ĐỘNG HỌC: " + ex.Message);
            }
            finally { btnKinPick.Enabled = true; }
        }

        // ════════════════════════════ 5 trục: góc + tốc độ ═══════════════════════════

        private void BuildAxisPanel()
        {
            _axisBuilding = true;

            for (int i = 0; i < AXIS_COUNT; i++)
            {
                int idx = i;
                int y0 = 38 + i * 62;

                Label lbl = new Label();
                lbl.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                lbl.Location = new Point(12, y0);
                lbl.Size = new Size(190, 20);
                lbl.TextAlign = ContentAlignment.MiddleLeft;

                TrackBar trk = new TrackBar();
                trk.AutoSize = false;
                trk.Location = new Point(6, y0 + 16);
                trk.Size = new Size(204, 36);
                trk.Minimum = 0;
                trk.Maximum = 180;
                trk.TickStyle = TickStyle.BottomRight;
                trk.TickFrequency = 30;
                trk.SmallChange = 1;
                trk.LargeChange = 10;
                trk.TabStop = true;
                trk.Value = AXIS_DEFAULT_ANGLE[i];

                NumericUpDown spd = new NumericUpDown();
                spd.Location = new Point(216, y0 + 20);
                spd.Size = new Size(68, 25);
                spd.Minimum = 1;
                spd.Maximum = 100;
                spd.Value = 50;
                spd.TextAlign = HorizontalAlignment.Center;

                trk.ValueChanged += (s, e) => OnAxisAngleChanged(idx);

                _axisLabel[i] = lbl;
                _axisTrack[i] = trk;
                _axisSpeed[i] = spd;
                UpdateAxisLabel(i);

                grpAxis.Controls.Add(lbl);
                grpAxis.Controls.Add(trk);
                grpAxis.Controls.Add(spd);
            }

            _axisBuilding = false;
        }

        private void UpdateAxisLabel(int i)
        {
            int angle = _axisTrack[i].Value;
            bool bad = IsAxisOutOfRange(angle);
            _axisLabel[i].Text = "Trục " + (i + 1) + ":   " + angle + "°"
                               + (bad ? "   ⚠ " + AXIS_MIN_ANGLE + "–" + AXIS_MAX_ANGLE : "");
            _axisLabel[i].ForeColor = bad ? Color.Crimson : SystemColors.ControlText;
        }

        private static bool IsAxisOutOfRange(int angle)
        {
            return angle < AXIS_MIN_ANGLE || angle > AXIS_MAX_ANGLE;
        }

        private void OnAxisAngleChanged(int i)
        {
            UpdateAxisLabel(i);
            if (_axisBuilding) return;

            _axisDirty.Add(i);
            _axisTimer.Stop();
            _axisTimer.Start();
        }

        private void ResetAxisSlidersToHome()
        {
            _axisTimer.Stop();
            _axisDirty.Clear();

            bool prev = _axisBuilding;
            _axisBuilding = true;
            try
            {
                for (int i = 0; i < AXIS_COUNT; i++)
                {
                    _axisTrack[i].Value = AXIS_DEFAULT_ANGLE[i];
                    UpdateAxisLabel(i);
                }
            }
            finally { _axisBuilding = prev; }
        }

        private void AxisTimer_Tick(object sender, EventArgs e)
        {
            _axisTimer.Stop();
            if (_axisDirty.Count == 0) return;

            List<int> axes = new List<int>(_axisDirty);
            _axisDirty.Clear();
            axes.Sort();

            if (!_robot.IsOpen) { SetStatus("Chưa kết nối robot — không gửi được lệnh trục."); return; }
            if (_state == RobotState.Busy) { SetStatus("Robot đang bận chu trình gắp — bỏ lệnh trục."); return; }

            List<string> outOfRange = new List<string>();
            foreach (int i in axes)
            {
                if (IsAxisOutOfRange(_axisTrack[i].Value)) outOfRange.Add("T" + (i + 1));

                string cmd = AXIS_SEND_SPEED
                    ? string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", AXIS_ID[i], _axisTrack[i].Value, (int)_axisSpeed[i].Value)
                    : string.Format(CultureInfo.InvariantCulture, "{0},{1}", AXIS_ID[i], _axisTrack[i].Value);
                _robot.SendLine(cmd);
            }

            string msg = "Đã gửi lệnh trục: " + string.Join(", ", axes.ConvertAll(a => "T" + (a + 1)));
            if (outOfRange.Count > 0)
                msg += ". CẢNH BÁO: " + string.Join(", ", outOfRange) + " ngoài giới hạn "
                     + AXIS_MIN_ANGLE + "–" + AXIS_MAX_ANGLE + "° — Arduino sẽ từ chối.";
            SetStatus(msg);
        }

        private void btnResetStats_Click(object sender, EventArgs e)
        {
            _classifier.Report.ResetReport();
            UpdateStats();
            SetStatus("Đã reset bộ đếm sản lượng.");
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            _pickTimeout.Stop();
            _axisTimer.Stop();
            _portScanTimer.Stop();
            _streamer.Stop();
            _vision.StopVisionStream();
            if (_pyStartCts != null) _pyStartCts.Cancel();
            KillPython();
            _robot.Close();
        }
    }
}