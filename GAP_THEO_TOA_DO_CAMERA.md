# Gắp theo toạ độ từ camera

> Phần bổ sung cho báo cáo dự án. Số liệu lấy từ mã nguồn (`file:dòng` ở [`DOI_CHIEU_MA_NGUON.md`](DOI_CHIEU_MA_NGUON.md)), từ `camera_calib.json` đã **tính lại** bằng chính `camera_calib.py`, hoặc từ **mô phỏng Python** của IK firmware (`tools/ik_sim.py`). Mỗi con số đều ghi rõ thuộc loại nào. Những gì **chưa đo trên robot thật** được đánh dấu *chưa đo* và có quy trình đo ở mục 10.

---

## 1. Bài toán và vì sao cần chuỗi gắp thứ hai

Chế độ TỰ ĐỘNG ban đầu chỉ dùng camera để **đọc màu**; việc gắp dựa trên một chuỗi góc khớp dạy tay (lệnh `pick`), nên vật phải nằm đúng một điểm cố định (nơi IR cuối băng tải dừng vật). Gắp theo toạ độ camera bỏ ràng buộc đó: camera cho biết vật **ở đâu** `(x, y)` trong hệ toạ độ robot, firmware dùng IK để đưa đầu kẹp tới đúng vị trí đó (lệnh `pickxy`).

| | `pick` (góc cố định) | `pickxy` (toạ độ camera) |
| --- | --- | --- |
| Thông tin lấy từ camera | Màu | Màu + `(x, y)` cm |
| Điều kiện vật | Đúng 1 điểm | Bất kỳ điểm nào robot với tới trong dải băng tải |
| Điểm yếu | Lệch vật vài cm là hỏng | Phụ thuộc chất lượng hiệu chuẩn `H` và IK |

**Giả định của thiết kế** (nếu một giả định sai, phần liên quan trong tài liệu này không còn đúng):

1. Mọi điểm gắp nằm trên **một mặt phẳng** (mặt băng tải) → đủ dùng homography, không cần mô hình camera 3D.
2. Camera và robot **không dịch chuyển** sau khi hiệu chuẩn.
3. Khi robot hạ xuống gắp, **vật đứng yên** (băng tải đã dừng).
4. Robot **không có trục xoay cổ tay** (chỉ 5 servo: đế, vai, khuỷu, cổ tay gập, kẹp) → không bù được góc xoay của vật quanh trục đứng.

---

## 2. Pipeline

Theo thứ tự thu thập → tiền xử lý → model → hậu xử lý → quyết định, kèm chỗ lỗi hay nằm.

### 2.1 Thu thập

Webcam USB `640×480` mở bằng `cv2.VideoCapture(CAM_INDEX, cv2.CAP_DSHOW)`; vòng lặp Tkinter gọi lại sau `10 ms`, nên tốc độ thực tế bị **quyết định bởi thời gian suy luận YOLO** (xử lý cùng luồng với giao diện Tkinter). Camera nhìn **nghiêng** xuống băng tải: trong ảnh mẫu băng tải chạy chéo khung hình, và ánh xạ góc khung hình sang toạ độ robot cho `(0,0) → (18,2; 4,3)`, `(640,0) → (24,7; 7,4)`, `(0,480) → (17,8; −5,9)`, `(640,480) → (27,1; 0,5)` cm.

Rủi ro ở khâu này: ảnh mẫu (`docs/assets/camera_vat_*.jpg`) cho thấy **mờ** (rung hoặc lấy nét) và vật trắng bị **cháy sáng** ở tâm; mỗi lần va chạm làm xê dịch camera đều **vô hiệu hoá `H`**. Giữ camera cố định bằng gá cứng, khoá lấy nét/phơi sáng tự động nếu driver cho phép (chưa kiểm tra).

### 2.2 Tiền xử lý

Không có bước riêng: ảnh BGR đưa thẳng vào `model(frame, conf=0.4)`, YOLO tự resize/letterbox. Ngưỡng `conf = 0,4` là **ngưỡng cố định**, chưa được chọn từ đường cong precision/recall.

### 2.3 Model

YOLO (`ultralytics`, trọng số `yeulanba.pt`). Tên lớp của model được ánh xạ sang nhãn dự án bằng **so khớp chuỗi con** không phân biệt hoa thường: `yellow|vang|vàng → YELLOW`, `white|trang|trắng → WHITE`, `green|xanh → GREEN`; lớp khác bị bỏ qua. Lúc khởi động script in danh sách lớp và cảnh báo nếu không lớp nào khớp.

*Phương án đối chứng đơn giản hơn:* HSV threshold + contour + morphology cho 3 màu bão hoà trên nền xanh đậm. Ưu: không cần dữ liệu, nhanh, tâm vật từ moment của contour. Nhược: nhạy ánh sáng; vật trắng cháy sáng và vật xanh lá ngả ngọc lam (ảnh `camera_vat_xanh_la.jpg`) khó đặt ngưỡng ổn định; dễ bị các miếng nhựa xanh lá nhạt ở mép băng tải làm nhiễu. YOLO là lựa chọn hợp lý cho dự án này; nên giữ HSV như baseline để so sánh khi báo cáo.

