# Robot Gắp Phân Loại Màu Trên Băng Tải — HUST 2026 — Sổ Tay Hệ Thống, Giao Thức & Gắp Theo Toạ Độ Camera

Một hệ thống tự động hoá nhỏ nhưng có đủ các lớp: băng tải, tay máy 5 servo, camera + YOLO, giao diện WinForms và hai chương trình viết ở hai ngôn ngữ nói chuyện với nhau qua Serial và HTTP. Vài tháng sau mở lại rất dễ quên: lệnh nào dùng góc cố định, lệnh nào dùng toạ độ camera, vì sao camera báo `x = 9999`, vì sao robot từ chối điểm `x = 16 cm` dù nằm trong dải băng tải? Repo này ghi lại những điều đó như một cuốn sổ tay kỹ thuật, đối chiếu từng con số với mã nguồn, để chỉ cần mở ra là **dựng lại, hiệu chuẩn và chạy lại được hệ thống**.

> **Đọc thêm:**
> - Từ vựng thống nhất của dự án (ID ≠ Trục, `pick` ≠ `pickxy`, "vật ổn định", ...): [`CONTEXT.md`](CONTEXT.md)
> - **Gắp theo toạ độ từ camera** (pipeline, hiệu chuẩn pixel → cm, chu trình `pickxy`, ngân sách sai số, test case): [`docs/GAP_THEO_TOA_DO_CAMERA.md`](docs/GAP_THEO_TOA_DO_CAMERA.md)
> - Bảng đối chiếu từng con số trong tài liệu với file và dòng mã nguồn: [`docs/DOI_CHIEU_MA_NGUON.md`](docs/DOI_CHIEU_MA_NGUON.md)

<p align="center">
  <img src="docs/assets/robot_gap_vat_vang.png" alt="Tay máy 5 servo gắp hộp vàng trên băng tải" width="48%">
  <img src="docs/assets/bang_tai_cam_bien.png" alt="Băng tải, 2 tay gạt servo và IR cuối băng tải" width="48%">
</p>

---

## 1. Nhìn nhanh hệ thống

Vật đi trên băng tải qua **2 trạm cảm biến IR + tay gạt servo** để loại vật theo chiều cao. Vật đạt yêu cầu đi tiếp tới **IR cuối băng tải** thì băng tải dừng. **Webcam USB** chạy YOLO phân loại vật theo 3 màu **WHITE / YELLOW / GREEN**; **tay máy** gắp vật và thả vào hộp tương ứng với màu. Toàn bộ điều khiển và giám sát nằm trên giao diện WinForms.

| Hạng mục | Giá trị | Ghi chú để giữ đồng bộ với code |
| --- | --- | --- |
| **Vi điều khiển** | Arduino Uno, Serial `115200` 8N1 | `SERIAL_BAUD` phải trùng giữa `robot_ik_v2_bangtai.ino` và `Form1.cs`. Cổng COM đang bị Serial Monitor giữ thì GUI không mở được |
| **Tay máy** | 5 servo qua **PCA9685** (I²C `0x40`, `50 Hz`) | Trục 1–5 trên GUI ↔ **ID (kênh PCA9685) `0, 1, 3, 4, 5`**; kênh `2` để trống |
| **Tốc độ servo** | Mặc định `50 %` ≈ `33,3 °/s` | `DPS_AT_100PCT = 1000/15 ≈ 66,7 °/s`; đặt riêng từng trục bằng `ID,góc,%` |
| **Băng tải** | Motor qua cầu H (`IN1 = 11`, `IN2 = 12`) | IR cuối băng tải chân `8` (active **LOW**): thấy vật → dừng; hết vật `1 s` → tự chạy thuận lại |
| **Phân loại chiều cao** | 2 IR (chân `6`, `7`) + 2 servo gạt (chân `9`, `10`) | Thấy vật → servo `85°` giữ `4 s` → về `0°` → nghỉ `0,5 s` |
| **Camera** | Webcam USB `640×480`, `cv2.CAP_DSHOW` | Chỉ **một** process được mở webcam |
| **Nhận diện** | YOLO (`ultralytics`), `conf = 0,4`, 3 lớp màu | Tên lớp của model khớp theo chuỗi con → `YELLOW` / `WHITE` / `GREEN` |
| **Hiệu chuẩn camera** | Homography 5 điểm, **RMS `0,25 cm`**, max `0,37 cm` | `camera_calib.json` (lưu `2026-12-18 09:58`), chỉ đúng với tư thế camera lúc hiệu chuẩn |
| **Góc đế khi thả** | **WHITE `140°`**, **YELLOW `155°`**, **GREEN `180°`** | `ClassifierManager.cs`, gửi kèm lệnh `pick` / `pickxy` |
| **Giao diện** | WinForms (.NET Framework), Visual Studio | Python do GUI tự chạy khi bấm **BẬT WEBCAMERA** |

