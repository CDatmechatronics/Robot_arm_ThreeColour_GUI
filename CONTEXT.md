# CONTEXT — Từ vựng thống nhất của dự án

Hệ thống có ba chương trình (Arduino C++, Python, C# WinForms) và nhiều đại lượng dễ nhầm: góc servo và góc khớp, toạ độ pixel và toạ độ robot, "Trục" trên GUI và "ID" trong firmware. File này chốt **một nghĩa duy nhất cho mỗi thuật ngữ** và chỉ ra nơi nó được định nghĩa. Khi viết tài liệu, issue hay commit, dùng đúng từ ở cột "Dùng", tránh từ ở cột "Tránh".

Số liệu cụ thể (giá trị, số dòng) nằm ở [`docs/DOI_CHIEU_MA_NGUON.md`](docs/DOI_CHIEU_MA_NGUON.md).

---

## 1. Phần cứng

| Dùng | Nghĩa trong dự án | Tránh | Định nghĩa ở |
| --- | --- | --- | --- |
| **Trục *n*** (1–5) | Tên **trên giao diện** của một khớp tay máy: Trục 1 = đế, 2 = vai, 3 = khuỷu, 4 = cổ tay, 5 = kẹp | "Motor *n*", "servo *n*" khi nói về GUI | `Form1.cs` (`AXIS_ID`) |
| **ID** (0, 1, 3, 4, 5) | **Kênh PCA9685** của servo đó; là số đứng trước dấu phẩy trong lệnh `ID,góc`. Trục 1–5 ↔ ID 0, 1, 3, 4, 5 (ID 2 bỏ trống) | "Số trục" khi nói về lệnh Serial | `MOTOR_ID[]` trong `.ino` |
| **Đế / Vai / Khuỷu / Cổ tay / Kẹp** | Tên cơ khí của 5 khớp (ID 0 / 1 / 3 / 4 / 5) | "Base", "joint 1" trộn lẫn | `.ino` |
| **Đầu kẹp** | Điểm cuối của tay máy, **là điểm mà toạ độ `(x, y, z)` của lệnh `ik` mô tả** (không phải cổ tay) | "End-effector", "tay" | `planIKWrist` |
| **Điểm cổ tay** | Điểm cách đầu kẹp `GRIPPER_LEN_CM = 8,8 cm` theo hướng kẹp; IK giải điểm này ở `z + 8,8` rồi suy ra đầu kẹp | — | `planIKWrist` |
| **HOME** | Tư thế an toàn `{40, 160, 45, 30, 60}°` cho ID `{0, 1, 3, 4, 5}`; mọi chu trình bắt đầu và kết thúc ở đây | "Vị trí 0", "reset" | `HOME_ANGLE[]` |
| **Băng tải** | Cơ cấu chạy vật; chạy thuận (`b_tien`) đưa vật về phía robot | "Conveyor" trong UI tiếng Việt | `.ino` phần C |
| **IR cuối băng tải** | Cảm biến IR chân `D8` tại cuối băng tải; thấy vật thì dừng băng tải | "Cảm biến thứ 3", "IR3" | `IR_END_PIN` |
| **Trạm gạt 1 / 2** | Một cặp *IR (`D6` / `D7`) + servo gạt (`D9` / `D10`)* loại vật theo chiều cao khỏi băng tải | "Servo phân loại" khi dễ lẫn với servo tay máy | `updateSortingSystem` |
| **Hộp thả** | Hộp theo màu nằm phía `+y` của robot; ứng với một **góc đế thả** | "Khay" (từ cũ của bản 4 hình) | `ClassifierManager.cs` |

## 2. Hệ toạ độ & đại lượng hình học

| Dùng | Nghĩa trong dự án | Tránh | Định nghĩa ở |
| --- | --- | --- | --- |
| **Toạ độ robot** `(x, y, z)` | cm, gốc ở **trục đế**; `x` là hướng tay vươn ra khi servo đế `= OFFSET1 = 65,7°`; `y` dương theo chiều servo đế tăng (phía hộp thả); `z` đo từ mặt đặt robot | "Toạ độ thực", "toạ độ thế giới" (dễ nhầm với pixel) | `tipXYZ`, `OFFSET1` |
| **Toạ độ pixel** `(u, v)` | Điểm trong ảnh `640×480`, gốc ở góc trên trái, `v` tăng xuống dưới | "x, y" (đã dành cho toạ độ robot) | `nhandienvatos_gui_green.py` |
| **Góc servo** | Số `0–180` gửi cho servo (`ID,góc`) | "Góc khớp" | `writeServo` |
| **Góc khớp** `θ1, θ2, θ3` | Góc hình học dùng trong IK; liên hệ với góc servo qua `OFFSET*` và `GAIN3` | "Góc servo" | `tipPlanar` |
| **`OFFSET1/2/3`, `GAIN3`, `OFFSET4`** | Hằng số hiệu chuẩn quy đổi servo ↔ khớp (`GAIN3 = 0,511`: khuỷu quay thực ≈ nửa độ lệnh) | "Hệ số bù" chung chung | `.ino` |
| **IK** | Từ `(x, y, z)` đầu kẹp ra 4 góc servo (đế, vai, khuỷu, cổ tay), kẹp thẳng xuống | "Động học ngược" lẫn với "gắp" | `planIKWrist` |
| **Độ lệch** (`lech`) | Khoảng cách (cm) giữa đầu kẹp thực hiện được và điểm yêu cầu sau IK | "Sai số IK" | `planIKWrist` |
| **Độ nghiêng** (`tilt`) | Góc kẹp lệch so với thẳng xuống; `pickxy` từ chối nếu `> 5°` | "Góc cổ tay" | `planIKWrist` |
| **Z_LIFT / Z_PICK** | `16,5 cm` (nhấc an toàn) / `9,5 cm` (gắp) trong `pickxy` | "Z cao", "Z thấp" | `PXY_Z_LIFT_CM`, `PXY_Z_PICK_CM` |
| **Dải băng tải** | Vùng `x ∈ [16; 26] cm` (băng tải rộng 6 cm, đường giữa `x = 21`, nới `2 cm` mỗi bên); chỉ vật trong dải mới được chọn gắp | "ROI" khi chưa nói rõ là theo toạ độ robot | `BELT_X_MIN/MAX` |

## 3. Thị giác & hiệu chuẩn

| Dùng | Nghĩa trong dự án | Tránh | Định nghĩa ở |
| --- | --- | --- | --- |
| **Nhãn màu** | Một trong `YELLOW` / `WHITE` / `GREEN` (chữ hoa) — giá trị `shape` trong JSON, vì tên trường là di sản của bản 4 hình | "Hình", "shape" khi nói chuyện | `class_to_label` |
| **Vật tin cậy nhất** | Vật có `conf` cao nhất trong khung hình; là cái `/detect` trả về, **dùng cho nhãn "Vật thể" và chế độ TỰ ĐỘNG** | "Vật được chọn" | `update_frame` |
| **Vật được chọn để gắp** | Vật nằm trong dải băng tải và **trên cùng khung hình**; là cái `/pick_target` trả về, **dùng cho GẮP ĐỘNG HỌC** | "Vật tin cậy nhất" | `choose_pick_target` |
| **Homography `H`** | Ma trận 3×3 đổi pixel → `(x, y)` cm trên một mặt phẳng; lưu trong `camera_calib.json` | "Ma trận hiệu chuẩn camera" (dễ nhầm với intrinsic/extrinsic — dự án **không** tính các ma trận đó) | `camera_calib.py` |
| **Điểm chuẩn** | Một cặp *(pixel ↔ `X, Y` cm)* lấy bằng cách đưa đầu kẹp tới điểm đã biết và click vào ảnh | "Điểm hiệu chuẩn" lẫn với điểm thả | `calib_add` |
| **RMS / max** | Căn bậc hai trung bình bình phương / lớn nhất của sai số `H` trên các điểm chuẩn (cm); **sai số trong mẫu** | "Độ chính xác gắp" | `camera_calib.fit` |
| **Chưa hiệu chuẩn** | Không có `camera_calib.json`; Python gửi `x = y = 9999` và `/pick_target` trả `UNCALIBRATED`; GUI từ chối gắp | — | `UNCALIBRATED_XY` |
| **Thứ tự `TOP` / `PLUS_Y`** | Quy tắc chọn vật khi có nhiều vật: `TOP` = `v` nhỏ nhất (trên cùng ảnh); `PLUS_Y` = `y` robot lớn nhất. `TOP` chỉ đúng nếu trên ảnh = `+y` | "Ưu tiên" chung chung | `PICK_ORDER` |
| **`fid`** | Số thứ tự khung hình do Python tăng mỗi lần `publish`; GUI dùng để **không đếm lặp** cùng một khung | "Frame id" trộn lẫn | `gui_bridge.py` |
| **`age_ms`** | Tuổi dữ liệu (ms) tính từ lần `publish` gần nhất; `> 1000` coi là Python bị treo | "Độ trễ" (không phải độ trễ xử lý) | `gui_bridge.py` |

## 4. Trạng thái & thông điệp

| Dùng | Nghĩa trong dự án | Tránh | Định nghĩa ở |
| --- | --- | --- | --- |
| **Vật ổn định** | Cùng nhãn màu và trong bán kính `2,5 cm` suốt `3` khung hình **mới** liên tiếp (`STABLE_FRAMES = 3`, poll `50 ms`) | "Vật đứng yên" (không đo vận tốc) | `VisionProcessor.cs` |
| **Khoá (latch)** | Sau khi báo một vật ổn định, không báo lại cho tới khi **vắng vật liên tục `1 s`** → vật kế tiếp mới là vật mới | "Debounce" (đó là cơ chế khác, chống nhiễu từng khung) | `VisionProcessor.cs` |
| **`pick <góc_đế>`** | Chuỗi gắp-thả **góc cố định** (đã dạy tay), vật phải ở điểm cố định | "Gắp tự động" khi nói riêng lệnh Serial | `cmdPick` |
| **`pickxy x y [góc_đế]`** | Chuỗi gắp-thả **theo toạ độ camera**: IK tại `Z_LIFT → Z_PICK` | "Gắp theo camera" nói chung chung | `cmdPickXY` |
| **GẮP ĐỘNG HỌC** | Tên **nút trên GUI** kích hoạt `pickxy` (động học = dùng IK) | Gọi lệnh `pickxy` là "GẮP ĐỘNG HỌC" | `btnKinPick_Click` |
| **Chế độ TỰ ĐỘNG** | Ô tick trên GUI: vision báo vật ổn định → gửi `pick` (**không** dùng toạ độ camera) | "Auto" | `chkAuto` |
| **`DONE`** | Dòng Arduino in khi một chu trình `pick`/`pickxy` về HOME xong. GUI cũng chấp nhận dòng `0` | "OK", "xong" | `updatePick`, `updatePickXY` |
| **`ERR,...`** | Dòng Arduino in khi từ chối hoặc huỷ; GUI huỷ chu trình và bắn `Resume` cho vision | "Lỗi" chung chung | `.ino` |
| **Bận (`Busy`)** | GUI đã gửi `pick`/`pickxy` mà chưa nhận `DONE`/`ERR`; trong lúc này vision bị `Pause`, lệnh trục bị bỏ; hết `60 s` thì GUI tự huỷ | "Đang chạy" | `RobotState` |
| **Sản lượng** | Bộ đếm theo màu; **tăng khi vision báo vật ổn định**, không phải khi robot gắp xong | "Số vật đã gắp" | `OnNewObject` |

## 5. Quy ước chung

- Tên lệnh Serial và log của Arduino viết **không dấu** (`Da toi diem.`, `ERR,khong toi`); giao diện và log C# có dấu.
- Đơn vị mặc định: **cm** cho toạ độ, **độ** cho góc, **ms** cho thời gian, **%** cho tốc độ servo (1–100).
- Một dòng Serial = một lệnh hoặc một phản hồi, kết thúc `\n`, tối đa `47` ký tự cho lệnh gửi xuống.
- Mọi tài liệu ghi số liệu phải kèm file nguồn; số lấy từ mô phỏng (không phải từ robot thật) phải ghi rõ **"mô phỏng"**.