### 2.4 Hậu xử lý

Với mỗi bounding box lớp hợp lệ, lấy **tâm bbox** `(cx, cy)` pixel rồi đổi sang `(x, y)` cm bằng `H` (mục 3). Sau đó:

1. Giữ vật có `x ∈ [BELT_X_MIN, BELT_X_MAX] = [16; 26] cm` (băng tải song song trục `y`, đường giữa `x = 21`, rộng `6 cm`, nới `2 cm` mỗi bên).
2. Trong các vật còn lại chọn vật ở **trên cùng khung hình** (`cy` nhỏ nhất; `PICK_ORDER = "TOP"`).

Vì sao "trên cùng": hộp thả nằm phía `+y` (góc đế `140–180°` lớn hơn `65,7°` của trục `x`), nên gắp vật phía `+y` trước thì khi mang đi thả, cánh tay quay ra xa các vật còn lại và không quét qua chúng. Quy tắc này chỉ đúng nếu **trên ảnh = `+y`**; `camera_calib.py` kiểm tra điều đó sau mỗi lần hiệu chuẩn (kết quả hiện tại: đúng, mục 3.5). Nếu camera được xoay, đổi `PICK_ORDER = "PLUS_Y"` (chọn `y` robot lớn nhất, không phụ thuộc hướng camera).

### 2.5 Quyết định và truyền lệnh

Python **không** gửi Serial. GUI C# gọi `GET /pick_target`, kiểm tra, rồi gửi `pickxy x y góc_thả` xuống Arduino (mục 5–6). Chọn kênh HTTP + Serial thay vì cho Python mở thẳng cổng COM là để **một chương trình duy nhất giữ cổng Serial** (tránh tranh chấp cổng), đổi lại có thêm một bước trễ HTTP (không đo, mục 8).

---

## 3. Hiệu chuẩn pixel → toạ độ robot (cm)

### 3.1 Mô hình

Quan hệ giữa pixel `(u, v)` và toạ độ robot `(X, Y)` trên mặt phẳng làm việc:

```text
s · [X, Y, 1]ᵀ = H · [u, v, 1]ᵀ        H là ma trận 3×3, chuẩn hoá h33 = 1  →  8 ẩn số
```

`camera_calib.fit` dùng `cv2.findHomography` (không RANSAC) khi có **≥ 5 điểm**, và **affine** bình phương tối thiểu (6 ẩn số) khi có 3–4 điểm. Lý do ngưỡng 5: homography có 8 ẩn số nên cần ≥ 4 điểm; với đúng 4 điểm nghiệm khớp tuyệt đối và sai số bằng 0 trên mẫu, **không cho biết gì** về chất lượng; từ 5 điểm trở lên mới có bậc tự do dư để đo sai số. Bộ lọc đầu vào: tối thiểu 3 điểm, các điểm phải trải ra `≥ 15 px` theo cả hai hướng (loại trường hợp thẳng hàng).

*Đánh đổi so với hiệu chuẩn camera đầy đủ (bàn cờ + `solvePnP`):*

| | Homography từ điểm chuẩn robot (đang dùng) | `calibrateCamera` + `solvePnP` |
| --- | --- | --- |
| Dụng cụ | Chỉ robot + chuột | Bàn cờ in, ảnh nhiều tư thế |
| Bù offset IK / cơ khí | **Có** (điểm chuẩn nằm sẵn trong hệ lệnh `ik`) | Không; cần thêm bước hand-eye |
| Sửa méo ống kính | **Không** | Có (`undistort`) |
| Phạm vi đúng | Một mặt phẳng Z duy nhất | Mọi độ cao đã biết |
| Khi camera/robot dịch | Làm lại toàn bộ (≈ 3 phút) | Chỉ làm lại ngoại tham số |

Khuyến nghị: giữ cách hiện tại; chỉ lên `undistort` nếu sai số vùng mép khung hình lớn hơn mong muốn (mục 8).

### 3.2 Quy trình thao tác

1. Kết nối Arduino, **BẬT WEBCAMERA**. Cửa sổ Python (Tkinter, `760×690`) hiện ảnh camera.
2. GUI: nhập `X Y Z` → **Đi tới** (gửi `ik X Y Z`). Robot về HOME, chờ `1 s`, rồi tới điểm; đầu kẹp dừng ở độ cao `Z`.
3. Python: gõ **cùng `X, Y`** vào hai ô *Robot đang ở X = … Y = …* rồi **click chuột vào đầu kẹp** trên ảnh (hoặc đặt vật ngay dưới đầu kẹp và bấm **Lấy tâm vật**). Một dấu `+` đỏ đánh số hiện lên.
4. Lặp 5–6 điểm **rải đều** vùng gắp, nằm trong tầm với (gợi ý trong code: `(18,−10) (18,10) (21,−8) (21,8) (21,0) (23,0)`; mô phỏng IK xác nhận các điểm này đều với tới được).
5. **TÍNH & LƯU**: ghi `camera_calib.json`, nạp ngay vào `gui_bridge`, thông báo RMS, sai số lớn nhất và điểm xấu nhất. Màu **xanh** khi `max ≤ 1,0 cm` và hướng ảnh đúng; **cam** nếu một trong hai không đạt. Có nút *Xoá điểm cuối* / *Xoá hết* để làm lại.

