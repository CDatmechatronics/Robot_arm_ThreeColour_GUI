using System;

namespace GUI_DAT_KTLT
{
    public class TrayCoordinate
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public char ShapeCode { get; set; }   // Ký tự gửi xuống Arduino: 'Y' = vàng, 'W' = trắng, 'G' = xanh lá, '?' = không hợp lệ
    }

    public class ClassifierManager
    {
        public ProductionReport Report { get; private set; }

        public ClassifierManager()
        {
            Report = new ProductionReport();
        }

        // Nhãn từ Python: "YELLOW" / "WHITE" / "GREEN".
        // Chỉ lấy tọa độ khay + mã, KHÔNG tăng đếm ở đây.
        // Việc tăng đếm nằm ở Form1, khi Arduino báo hoàn thành (statusCode = "0").
        //
        // LƯU Ý: tọa độ khay bên dưới là GIÁ TRỊ MẪU lấy từ bản 4 hình cũ,
        // cần đo và sửa lại theo vị trí khay thật của hộp vàng / trắng / xanh lá.
        public TrayCoordinate GetTrayCoordinate(string label)
        {
            var tray = new TrayCoordinate { X = 0, Y = 0, Z = 0, ShapeCode = '?' };
            if (string.IsNullOrEmpty(label)) return tray;

            switch (label.Trim().ToUpper())
            {
                case "YELLOW":   // Hình hộp màu vàng
                    tray.X = 40f; tray.Y = 115f; tray.Z = 80f;
                    tray.ShapeCode = 'Y';
                    break;
                case "WHITE":    // Hình hộp màu trắng
                    tray.X = 90f; tray.Y = 130f; tray.Z = 60f;
                    tray.ShapeCode = 'W';
                    break;
                case "GREEN":    // Hình hộp màu xanh lá
                    tray.X = 140f; tray.Y = 115f; tray.Z = 70f;   // TODO: GIÁ TRỊ MẪU, đo lại khay xanh lá thật
                    tray.ShapeCode = 'G';
                    break;
            }
            return tray;
        }

        // Gọi từ Form1 khi Arduino báo "0" (hoàn thành 1 chu trình gắp)
        public void TangSoLuong(string label)
        {
            if (string.IsNullOrEmpty(label)) return;
            switch (label.Trim().ToUpper())
            {
                case "YELLOW": Report.SoLuongYellow++; break;
                case "WHITE": Report.SoLuongWhite++; break;
                case "GREEN": Report.SoLuongGreen++; break;
            }
        }

        // === [NEW CODE START] === Góc đế (ID 0) khi thả theo màu: gửi kèm lệnh "pick <góc>" xuống Arduino
        // === [NEW CODE START] === góc đế thả theo màu (chuỗi pick mới): trắng 140, vàng 155, xanh lá 180
        // [OLD] public const int DROP_ANGLE_GREEN = 145;    // hộp xanh lá
        // [OLD] public const int DROP_ANGLE_YELLOW = 160;   // hộp vàng
        // [OLD] public const int DROP_ANGLE_WHITE = 180;    // hộp trắng
        public const int DROP_ANGLE_GREEN = 180;    // hộp xanh lá
        public const int DROP_ANGLE_YELLOW = 155;   // hộp vàng
        public const int DROP_ANGLE_WHITE = 140;    // hộp trắng
        // === [NEW CODE END] ===

        /// <summary>Trả góc đế khi thả; -1 nếu nhãn không hợp lệ.</summary>
        public int GetDropAngle(string label)
        {
            if (string.IsNullOrEmpty(label)) return -1;
            switch (label.Trim().ToUpper())
            {
                case "GREEN": return DROP_ANGLE_GREEN;
                case "YELLOW": return DROP_ANGLE_YELLOW;
                case "WHITE": return DROP_ANGLE_WHITE;
            }
            return -1;
        }
        // === [NEW CODE END] ===
    }
}