<p align="center">
  <img src="docs/assets/giao_dien_winform.png" alt="Giao diện WinForms điều khiển hệ thống" width="92%">
</p>

---

## 2. Kiến trúc & luồng dữ liệu

Python **không** nói chuyện trực tiếp với Arduino. GUI C# là tầng điều phối duy nhất giữ cổng Serial: nó hỏi Python "vật nào, ở đâu, màu gì" qua HTTP rồi mới đổi thành lệnh Serial.

```mermaid
flowchart LR
    CAM["Webcam USB 640x480"] --> PY["Python: YOLO + homography + chọn vật<br/>nhandienvatos_gui_green.py<br/>gui_bridge.py (Flask :5000)"]
    PY -- "MJPEG /video_feed" --> GUI
    PY -- "JSON /detect, /pick_target" --> GUI
    GUI["GUI C# WinForms<br/>Form1 + VisionProcessor + ArduinoLink"] -- "Serial 115200: pick, pickxy, ik, home, b_tien ..." --> UNO["Arduino Uno<br/>robot_ik_v2_bangtai.ino"]
    UNO -- "DONE / ERR,... / log" --> GUI
    UNO --> PCA["PCA9685"] --> SERVOS["5 servo tay máy"]
    UNO --> HB["Cầu H"] --> BELT["Băng tải"]
    IRE["IR cuối băng tải (D8)"] --> UNO
    SORT["2 IR (D6, D7) + 2 servo gạt (D9, D10)"] <--> UNO
```

| Kênh | Hướng | Nội dung | Định nghĩa ở |
| --- | --- | --- | --- |
| HTTP `GET /video_feed` | Python → GUI | Luồng MJPEG hiển thị lên ô WebCamera | `gui_bridge.py`, `MjpegStreamer.cs` |
| HTTP `GET /detect` | Python → GUI | `{shape, x, y, fid, age_ms}` của vật tin cậy nhất; GUI poll `50 ms` | `gui_bridge.py`, `VisionProcessor.cs` |
| HTTP `GET /pick_target` | Python → GUI | `{found, reason, shape, x, y, n, fid, age_ms}` của **vật được chọn để gắp** (đã lọc dải băng tải) | `gui_bridge.py`, `Form1.cs` |
| HTTP `GET /health` | Python → GUI | Server sống chưa (GUI chờ tối đa `90 s` khi nạp model) | `gui_bridge.py`, `Form1.cs` |
| Serial | GUI ↔ Arduino | Mỗi lệnh / phản hồi là một dòng kết thúc `\n` | `ArduinoLink.cs`, `robot_ik_v2_bangtai.ino` |

---

## 3. Hai cách gắp trong hệ thống

Firmware có **hai chuỗi gắp độc lập**. Phân biệt rõ vì chúng dùng dữ liệu camera theo cách rất khác nhau.

