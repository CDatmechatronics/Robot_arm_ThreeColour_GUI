using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Management;                 // tra tên thiết bị (Arduino/CH340...) qua WMI — cần Reference System.Management
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GUI_DAT_KTLT
{
    /// <summary>Một cổng COM + tên thiết bị Windows đặt cho nó. ToString() là chuỗi hiện trong ComboBox.</summary>
    public class SerialPortInfo
    {
        public string PortName { get; set; }          // "COM3"
        public string Description { get; set; }       // "Arduino Uno", "USB-SERIAL CH340"... ("" nếu không tra được)
        public bool LooksLikeArduino { get; set; }    // đoán theo tên: Arduino / CH340 / CP210x / FTDI / USB Serial

        public override string ToString()
        {
            return string.IsNullOrEmpty(Description) ? PortName : PortName + " — " + Description;
        }
    }

    /// <summary>
    /// Kết nối Serial với một Arduino theo giao thức ASCII, mỗi lệnh/phản hồi là một dòng kết thúc bằng '\n'.
    /// Dùng cho cả robot (115200) lẫn băng tải (mỗi thiết bị một instance).
    /// Mọi event được bắn từ thread của SerialPort → nơi nhận PHẢI marshal sang UI thread.
    /// </summary>
    public class ArduinoLink : IDisposable
    {
        private SerialPort _port;
        private readonly StringBuilder _rx = new StringBuilder();
        private readonly object _rxLock = new object();
        private readonly object _txLock = new object();

        public string Name { get; private set; }
        public string PortName { get; private set; }     // cổng đang mở (null nếu chưa kết nối)
        public bool IsOpen { get { return _port != null && _port.IsOpen; } }

        public event Action<string> OnLine;              // một dòng hoàn chỉnh từ Arduino (đã Trim)
        public event Action<string> OnLogMessage;
        public event Action<bool> OnConnectionChanged;

        public ArduinoLink(string name) { Name = name; }

        public static string[] GetPorts()
        {
            string[] ports = SerialPort.GetPortNames();
            Array.Sort(ports, StringComparer.OrdinalIgnoreCase);
            return ports;
        }

        /// <summary>
        /// Liệt kê cổng COM kèm tên thiết bị. Gọi trên thread nền (WMI có thể mất vài trăm ms lần đầu).
        /// WMI lỗi/bị chặn → vẫn trả danh sách cổng, chỉ thiếu phần mô tả.
        /// </summary>
        public static List<SerialPortInfo> GetPortInfos()
        {
            List<SerialPortInfo> result = new List<SerialPortInfo>();
            foreach (string p in GetPorts()) result.Add(new SerialPortInfo { PortName = p, Description = "" });

            try
            {
                // Tên PnP của cổng nối tiếp luôn kết thúc bằng "(COMx)", vd "Arduino Uno (COM3)"
                using (ManagementObjectSearcher searcher =
                       new ManagementObjectSearcher("SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%)'"))
                {
                    foreach (ManagementBaseObject o in searcher.Get())
                    {
                        string full = o["Name"] as string;
                        if (full == null) continue;
                        Match m = Regex.Match(full, @"\((COM\d+)\)\s*$", RegexOptions.IgnoreCase);
                        if (!m.Success) continue;

                        SerialPortInfo info = result.Find(
                            x => string.Equals(x.PortName, m.Groups[1].Value, StringComparison.OrdinalIgnoreCase));
                        if (info == null) continue;

                        info.Description = full.Substring(0, m.Index).Trim();
                        info.LooksLikeArduino = Regex.IsMatch(full,
                            "Arduino|CH340|CH341|CP210|FTDI|USB Serial|USB-SERIAL", RegexOptions.IgnoreCase);
                    }
                }
            }
            catch { /* không tra được tên thì thôi, vẫn dùng được theo số COM */ }

            return result;
        }

        public async Task<bool> OpenAsync(string portName, int baud)
        {
            Close();
            SerialPort p = null;
            try
            {
                p = new SerialPort(portName, baud, Parity.None, 8, StopBits.One);
                p.Encoding = Encoding.ASCII;
                p.ReadTimeout = 500;
                p.WriteTimeout = 500;
                p.DataReceived += Port_DataReceived;
                p.Open();
                _port = p;
                PortName = portName;
                Log("Đã mở " + portName + " @ " + baud + ", chờ Arduino khởi động...");

                // Arduino Uno bị reset khi cổng serial được mở (tín hiệu DTR) → bootloader
                // chiếm ~1-2 s. Gửi lệnh trong khoảng này sẽ bị mất.
                await Task.Delay(2000);
                if (_port != p) return false;            // Close() được gọi trong lúc chờ

                p.DiscardInBuffer();
                lock (_rxLock) { _rx.Clear(); }
                RaiseConnection(true);
                Log("Sẵn sàng.");
                return true;
            }
            catch (Exception ex)
            {
                // UnauthorizedAccess = cổng đang bị chương trình khác giữ (hay gặp nhất: Serial Monitor của Arduino IDE)
                Log(ex is UnauthorizedAccessException
                    ? "Cổng " + portName + " đang bị chương trình khác chiếm (Serial Monitor của Arduino IDE, PuTTY...). Đóng nó rồi kết nối lại."
                    : "Lỗi mở cổng: " + ex.Message);
                if (_port == p) Close();
                else if (p != null) { try { p.Dispose(); } catch { } }
                return false;
            }
        }

        public void Close()
        {
            SerialPort p = _port;
            _port = null;
            PortName = null;
            if (p == null) return;
            try
            {
                p.DataReceived -= Port_DataReceived;
                if (p.IsOpen) p.Close();
            }
            catch { }
            try { p.Dispose(); } catch { }
            Log("Đã đóng cổng.");
            RaiseConnection(false);
        }

        public bool SendLine(string text)
        {
            SerialPort p = _port;
            if (p == null || !p.IsOpen)
            {
                Log("Chưa kết nối, bỏ lệnh: " + text);
                return false;
            }
            try
            {
                lock (_txLock) { p.Write(text + "\n"); }
                Log("→ " + text);
                return true;
            }
            catch (Exception ex)
            {
                Log("Lỗi gửi (mất kết nối?): " + ex.Message);
                Close();
                return false;
            }
        }

        // ── Nhận: gom byte vào buffer, tách theo '\n' ──────────────────────────────
        // Không dùng ReadLine() trong DataReceived vì có thể block khi dòng chưa đủ.
        private void Port_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            SerialPort p = sender as SerialPort;
            if (p == null || p != _port) return;

            string chunk;
            try { chunk = p.ReadExisting(); }
            catch { return; }

            List<string> lines = new List<string>();
            lock (_rxLock)
            {
                _rx.Append(chunk);
                while (true)
                {
                    string all = _rx.ToString();
                    int idx = all.IndexOf('\n');
                    if (idx < 0) break;
                    string line = all.Substring(0, idx).Trim();
                    _rx.Remove(0, idx + 1);
                    if (line.Length > 0) lines.Add(line);
                }
                if (_rx.Length > 4096) _rx.Clear();      // chống tràn nếu Arduino gửi rác không có '\n'
            }

            // Bắn event NGOÀI lock để handler chậm không chặn việc nhận
            foreach (string l in lines)
            {
                Action<string> h = OnLine;
                if (h != null) h(l);
            }
        }

        private void RaiseConnection(bool connected)
        {
            Action<bool> h = OnConnectionChanged;
            if (h != null) h(connected);
        }

        private void Log(string msg)
        {
            Action<string> h = OnLogMessage;
            if (h != null) h("[" + DateTime.Now.ToString("HH:mm:ss") + "] [" + Name + "] " + msg);
        }

        public void Dispose() { Close(); }
    }
}