using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GUI_DAT_KTLT
{
    /// <summary>
    /// MJPEG client (thay ESP32Streamer). Nguồn là Python /video_feed.
    /// Sửa so với bản cũ:
    ///  - Bitmap được COPY độc lập với MemoryStream trước khi đưa lên UI (hết lỗi GDI+).
    ///  - BufferedStream cho network stream (không đọc từng byte qua socket).
    ///  - EOF → thoát vòng đọc và reconnect, không quay vô hạn.
    ///  - Stop() Abort request nên ReadByte đang block được ngắt ngay.
    ///  - Bỏ frame khi UI chưa vẽ xong frame trước (không dồn hàng đợi → không lag tích luỹ).
    /// </summary>
    public class MjpegStreamer
    {
        private readonly PictureBox _pictureBox;
        private CancellationTokenSource _cts;
        private int _uiBusy = 0;

        public event Action<string> OnLogMessage;
        public bool IsStreaming { get; private set; }

        public MjpegStreamer(PictureBox pictureBox) { _pictureBox = pictureBox; }

        public void Start(string url)
        {
            if (IsStreaming) return;
            IsStreaming = true;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            Log("Kết nối luồng ảnh " + url);
            Task.Run(() => RunLoop(url, token));
        }

        public void Stop()
        {
            if (!IsStreaming) return;
            IsStreaming = false;
            if (_cts != null) _cts.Cancel();
            Log("Đã đóng luồng ảnh.");
        }

        private async Task RunLoop(string url, CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                    request.Timeout = 3000;            // chờ response header
                    request.ReadWriteTimeout = 5000;   // stream đứng quá 5 s → ném lỗi → reconnect

                    using (token.Register(() => request.Abort()))
                    using (WebResponse response = request.GetResponse())
                    using (Stream raw = response.GetResponseStream())
                    using (BufferedStream stream = new BufferedStream(raw, 64 * 1024))
                    {
                        Log("Đã nhận luồng ảnh.");
                        while (!token.IsCancellationRequested)
                        {
                            byte[] jpeg = ReadJpegFrame(stream, token);
                            if (jpeg == null) break;   // EOF → reconnect
                            ShowFrame(jpeg);
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                        Log("Lỗi luồng ảnh: " + ex.Message + " (thử lại sau 1 s)");
                }

                try { await Task.Delay(1000, token); }
                catch (OperationCanceledException) { break; }
            }
            IsStreaming = false;
        }

        /// <summary>Quét marker SOI (FFD8) … EOI (FFD9). Trả null khi hết stream hoặc bị hủy.</summary>
        private static byte[] ReadJpegFrame(Stream s, CancellationToken token)
        {
            MemoryStream ms = new MemoryStream(64 * 1024);
            int prev = -1;
            bool started = false;
            int b;
            while (!token.IsCancellationRequested && (b = s.ReadByte()) != -1)
            {
                if (!started)
                {
                    if (prev == 0xFF && b == 0xD8)
                    {
                        started = true;
                        ms.WriteByte(0xFF);
                        ms.WriteByte(0xD8);
                    }
                }
                else
                {
                    ms.WriteByte((byte)b);
                    if (prev == 0xFF && b == 0xD9) return ms.ToArray();
                }
                prev = b;
            }
            return null;
        }

        private void ShowFrame(byte[] jpeg)
        {
            if (_pictureBox == null || _pictureBox.IsDisposed) return;

            // UI chưa vẽ xong frame trước → bỏ frame này
            if (Interlocked.Exchange(ref _uiBusy, 1) == 1) return;

            Bitmap bmp;
            try
            {
                using (MemoryStream ms = new MemoryStream(jpeg))
                using (Image img = Image.FromStream(ms))
                {
                    bmp = new Bitmap(img);   // bản sao độc lập, không còn phụ thuộc ms
                }
            }
            catch
            {
                Interlocked.Exchange(ref _uiBusy, 0);
                return;
            }

            try
            {
                _pictureBox.BeginInvoke((MethodInvoker)delegate
                {
                    Image old = _pictureBox.Image;
                    _pictureBox.Image = bmp;
                    if (old != null) old.Dispose();
                    Interlocked.Exchange(ref _uiBusy, 0);
                });
            }
            catch
            {
                bmp.Dispose();
                Interlocked.Exchange(ref _uiBusy, 0);
            }
        }

        private void Log(string msg)
        {
            Action<string> h = OnLogMessage;
            if (h != null) h("[" + DateTime.Now.ToString("HH:mm:ss") + "] [Stream] " + msg);
        }
    }
}
