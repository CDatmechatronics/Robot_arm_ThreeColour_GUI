using System;
using System.Drawing;
using System.Windows.Forms;

namespace GUI_DAT_KTLT
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            // ── Khai báo control ─────────────────────────────────────────────
            this.pnlHeader = new Panel();
            this.lblTitle = new Label();
            this.ledCamera = new Label();
            this.ledRobot = new Label();
            this.ledConveyor = new Label();

            this.pnlInfo = new Panel();
            this.pbLogo = new PictureBox();
            this.lblUni = new Label();
            this.lblUniEn = new Label();
            this.lblGroup = new Label();
            this.lblMembersCap = new Label();
            this.lblMembers = new Label();

            this.grpAxis = new GroupBox();
            this.lblAxisSpeedCap = new Label();

            this.grpCamera = new GroupBox();
            this.pbCamera = new PictureBox();
            this.lblDetect = new Label();
            this.btnVision = new Button();

            this.grpLog = new GroupBox();
            this.rtbLog = new RichTextBox();

            this.grpConn = new GroupBox();
            this.lblRobotPort = new Label();
            this.cboRobotPort = new ComboBox();
            this.btnRobot = new Button();
            this.btnRefreshPorts = new Button();

            this.grpControl = new GroupBox();
            this.chkAuto = new CheckBox();
            this.lblConv = new Label();
            this.btnConvFwd = new Button();
            this.btnConvRev = new Button();
            this.btnConvStop = new Button();
            this.lblXYZ = new Label();
            this.numX = new NumericUpDown();
            this.numY = new NumericUpDown();
            this.numZ = new NumericUpDown();
            this.btnMove = new Button();
            this.btnHome = new Button();
            this.btnGripOpen = new Button();
            this.btnGripClose = new Button();
            // [OLD] this.btnEStop = new Button();   // nút TẠM DỪNG đã được thay bằng nhóm "GẮP THEO CAMERA" bên dưới
            // === [NEW CODE START] === nhóm riêng (tách khỏi ĐIỀU KHIỂN) chứa nút GẮP ĐỘNG HỌC
            this.grpPick = new GroupBox();
            this.btnKinPick = new Button();
            // === [NEW CODE END] ===

            this.grpStats = new GroupBox();
            this.lblYellowCap = new Label();
            this.lblYellowVal = new Label();
            this.lblWhiteCap = new Label();
            this.lblWhiteVal = new Label();
            this.lblGreenCap = new Label();
            this.lblGreenVal = new Label();
            this.lblTotalCap = new Label();
            this.lblTotalVal = new Label();
            this.btnResetStats = new Button();

            this.lblStatus = new Label();

            ((System.ComponentModel.ISupportInitialize)(this.pbLogo)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pbCamera)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numX)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numY)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numZ)).BeginInit();
            this.SuspendLayout();

            // ── Form: 1280 x 648 ─────────────────────────────────────────────
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Font = new Font("Segoe UI", 9F);
            this.BackColor = Color.FromArgb(245, 247, 250);
            this.ClientSize = new Size(1280, 648);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Hệ thống Điều khiển Cánh tay Robot";
            this.FormClosing += new FormClosingEventHandler(this.Form1_FormClosing);

            // ── Header ───────────────────────────────────────────────────────
            this.pnlHeader.BackColor = Color.FromArgb(11, 61, 145);
            this.pnlHeader.Dock = DockStyle.Top;
            this.pnlHeader.Height = 56;
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Controls.Add(this.ledCamera);
            this.pnlHeader.Controls.Add(this.ledRobot);
            this.pnlHeader.Controls.Add(this.ledConveyor);

            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            this.lblTitle.ForeColor = Color.White;
            this.lblTitle.Location = new Point(16, 14);
            this.lblTitle.Text = "HỆ THỐNG CÁNH TAY ROBOT - BĂNG TẢI PHÂN LOẠI SẢN PHẨM";

            this.ledCamera.AutoSize = true;
            this.ledCamera.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.ledCamera.ForeColor = Color.Tomato;
            this.ledCamera.Location = new Point(974, 19);
            this.ledCamera.Text = "● WebCamera";

            this.ledRobot.AutoSize = true;
            this.ledRobot.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.ledRobot.ForeColor = Color.Tomato;
            this.ledRobot.Location = new Point(1095, 19);
            this.ledRobot.Text = "● Robot";

            this.ledConveyor.AutoSize = true;
            this.ledConveyor.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.ledConveyor.ForeColor = Color.Tomato;
            this.ledConveyor.Location = new Point(1181, 19);
            this.ledConveyor.Text = "● Băng tải";

            // ── Cột trái (x=16, rộng 296): thẻ thông tin trường + 6 trục ─────
            this.pnlInfo.BackColor = Color.White;
            this.pnlInfo.BorderStyle = BorderStyle.FixedSingle;
            this.pnlInfo.Location = new Point(16, 68);
            this.pnlInfo.Size = new Size(296, 168);
            this.pnlInfo.Controls.Add(this.pbLogo);
            this.pnlInfo.Controls.Add(this.lblUni);
            this.pnlInfo.Controls.Add(this.lblUniEn);
            this.pnlInfo.Controls.Add(this.lblGroup);
            this.pnlInfo.Controls.Add(this.lblMembersCap);
            this.pnlInfo.Controls.Add(this.lblMembers);

            // Ảnh logo được gán trong Form1.cs (LogoData.Load())
            this.pbLogo.Location = new Point(10, 10);
            this.pbLogo.Size = new Size(52, 78);
            this.pbLogo.SizeMode = PictureBoxSizeMode.Zoom;
            this.pbLogo.TabStop = false;

            this.lblUni.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblUni.ForeColor = Color.FromArgb(150, 10, 20);
            this.lblUni.Location = new Point(70, 10);
            this.lblUni.Size = new Size(220, 22);
            this.lblUni.Text = "Đại học Bách khoa Hà Nội";

            this.lblUniEn.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.lblUniEn.ForeColor = Color.FromArgb(150, 10, 20);
            this.lblUniEn.Location = new Point(70, 32);
            this.lblUniEn.Size = new Size(220, 32);
            this.lblUniEn.Text = "Hanoi University of Science and Technology";

            this.lblGroup.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            this.lblGroup.ForeColor = Color.FromArgb(150, 10, 20);
            this.lblGroup.Location = new Point(70, 60);
            this.lblGroup.Size = new Size(220, 30);
            this.lblGroup.Text = "NHÓM 6";

            this.lblMembersCap.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.lblMembersCap.ForeColor = Color.FromArgb(64, 64, 64);
            this.lblMembersCap.Location = new Point(10, 100);
            this.lblMembersCap.Size = new Size(276, 20);
            this.lblMembersCap.Text = "Danh sách thành viên:";

            this.lblMembers.Font = new Font("Segoe UI", 9F);
            this.lblMembers.Location = new Point(18, 122);
            this.lblMembers.Size = new Size(270, 40);
            this.lblMembers.Text = "Đào Công Đạt — MSSV: 202417333\r\nNguyễn Văn Kiên — MSSV: 202417466";

            // 6 hàng (nhãn + TrackBar + tốc độ) được tạo bằng code trong BuildAxisPanel() của Form1.cs
            this.grpAxis.Location = new Point(16, 244);
            this.grpAxis.Size = new Size(296, 364);
            this.grpAxis.Text = "ĐIỀU KHIỂN ĐỘNG CƠ";
            this.grpAxis.Controls.Add(this.lblAxisSpeedCap);

            this.lblAxisSpeedCap.Font = new Font("Segoe UI", 8.5F, FontStyle.Italic);
            this.lblAxisSpeedCap.ForeColor = Color.FromArgb(90, 90, 90);
            this.lblAxisSpeedCap.Location = new Point(212, 16);
            this.lblAxisSpeedCap.Size = new Size(72, 18);
            this.lblAxisSpeedCap.Text = "Tốc độ (%)";
            this.lblAxisSpeedCap.TextAlign = ContentAlignment.MiddleCenter;

            // ── Cột giữa (x=324): WebCamera 480x360 + nhật ký ────────────────
            this.grpCamera.Location = new Point(324, 68);
            this.grpCamera.Size = new Size(504, 432);
            this.grpCamera.Text = "WebCamera";
            this.grpCamera.Controls.Add(this.pbCamera);
            this.grpCamera.Controls.Add(this.lblDetect);
            this.grpCamera.Controls.Add(this.btnVision);

            this.pbCamera.BackColor = Color.Black;
            this.pbCamera.BorderStyle = BorderStyle.FixedSingle;
            this.pbCamera.Location = new Point(12, 24);
            this.pbCamera.Size = new Size(480, 360);
            this.pbCamera.SizeMode = PictureBoxSizeMode.Zoom;
            this.pbCamera.TabStop = false;

            this.lblDetect.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblDetect.Location = new Point(12, 392);
            this.lblDetect.Size = new Size(330, 28);
            this.lblDetect.Text = "Vật thể: ---";
            this.lblDetect.TextAlign = ContentAlignment.MiddleLeft;

            this.btnVision.Location = new Point(350, 388);
            this.btnVision.Size = new Size(142, 34);
            this.btnVision.Text = "BẬT WEBCAMERA";
            this.btnVision.Click += new EventHandler(this.btnVision_Click);

            this.grpLog.Location = new Point(324, 508);
            this.grpLog.Size = new Size(504, 100);
            this.grpLog.Text = "NHẬT KÝ";
            this.grpLog.Controls.Add(this.rtbLog);

            this.rtbLog.BackColor = Color.FromArgb(30, 30, 30);
            this.rtbLog.Font = new Font("Consolas", 8.5F);
            this.rtbLog.ForeColor = Color.Gainsboro;
            this.rtbLog.Location = new Point(8, 20);
            this.rtbLog.ReadOnly = true;
            this.rtbLog.ScrollBars = RichTextBoxScrollBars.Vertical;
            this.rtbLog.Size = new Size(488, 72);
            this.rtbLog.WordWrap = true;

            // ── Cột phải (x=840, rộng 424): Kết nối (robot + băng tải dùng chung 1 cổng COM) ──
            this.grpConn.Location = new Point(840, 68);
            this.grpConn.Size = new Size(424, 64);
            this.grpConn.Text = "KẾT NỐI ARDUINO";
            this.grpConn.Controls.Add(this.lblRobotPort);
            this.grpConn.Controls.Add(this.cboRobotPort);
            this.grpConn.Controls.Add(this.btnRobot);
            this.grpConn.Controls.Add(this.btnRefreshPorts);

            this.lblRobotPort.Location = new Point(12, 29);
            this.lblRobotPort.Size = new Size(70, 22);
            this.lblRobotPort.Text = "Cổng COM:";
            this.cboRobotPort.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cboRobotPort.Location = new Point(86, 26);
            this.cboRobotPort.Size = new Size(104, 25);
            this.btnRobot.Location = new Point(198, 24);
            this.btnRobot.Size = new Size(96, 29);
            this.btnRobot.Text = "Kết nối";
            this.btnRobot.Click += new EventHandler(this.btnRobot_Click);

            this.btnRefreshPorts.Location = new Point(302, 24);
            this.btnRefreshPorts.Size = new Size(110, 29);
            this.btnRefreshPorts.Text = "Quét cổng COM";
            this.btnRefreshPorts.Click += new EventHandler(this.btnRefreshPorts_Click);

            // ── Cột phải: Điều khiển ─────────────────────────────────────────
            this.grpControl.Location = new Point(840, 140);
            // [OLD] this.grpControl.Size = new Size(424, 232);   // cao 232 vì còn hàng nút TẠM DỪNG
            this.grpControl.Size = new Size(424, 190);            // [NEW] bỏ hàng TẠM DỪNG → thấp lại, nhường chỗ cho nhóm GẮP ĐỘNG HỌC
            this.grpControl.Text = "ĐIỀU KHIỂN";
            this.grpControl.Controls.Add(this.chkAuto);
            this.grpControl.Controls.Add(this.lblConv);
            this.grpControl.Controls.Add(this.btnConvFwd);
            this.grpControl.Controls.Add(this.btnConvRev);
            this.grpControl.Controls.Add(this.btnConvStop);
            this.grpControl.Controls.Add(this.lblXYZ);
            this.grpControl.Controls.Add(this.numX);
            this.grpControl.Controls.Add(this.numY);
            this.grpControl.Controls.Add(this.numZ);
            this.grpControl.Controls.Add(this.btnMove);
            this.grpControl.Controls.Add(this.btnHome);
            this.grpControl.Controls.Add(this.btnGripOpen);
            this.grpControl.Controls.Add(this.btnGripClose);
            // [OLD] this.grpControl.Controls.Add(this.btnEStop);

            this.chkAuto.AutoSize = true;
            this.chkAuto.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.chkAuto.Location = new Point(12, 26);
            this.chkAuto.Text = "Chế độ TỰ ĐỘNG (vision → gắp → thả)";
            this.chkAuto.CheckedChanged += new EventHandler(this.chkAuto_CheckedChanged);

            this.lblConv.Location = new Point(12, 66);
            this.lblConv.Size = new Size(60, 22);
            this.lblConv.Text = "Băng tải:";
            this.btnConvFwd.Location = new Point(76, 60);
            this.btnConvFwd.Size = new Size(104, 30);
            this.btnConvFwd.Text = "Chạy ▶";
            this.btnConvFwd.Click += new EventHandler(this.btnConvFwd_Click);
            this.btnConvRev.Location = new Point(186, 60);
            this.btnConvRev.Size = new Size(104, 30);
            this.btnConvRev.Text = "◀ Ngược";
            this.btnConvRev.Click += new EventHandler(this.btnConvRev_Click);
            this.btnConvStop.Location = new Point(296, 60);
            this.btnConvStop.Size = new Size(116, 30);
            this.btnConvStop.Text = "Dừng";
            this.btnConvStop.Click += new EventHandler(this.btnConvStop_Click);

            this.lblXYZ.Location = new Point(12, 110);
            this.lblXYZ.Size = new Size(60, 22);
            this.lblXYZ.Text = "X Y Z:";
            this.numX.DecimalPlaces = 1;
            this.numX.Minimum = -500;
            this.numX.Maximum = 500;
            this.numX.Location = new Point(76, 106);
            this.numX.Size = new Size(76, 25);
            this.numY.DecimalPlaces = 1;
            this.numY.Minimum = -500;
            this.numY.Maximum = 500;
            this.numY.Location = new Point(158, 106);
            this.numY.Size = new Size(76, 25);
            this.numZ.DecimalPlaces = 1;
            this.numZ.Minimum = -500;
            this.numZ.Maximum = 500;
            this.numZ.Location = new Point(240, 106);
            this.numZ.Size = new Size(76, 25);
            this.btnMove.Location = new Point(324, 103);
            this.btnMove.Size = new Size(88, 30);
            this.btnMove.Text = "Đi tới";
            this.btnMove.Click += new EventHandler(this.btnMove_Click);

            this.btnHome.Location = new Point(12, 148);
            this.btnHome.Size = new Size(120, 30);
            this.btnHome.Text = "Về HOME";
            this.btnHome.Click += new EventHandler(this.btnHome_Click);
            this.btnGripOpen.Location = new Point(138, 148);
            this.btnGripOpen.Size = new Size(134, 30);
            this.btnGripOpen.Text = "Mở gripper";
            this.btnGripOpen.Click += new EventHandler(this.btnGripOpen_Click);
            this.btnGripClose.Location = new Point(278, 148);
            this.btnGripClose.Size = new Size(134, 30);
            this.btnGripClose.Text = "Đóng gripper";
            this.btnGripClose.Click += new EventHandler(this.btnGripClose_Click);

            // [OLD] this.btnEStop.BackColor = Color.Crimson;
            // [OLD] this.btnEStop.FlatStyle = FlatStyle.Flat;
            // [OLD] this.btnEStop.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            // [OLD] this.btnEStop.ForeColor = Color.White;
            // [OLD] this.btnEStop.Location = new Point(12, 188);
            // [OLD] this.btnEStop.Size = new Size(400, 34);
            // [OLD] this.btnEStop.Text = "TẠM DỪNG";
            // [OLD] this.btnEStop.UseVisualStyleBackColor = false;
            // [OLD] this.btnEStop.Click += new EventHandler(this.btnEStop_Click);

            // === [NEW CODE START] === ── Cột phải: GẮP THEO CAMERA (nhóm riêng, nằm giữa ĐIỀU KHIỂN và THỐNG KÊ) ──
            // Bấm nút → C# hỏi Python vật cần gắp (/pick_target: trong dải băng tải, trên cùng khung hình = bên trái robot)
            // → gửi "pickxy x y" → Arduino giải IK và chạy chu trình gắp (xem Form1.cs: btnKinPick_Click).
            this.grpPick.Location = new Point(840, 336);
            this.grpPick.Size = new Size(424, 58);
            this.grpPick.Text = "GẮP THEO CAMERA";
            this.grpPick.Controls.Add(this.btnKinPick);

            this.btnKinPick.BackColor = Color.FromArgb(11, 61, 145);
            this.btnKinPick.FlatStyle = FlatStyle.Flat;
            this.btnKinPick.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.btnKinPick.ForeColor = Color.White;
            this.btnKinPick.Location = new Point(12, 19);
            this.btnKinPick.Size = new Size(400, 32);
            this.btnKinPick.Text = "GẮP ĐỘNG HỌC";
            this.btnKinPick.UseVisualStyleBackColor = false;
            this.btnKinPick.Click += new EventHandler(this.btnKinPick_Click);
            // === [NEW CODE END] ===

            // ── Cột phải: Thống kê ───────────────────────────────────────────
            // [OLD] this.grpStats.Location = new Point(840, 380);
            // [OLD] this.grpStats.Size = new Size(424, 228);
            this.grpStats.Location = new Point(840, 400);   // [NEW] dời xuống nhường chỗ nhóm GẮP THEO CAMERA; đáy vẫn ở y = 608
            this.grpStats.Size = new Size(424, 208);
            this.grpStats.Text = "THỐNG KÊ SẢN LƯỢNG";
            this.grpStats.Controls.Add(this.lblYellowCap);
            this.grpStats.Controls.Add(this.lblYellowVal);
            this.grpStats.Controls.Add(this.lblWhiteCap);
            this.grpStats.Controls.Add(this.lblWhiteVal);
            this.grpStats.Controls.Add(this.lblGreenCap);
            this.grpStats.Controls.Add(this.lblGreenVal);
            this.grpStats.Controls.Add(this.lblTotalCap);
            this.grpStats.Controls.Add(this.lblTotalVal);
            this.grpStats.Controls.Add(this.btnResetStats);

            this.lblYellowCap.Font = new Font("Segoe UI", 10F);
            this.lblYellowCap.Location = new Point(12, 40);
            this.lblYellowCap.Size = new Size(220, 26);
            this.lblYellowCap.Text = "Hình hộp màu vàng";
            this.lblYellowCap.TextAlign = ContentAlignment.MiddleLeft;
            this.lblYellowVal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.lblYellowVal.Location = new Point(240, 40);
            this.lblYellowVal.Size = new Size(60, 26);
            this.lblYellowVal.Text = "0";
            this.lblYellowVal.TextAlign = ContentAlignment.MiddleRight;

            this.lblWhiteCap.Font = new Font("Segoe UI", 10F);
            this.lblWhiteCap.Location = new Point(12, 84);
            this.lblWhiteCap.Size = new Size(220, 26);
            this.lblWhiteCap.Text = "Hình hộp màu trắng";
            this.lblWhiteCap.TextAlign = ContentAlignment.MiddleLeft;
            this.lblWhiteVal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.lblWhiteVal.Location = new Point(240, 84);
            this.lblWhiteVal.Size = new Size(60, 26);
            this.lblWhiteVal.Text = "0";
            this.lblWhiteVal.TextAlign = ContentAlignment.MiddleRight;

            this.lblGreenCap.Font = new Font("Segoe UI", 10F);
            this.lblGreenCap.Location = new Point(12, 128);
            this.lblGreenCap.Size = new Size(220, 26);
            this.lblGreenCap.Text = "Hình hộp màu xanh lá";
            this.lblGreenCap.TextAlign = ContentAlignment.MiddleLeft;
            this.lblGreenVal.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.lblGreenVal.Location = new Point(240, 128);
            this.lblGreenVal.Size = new Size(60, 26);
            this.lblGreenVal.Text = "0";
            this.lblGreenVal.TextAlign = ContentAlignment.MiddleRight;



            this.lblTotalCap.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblTotalCap.Location = new Point(12, 172);
            this.lblTotalCap.Size = new Size(220, 24);
            this.lblTotalCap.Text = "TỔNG";
            this.lblTotalVal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.lblTotalVal.ForeColor = Color.FromArgb(11, 61, 145);
            this.lblTotalVal.Location = new Point(240, 172);
            this.lblTotalVal.Size = new Size(60, 24);
            this.lblTotalVal.Text = "0";
            this.lblTotalVal.TextAlign = ContentAlignment.MiddleRight;

            this.btnResetStats.Location = new Point(324, 168);
            this.btnResetStats.Size = new Size(88, 32);
            this.btnResetStats.Text = "Reset";
            this.btnResetStats.Click += new EventHandler(this.btnResetStats_Click);

            // ── Thanh trạng thái ─────────────────────────────────────────────
            this.lblStatus.Font = new Font("Segoe UI", 9.5F);
            this.lblStatus.Location = new Point(16, 614);
            this.lblStatus.Size = new Size(1248, 26);
            this.lblStatus.Text = "Sẵn sàng.";
            this.lblStatus.TextAlign = ContentAlignment.MiddleLeft;

            // ── Thêm vào form ────────────────────────────────────────────────
            this.Controls.Add(this.pnlInfo);
            this.Controls.Add(this.grpAxis);
            this.Controls.Add(this.grpCamera);
            this.Controls.Add(this.grpLog);
            this.Controls.Add(this.grpConn);
            this.Controls.Add(this.grpControl);
            this.Controls.Add(this.grpPick);   // [NEW]
            this.Controls.Add(this.grpStats);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.pnlHeader);

            ((System.ComponentModel.ISupportInitialize)(this.pbLogo)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pbCamera)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numX)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numY)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numZ)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
        #endregion

        private Panel pnlHeader;
        private Label lblTitle, ledCamera, ledRobot, ledConveyor;

        private Panel pnlInfo;
        private PictureBox pbLogo;
        private Label lblUni, lblUniEn, lblGroup, lblMembersCap, lblMembers;

        private GroupBox grpAxis;
        private Label lblAxisSpeedCap;

        private GroupBox grpCamera;
        private PictureBox pbCamera;
        private Label lblDetect;
        private Button btnVision;

        private GroupBox grpLog;
        private RichTextBox rtbLog;

        private GroupBox grpConn;
        private Label lblRobotPort;
        private ComboBox cboRobotPort;
        private Button btnRobot, btnRefreshPorts;

        private GroupBox grpControl;
        private CheckBox chkAuto;
        private Label lblConv, lblXYZ;
        private Button btnConvFwd, btnConvRev, btnConvStop;
        private NumericUpDown numX, numY, numZ;
        // [OLD] private Button btnMove, btnHome, btnGripOpen, btnGripClose, btnEStop;
        private Button btnMove, btnHome, btnGripOpen, btnGripClose;

        // [NEW] nhóm GẮP THEO CAMERA + nút GẮP ĐỘNG HỌC
        private GroupBox grpPick;
        private Button btnKinPick;

        private GroupBox grpStats;
        private Label lblYellowCap, lblYellowVal, lblWhiteCap, lblWhiteVal, lblGreenCap, lblGreenVal;
        private Label lblTotalCap, lblTotalVal;
        private Button btnResetStats;

        private Label lblStatus;
    }
}