Nếu Z hướng dẫn trong code là `10,5` còn Z gắp là `9,5`, xem mục 8.

### 3.3 Kết quả hiện có

`camera_calib.json`, lưu `2026-12-18 09:58:38`, 5 điểm → homography. Đã **tái tính** lại từ 5 cặp điểm bằng `camera_calib.fit`: RMS `0,251 cm`, max `0,367 cm` — khớp file.

```text
H = [[ 0.015736, -0.013573, 18.20264],
     [ 0.006618, -0.017025,  4.29755],
     [ 0.000227, -0.000714,  1.00000]]
```

| # | Pixel `(u, v)` | Robot `(X, Y)` cm | Sai số |
| --- | --- | --- | --- |
| 1 | `(385, 308)` | `(23,0; 2,0)` | `0,21 cm` |
| 2 | `(263, 47)` | `(21,5; 5,0)` | `0,37 cm` |
| 3 | `(234, 423)` | `(21,5; −2,0)` | `0,20 cm` |
| 4 | `(140, 7)` | `(19,5; 5,0)` | `0,28 cm` |
| 5 | `(99, 384)` | `(19,5; −2,0)` | `0,13 cm` |

Tỉ lệ cục bộ tại tâm khung hình: `≈ 74 px/cm` theo `u`, `≈ 58 px/cm` theo `v` (khác nhau do góc nhìn nghiêng). Sai số `0,25 cm` ứng với `≈ 15–18 px`, tức **lớn hơn nhiều** độ phân giải pixel: nguồn sai số chủ yếu là **độ chính xác đặt đầu kẹp và cú click chuột**, không phải lượng tử hoá ảnh.

### 3.4 Chỉ số này nói gì và không nói gì

- RMS/max ở trên là sai số **trong mẫu** (đo trên chính các điểm dùng để fit) nên lạc quan. Với 5 điểm và 8 ẩn số, mô hình chỉ còn 2 bậc tự do dư.
- Phép thử phụ (chạy trong sandbox, *chỉ mang tính tham khảo*): bỏ lần lượt từng điểm, fit **affine** bằng 4 điểm còn lại, đo sai số tại điểm bị bỏ → `1,25 / 0,63 / 0,66 / 0,56 / 0,60 cm`, trung bình `0,74 cm`. Đây là mô hình khác (affine) và số điểm ít hơn, nên **không** so trực tiếp được với `0,25 cm`; nó chỉ cho thấy sai số ngoài mẫu có thể cao gấp vài lần.
- Cách đúng để biết độ chính xác thực: **đặt vật tại các vị trí kiểm tra không dùng khi hiệu chuẩn**, đọc toạ độ overlay, và đo vị trí thật (mục 10).

### 3.5 Vùng được hiệu chuẩn và hướng ảnh

| | Khoảng |
| --- | --- |
| Điểm chuẩn phủ | `x ∈ [19,5; 23,0]`, `y ∈ [−2,0; 5,0]` cm |
| Dải lọc của Python | `x ∈ [16; 26]` |
| Khung hình ánh xạ tới | `x ≈ 17,8…27,1`, `y ≈ −5,9…+7,4` |

Điểm chuẩn chỉ phủ một phần nhỏ vùng cần gắp: vật ở `|y| > 5` hoặc `x < 19,5` / `x > 23` được định vị bằng **ngoại suy** của homography, sai số tăng dần theo khoảng cách tới điểm chuẩn gần nhất. Khuyến nghị thêm điểm chuẩn ở `y ≈ ±8` và `x ≈ 18 / 25`.

Kiểm tra hướng ảnh (`top_faces_plus_y`): đi từ ¾ dưới lên ¼ trên khung hình dịch `(Δx, Δy) = (−0,6; +4,1) cm` → **trên ảnh = `+y`**, đúng `PICK_ORDER = "TOP"`.

---

## 4. Chọn vật được gắp

`choose_pick_target(objs)` (Python) trả `(info, top)`:

| Điều kiện (theo thứ tự kiểm) | `found` | `reason` |
| --- | --- | --- |
| Không thấy vật nào (đã lọc 3 màu) | `false` | `NO_OBJECT` |
| Có vật nhưng chưa hiệu chuẩn | `false` | `UNCALIBRATED` |
| Có vật, đã hiệu chuẩn, không vật nào trong dải `x ∈ [16; 26]` | `false` | `OUT_OF_BELT` |
| Còn ít nhất một vật trong dải | `true` | `OK` — vật trên cùng ảnh |

