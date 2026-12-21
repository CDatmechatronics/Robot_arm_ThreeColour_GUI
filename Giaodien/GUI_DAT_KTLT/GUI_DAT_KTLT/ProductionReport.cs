using System;

namespace GUI_DAT_KTLT
{
    public class ProductionReport
    {
        // Bộ đếm sản lượng độc lập cho 3 loại hộp theo màu
        public int SoLuongYellow { get; set; } = 0;   // Hình hộp màu vàng
        public int SoLuongWhite { get; set; } = 0;    // Hình hộp màu trắng
        public int SoLuongGreen { get; set; } = 0;    // Hình hộp màu xanh lá

        // Tổng sản lượng
        public int TongSoSanPham => SoLuongYellow + SoLuongWhite + SoLuongGreen;

        /// <summary>
        /// Xóa sạch bộ đếm sản lượng khi nhấn nút Reset
        /// </summary>
        public void ResetReport()
        {
            SoLuongYellow = 0;
            SoLuongWhite = 0;
            SoLuongGreen = 0;
        }
    }
}