| | **Tự động** — lệnh `pick <góc_đế>` | **Gắp động học** — lệnh `pickxy x y [góc_đế]` |
| --- | --- | --- |
| Kích hoạt | Tick **Chế độ TỰ ĐỘNG**; vision báo vật đứng yên `3` frame mới liên tiếp | Bấm nút **GẮP ĐỘNG HỌC** (thủ công) |
| Camera dùng để làm gì | **Chỉ lấy màu** → chọn góc thả | Lấy **màu và toạ độ (x, y) cm** → robot tự đi tới vật |
| Cách gắp | Chuỗi góc khớp cố định (đã dạy tay): đế `105°`, vai `150°`, khuỷu `70°`, cổ tay `85°`, kẹp `45°` | IK tại `(x, y, Z = 16,5 → 9,5 cm)`, kẹp luôn hướng thẳng xuống |
| Vị trí vật | Phải nằm đúng **một điểm cố định** (nơi IR cuối băng tải dừng vật) | **Bất kỳ** điểm nào trong vùng tầm với của dải băng tải |
| Băng tải | IR dừng; tự chạy lại khi vật được lấy đi `1 s` | Arduino **dừng** băng tải ngay khi nhận lệnh và **không tự chạy lại** — bấm **Chạy ▶** |
| Kết thúc | In `DONE` → GUI `Resume` vision, đưa thanh trượt về HOME | Như bên trái |

Cả hai đều thả theo màu: **WHITE 140° · YELLOW 155° · GREEN 180°**.

---

## 4. Gắp theo toạ độ từ camera

> Bản đầy đủ (công thức, bảng sai số, test case): [`docs/GAP_THEO_TOA_DO_CAMERA.md`](docs/GAP_THEO_TOA_DO_CAMERA.md)

### 4.1 Pipeline

| Khâu | Việc làm | Hiện thực | Lỗi thường nằm ở đây khi... |
| --- | --- | --- | --- |
| 1. Thu thập | Webcam `640×480` nhìn nghiêng xuống băng tải | `cv2.VideoCapture(CAM_INDEX, CAP_DSHOW)` | Ảnh mờ do rung / lấy nét; đổi vị trí camera là **mất hiệu chuẩn** |
| 2. Tiền xử lý | Không có bước riêng; YOLO tự resize | `model(frame, conf=0.4)` | Vật nằm sát mép khung hình |
| 3. Model | YOLO phát hiện bounding box + lớp màu | `yeulanba.pt` | Nhầm lớp, đặc biệt vật xanh lá trên nền băng tải xanh đậm |
| 4. Hậu xử lý | Tâm bbox → (x, y) cm bằng **homography** `H`; lọc dải băng tải `x ∈ [16; 26] cm`; chọn vật **trên cùng khung hình** | `gui_bridge.to_world`, `choose_pick_target` | `H` sai / ngoại suy ngoài vùng đã hiệu chuẩn |
| 5. Quyết định | GUI gọi `/pick_target` → gửi `pickxy x y góc_thả` | `Form1.btnKinPick_Click` | Dữ liệu cũ (`age_ms`), băng tải còn chạy lúc lấy toạ độ |

### 4.2 Hiệu chuẩn bằng chính robot (không cần bàn cờ)

Ý tưởng: ra lệnh cho **đầu kẹp robot** tới điểm `(X, Y, Z)` đã biết, rồi bấm chuột vào đầu kẹp trên ảnh → được một cặp *(pixel ↔ cm)*. Vì dùng cùng lệnh `ik x y z` mà `pickxy` sử dụng, toạ độ camera nằm **sẵn trong hệ của firmware** và bù luôn sai số offset của IK.

1. Kết nối Arduino, bấm **BẬT WEBCAMERA** (GUI tự chạy script Python; cửa sổ Tkinter xuất hiện).
2. Trên GUI nhập `X Y Z` rồi bấm **Đi tới** → đầu kẹp dừng đúng điểm. Hướng dẫn trong `camera_calib.py` dùng `Z = 10,5` (xem mục 10 về chênh lệch với `Z = 9,5` của `pickxy`).
3. Trong cửa sổ Python gõ cùng `X, Y` rồi **click vào đầu kẹp** trên ảnh (hoặc đặt vật dưới đầu kẹp và bấm **Lấy tâm vật**).
4. Lặp 5–6 điểm rải đều vùng gắp → **TÍNH & LƯU** → ghi `camera_calib.json`, nạp ngay vào `gui_bridge`.