Lưu ý thứ tự: nếu **không có vật**, kết quả luôn là `NO_OBJECT`, kể cả khi chưa hiệu chuẩn.

Overlay trên ảnh (cũng hiện lên ô WebCamera của GUI): chấm vàng + toạ độ `x,y` cm cạnh mỗi vật, **vòng tím + chữ `GAP`** quanh vật được chọn, dấu `+` đỏ đánh số cho các điểm chuẩn đang thu thập, dòng đỏ `CHUA HIEU CHUAN CAMERA` khi thiếu `H`.

> `/detect` (nhãn "Vật thể" và chế độ TỰ ĐỘNG) trả **vật có `conf` cao nhất**, **không** lọc dải băng tải; `/pick_target` trả **vật trên cùng trong dải**. Hai vật này có thể khác nhau. Màu dùng để chọn hộp thả của GẮP ĐỘNG HỌC là màu của vật ở `/pick_target`.

---

## 5. Hợp đồng HTTP `GET /pick_target`

```json
{ "found": true, "reason": "OK", "shape": "YELLOW",
  "x": 21.5, "y": 5.0, "n": 2, "fid": 1873, "age_ms": 42.1 }
```

| Trường | Ý nghĩa |
| --- | --- |
| `found`, `reason` | Xem bảng mục 4 |
| `shape` | `YELLOW` / `WHITE` / `GREEN`, hoặc `---` khi không có vật |
| `x`, `y` | Toạ độ robot (cm), làm tròn `0,1` |
| `n` | Số vật nằm trong dải băng tải (khi `found = false`: số vật thấy được) |
| `fid` | Số khung hình, tăng mỗi lần Python `publish` |
| `age_ms` | Tuổi dữ liệu; GUI từ chối nếu `> 1000` |

Server Flask chạy ở thread nền (`127.0.0.1:5000`), đọc/ghi trạng thái dưới một `threading.Lock`; log request của `werkzeug` bị tắt vì `/detect` được poll `20 lần/giây`.

---

## 6. GUI C#: nút GẮP ĐỘNG HỌC

`Form1.btnKinPick_Click` kiểm tra tuần tự, mỗi bước thất bại sẽ dừng và báo lên thanh trạng thái:

| # | Kiểm tra | Thông báo khi thất bại |
| --- | --- | --- |
| 1 | Robot đang rảnh (`Idle`) | `Robot đang bận chu trình gắp.` |
| 2 | Cổng Arduino đang mở | `Chưa kết nối robot — không gắp được.` |
| 3 | Luồng WebCamera đang chạy | `WebCamera chưa chạy — bấm BẬT WEBCAMERA trước.` |
| 4 | Gọi `/pick_target` thành công | `Không hỏi được vật cần gắp từ Python: …` |
| 5 | `age_ms ≤ 1000` | `Dữ liệu camera đã cũ — script nhận diện có thể đang treo.` |
| 6 | `found = true` | `Không thấy vật nào…` / `Camera CHƯA hiệu chuẩn…` / `Có vật nhưng không vật nào nằm trong dải băng tải (đã loại).` |
| 7 | `x`, `y` chưa phải `9999` | `Camera CHƯA hiệu chuẩn — từ chối gắp.` |
| 8 | Còn có góc thả cho màu đó | `Không có góc thả cho màu '…' — bỏ qua.` |

Qua cả 8 bước, GUI gửi `pickxy x y góc_thả` (định dạng `F1`, dấu chấm thập phân bất kể ngôn ngữ Windows), chuyển sang `Busy`, `Pause` vision và đặt bộ hẹn giờ `60 s`. Khi nhận `DONE` hoặc `0`: `Resume` vision, đưa các thanh trượt về HOME và báo `Hoàn thành: <tên màu>. Tổng = <n>`. Nhận `ERR…` hoặc quá hạn: huỷ chu trình.

Góc thả theo màu: **WHITE `140°` · YELLOW `155°` · GREEN `180°`**.

---

## 7. Firmware: lệnh `pickxy x y [góc_đế]`

### 7.1 Kiểm tra đầu vào (trước khi robot cử động)

| Lỗi | Phản hồi |
| --- | --- |
| Không có PCA9685 | `ERR,khong thay PCA9685` |
| Đang chạy `pick`/`pickxy`/chuỗi IK hoặc còn trục di chuyển | `ERR,robot dang ban` |
| Sai cú pháp (không phải 2–3 số) | `ERR,sai cu phap. Dung: pickxy x y [goc_de_tha], vd: pickxy 21 -2 155` |
| `NaN`, `∞` hoặc `|x|`, `|y| > 100` | `ERR,toa do khong hop le (NaN/vo cuc/|gia tri| > 100 cm)` |
| Góc đế thả ngoài `0–180` | `ERR,goc de tha ngoai gioi han` |
| IK tại `Z = 16,5` hoặc `Z = 9,5` không đạt | `ERR,khong toi (x,y,<Z>) ngoai tam voi` hoặc `… lech <d> cm, nghieng <t> do (vuot nguong)` |

