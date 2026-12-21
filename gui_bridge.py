"""
gui_bridge.py — cầu nối giữa script nhận diện CÓ SẴN của bạn và giao diện C# (GUI_DAT_KTLT).

Script của bạn vẫn tự mở webcam, tự nhận diện như cũ. Chỉ cần thêm 3 việc:
    import gui_bridge
    gui_bridge.start()                                   # 1 lần, trước vòng lặp
    gui_bridge.publish(label, x, y, annotated_frame)     # mỗi vòng lặp, sau khi nhận diện xong

  label : "YELLOW" (hộp vàng) | "WHITE" (hộp trắng) | None nếu không thấy vật
  x, y  : toạ độ THỰC của vật (cùng đơn vị với tray bên ClassifierManager.cs và IK trên Arduino)
  frame : ảnh BGR đã vẽ kết quả (hiện lên ô WebCamera của giao diện); None = không cập nhật ảnh

Server mở tại http://127.0.0.1:5000 :
    /detect      JSON {"shape","x","y","fid","age_ms"}   → C# VisionProcessor poll
    /video_feed  MJPEG                                    → C# MjpegStreamer
    /pick_target JSON {"found","reason","shape","x","y","n","fid","age_ms"}  → C# nút GẮP ĐỘNG HỌC   [NEW]
    /health      kiểm tra server sống

CHÚ Ý: chỉ MỘT process được mở webcam. Đã dùng script của bạn thì KHÔNG chạy detect_server.py cùng lúc.
"""
import logging
import threading
import time

import cv2
import numpy as np
from flask import Flask, Response, jsonify

HOST, PORT = "127.0.0.1", 5000
JPEG_QUALITY = 80
NO_OBJECT = "---"

_lock = threading.Lock()
# === [NEW CODE START] === "pick": vật được CHỌN ĐỂ GẮP khi bấm nút GẮP ĐỘNG HỌC bên C# (xem /pick_target)
_state = {"shape": NO_OBJECT, "x": 0.0, "y": 0.0, "fid": 0, "ts": 0.0, "jpeg": b"",
          "pick": {"found": False, "reason": "NO_FRAME", "shape": NO_OBJECT, "x": 0.0, "y": 0.0, "n": 0}}
# === [NEW CODE END] ===
# [OLD] _state = {"shape": NO_OBJECT, "x": 0.0, "y": 0.0, "fid": 0, "ts": 0.0, "jpeg": b""}
_app = Flask(__name__)
_H = None   # ma trận homography pixel → toạ độ thực (tuỳ chọn)

# /detect được poll 5 lần/giây → tắt log request của Flask cho đỡ rối console
logging.getLogger("werkzeug").setLevel(logging.ERROR)


# ───────────────────── Hiệu chuẩn pixel → toạ độ thực (tuỳ chọn) ─────────────────────
def set_calibration(pixel_pts, world_pts):
    """4 điểm pixel ↔ 4 điểm thực trên cùng mặt phẳng làm việc. Gọi 1 lần nếu script của bạn chỉ có toạ độ pixel."""
    global _H
    _H = cv2.getPerspectiveTransform(np.float32(pixel_pts), np.float32(world_pts))


def to_world(cx_px, cy_px):
    """Đổi pixel → toạ độ thực. Chưa hiệu chuẩn thì trả nguyên pixel."""
    if _H is None:
        return float(cx_px), float(cy_px)
    wx, wy = cv2.perspectiveTransform(np.float32([[[cx_px, cy_px]]]), _H)[0][0]
    return float(wx), float(wy)


# === [NEW CODE START] === Nhận ma trận 3x3 do camera_calib.py tính (affine hoặc homography), đơn vị cm trong hệ của lệnh "ik"
def set_homography(H):
    """Đặt thẳng ma trận pixel → toạ độ robot (cm). Dùng sau khi hiệu chuẩn bằng camera_calib.py."""
    global _H
    _H = np.float64(H)


def is_calibrated():
    """True nếu đã có ma trận hiệu chuẩn (từ camera_calib.json hoặc set_calibration)."""
    return _H is not None