Mô hình: 3–4 điểm → affine (bình phương tối thiểu); **≥ 5 điểm → homography** (còn dư bậc tự do để đo sai số). Công cụ báo "Đạt" khi sai số lớn nhất ≤ `1,0 cm` và cảnh báo nếu phía **trên ảnh không phải `+y`** (khi đó quy tắc "gắp vật trên cùng trước" có thể quét tay máy qua vật khác).

**Kết quả hiệu chuẩn hiện có** (`camera_calib.json`, đã tái tính lại — khớp file):

| # | Pixel `(u, v)` | Robot `(X, Y)` cm | Sai số |
| --- | --- | --- | --- |
| 1 | `(385, 308)` | `(23,0; 2,0)` | `0,21 cm` |
| 2 | `(263, 47)` | `(21,5; 5,0)` | `0,37 cm` |
| 3 | `(234, 423)` | `(21,5; −2,0)` | `0,20 cm` |
| 4 | `(140, 7)` | `(19,5; 5,0)` | `0,28 cm` |
| 5 | `(99, 384)` | `(19,5; −2,0)` | `0,13 cm` |

RMS `0,25 cm`, max `0,37 cm`. Hướng ảnh: đi từ ¾ dưới lên ¼ trên khung hình dịch `(−0,6; +4,1) cm` → **trên ảnh = `+y`**, đúng quy ước `PICK_ORDER = "TOP"`. Đây là sai số **trong mẫu** (điểm dùng để fit); đừng đọc nó như sai số gắp thực tế — xem ngân sách sai số ở tài liệu chi tiết.

<p align="center">
  <img src="docs/assets/camera_vat_xanh_la.jpg" alt="Khung hình camera: vật xanh lá trên băng tải" width="40%">
  <img src="docs/assets/camera_vat_trang.jpg" alt="Khung hình camera: vật trắng trên băng tải" width="40%">
</p>

### 4.3 Chu trình `pickxy` trên Arduino

Nếu robot chưa ở HOME thì về HOME trước. Sau đó, mỗi bước chờ xong chuyển động rồi nghỉ `200 ms` (`500 ms` sau khi đóng kẹp):

| Bước | Hành động | Đích |
| --- | --- | --- |
| B0 | Mở kẹp | `5,120` |
| B1 | Đầu kẹp lên trên vật | `(x, y, Z = 16,5)` bằng IK, kẹp thẳng đứng |
| B2 | Hạ xuống | `(x, y, Z = 9,5)` |
| B3 | Đóng kẹp | `5,40` |
| B4 | Nhấc thẳng lên | `(x, y, Z = 16,5)` |
| B5 | Vai về `160°`, giữ khuỷu `≤ 35°` | `1,160` (tránh tụt xuống bàn) |
| B6 | Quay đế tới hộp màu | `0,<140 / 155 / 180>` |
| B7 | Mở kẹp thả vật | `5,105` |
| — | Về HOME rồi in `DONE` | `{40, 160, 45, 30, 60}` |

Trước khi chạy, firmware giải IK ở **cả** `Z = 16,5` và `Z = 9,5` và **từ chối** nếu độ lệch đầu kẹp `> 1,0 cm` hoặc kẹp nghiêng `> 5°`. Khi đó trả `ERR,khong toi ...` và GUI huỷ chu trình.

**Mô phỏng IK** (port Python của firmware, `tools/ik_sim.py`, **chưa chạy trên phần cứng**): vùng `pickxy` chấp nhận ở `y = 0` là `x ∈ [18,3; 26,3] cm`, ở `|y| = 8` là `x ∈ [16,5; 25,1] cm`; một chu trình ở `50 %` tốc độ ước tính **≈ 20–21 s** (GUI huỷ chu trình sau `60 s`).

---

## 5. Sơ đồ chân & kênh PCA9685