Bỏ trống `góc_đế` thì dùng mặc định `150°`. Ngưỡng chấp nhận IK: độ lệch đầu kẹp `≤ 1,0 cm` **và** độ nghiêng `≤ 5°`.

### 7.2 IK (tóm tắt)

Gọi `r = √(x²+y²)`, `s = z − D1` với `D1 = 9,7`; hai link `L2 = 11,8`, `L3 = 22,7`; đầu kẹp dài `8,8 cm`. IK giải **điểm cổ tay** ở độ cao `z + 8,8` để đầu kẹp hướng thẳng xuống:

```text
D   = (R² + S² − L2² − L3²) / (2·L2·L3)        (R, S: toạ độ trong mặt phẳng đứng của tay; cần |D| ≤ 1)
θ3  = atan2(±√(1−D²), D)                        thử cả hai nghiệm khuỷu, nhận nghiệm đầu tiên trong giới hạn servo
θ2  = atan2(S, R) − atan2(L3·sin θ3, L2 + L3·cos θ3)
servo đế = atan2(y, x) + OFFSET1(65,7°)         (thử cả hướng ngược +180° nếu ALLOW_REACH_BACKWARD)
servo vai = θ2 + OFFSET2(74,0°)
servo khuỷu = (OFFSET3(−65,2°) − θ3) / GAIN3(0,511)
servo cổ tay = OFFSET4(43°) + [(vai − 74) + (−65,2 − 0,511·khuỷu)] + 90°   → hướng kẹp = −90° (thẳng xuống)
```

Nếu không có nghiệm trong giới hạn servo (đế/vai `0–180°`, khuỷu `0–130°`), hàm tìm điểm gần nhất bằng cách thử các biên và trả độ lệch; `pickxy` sẽ từ chối nếu độ lệch `> 1,0 cm`.

**Kết quả mô phỏng** (`tools/ik_sim.py`, port Python của firmware, **chưa đối chiếu với robot thật**), góc servo `[đế, vai, khuỷu, cổ tay]`:

| `(x, y)` cm | `Z = 16,5` | `Z = 9,5` | Lệch / nghiêng |
| --- | --- | --- | --- |
| `(21; 0)` | `65,7 / 170,6 / 42,3 / 142,8` | `65,7 / 171,2 / 78,1 / 125,1` | `0,00 cm / 0°` |
| `(21,5; 5)` | `78,8 / 165,5 / 32,6 / 142,6` | `78,8 / 165,9 / 68,2 / 124,9` | `0,00 cm / 0°` |
| `(21,5; −2)` | `60,4 / 167,8 / 37,0 / 142,7` | `60,4 / 168,3 / 72,6 / 125,0` | `0,00 cm / 0°` |
| `(19,5; −2)` | `59,8 / 177,3 / 54,2 / 143,5` | `59,8 / 178,3 / 90,6 / 125,8` | `0,00 cm / 0°` |
| `(26; 0)` | `65,7 / 149,0 / 0 / 142,8` | `65,7 / 147,0 / 28,5 / 126,2` | `0,67 cm` (Z=16,5, khuỷu chạm `0°`) |
| `(16; 0)` | `65,7 / 180 / 55,4 / 145,5` | `65,7 / 180 / 95,7 / 124,9` | `2,98 / 3,25 cm` → **từ chối** (vai chạm `180°`) |
| `(60; 0)` | ngoài tầm với | ngoài tầm với | từ chối |

Cả 5 điểm đã hiệu chuẩn đều qua ngưỡng `lệch ≤ 1 cm, nghiêng ≤ 5°`. **Vùng `pickxy` chấp nhận** (đủ cả hai độ cao): ở `y = 0` là `x ∈ [18,3; 26,3]`; ở `|y| = 5` là `[17,6; 25,9]`; ở `|y| = 8` là `[16,5; 25,1]`; ở `|y| = 10` là `[15,3; 24,4]`. Gần mép gần robot (`x ≲ 19`) servo vai đã sát `180°`, nên **dải lọc `x ≥ 16` của Python rộng hơn vùng robot với tới** (mục 8).

### 7.3 Chuỗi B0–B7

Nếu robot chưa ở HOME: về HOME trước. Mỗi bước chờ mọi trục dừng, nghỉ `200 ms` (`500 ms` sau B3), rồi sang bước kế. Lúc bắt đầu Arduino **dừng băng tải** (`stopMotorNow`) và huỷ cơ chế tự chạy lại.

| Bước | Mục tiêu | Ghi chú |
| --- | --- | --- |
| B0 | Mở kẹp `5,120` | Mở trước khi tới gần vật |
| B1 | `(x, y, 16,5)` bằng IK | Đưa đầu kẹp lên **phía trên** vật |
| B2 | `(x, y, 9,5)` bằng IK | Hạ thẳng xuống |
| B3 | Đóng kẹp `5,40` | Nghỉ `500 ms` cho kẹp chặt |
| B4 | `(x, y, 16,5)` | Nhấc thẳng vật ra khỏi băng tải |
| B5 | Vai `1,160`; khuỷu `≤ 35°` | Nếu khuỷu đang `> 35°` thì đặt về `35°` để không tụt xuống bàn khi vai về `160°` |
| B6 | Đế `0,<140/155/180>` | Quay tới hộp theo màu |
| B7 | Mở kẹp `5,105` | Thả vật |
| — | Về HOME, in `DONE` | HOME `{40, 160, 45, 30, 60}` |