# === [NEW CODE END] ===


# ───────────────────── API cho script của bạn ─────────────────────
# [OLD] def publish(label, x=0.0, y=0.0, frame=None):
def publish(label, x=0.0, y=0.0, frame=None, target=None):   # [NEW] target = dict vật được chọn để gắp (None = giữ nguyên)
    """Cập nhật kết quả mới nhất. Gọi mỗi vòng lặp (kể cả khi không thấy vật: label=None)."""
    jpeg = None
    if frame is not None:
        ok, buf = cv2.imencode(".jpg", frame, [cv2.IMWRITE_JPEG_QUALITY, JPEG_QUALITY])
        if ok:
            jpeg = buf.tobytes()
    with _lock:
        if label:
            _state["shape"] = str(label).strip().upper()
            _state["x"], _state["y"] = round(float(x), 1), round(float(y), 1)
        else:
            _state["shape"] = NO_OBJECT
            _state["x"] = _state["y"] = 0.0
        if target is not None:      # [NEW] vật được chọn để gắp (tính trong nhandienvatos_gui_green.py)
            _state["pick"] = dict(target)
        _state["fid"] += 1          # C# dùng fid để biết đây là frame MỚI
        _state["ts"] = time.time()  # C# dùng tuổi dữ liệu để bỏ kết quả cũ nếu script bị treo
        if jpeg is not None:
            _state["jpeg"] = jpeg


def start(host=HOST, port=PORT):
    """Chạy HTTP server ở thread nền (daemon): không chặn vòng lặp nhận diện của bạn."""
    t = threading.Thread(
        target=lambda: _app.run(host=host, port=port, threaded=True, use_reloader=False),
        daemon=True,
    )
    t.start()
    print("[gui_bridge] Server tại http://%s:%d  (/detect, /pick_target, /video_feed)" % (host, port))   # [NEW] thêm /pick_target
    return t


# ───────────────────── Routes ─────────────────────
@_app.route("/detect")
def _detect():
    with _lock:
        age_ms = (time.time() - _state["ts"]) * 1000.0 if _state["ts"] else 1e9
        return jsonify(shape=_state["shape"], x=_state["x"], y=_state["y"],
                       fid=_state["fid"], age_ms=round(age_ms, 1))


# === [NEW CODE START] === C# bấm GẮP ĐỘNG HỌC → hỏi vật nào cần gắp (toạ độ robot, cm)
# found=true  → shape + (x, y) là vật nằm TRONG dải băng tải và ở TRÊN CÙNG khung hình (= bên trái robot)
# found=false → reason: NO_FRAME | NO_OBJECT | UNCALIBRATED | OUT_OF_BELT   (C# hiện lý do lên thanh trạng thái)
# age_ms lớn (> ~1000) nghĩa là script nhận diện bị treo → C# phải từ chối.
@_app.route("/pick_target")
def _pick_target():
    with _lock:
        age_ms = (time.time() - _state["ts"]) * 1000.0 if _state["ts"] else 1e9
        p = _state["pick"]
        return jsonify(found=bool(p.get("found")), reason=p.get("reason", ""), shape=p.get("shape", NO_OBJECT),
                       x=p.get("x", 0.0), y=p.get("y", 0.0), n=p.get("n", 0),
                       fid=_state["fid"], age_ms=round(age_ms, 1))
# === [NEW CODE END] ===


def _mjpeg_gen():
    last = -1
    while True:
        with _lock:
            fid, jpeg = _state["fid"], _state["jpeg"]
        if fid == last or not jpeg:
            time.sleep(0.01)
            continue
        last = fid
        yield b"--frame\r\nContent-Type: image/jpeg\r\n\r\n" + jpeg + b"\r\n"
        time.sleep(0.03)


@_app.route("/video_feed")
def _video_feed():
    return Response(_mjpeg_gen(), mimetype="multipart/x-mixed-replace; boundary=frame")


@_app.route("/health")
def _health():
    return jsonify(ok=True)