| Nhóm | Chân / kênh | Chức năng | Chú ý sống còn khi đấu dây |
| --- | --- | --- | --- |
| **I²C → PCA9685** | `A4` (SDA), `A5` (SCL), địa chỉ `0x40` | 5 servo tay máy | Thiếu PCA9685 thì firmware báo `!! KHONG THAY PCA9685` và không điều khiển robot |
| **Servo đế** | Kênh `0` (ID 0) | Quay đế, xung `544–2400 µs` | `HOME = 40°`; góc thả `140–180°` |
| **Servo vai** | Kênh `1` (ID 1) | Xung `544–2400 µs` | `HOME = 160°` |
| **Servo khuỷu** | Kênh `3` (ID 3) | Xung `544–2400 µs` | `HOME = 45°`; IK giới hạn `≤ 130°` (không cho khuỷu gập xuống) |
| **Servo cổ tay** | Kênh `4` (ID 4) | Xung `600–2400 µs` | `HOME = 30°`; IK tự đặt để kẹp thẳng đứng |
| **Servo kẹp** | Kênh `5` (ID 5) | Mở `120°` / đóng `40°` / thả `105°` | `HOME = 60°` |
| **Băng tải** | `D11` (IN1), `D12` (IN2) | Thuận: `IN1 = HIGH`; ngược: `IN2 = HIGH` | Đảo chiều có dead-time `300 ms` để không đảo cực đột ngột |
| **IR cuối băng tải** | `D8`, `INPUT_PULLUP` | Active **LOW**, debounce `30 ms` | Quên rút vật ra → băng tải không chạy thuận được |
| **IR trạm 1 / 2** | `D6` / `D7` | Phát hiện vật cần gạt | Không dùng `pullup` trong code — module phải tự kéo mức |
| **Servo gạt 1 / 2** | `D9` / `D10` (`Servo.h`) | `85°` giữ `4 s` → `0°` | Chạy non-blocking, không chặn vòng lặp robot |

> ⚠️ Không dùng `D0/D1` cho thiết bị khác (đang là cổng USB-Serial).

---

## 6. Hình học robot & hiệu chuẩn IK

<p align="center">
  <img src="docs/assets/ban_ve_robot_side_view.png" alt="Bản vẽ side view của tay máy" width="38%">
  <img src="docs/assets/robot_tong_the.png" alt="Tay máy và mạch điều khiển thực tế" width="38%">
</p>

| Tham số (firmware) | Giá trị | Ý nghĩa |
| --- | --- | --- |
| `D1` | `9,7 cm` | Độ cao khớp vai so với gốc (bản vẽ: `97,45 mm`) |
| `L2` | `11,8 cm` | Link 2 (bản vẽ: `117,65 mm`) |
| `L3` | `22,7 cm` | Link 3 (hiệu chuẩn thực tế) |
| `GRIPPER_LEN_CM` | `8,8 cm` | Từ cổ tay tới đầu kẹp (bản vẽ: `88,37 mm`) |
| `OFFSET1 / 2 / 3` | `65,7° / 74,0° / −65,2°` | Servo đế = `θ1 + 65,7`; servo vai = `θ2 + 74,0`; `θ3 = −65,2 − GAIN3·servoKhuỷu` |
| `GAIN3` | `0,511` | Độ quay thực của khuỷu / độ lệnh servo (khớp khuỷu không truyền 1:1) |
| `OFFSET4` | `43,0°` | Quy đổi góc servo cổ tay → hướng kẹp |
| Giới hạn IK | đế/vai `0–180°`, khuỷu `0–130°` | `ALLOW_ELBOW_DOWN = false` |
| `COORD_MAX` | `100 cm` | Từ chối mọi toạ độ `|giá trị| > 100` |

**Hệ toạ độ robot (cm):** gốc ở trục đế; trục `x` là hướng tay vươn ra khi servo đế `= 65,7°` (`OFFSET1`); `y` dương theo chiều servo đế tăng — phía hộp thả (`140–180°`). Băng tải **song song trục `y`**, đường giữa ở `x = 21 cm`, rộng `6 cm`.

IK giải "kẹp thẳng đứng": tính điểm cổ tay tại `z + GRIPPER_LEN_CM`, rồi đặt servo cổ tay để hướng kẹp luôn hướng xuống. Nếu servo cổ tay chạm giới hạn `0–180°`, `ik` cảnh báo "kẹp KHÔNG còn thẳng đứng" còn `pickxy` từ chối (nghiêng `> 5°`).