**Thời gian** (mô phỏng, tốc độ `50 % ≈ 33,3 °/s`, mỗi trục chạy độc lập với tốc độ riêng, chưa bấm giờ trên robot):

| Vật → hộp | Tổng |
| --- | --- |
| `(21,5; 5)` → GREEN (đế `180°`) | `≈ 21,2 s` |
| `(21; 0)` → YELLOW (đế `155°`) | `≈ 20,2 s` |
| `(21,5; −2)` → WHITE (đế `140°`) | `≈ 19,8 s` |

Thời gian này còn xa mức huỷ `60 s` của GUI. Tốc độ từng trục **được giữ lại** từ lần đặt gần nhất bằng `ID,góc,%`, nên thanh trượt tốc độ trên GUI ảnh hưởng thời gian chu trình.

### 7.4 Huỷ và từ chối khi đang chạy

Trong lúc `pickxy` chạy: `stop`, `allstop`, `home` **huỷ** chu trình (in `ERR,pickxy bi huy`); các lệnh chuyển động khác (`ik`, `ID,góc`, `pick`, `pickxy`, `b_tien`, `b_lui`) bị từ chối với `ERR,dang chay pickxy - cho DONE hoac go 'stop'`.

---

## 8. Ngân sách sai số

Sai số vị trí đầu kẹp so với tâm vật là tổng hợp các nguồn sau. Cột "Trạng thái" nói rõ con số đến từ đâu.

| Nguồn | Độ lớn | Trạng thái | Giảm bằng cách |
| --- | --- | --- | --- |
| Hiệu chuẩn `H`, trong mẫu | RMS `0,25`, max `0,37 cm` | **Đo** (tái tính từ file) | Thêm điểm, đặt đầu kẹp cẩn thận |
| Hiệu chuẩn `H`, ngoài mẫu | `≈ 0,6–1,3 cm` (phép thử bỏ-một-điểm, affine 4 điểm) | **Đo tham khảo** | Thêm điểm chuẩn ở vùng mép; kiểm bằng điểm thử độc lập |
| IK so với điểm yêu cầu | `≤ 1,0 cm` (ngưỡng), `0,00` tại các điểm đã hiệu chuẩn | **Mô phỏng** | Hiệu chuẩn lại `OFFSET*`, `GAIN3` nếu đo thực lệch |
| Chênh độ cao hiệu chuẩn (`Z = 10,5`) và gắp (`Z = 9,5`) | ≈ 1 cm theo phương đứng; ảnh hưởng ngang phụ thuộc góc nhìn | *Chưa đo* | Hiệu chuẩn ở đúng độ cao dùng để gắp, hoặc đo bù |
| Tâm bbox ≠ tâm vật (mờ, bị che, vật cắt mép khung) | — | *Chưa đo* | So tâm bbox với tâm vật thật trên vài chục ảnh |
| Méo ống kính webcam | — | *Chưa đo* | `undistort` trước khi suy luận |
| Độ trễ + băng tải còn chạy lúc đo | Quãng đường vật trôi = vận tốc băng tải × (độ trễ HTTP + thời gian tới lúc dừng) | *Chưa đo* | **Dừng băng tải trước**, hạ ngưỡng `PICK_TARGET_MAX_AGE_MS` |
| Độ lặp lại và backlash của servo | — | *Chưa đo* | Lặp lại cùng điểm 10 lần, đo độ phân tán |
| Góc xoay của vật | Không bù được (không có trục xoay cổ tay) | Hạn chế cơ khí | Căn vật theo cạnh băng tải; mở kẹp rộng hơn |

---

## 9. Test case

Các kết quả mong đợi suy ra từ mã nguồn; số góc servo lấy từ mô phỏng nên có thể lệch `~0,1°` do khác kiểu số thực. **Chưa test nào ở đây được chạy trên phần cứng ở thời điểm viết tài liệu.**

### 9.1 Phía camera / GUI

