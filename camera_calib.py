"""
camera_calib.py — hiệu chuẩn camera → toạ độ robot (cm) KHÔNG cần bàn cờ, KHÔNG cần in gì cả.

Ý tưởng: dùng CHÍNH ROBOT làm điểm chuẩn.
  1. Ra lệnh cho robot đưa ĐẦU KẸP tới điểm (X, Y, Z=10.5) đã biết  (ô X Y Z + "Đi tới" trên giao diện C#).
  2. Gõ X, Y đó vào cửa sổ Python rồi bấm chuột vào đầu kẹp trên ảnh  → được 1 cặp (pixel ↔ X,Y cm).
  3. Lặp 4–6 điểm rải đều vùng gắp → "TÍNH & LƯU".
Toạ độ tính ra nằm sẵn trong hệ của lệnh "ik x y z" / "pickxy x y" của Arduino, nên bù luôn sai số
offset IK, và đo ở đúng độ cao gắp (Z=10.5) nên không bị lệch do góc nhìn (parallax).

Mô hình:  3–4 điểm → phép biến đổi affine (bình phương tối thiểu);  ≥ 5 điểm → homography.
Hàm trả về sai số (cm) của từng điểm để bạn biết hiệu chuẩn có đạt không.
"""
import json
import os
import time

import cv2
import numpy as np

CALIB_FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "camera_calib.json")
MIN_POINTS = 3
HOMOGRAPHY_FROM = 5          # từ bấy nhiêu điểm trở lên mới dùng homography (ít hơn thì affine, còn dư bậc tự do để đo sai số)
MIN_SPREAD_PX = 15.0         # các điểm phải trải ra ≥ bấy nhiêu pixel theo CẢ HAI hướng (tránh thẳng hàng)


def _apply(H, pixel_pts):
    pts = np.float32(pixel_pts).reshape(-1, 1, 2)
    return cv2.perspectiveTransform(pts, np.float64(H)).reshape(-1, 2)


def fit(pixel_pts, world_pts):
    """Trả về (H 3x3, rms_cm, max_cm, errors_cm). Ném ValueError nếu dữ liệu không dùng được."""
    src = np.float64(pixel_pts)
    dst = np.float64(world_pts)
    n = len(src)
    if n < MIN_POINTS:
        raise ValueError("Cần ít nhất %d điểm (đang có %d)." % (MIN_POINTS, n))

    # các điểm không được thẳng hàng / chụm vào nhau
    sv = np.linalg.svd(src - src.mean(axis=0), compute_uv=False)
    if sv[-1] / np.sqrt(n) < MIN_SPREAD_PX:
        raise ValueError("Các điểm gần như thẳng hàng hoặc quá sát nhau — chọn điểm rải đều hơn.")

    if n >= HOMOGRAPHY_FROM:
        H, _ = cv2.findHomography(np.float32(src), np.float32(dst), 0)
        if H is None:
            raise ValueError("Không tính được homography — kiểm tra lại các điểm.")
    else:
        P = np.hstack([src, np.ones((n, 1))])
        M, *_ = np.linalg.lstsq(P, dst, rcond=None)           # 3x2:  [x y 1] @ M = [X Y]
        H = np.array([[M[0, 0], M[1, 0], M[2, 0]],
                      [M[0, 1], M[1, 1], M[2, 1]],
                      [0.0, 0.0, 1.0]])

    err = np.hypot(*(_apply(H, src) - dst).T)
    return H, float(np.sqrt(np.mean(err ** 2))), float(err.max()), [float(e) for e in err]


def top_faces_plus_y(H, width=640, height=480):
    """Hướng 'lên trên ảnh' tương ứng chiều nào ở toạ độ robot? Trả về (ok, dx, dy) với (dx, dy) = dịch chuyển (cm) khi đi từ
    1/4 dưới lên 1/4 trên khung hình. ok = True nếu đi lên ảnh là đi về phía +y (và chủ yếu theo y, không bị xoay ngang).
    +y là phía hộp thả (góc đế thả 140–180° > 88.5°) → gắp vật phía +y trước thì không quét qua vật còn lại."""
    top, bot = _apply(H, [(width / 2.0, height * 0.25), (width / 2.0, height * 0.75)])
    dx, dy = float(top[0] - bot[0]), float(top[1] - bot[1])
    return (dy > 0 and abs(dy) > abs(dx)), dx, dy


def save(H, points, rms_cm, max_cm, path=CALIB_FILE):
    """points = [(px, py, X, Y), ...]"""
    data = {
        "H": np.asarray(H, dtype=float).tolist(),
        "points": [[float(v) for v in p] for p in points],
        "rms_cm": rms_cm,
        "max_cm": max_cm,
        "saved": time.strftime("%Y-%m-%d %H:%M:%S"),
    }
    with open(path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)


def load(path=CALIB_FILE):
    """Trả về (H, info_dict) hoặc (None, None) nếu chưa có / file hỏng."""
    try:
        with open(path, "r", encoding="utf-8") as f:
            data = json.load(f)
        H = np.array(data["H"], dtype=float)
        if H.shape != (3, 3):
            return None, None
        return H, data
    except (OSError, ValueError, KeyError):
        return None, None