---

## 7. Lệnh Serial (GUI ↔ Arduino)

| Lệnh | Tác dụng | Phản hồi chính |
| --- | --- | --- |
| `ik x y z` hoặc `x y z` | Đầu kẹp tới `(x, y, z)` cm; luôn về HOME → chờ `1 s` → tới điểm | `Da toi diem.` / `Khong toi` |
| `ID,góc` / `ID,góc,%` | Servo kênh `ID` tới `góc` (0–180); `%` đặt tốc độ 1–100 | `Dong co ID da toi ... do` |
| `home` · `stop` · `allstop` · `pos` · `help` | Về HOME · dừng robot · dừng robot **và** băng tải · xem vị trí · trợ giúp | — |
| `b_tien` · `b_lui` · `b_dung` | Băng tải thuận / ngược / dừng | `>> Bang tai CHAY THUAN` ... |
| `pick <góc_đế>` | Chuỗi gắp-thả **góc cố định** theo màu | `DONE` hoặc `ERR,...` |
| `pickxy x y [góc_đế]` | Gắp **theo toạ độ camera** (mặc định góc đế `150°` nếu bỏ trống) | `PickXY: ...` → `DONE` hoặc `ERR,...` |

GUI coi `0` hoặc dòng bắt đầu bằng `DONE` là hoàn thành, `ERR...` là lỗi. Khi robot đang chạy `pick`/`pickxy`, mọi lệnh chuyển động khác bị từ chối (`ERR,dang chay ...`) trừ `stop`, `allstop`, `home` (các lệnh này **huỷ** chu trình).

---

## 8. Cài đặt & chạy

**Arduino:** Arduino IDE, board **Arduino Uno**, thư viện `Adafruit PWM Servo Driver Library` (kèm `Wire`, `Servo`). Nạp `firmware/robot_ik_v2_bangtai/robot_ik_v2_bangtai.ino`, **đóng Serial Monitor** sau khi nạp.

**Python 3.x (Windows):**

```bash
pip install -r requirements.txt
```

Đặt `yeulanba.pt` (trọng số YOLO, **không đưa lên repo**) và sửa 2 đường dẫn tuyệt đối đầu `nhandienvatos_gui_green.py` (`SAVE_DIR`, `MODEL_PATH`).

**GUI:** mở `gui/GUI_DAT_KTLT` bằng Visual Studio, cài NuGet `Newtonsoft.Json`, thêm Reference `System.Management`, sửa `PYTHON_SCRIPT` ở đầu `Form1.cs` trỏ tới script Python, build **x64**.

**Trình tự chạy mỗi lần:**

1. Cắm USB Arduino → mở GUI → chọn cổng COM → **Kết nối** (chờ ~2 s vì Uno tự reset khi mở cổng).
2. Bấm **BẬT WEBCAMERA** (nạp YOLO có thể mất vài giây; đèn *WebCamera* chuyển xanh khi server sẵn sàng).
3. Lần đầu hoặc sau khi **dịch camera**: hiệu chuẩn theo mục 4.2.
4. Chọn chế độ: tick **TỰ ĐỘNG**, hoặc **dừng băng tải** rồi bấm **GẮP ĐỘNG HỌC**.

---

## 9. Cấu trúc repo

```text
.
├── README.md
├── CONTEXT.md                      # từ vựng thống nhất
├── requirements.txt
├── docs/
│   ├── GAP_THEO_TOA_DO_CAMERA.md   # gắp theo toạ độ camera (chi tiết)
│   ├── DOI_CHIEU_MA_NGUON.md       # số liệu ↔ file:dòng
│   └── assets/                     # ảnh thực tế, bản vẽ, ảnh camera
├── tools/ik_sim.py                 # port Python của IK firmware (kiểm chứng số liệu)
├── firmware/robot_ik_v2_bangtai/robot_ik_v2_bangtai.ino     # (đăng sau)
├── vision/                         # (đăng sau)
│   ├── nhandienvatos_gui_green.py
│   ├── gui_bridge.py
│   ├── camera_calib.py
│   └── camera_calib.json
└── gui/GUI_DAT_KTLT/               # (đăng sau) Form1.cs, ArduinoLink.cs, VisionProcessor.cs, ...
```