| ID | Thao tác | Kết quả mong đợi |
| --- | --- | --- |
| C1 | `curl http://127.0.0.1:5000/health` | `{"ok": true}` |
| C2 | Bỏ hết vật khỏi khung, `curl .../pick_target` | `found:false`, `reason:"NO_OBJECT"`, `n:0`; GUI: *Không thấy vật nào trong khung hình.* |
| C3 | Đổi tên `camera_calib.json`, chạy lại Python, đặt 1 vật vào khung | Chữ đỏ `CHUA HIEU CHUAN CAMERA`; `reason:"UNCALIBRATED"`; `/detect` trả `x = y = 9999`; GUI từ chối gắp |
| C4 | Đặt vật cách băng tải `> 2 cm` (ngoài `x ∈ [16; 26]`) | `reason:"OUT_OF_BELT"`; GUI: *…không vật nào nằm trong dải băng tải (đã loại).* |
| C5 | Hai vật trong dải, vật A cao hơn vật B trên ảnh | Vòng tím `GAP` quanh A; `n:2`; trạng thái GUI có *vật ưu tiên (+y) trong 2 vật* |
| C6 | Đặt tâm vật đúng các điểm chuẩn | Toạ độ overlay lệch điểm chuẩn thật `≲ 0,4 cm` (đây là sai số **trong mẫu**, không phải sai số gắp) |
| C7 | Tắt script Python khi GUI đang stream | GUI log `Script đã dừng`, đèn WebCamera đỏ; bấm GẮP ĐỘNG HỌC → *WebCamera chưa chạy…* |
| C8 | Chèn tạm `time.sleep(2)` vào `update_frame` rồi bấm nút | *Dữ liệu camera đã cũ…* (khó tái tạo khác; nếu Python bị treo hẳn thì lỗi là *Không hỏi được vật cần gắp…*) |

### 9.2 Phía firmware (gõ qua Serial Monitor, **đóng GUI trước**)

| ID | Lệnh | Kết quả mong đợi |
| --- | --- | --- |
| F1 | `pickxy 21.5 5 180` (robot ở HOME, không vật) | `PickXY: (21.5, 5.0) cm \| Z 16.5 -> 9.5 \| goc de tha 180`, dòng `Servo tai Z lift: 78.8 / 165.5 / 32.6 / 142.6 \| Z pick: 78.8 / 165.9 / 68.2 / 124.9`, sau `≈ 21 s` in `DONE`; băng tải dừng |
| F2 | `pickxy 21 0` | `goc de tha 150` (mặc định) |
| F3 | `pickxy 16 0 155` | `ERR,khong toi (x,y,16.5) lech 3.0 cm, nghieng 0.0 do (vuot nguong)`; robot **không** cử động, băng tải không bị dừng |
| F4 | `pickxy 60 0 155` | `ERR,khong toi (x,y,16.5) ngoai tam voi` |
| F5 | `pickxy 21 0 200` | `ERR,goc de tha ngoai gioi han` |
| F6 | `pickxy abc` | `ERR,sai cu phap. Dung: pickxy x y [goc_de_tha], vd: pickxy 21 -2 155` |
| F7 | Gõ `pickxy 21 0 155` khi đang chạy chu trình | `ERR,dang chay pickxy - cho DONE hoac go 'stop'` |
| F8 | Gõ `stop` giữa chu trình | `ERR,pickxy bi huy` rồi `ROBOT DA DUNG` |
| F9 | Sau `DONE` của F1 | Băng tải **vẫn dừng** cho tới khi gõ `b_tien` |

### 9.3 Tích hợp (GUI + camera + robot)

| ID | Kịch bản | Kết quả mong đợi |
| --- | --- | --- |
| I1 | Dừng băng tải, đặt 1 vật vàng tại `(21,5; 5)`, bấm GẮP ĐỘNG HỌC | Trạng thái `GẮP ĐỘNG HỌC: Hộp vàng tại (21.5, 5.0) cm → thả ở góc đế 155°.`; B0–B7; vật rơi vào hộp vàng; `Hoàn thành: Hộp vàng.` |
| I2 | Lặp I1 với vật trắng (`140°`) và xanh lá (`180°`) | Vật rơi đúng hộp từng màu |
| I3 | Hai vật cùng lúc trong dải | Vật phía `+y` (trên ảnh) được gắp trước; vật còn lại không bị tay máy quét trúng |
| I4 | Vật đặt ở `x = 16,5; y = 0` | Python chọn vật, firmware từ chối (`ERR,khong toi`), GUI báo huỷ chu trình, robot đứng yên |

---

## 10. Chế độ lỗi và an toàn