---

## 10. Hạn chế đã biết & điểm cần xử lý trước khi tin số liệu

| # | Vấn đề | Hệ quả | Hướng xử lý |
| --- | --- | --- | --- |
| 1 | **Không có nút dừng khẩn trên GUI** (`btnEStop` đã bị comment trong Designer) và Serial bị GUI giữ nên không gõ được `allstop` | Trong lúc robot chạy `pickxy`/`pick`, GUI từ chối cả lệnh trục lẫn Về HOME; chỉ dừng được bằng cách ngắt nguồn servo / Arduino | Cắt nguồn servo bằng nút nhấn vật lý; khôi phục nút "TẠM DỪNG" gọi `allstop` |
| 2 | Hiệu chuẩn ở `Z = 10,5` (`camera_calib.py`) nhưng `pickxy` gắp ở `Z = 9,5` | Sai số thị sai ~1 cm theo phương đứng chưa được bù | Thống nhất một độ cao, hoặc đo lại ở độ cao tâm vật |
| 3 | Dải lọc băng tải `x ∈ [16; 26]` rộng hơn vùng robot với tới (`y ≈ 0`: `x ≥ 18,3`) | Vật ở `x = 16–18` được chọn nhưng bị firmware từ chối (`ERR,khong toi`) | Thu hẹp `BELT_MARGIN_CM` hoặc chấp nhận (lỗi an toàn: robot không chạy) |
| 4 | 5 điểm chuẩn chỉ phủ `x ∈ [19,5; 23]`, `y ∈ [−2; 5]` cm; khung hình ánh xạ tới `y ≈ −6…+7` | Ngoại suy gần mép trên/dưới khung hình | Thêm điểm chuẩn ở `y ≈ ±8` |
| 5 | GUI lấy toạ độ khi băng tải **còn chạy**; Arduino dừng băng tải sau đó | Vật có thể trôi giữa lúc đo và lúc gắp (ngưỡng tuổi dữ liệu `1000 ms` khá rộng) | Luôn **dừng băng tải** rồi mới bấm GẮP ĐỘNG HỌC |
| 6 | Gắp động học **chưa nối** vào chế độ TỰ ĐỘNG | Tự động vẫn gắp ở điểm cố định | Gọi `/pick_target` từ `StartPick` khi IR cuối dừng vật |
| 7 | Các trục chạy độc lập (không nội suy đường thẳng trong không gian Cartesian) | Quỹ đạo B1 từ HOME có thể quét qua vùng băng tải | Giữ vùng quanh băng tải trống khi thử |
| 8 | Miếng nhựa xanh lá nhạt ở mép băng tải trong ảnh có màu gần lớp `GREEN` | Có thể là nguồn nhận nhầm — **chưa kiểm tra** | Xem log YOLO khi không có vật; thêm lớp "nền" hoặc lọc theo vùng |
| 9 | Sản lượng tăng khi vision báo vật ổn định, **không** phải khi robot gắp xong; nút GẮP ĐỘNG HỌC không tăng bộ đếm | Số liệu thống kê có thể lệch số vật thực gắp | Chuyển điểm tăng đếm sang `OnPickDone` |
| 10 | Đường dẫn tuyệt đối (`C:\Users\Admin\...`), `Form1.cs` gọi `LogoData.Load()`, trọng số `.pt` | Không build/chạy được trên máy khác | Dùng đường dẫn tương đối / file cấu hình; thêm `LogoData.cs` |

---

## 11. Nhóm thực hiện

**Nhóm 6** — Đại học Bách khoa Hà Nội, Trường Cơ khí (học phần Kỹ thuật lập trình — Cơ điện tử):
**Đào Công Đạt**, **Nguyễn Văn Kiên**.