| Chế độ lỗi | Dấu hiệu | Hệ quả | Phòng ngừa |
| --- | --- | --- | --- |
| Camera bị xê dịch sau hiệu chuẩn | Overlay `x,y` lệch so với vị trí thật nhưng không báo lỗi | Robot gắp **trượt có hệ thống** | Gá cứng; sau khi chạm vào camera thì hiệu chuẩn lại |
| `H` ngoại suy ở mép khung hình | Sai số tăng với vật xa các điểm chuẩn | Gắp trượt vài mm–cm | Thêm điểm chuẩn ở mép |
| Băng tải còn chạy lúc lấy toạ độ | Vật trôi trước khi robot tới | Gắp trượt theo hướng chạy băng tải | Bấm **Dừng** rồi mới **GẮP ĐỘNG HỌC** |
| Nhận nhầm lớp / vật nền | Vòng `GAP` quanh thứ không phải vật | Robot gắp vào mép băng tải | Giám sát log, ngưỡng `conf`, lọc vùng; miếng nhựa xanh lá nhạt ở mép là ứng viên cần kiểm |
| Quỹ đạo quét qua vật khác | B1 từ HOME đi qua vùng băng tải do các trục chạy độc lập | Va chạm | Giữ vùng quanh băng tải trống khi thử; xem xét đưa B1 thành chuỗi trung gian |
| Servo vai sát `180°` ở mép gần | Khuỷu/vai chạm giới hạn, IK báo lệch | Bị từ chối (an toàn) hoặc gắp lệch nhẹ | Dời băng tải ra xa hoặc giới hạn `BELT_MARGIN_CM` |
| Mất kết nối giữa chu trình | GUI đóng cổng → `AbortPickCycle` | Firmware vẫn chạy nốt chu trình hiện tại | Nút dừng vật lý / ngắt nguồn |
| **Không có nút dừng khẩn trên GUI** | `btnEStop` đã comment trong Designer; Serial bị GUI giữ nên không gõ được `allstop` | Không dừng được robot bằng phần mềm | Nút dừng vật lý cắt nguồn servo; khôi phục nút gọi `allstop` |

> **Quy tắc vận hành khi thử lần đầu:** mô phỏng `ik_sim.py` → `ik x y z` ở độ cao an toàn → `pickxy` không vật, tay đặt cạnh nút ngắt nguồn → mới thử có vật.

---

## 11. Cần đo để hoàn thiện báo cáo

Các con số dưới đây **chưa có** trong repo và nên được đo trên robot thật. Điền vào bảng rồi cập nhật tài liệu.

### 11.1 Tỉ lệ gắp thành công

Mỗi ô `màu × vị trí` thử ít nhất `10` lần, **bỏ qua** các điểm đã dùng làm điểm chuẩn để tránh lạc quan:

| Màu | Vị trí `(x; y)` cm | Số lần | Thành công | Trượt | Rơi | Bị từ chối (`ERR`) | Sai hộp |
| --- | --- | --- | --- | --- | --- | --- | --- |
| YELLOW | `(21; 1)` | | | | | | |
| WHITE | `(21; 1)` | | | | | | |
| GREEN | `(21; 1)` | | | | | | |
| YELLOW | `(21; 6)` | | | | | | |
| … | | | | | | | |

### 11.2 Sai số định vị độc lập

Đặt vật tại `≥ 10` vị trí **không** dùng khi hiệu chuẩn, đo vị trí tâm thật (thước + mốc đã biết trong hệ robot), so với toạ độ overlay. Ghi sai số trung bình, độ lệch chuẩn và lớn nhất theo `x` và `y`.

### 11.3 FPS và độ trễ suy luận

Đoạn dưới đo thời gian suy luận một khung hình (**chưa chạy thử**; tách khỏi `nhandienvatos_gui_green.py` để không ảnh hưởng chương trình chính):

```python
import time, statistics
import cv2
from ultralytics import YOLO

MODEL_PATH = "yeulanba.pt"      # đường dẫn model của bạn
N_WARMUP, N_MEASURE = 10, 100   # bỏ vài khung đầu vì lần chạy đầu luôn chậm

model = YOLO(MODEL_PATH)
cap = cv2.VideoCapture(0, cv2.CAP_DSHOW)          # cùng cách mở với script chính
cap.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
cap.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)

ms = []
for i in range(N_WARMUP + N_MEASURE):
    ok, frame = cap.read()
    if not ok:
        raise RuntimeError("Không đọc được khung hình (kiểm tra CAM_INDEX / driver)")
    t0 = time.perf_counter()
    model(frame, conf=0.4, verbose=False)         # chỉ đo phần suy luận
    if i >= N_WARMUP:
        ms.append((time.perf_counter() - t0) * 1000.0)
cap.release()

print("suy luận: TB %.1f ms | trung vị %.1f ms | p95 %.1f ms | ≈ %.1f FPS"
      % (statistics.mean(ms), statistics.median(ms),
         sorted(ms)[int(0.95 * len(ms))], 1000.0 / statistics.mean(ms)))
```

*Test case:* chạy khi `nhandienvatos_gui_green.py` **đang tắt** (chỉ một process được mở webcam); kết quả mong đợi là một dòng 4 số. *Failure mode:* webcam bận → `Không đọc được khung hình`; chạy trên CPU thì số rất khác GPU, nên ghi rõ phần cứng khi báo cáo. Độ trễ đầu-cuối thực tế còn cộng thời gian đọc khung, vẽ overlay, `imencode` JPEG và HTTP.

### 11.4 Việc nên làm sau cùng

1. Nối `pickxy` vào chế độ TỰ ĐỘNG: khi IR cuối dừng băng tải và có vật ổn định, gọi `/pick_target` thay vì `pick`.
2. Chuyển điểm tăng bộ đếm sang `OnPickDone`.
3. Thống nhất `Z` hiệu chuẩn và `Z` gắp.
4. Thêm nút dừng khẩn (phần mềm và phần cứng).
5. Đưa các đường dẫn tuyệt đối ra file cấu hình.
