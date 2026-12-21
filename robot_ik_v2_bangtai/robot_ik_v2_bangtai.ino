// =====================================================================
//  robot_ik_v2_bangtai.ino
//  ROBOT 5 TRỤC (PCA9685) có IK "x y z" + BĂNG TẢI (cầu H + IR cuối băng tải)
//  + HỆ THỐNG PHÂN LOẠI (2 Servo + 2 Cảm biến IR)
//  Điều khiển qua Serial Monitor: 115200 baud, line ending = Newline
//
//  LỆNH ROBOT
//    x y z         : toạ độ đầu tay (cm), các số cách nhau bằng KHOẢNG TRẮNG, vd: 21 0 9.5
//    ik x y z      : như trên; cho phép phân cách bằng dấu phẩy: ik 21,0,9.5
//    ID,góc        : servo kênh ID quay tới góc 0-180 (tốc độ hiện tại của trục)
//    ID,góc,%      : như trên và đặt luôn tốc độ trục đó = % (1–100)
//    pos           : xem góc + tốc độ hiện tại + vị trí đầu tay ước lượng
//    home          : về vị trí HOME (huỷ chuỗi IK nếu đang chạy)
//    stop          : dừng robot tại chỗ, huỷ chuỗi IK (băng tải không bị ảnh hưởng)
//    pick góc_đế   : chuỗi gắp-thả tự động theo màu -> in "DONE"
//    pickxy x y [góc_đế] : gắp theo toạ độ camera:
//                          5,120 -> Z=16.5 -> Z=9.5 -> 5,40 -> Z=16.5 -> Vai 160° -> 0,<góc màu> -> 5,105 -> home -> "DONE"
//  LỆNH BĂNG TẢI
//    b_tien / b_lui / b_dung
//  LỆNH CHUNG
//    allstop       : dừng robot VÀ băng tải
//    help          : in danh sách lệnh
// =====================================================================
#include <Wire.h>
#include <Adafruit_PWMServoDriver.h>
#include <Servo.h>                          // Servo phân loại (chân 9, 10)
#include <math.h>

// ===================== CẤU HÌNH PCA9685 =====================
// >>> PHẦN A <<< Cấu hình, trạng thái, tiện ích, servo non-blocking
const uint8_t PCA_ADDR = 0x40;
const uint32_t PCA_OSC_HZ = 27000000;
const uint16_t PWM_FREQ_HZ = 50;

Adafruit_PWMServoDriver pwm = Adafruit_PWMServoDriver(PCA_ADDR);
bool pcaOk = false;

// ===================== CẤU HÌNH CHUNG =====================
const unsigned long SERIAL_BAUD = 115200;
const bool LATCH_SHUTDOWN = false;
bool systemLocked = false;

// ===================== CẤU HÌNH ROBOT (5 SERVO, CH2 để trống) =====================
// Thứ tự mảng: [0: đế (ID 0), 1: vai (ID 1), 2: khuỷu (ID 3), 3: cổ tay (ID 4), 4: gripper (ID 5)]
const uint8_t  NUM_MOTORS = 5;
const uint8_t  MOTOR_ID[NUM_MOTORS]     = {0, 1, 3, 4, 5};
const uint16_t PULSE_MIN_US[NUM_MOTORS] = {544, 544, 544, 600, 600};
const uint16_t PULSE_MAX_US[NUM_MOTORS] = {2400, 2400, 2400, 2400, 2400};
const int      MIN_ANGLE[NUM_MOTORS]    = {0,   0,   0,   0,   0};
const int      MAX_ANGLE[NUM_MOTORS]    = {180, 180, 180, 180, 180};
const float    HOME_ANGLE[NUM_MOTORS]   = {40, 160, 45, 30, 60};

// ===================== CẤU HÌNH TỐC ĐỘ TỪNG TRỤC =====================
const float DPS_AT_100PCT   = 1000.0 / 15.0;
const int   SPEED_MIN_PCT     = 1;
const int   SPEED_MAX_PCT     = 100;
const int   SPEED_DEFAULT_PCT = 50;
const unsigned long TICK_MS      = 5;
const unsigned long HOME_WAIT_MS = 1000;

// ===================== CẤU HÌNH BĂNG TẢI =====================
const int MOTOR_IN1  = 11;
const int MOTOR_IN2  = 12;
const int IR_END_PIN = 8;

const int SENSOR_ACTIVE = LOW;
const unsigned long IR_DEBOUNCE_MS  = 30;
const unsigned long DIR_DEADTIME_MS = 300;
const unsigned long RESUME_DELAY_MS = 1000;

// ===================== CẤU HÌNH HỆ THỐNG PHÂN LOẠI =====================
Servo servo1; // Servo 1 (chân 9) - Hất vật 1
Servo servo2; // Servo 2 (chân 10) - Hất vật 2

const int camBien1 = 6;
const int camBien2 = 7;
const int chanServo1 = 9;
const int chanServo2 = 10;

int stateHat1 = 0;
int stateHat2 = 0;
unsigned long timerHat1 = 0;
unsigned long timerHat2 = 0;

// ===================== TRẠNG THÁI ROBOT =====================
float    curAngle[NUM_MOTORS];
float    tgtAngle[NUM_MOTORS];
bool     moving[NUM_MOTORS];
int      speedPct[NUM_MOTORS];
float    axisDps[NUM_MOTORS];
uint16_t lastUs[NUM_MOTORS];
unsigned long lastTick = 0;

// ===================== TRẠNG THÁI BĂNG TẢI =====================
enum SystemState : uint8_t { STATE_STOPPED = 0, STATE_FORWARD = 1, STATE_REVERSE = 2 };

SystemState currentState = STATE_STOPPED;
SystemState targetState  = STATE_STOPPED;
unsigned long motorStopTime = 0;

bool objectAtEnd = false;
int lastRawReading = HIGH;
unsigned long lastRawChange = 0;

bool waitingForClear = false;
bool clearTimerRunning = false;
unsigned long clearSince = 0;

// ===================== BỘ ĐỆM DÒNG LỆNH SERIAL =====================
char lineBuf[48];
uint8_t lineLen = 0;
bool lineOverflow = false;

// =====================================================================
//  TIỆN ÍCH
// =====================================================================
int indexOfId(int id) {
  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    if (MOTOR_ID[i] == id) return i;
  }
  return -1;
}

bool parseInt(const char* s, int &out) {
  while (*s == ' ') s++;
  bool neg = false;
  if (*s == '-') { neg = true; s++; }
  if (*s < '0' || *s > '9') return false;
  long v = 0;
  while (*s >= '0' && *s <= '9') {
    v = v * 10 + (*s - '0');
    if (v > 10000) return false;
    s++;
  }
  while (*s == ' ') s++;
  if (*s != '\0') return false;
  out = neg ? -(int)v : (int)v;
  return true;
}

void trimTrailing(char* s) {
  size_t n = strlen(s);
  while (n > 0 && s[n - 1] == ' ') s[--n] = '\0';
}

void printFloat1(float v) { Serial.print(v, 1); }

bool isSep(char c) { return c == ' ' || c == ',' || c == '\t'; }

bool nextFloatStrict(const char *&p, float &out) {
  while (isSep(*p)) p++;
  if (*p == '\0') return false;
  char *end;
  float v = (float)strtod(p, &end);
  if (end == p) return false;
  if (*end != '\0' && !isSep(*end)) return false;
  p = end;
  out = v;
  return true;
}

// =====================================================================
//  ROBOT: XUẤT XUNG PWM VÀ CHUYỂN ĐỘNG
// =====================================================================
void writeServo(uint8_t i) {
  if (!pcaOk) return;
  float a = curAngle[i];
  if (a < 0.0f) a = 0.0f;
  if (a > 180.0f) a = 180.0f;
  uint16_t us = (uint16_t)(PULSE_MIN_US[i] + a * (float)(PULSE_MAX_US[i] - PULSE_MIN_US[i]) / 180.0f + 0.5f);
  if (us != lastUs[i]) {
    pwm.writeMicroseconds(MOTOR_ID[i], us);
    lastUs[i] = us;
  }
}

void setSpeed(uint8_t i, int pct) {
  speedPct[i] = pct;
  axisDps[i] = DPS_AT_100PCT * (float)pct / 100.0f;
}

void setTarget(uint8_t i, float angle) {
  tgtAngle[i] = angle;
  moving[i] = (curAngle[i] != angle);
}

bool anyMoving() {
  for (uint8_t i = 0; i < NUM_MOTORS; i++) if (curAngle[i] != tgtAngle[i]) return true;
  return false;
}

bool allAtHome() {
  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    if (curAngle[i] != HOME_ANGLE[i] || tgtAngle[i] != HOME_ANGLE[i]) return false;
  }
  return true;
}

void setAllTargetsHome() {
  for (uint8_t i = 0; i < NUM_MOTORS; i++) setTarget(i, HOME_ANGLE[i]);
}

void updateServos() {
  unsigned long now = millis();
  if (now - lastTick < TICK_MS) return;
  float dt = (float)(now - lastTick) / 1000.0f;
  lastTick = now;
  if (dt > 0.05f) dt = 0.05f;

  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    float d = tgtAngle[i] - curAngle[i];
    if (d == 0.0f) continue;
    float step = axisDps[i] * dt;
    if (fabs(d) <= step) curAngle[i] = tgtAngle[i];
    else curAngle[i] += (d > 0.0f) ? step : -step;
    writeServo(i);

    if (curAngle[i] == tgtAngle[i] && moving[i]) {
      moving[i] = false;
      Serial.print(F("   Dong co "));
      Serial.print(MOTOR_ID[i]);
      Serial.print(F(" da toi "));
      Serial.print((int)(curAngle[i] + 0.5f));
      Serial.println(F(" do"));
    }
  }
}


// #########################################################################################################
// ##  PHẦN B — ĐỘNG HỌC (FK / IK) + GẮP THEO TOẠ ĐỘ CAMERA (lệnh pickxy)                               ##
// #########################################################################################################
//  ── CHU TRÌNH pickxy x y [góc_đế] ───────────────────────────────────────────────────────────────────────
//    (nếu chưa ở HOME: về HOME trước)
//    B0  mở gripper            5,120
//    B1  đầu kẹp lên           (x, y, Z = 16.5 cm)    ← IK, kẹp thẳng đứng
//    B2  hạ xuống              (x, y, Z = 9.5 cm)     ← IK, kẹp thẳng đứng
//    B3  đóng gripper          5,40                   (nghỉ 0,5 s cho kẹp chặt)
//    B4  nhấc lên lại          (x, y, Z = 16.5 cm)    ← rút thẳng vật khỏi băng tải
//    B5  Vai (Trục 2, ID 1)    1,160                  ← [NEW] (kèm giữ khuỷu <= 35° để không tụt bàn)
//    B6  quay đế tới chỗ thả   0,<góc theo MÀU>       ← trắng 140 / vàng 155 / xanh lá 180
//    B7  mở kẹp nhả vật        5,105                  ← [NEW] thả vật (đã bỏ bước hạ vai 1,90 cũ)
//    về HOME  →  in "DONE"
// #########################################################################################################

// ────────────────────────────────── B1. THÔNG SỐ HÌNH HỌC + HIỆU CHỈNH + GIỚI HẠN IK ──────────────────────────────────
const float D1 = 9.7;                       // độ cao khớp vai (cm)
const float L2 = 11.8;                      // link 2 (cm)
const float L3 = 22.7;                      // link 3 (cm)

// Hiệu chuẩn từ 3 điểm đo thực tế (đã kiểm chứng gắp chính xác)
const float OFFSET1 = 65.7;                 // servo đế    = th1 + OFFSET1
const float OFFSET2 = 74.0;                 // servo vai   = th2 + OFFSET2
const float OFFSET3 = -65.2;                // th3         = OFFSET3 - GAIN3 * servoKhuyu
const float GAIN3   = 0.511;                // tỉ lệ độ quay thực khớp khuỷu / độ lệnh servo

const bool  ALLOW_ELBOW_DOWN = false;
const bool  ALLOW_REACH_BACKWARD = true;

const float IK_LO[3] = {0.0f, 0.0f, 0.0f};
const float IK_HI[3] = {180.0f, 180.0f, ALLOW_ELBOW_DOWN ? 180.0f : 130.0f};

const bool  IK_USE_WRIST   = true;
const float GRIPPER_LEN_CM = 8.8;
const float OFFSET4        = 43.0;
const uint8_t IK_AXES = IK_USE_WRIST ? 4 : 3;

const float COORD_MAX   = 100.0;
const float MAX_LECH_CM = 1000.0;

// Bù cao độ Z(x, y) tuỳ chọn (mặc định tắt)
const bool  USE_Z_COMP = false;
const float Z_COMP_C0  = 0.0f;
const float Z_COMP_CX  = 0.0f;
const float Z_COMP_CY  = 0.0f;
const float Z_COMP_CR  = 0.0f;

float compZ(float x, float y, float z) {
  if (!USE_Z_COMP) return z;
  float r = sqrt(x * x + y * y);
  return z + Z_COMP_C0 + Z_COMP_CX * x + Z_COMP_CY * y + Z_COMP_CR * r;
}

// ────────────────────────────────── B2. TRẠNG THÁI CHUỖI IK ──────────────────────────────────
enum SeqState : uint8_t { SEQ_IDLE = 0, SEQ_HOMING = 1, SEQ_HOME_WAIT = 2, SEQ_MOVING = 3 };
SeqState seq = SEQ_IDLE;
float    ikTarget[4];
unsigned long waitSince = 0;

// =====================================================================
//  IK: TÌM TƯ THẾ GẦN NHẤT
// =====================================================================
float wrapServo(float v) {
  while (v <= -90.0f) v += 360.0f;
  while (v > 270.0f) v -= 360.0f;
  return v;
}

float wrapDeg180(float d) {
  while (d <= -180.0f) d += 360.0f;
  while (d > 180.0f)   d -= 360.0f;
  return d;
}

float clampf(float v, float lo, float hi) {
  if (v < lo) return lo;
  if (v > hi) return hi;
  return v;
}

float atan2s(float y, float x) {
  if (fabs(x) + fabs(y) < 1e-6f) return 0.0f;
  return atan2(y, x);
}

// ────────────────────────────────── B3. ĐỘNG HỌC THUẬN (FK) ──────────────────────────────────
void tipPlanar(float sb, float sc, float &R, float &S) {
  float th2  = (sb - OFFSET2) * DEG_TO_RAD;
  float th23 = th2 + (OFFSET3 - GAIN3 * sc) * DEG_TO_RAD;
  R = L2 * cos(th2) + L3 * cos(th23);
  S = L2 * sin(th2) + L3 * sin(th23);
}

void tipXYZ(float sa, float sb, float sc, float &x, float &y, float &z) {
  float R, S;
  tipPlanar(sb, sc, R, S);
  float th1 = (sa - OFFSET1) * DEG_TO_RAD;
  x = R * cos(th1);
  y = R * sin(th1);
  z = D1 + S;
}

float gripDirDeg(float sb, float sc, float sw) {
  float th23 = (sb - OFFSET2) + (OFFSET3 - GAIN3 * sc);
  return th23 - (sw - OFFSET4);
}

void tipXYZw(float sa, float sb, float sc, float sw, float &x, float &y, float &z) {
  float R, S;
  tipPlanar(sb, sc, R, S);
  float phi4 = gripDirDeg(sb, sc, sw) * DEG_TO_RAD;
  R += GRIPPER_LEN_CM * cos(phi4);
  S += GRIPPER_LEN_CM * sin(phi4);
  float th1 = (sa - OFFSET1) * DEG_TO_RAD;
  x = R * cos(th1);
  y = R * sin(th1);
  z = D1 + S;
}

// ────────────────────────────────── B4. ĐỘNG HỌC NGHỊCH (IK) ──────────────────────────────────
void consider(float sb, float sc, float Rt, float St, float &best, float &bb, float &bc) {
  float R, S;
  tipPlanar(sb, sc, R, S);
  float e = sqrt((R - Rt) * (R - Rt) + (S - St) * (S - St));
  if (e < best) { best = e; bb = sb; bc = sc; }
}

float planarBest(float Rt, float St, float &sbOut, float &scOut) {
  float Dp = (Rt * Rt + St * St - L2 * L2 - L3 * L3) / (2.0f * L2 * L3);
  if (Dp <= 1.0f && Dp >= -1.0f) {
    float root = sqrt(max(0.0f, 1.0f - Dp * Dp));
    for (uint8_t k = 0; k < 2; k++) {
      float th3 = atan2((k == 0) ? -root : root, Dp);
      float th2 = atan2s(St, Rt) - atan2(L3 * sin(th3), L2 + L3 * cos(th3));
      float sb  = wrapServo(th2 * RAD_TO_DEG + OFFSET2);
      float sc  = (OFFSET3 - th3 * RAD_TO_DEG) / GAIN3;
      if (sb >= IK_LO[1] && sb <= IK_HI[1] && sc >= IK_LO[2] && sc <= IK_HI[2]) {
        sbOut = sb; scOut = sc;
        return 0.0f;
      }
    }
  }

  float best = 1e9f, bb = IK_LO[1], bc = IK_LO[2];

  float scFix[3];
  uint8_t nFix = 0;
  scFix[nFix++] = IK_LO[2];
  scFix[nFix++] = IK_HI[2];
  float scFold = (OFFSET3 + 180.0f) / GAIN3;
  if (scFold > IK_LO[2] && scFold < IK_HI[2]) scFix[nFix++] = scFold;
  for (uint8_t i = 0; i < nFix; i++) {
    float th3  = (OFFSET3 - GAIN3 * scFix[i]) * DEG_TO_RAD;
    float beta = atan2(L3 * sin(th3), L2 + L3 * cos(th3));
    float th2  = atan2s(St, Rt) - beta;
    float sb   = clampf(wrapServo(th2 * RAD_TO_DEG + OFFSET2), IK_LO[1], IK_HI[1]);
    consider(sb, scFix[i], Rt, St, best, bb, bc);
  }

  const float sbFix[2] = {IK_LO[1], IK_HI[1]};
  for (uint8_t i = 0; i < 2; i++) {
    float th2 = (sbFix[i] - OFFSET2) * DEG_TO_RAD;
    float ex = L2 * cos(th2), ey = L2 * sin(th2);
    float phi = atan2s(St - ey, Rt - ex);
    float th3Deg = wrapDeg180((phi - th2) * RAD_TO_DEG);
    float sc     = clampf((OFFSET3 - th3Deg) / GAIN3, IK_LO[2], IK_HI[2]);
    consider(sbFix[i], sc, Rt, St, best, bb, bc);
    consider(sbFix[i], IK_LO[2], Rt, St, best, bb, bc);
    consider(sbFix[i], IK_HI[2], Rt, St, best, bb, bc);
  }
  sbOut = bb; scOut = bc;
  return best;
}

float planIK(float x, float y, float z, float out[3]) {
  float r = sqrt(x * x + y * y);
  float s = z - D1;
  float D = (r * r + s * s - L2 * L2 - L3 * L3) / (2.0f * L2 * L3);
  if (D > 1.0f || D < -1.0f) return -1.0f;

  float azDeg = (r < 0.001f) ? 0.0f : atan2(y, x) * RAD_TO_DEG;
  uint8_t nBase = (r < 0.001f || !ALLOW_REACH_BACKWARD) ? 1 : 2;
  float bestDev = 1e9f;
  for (uint8_t k = 0; k < nBase; k++) {
    float sa = (r < 0.001f) ? OFFSET1
             : clampf(wrapServo(azDeg + (k == 0 ? 0.0f : 180.0f) + OFFSET1), IK_LO[0], IK_HI[0]);
    float th1c = (sa - OFFSET1) * DEG_TO_RAD;
    float Rt   = x * cos(th1c) + y * sin(th1c);
    float perp = -x * sin(th1c) + y * cos(th1c);
    float sb, sc;
    float pl  = planarBest(Rt, s, sb, sc);
    float dev = sqrt(pl * pl + perp * perp);
    if (dev < bestDev) {
      bestDev = dev;
      out[0] = sa; out[1] = sb; out[2] = sc;
    }
  }
  return bestDev;
}

float planIKWrist(float x, float y, float z, float out[4], float &tiltOut) {
  float lechW = planIK(x, y, z + GRIPPER_LEN_CM, out);
  if (lechW < 0.0f) return -1.0f;
  float th23 = (out[1] - OFFSET2) + (OFFSET3 - GAIN3 * out[2]);
  out[3] = clampf(OFFSET4 + th23 + 90.0f, (float)MIN_ANGLE[3], (float)MAX_ANGLE[3]);
  tiltOut = gripDirDeg(out[1], out[2], out[3]) + 90.0f;
  float tx, ty, tz;
  tipXYZw(out[0], out[1], out[2], out[3], tx, ty, tz);
  float dx = tx - x, dy = ty - y, dz = tz - z;
  return sqrt(dx * dx + dy * dy + dz * dz);
}


// ────────────────────────────────── B5. CHUỖI IK  "VỀ HOME → CHỜ → TỚI ĐIỂM"  +  LỆNH  ik x y z ──────────────────────────────────
void ikCancel() {
  if (seq != SEQ_IDLE) {
    seq = SEQ_IDLE;
    Serial.println(F("   Huy chuoi IK dang chay"));
  }
}

void startMove() {
  for (uint8_t i = 0; i < IK_AXES; i++) setTarget(i, ikTarget[i]);
  seq = SEQ_MOVING;
  Serial.println(F("   Di chuyen toi diem..."));
}

void updateSequence() {
  switch (seq) {
    case SEQ_IDLE:
      return;
    case SEQ_HOMING:
      if (allAtHome()) {
        waitSince = millis();
        seq = SEQ_HOME_WAIT;
        Serial.println(F("   Da toi HOME, cho on dinh..."));
      }
      return;
    case SEQ_HOME_WAIT:
      if (millis() - waitSince >= HOME_WAIT_MS) startMove();
      return;
    case SEQ_MOVING:
      if (curAngle[0] == ikTarget[0] && curAngle[1] == ikTarget[1] && curAngle[2] == ikTarget[2]
          && (!IK_USE_WRIST || curAngle[3] == ikTarget[3])) {
        seq = SEQ_IDLE;
        Serial.println(F("Da toi diem."));
      }
      return;
  }
}

void cmdIk(const char *args) {
  if (!pcaOk) { Serial.println(F("!! Khong thay PCA9685 - khong dieu khien duoc robot.")); return; }
  if (seq != SEQ_IDLE || anyMoving()) {
    Serial.println(F("!! Robot dang ban - bo qua lenh. Cho xong hoac go 'stop'."));
    return;
  }

  float v[3];
  const char *p = args;
  for (uint8_t k = 0; k < 3; k++) {
    if (!nextFloatStrict(p, v[k])) { Serial.println(F("!! Sai cu phap. Nhap: x y z  hoac  ik x y z (cm), vd: 21 0 9.5")); return; }
  }
  while (isSep(*p)) p++;
  if (*p != '\0') { Serial.println(F("!! Sai cu phap: chi nhan 3 so x y z.")); return; }
  for (uint8_t k = 0; k < 3; k++) {
    if (!isfinite(v[k]) || v[k] > COORD_MAX || v[k] < -COORD_MAX) {
      Serial.println(F("!! Toa do khong hop le (NaN/vo cuc/|gia tri| > 100 cm)."));
      return;
    }
  }

  float q[4];
  float tilt = 0.0f;
  float zCmd = compZ(v[0], v[1], v[2]);
  float lech = IK_USE_WRIST ? planIKWrist(v[0], v[1], zCmd, q, tilt) : planIK(v[0], v[1], zCmd, q);
  if (lech < 0.0f) {
    Serial.println(F("Khong toi"));
    if (IK_USE_WRIST) {
      Serial.print(F("   (diem co tay = z + ")); Serial.print(GRIPPER_LEN_CM, 1);
      Serial.println(F(" cm nam ngoai tam voi cua 3 truc)"));
    }
    return;
  }
  if (lech > MAX_LECH_CM) {
    Serial.print(F("Khong toi (dau tay lech ")); Serial.print(lech, 1);
    Serial.println(F(" cm, vuot MAX_LECH_CM)"));
    return;
  }

  float tx, ty, tz;
  if (IK_USE_WRIST) tipXYZw(q[0], q[1], q[2], q[3], tx, ty, tz);
  else              tipXYZ(q[0], q[1], q[2], tx, ty, tz);
  Serial.print(F("Lenh: (")); Serial.print(v[0], 1); Serial.print(F(", "));
  Serial.print(v[1], 1); Serial.print(F(", ")); Serial.print(v[2], 1); Serial.println(F(") cm"));
  Serial.print(F("Servo kenh 0/1/3 = ")); printFloat1(q[0]); Serial.print(F(" / "));
  printFloat1(q[1]); Serial.print(F(" / ")); printFloat1(q[2]); Serial.println(F(" do"));
  Serial.print(F("Dau tay du kien: (")); Serial.print(tx, 1); Serial.print(F(", "));
  Serial.print(ty, 1); Serial.print(F(", ")); Serial.print(tz, 1);
  Serial.print(F(") cm, lech ")); Serial.print(lech, 1); Serial.println(F(" cm"));
  if (IK_USE_WRIST) {
    Serial.print(F("Servo co tay (ID 4) = ")); printFloat1(q[3]);
    Serial.print(F(" do, kep nghieng ")); Serial.print(tilt, 1); Serial.println(F(" do so voi thang xuong"));
    if (fabs(tilt) > 0.5f)
      Serial.println(F("!! Co tay cham gioi han 0-180: kep KHONG con thang dung o diem nay."));
  }

  for (uint8_t i = 0; i < IK_AXES; i++) ikTarget[i] = q[i];
  if (allAtHome()) {
    startMove();
  } else {
    setAllTargetsHome();
    seq = SEQ_HOMING;
    Serial.println(F("   Dang ve HOME (cho 1 s sau khi toi HOME)..."));
  }
}


// ────────────────────────────────── B6. GẮP THEO TOẠ ĐỘ CAMERA — lệnh  pickxy x y [góc_đế] ──────────────────────────────────
bool pickWordIs(const char *s, const char *w, bool allowArgs);
bool pickBusy();
void stopMotorNow();
void cancelAutoResume();

const float PXY_Z_PICK_CM       = 9.5;       // cao độ gắp (cm)
const float PXY_Z_LIFT_CM       = 16.5;      // cao độ nhấc an toàn (cm)
const int   PXY_GRIP_OPEN       = 120;       // gripper (ID 5) mở trước khi hạ xuống gắp
const int   PXY_GRIP_CLOSE      = 40;        // gripper (ID 5) đóng để gắp vật
// === [NEW CODE START] === Tư thế mang vật sang hộp thả & thả vật
// [OLD] const int PXY_SHOULDER_DN = 90;     // bỏ bước hạ vai 1,90 cũ
// [OLD] const int PXY_GRIP_REL    = 90;
const int   PXY_SHOULDER_CARRY  = 160;       // B5: Trục 2 (Vai, ID 1) -> 160°
const int   PXY_ELBOW_CARRY_MAX = 35;        // B5: giữ khuỷu (ID 3) <= 35° để không bị tụt xuống bàn khi vai về 160°
const int   PXY_GRIP_REL        = 105;       // B7: mở kẹp nhả vật (giống chuỗi pick: 5,105) rồi về HOME
// === [NEW CODE END] ===
const int   PXY_DROP_BASE       = 150;       // B6: góc đế thả mặc định nếu không kèm số (C# gửi theo màu: 140/155/180)
const float PXY_MAX_LECH_CM     = 1.0;
const float PXY_MAX_TILT_DEG    = 5.0;
const unsigned long PXY_SETTLE_MS      = 200;
const unsigned long PXY_GRIP_SETTLE_MS = 500;
const bool  PXY_RETURN_HOME     = true;
const int8_t PXY_LAST_STEP      = 7;         // B0..B7; sau B7 là về HOME

bool    pxyActive   = false;
bool    pxySettling = false;
int8_t  pxyStep     = 0;
int     pxyDropAngle = PXY_DROP_BASE;
float   pxyUp[4];
float   pxyDown[4];
unsigned long pxySettleSince = 0;

bool pxySolve(float x, float y, float z, float q[4], float &lech, float &tilt) {
  tilt = 0.0f;
  lech = IK_USE_WRIST ? planIKWrist(x, y, z, q, tilt) : planIK(x, y, z, q);
  if (lech < 0.0f) return false;
  return lech <= PXY_MAX_LECH_CM && fabs(tilt) <= PXY_MAX_TILT_DEG;
}

void pxyPrintWhy(float lech, float tilt) {
  if (lech < 0.0f) { Serial.println(F("ngoai tam voi")); return; }
  Serial.print(F("lech ")); Serial.print(lech, 1); Serial.print(F(" cm, nghieng ")); Serial.print(tilt, 1);
  Serial.println(F(" do (vuot nguong)"));
}

void pxyCancel() {
  if (!pxyActive) return;
  pxyActive = false;
  pxySettling = false;
  Serial.println(F("ERR,pickxy bi huy"));
}

void pxyIssueStep() {
  pxySettling = false;
  if (pxyStep < 0 || pxyStep > PXY_LAST_STEP) { setAllTargetsHome(); return; }
  int iBase = indexOfId(0), iSho = indexOfId(1), iElb = indexOfId(3), iGrip = indexOfId(5);
  if (iBase < 0 || iSho < 0 || iElb < 0 || iGrip < 0) {
    pxyActive = false;
    Serial.println(F("ERR,pickxy: ID 0/1/3/5 khong ton tai"));
    return;
  }
  switch (pxyStep) {
    case 0: setTarget(iGrip, (float)PXY_GRIP_OPEN); break;
    case 1: for (uint8_t i = 0; i < IK_AXES; i++) setTarget(i, pxyUp[i]); break;
    case 2: for (uint8_t i = 0; i < IK_AXES; i++) setTarget(i, pxyDown[i]); break;
    case 3: setTarget(iGrip, (float)PXY_GRIP_CLOSE); break;
    case 4: for (uint8_t i = 0; i < IK_AXES; i++) setTarget(i, pxyUp[i]); break;   // nhấc vật thẳng đứng lên Z=16.5
    // === [NEW CODE START] === B5: Vai (Trục 2, ID 1) = 160° -> B6: Đế 0,<góc màu> -> B7: mở kẹp 5,105 -> về HOME
    case 5:
      setTarget(iSho, (float)PXY_SHOULDER_CARRY);                                  // 1,160 (Trục 2 = 160°)
      if (curAngle[iElb] > (float)PXY_ELBOW_CARRY_MAX)                             // giữ khuỷu <= 35° để không tụt xuống bàn
        setTarget(iElb, (float)PXY_ELBOW_CARRY_MAX);
      break;
    case 6: setTarget(iBase, (float)pxyDropAngle); break;                          // 0,<góc theo màu>: 140 / 155 / 180
    case 7: setTarget(iGrip, (float)PXY_GRIP_REL); break;                          // 5,105 mở kẹp thả vật
    // === [NEW CODE END] ===
  }
}

bool pxyStepDone() {
  if (pxyStep < 0 || pxyStep > PXY_LAST_STEP) return allAtHome();
  return !anyMoving();
}

void updatePickXY() {
  if (!pxyActive) return;
  if (!pxySettling) {
    if (!pxyStepDone()) return;
    pxySettling = true;
    pxySettleSince = millis();
    return;
  }
  unsigned long wait = (pxyStep == 3) ? PXY_GRIP_SETTLE_MS : PXY_SETTLE_MS;
  if (millis() - pxySettleSince < wait) return;

  bool finished = (pxyStep > PXY_LAST_STEP) || (pxyStep == PXY_LAST_STEP && !PXY_RETURN_HOME);
  if (finished) {
    pxyActive = false;
    pxySettling = false;
    Serial.println(F("DONE"));
    return;
  }
  pxyStep++;
  pxyIssueStep();
}

void cmdPickXY(const char *args) {
  if (!pcaOk) { Serial.println(F("ERR,khong thay PCA9685")); return; }
  if (pxyActive || pickBusy() || seq != SEQ_IDLE || anyMoving()) {
    Serial.println(F("ERR,robot dang ban"));
    return;
  }

  float x, y, ang = (float)PXY_DROP_BASE;
  const char *p = args;
  if (!nextFloatStrict(p, x) || !nextFloatStrict(p, y)) {
    Serial.println(F("ERR,sai cu phap. Dung: pickxy x y [goc_de_tha], vd: pickxy 21 -2 155"));
    return;
  }
  while (isSep(*p)) p++;
  if (*p != '\0' && !nextFloatStrict(p, ang)) {
    Serial.println(F("ERR,sai cu phap. Dung: pickxy x y [goc_de_tha]"));
    return;
  }
  while (isSep(*p)) p++;
  if (*p != '\0') { Serial.println(F("ERR,sai cu phap: toi da 3 so (x y [goc_de_tha])")); return; }

  if (!isfinite(x) || !isfinite(y) || fabs(x) > COORD_MAX || fabs(y) > COORD_MAX) {
    Serial.println(F("ERR,toa do khong hop le (NaN/vo cuc/|gia tri| > 100 cm)"));
    return;
  }
  if (!isfinite(ang) || ang < MIN_ANGLE[0] || ang > MAX_ANGLE[0]) {
    Serial.println(F("ERR,goc de tha ngoai gioi han"));
    return;
  }

  float lech, tilt;
  if (!pxySolve(x, y, PXY_Z_LIFT_CM, pxyUp, lech, tilt)) {
    Serial.print(F("ERR,khong toi (x,y,")); Serial.print(PXY_Z_LIFT_CM, 1); Serial.print(F(") "));
    pxyPrintWhy(lech, tilt);
    return;
  }
  float zPick = compZ(x, y, PXY_Z_PICK_CM);
  if (!pxySolve(x, y, zPick, pxyDown, lech, tilt)) {
    Serial.print(F("ERR,khong toi (x,y,")); Serial.print(zPick, 1); Serial.print(F(") "));
    pxyPrintWhy(lech, tilt);
    return;
  }

  pxyDropAngle = (int)(ang + 0.5f);
  Serial.print(F("PickXY: (")); Serial.print(x, 1); Serial.print(F(", ")); Serial.print(y, 1);
  Serial.print(F(") cm | Z ")); Serial.print(PXY_Z_LIFT_CM, 1); Serial.print(F(" -> ")); Serial.print(zPick, 1);
  Serial.print(F(" | goc de tha ")); Serial.println(pxyDropAngle);
  Serial.print(F("   Servo tai Z lift: ")); printFloat1(pxyUp[0]); Serial.print(F(" / ")); printFloat1(pxyUp[1]);
  Serial.print(F(" / ")); printFloat1(pxyUp[2]); Serial.print(F(" / ")); printFloat1(pxyUp[3]);
  Serial.print(F("  |  Z pick: ")); printFloat1(pxyDown[0]); Serial.print(F(" / ")); printFloat1(pxyDown[1]);
  Serial.print(F(" / ")); printFloat1(pxyDown[2]); Serial.print(F(" / ")); printFloat1(pxyDown[3]);
  Serial.println();

  stopMotorNow();
  cancelAutoResume();
  pxyActive = true;
  pxyStep = allAtHome() ? 0 : -1;
  pxyIssueStep();
}

bool pxyGuard(const char *line) {
  if (!pxyActive) return false;
  if (pickWordIs(line, "stop", false) || pickWordIs(line, "allstop", false) || pickWordIs(line, "home", false)) {
    pxyCancel();
    return false;
  }
  bool motion = !isalpha((unsigned char)*line)
             || pickWordIs(line, "ik", true)
             || pickWordIs(line, "pick", true)
             || pickWordIs(line, "pickxy", true)
             || pickWordIs(line, "b_tien", false)
             || pickWordIs(line, "b_lui", false);
  if (motion) {
    Serial.println(F("ERR,dang chay pickxy - cho DONE hoac go 'stop'"));
    return true;
  }
  return false;
}
// #########################################################################################################
// ##  HẾT PHẦN B                                                                                     ##
// #########################################################################################################

// =====================================================================
//  BĂNG TẢI: MOTOR, CẢM BIẾN, TỰ CHẠY LẠI
//  >>> PHẦN C <<<
// =====================================================================
void motorStop()    { digitalWrite(MOTOR_IN1, LOW);  digitalWrite(MOTOR_IN2, LOW);  }
void motorForward() { digitalWrite(MOTOR_IN1, HIGH); digitalWrite(MOTOR_IN2, LOW);  }
void motorReverse() { digitalWrite(MOTOR_IN1, LOW);  digitalWrite(MOTOR_IN2, HIGH); }

void stopMotorNow() {
  motorStop();
  targetState = STATE_STOPPED;
  currentState = STATE_STOPPED;
  motorStopTime = millis();
}

void cancelAutoResume() {
  waitingForClear = false;
  clearTimerRunning = false;
}

void updateSensor() {
  int raw = digitalRead(IR_END_PIN);

  if (raw != lastRawReading) {
    lastRawReading = raw;
    lastRawChange = millis();
  }

  if (millis() - lastRawChange >= IR_DEBOUNCE_MS) {
    objectAtEnd = (raw == SENSOR_ACTIVE);
  }
}

void checkEndStop() {
  if (objectAtEnd && targetState == STATE_FORWARD) {
    stopMotorNow();
    waitingForClear = true;
    clearTimerRunning = false;
    Serial.println(F("!! IR phat hien VAT o cuoi bang tai -> DUNG, cho lay vat ra"));
  }
}

void updateAutoResume() {
  if (!waitingForClear) return;

  if (objectAtEnd) {
    clearTimerRunning = false;
    return;
  }

  if (!clearTimerRunning) {
    clearTimerRunning = true;
    clearSince = millis();
    Serial.println(F("   Da lay vat ra, cho on dinh..."));
  }

  if (millis() - clearSince >= RESUME_DELAY_MS) {
    cancelAutoResume();
    targetState = STATE_FORWARD;
    Serial.println(F(">> Tu dong CHAY THUAN lai"));
  }
}

void updateMotor() {
  if (currentState == targetState) return;

  if (currentState != STATE_STOPPED) {
    motorStop();
    currentState = STATE_STOPPED;
    motorStopTime = millis();
    Serial.println(F(">> Motor da DUNG"));
  }

  if (targetState != STATE_STOPPED && (millis() - motorStopTime >= DIR_DEADTIME_MS)) {
    if (targetState == STATE_FORWARD) {
      motorForward();
      Serial.println(F(">> Bang tai CHAY THUAN"));
    } else {
      motorReverse();
      Serial.println(F(">> Bang tai CHAY NGUOC"));
    }
    currentState = targetState;
  }
}

// =====================================================================
//  CÁC LỆNH
//  >>> PHẦN D <<<
// =====================================================================
void printHelp() {
  Serial.println(F("=== ROBOT 5 TRUC (IK) + BANG TAI ==="));
  Serial.println(F("ROBOT:"));
  Serial.println(F("  x y z      : vd '21 0 9.5' -> dau tay toi (21,0,9.5) cm"));
  Serial.println(F("  ik x y z   : nhu tren, cho phep dau phay: 'ik 21,0,9.5'"));
  if (IK_USE_WRIST) Serial.println(F("               [IK co tay] x y z = DAU KEP, kep luon chia thang xuong"));
  Serial.println(F("               luon ve HOME -> cho 1 s -> toi diem; dang chay thi tu choi"));
  Serial.println(F("  ID,goc     : vd '4,30' -> dong co 4 toi 30 do (toc do hien tai)"));
  Serial.println(F("  ID,goc,%   : vd '4,30,80' -> nhu tren, dat toc do 80% (1-100)"));
  Serial.println(F("  pos        : xem goc + toc do hien tai + vi tri dau tay"));
  Serial.println(F("  home       : ve vi tri HOME"));
  Serial.println(F("  stop       : dung robot (bang tai khong bi anh huong)"));
  Serial.println(F("  pick goc   : gap-tha tu dong, goc = goc de khi tha (vd 'pick 155'), xong in DONE"));
  Serial.println(F("  pickxy x y [goc] : gap theo toa do camera -> Vai 160 -> 0,goc -> 5,105 -> home -> DONE"));
  Serial.println(F("BANG TAI:"));
  Serial.println(F("  b_tien     : chay thuan (dung khi IR cuoi bang tai thay vat,"));
  Serial.println(F("               tu chay lai khi lay vat ra)"));
  Serial.println(F("  b_lui      : chay nguoc"));
  Serial.println(F("  b_dung     : dung bang tai"));
  Serial.println(F("CHUNG:"));
  Serial.println(F("  allstop    : dung ca robot va bang tai"));
  Serial.println(F("  help       : hien thi huong dan nay"));
  Serial.print(F("ID (kenh) hop le: "));
  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    Serial.print(MOTOR_ID[i]);
    Serial.print(i < NUM_MOTORS - 1 ? ", " : "\n");
  }
}

void cmdPos() {
  Serial.print(F("Vi tri hien tai (ID=goc @toc do):"));
  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    Serial.print(F(" ["));
    Serial.print(MOTOR_ID[i]);
    Serial.print('=');
    Serial.print((int)(curAngle[i] + 0.5f));
    Serial.print(F(" @"));
    Serial.print(speedPct[i]);
    Serial.print(F("%]"));
  }
  Serial.println();
  float x, y, z;
  if (IK_USE_WRIST) tipXYZw(curAngle[0], curAngle[1], curAngle[2], curAngle[3], x, y, z);
  else              tipXYZ(curAngle[0], curAngle[1], curAngle[2], x, y, z);
  Serial.print(F("Dau tay uoc luong: ("));
  Serial.print(x, 1); Serial.print(F(", "));
  Serial.print(y, 1); Serial.print(F(", "));
  Serial.print(z, 1); Serial.println(F(") cm"));
  if (IK_USE_WRIST) {
    Serial.print(F("Huong kep: "));
    Serial.print(gripDirDeg(curAngle[1], curAngle[2], curAngle[3]), 0);
    Serial.println(F(" do (-90 = thang xuong, 0 = nam ngang)"));
  }
}

void cmdHome() {
  if (!pcaOk) { Serial.println(F("!! Khong thay PCA9685 - khong dieu khien duoc robot.")); return; }
  ikCancel();
  setAllTargetsHome();
  Serial.println(F("Ve vi tri HOME"));
}

void cmdRobotStop() {
  ikCancel();
  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    tgtAngle[i] = curAngle[i];
    moving[i] = false;
  }
  Serial.println(F("ROBOT DA DUNG"));
}

void handleMoveCommand(char* line) {
  if (!pcaOk) {
    Serial.println(F("!! Khong thay PCA9685 - khong dieu khien duoc robot."));
    return;
  }
  if (seq != SEQ_IDLE) {
    Serial.println(F("!! Dang chay chuoi IK - bo qua lenh ID,goc. Cho xong hoac go 'stop'."));
    return;
  }
  char* comma1 = strchr(line, ',');
  if (comma1 == NULL) {
    Serial.println(F("!! Sai cu phap. Dung: ID,goc  hoac  ID,goc,%  (vd: 4,30 hoac 4,30,80)"));
    return;
  }
  *comma1 = '\0';
  char* angleStr = comma1 + 1;

  char* pctStr = NULL;
  char* comma2 = strchr(angleStr, ',');
  if (comma2 != NULL) {
    *comma2 = '\0';
    pctStr = comma2 + 1;
  }

  int id, angle, pct = 0;
  if (!parseInt(line, id) || !parseInt(angleStr, angle) ||
      (pctStr != NULL && !parseInt(pctStr, pct))) {
    Serial.println(F("!! ID, goc, % phai la so nguyen. Vd: 4,30,80"));
    return;
  }

  int i = indexOfId(id);
  if (i < 0) {
    Serial.print(F("!! ID "));
    Serial.print(id);
    Serial.println(F(" khong ton tai."));
    return;
  }
  if (angle < MIN_ANGLE[i] || angle > MAX_ANGLE[i]) {
    Serial.print(F("!! Goc ngoai gioi han cua dong co "));
    Serial.print(id);
    Serial.print(F(" ("));
    Serial.print(MIN_ANGLE[i]);
    Serial.print(F("-"));
    Serial.print(MAX_ANGLE[i]);
    Serial.println(F(")"));
    return;
  }
  if (pctStr != NULL && (pct < SPEED_MIN_PCT || pct > SPEED_MAX_PCT)) {
    Serial.print(F("!! Toc do phai tu "));
    Serial.print(SPEED_MIN_PCT);
    Serial.print(F(" den "));
    Serial.print(SPEED_MAX_PCT);
    Serial.println(F(" (%)"));
    return;
  }

  if (pctStr != NULL) setSpeed(i, pct);
  setTarget(i, (float)angle);

  Serial.print(F("Dong co "));
  Serial.print(id);
  Serial.print(F(" -> "));
  Serial.print(angle);
  Serial.print(F(" do, toc do "));
  Serial.print(speedPct[i]);
  Serial.println(F("%"));
}

void cmdBeltForward() {
  if (objectAtEnd) {
    Serial.println(F("!! Con vat o cuoi bang tai - khong the chay thuan."));
    Serial.println(F("   Lay vat ra hoac dung b_lui de chay nguoc."));
    return;
  }
  cancelAutoResume();
  targetState = STATE_FORWARD;
  Serial.println(F("Lenh: BANG TAI CHAY THUAN"));
}

void cmdBeltReverse() {
  cancelAutoResume();
  targetState = STATE_REVERSE;
  Serial.println(F("Lenh: BANG TAI CHAY NGUOC"));
}

void cmdBeltStop() {
  cancelAutoResume();
  Serial.println(F("Lenh: BANG TAI DUNG"));
  stopMotorNow();
}

void cmdAllStop() {
  Serial.println(F("Lenh: DUNG TAT CA"));
  cmdRobotStop();
  cancelAutoResume();
  stopMotorNow();
  if (LATCH_SHUTDOWN) {
    systemLocked = true;
    Serial.println(F("He thong da KHOA. Bam Reset de chay lai."));
  }
}

// ========================================================================
//  CHUỖI GẮP - THẢ TỰ ĐỘNG THEO MÀU:  lệnh  "pick <góc_đế>"
// ========================================================================
const unsigned long PICK_SETTLE_MS = 200;
const uint8_t PICK_N = 9;
const uint8_t PICK_GROUPS = 6;
const uint8_t PICK_DROP_STEP = 7;
const uint8_t PICK_ID[PICK_N]  = {0,   5,   1,   3,  4,                    5,  1,   0,  5};
const int     PICK_ANG[PICK_N] = {105, 120, 150, 70, 85,                   45, 170, 0,  105};
const uint8_t PICK_GRP[PICK_N] = {0,   1,   1,   1,  1,                    2,  3,   4,  5};

bool    pickActive   = false;
bool    pickSettling = false;
int8_t  pickStep     = 0;
int     pickDropAngle = 0;
unsigned long pickSettleSince = 0;
bool pickBusy() { return pickActive; }

bool pickIsHomeStep() { return pickStep < 0 || pickStep >= (int8_t)PICK_GROUPS; }

void pickCancel() {
  if (!pickActive) return;
  pickActive = false;
  pickSettling = false;
  Serial.println(F("ERR,pick bi huy"));
}

void pickIssueStep() {
  pickSettling = false;
  if (pickIsHomeStep()) { setAllTargetsHome(); return; }
  for (uint8_t r = 0; r < PICK_N; r++) {
    if (PICK_GRP[r] != (uint8_t)pickStep) continue;
    int i = indexOfId(PICK_ID[r]);
    if (i < 0) {
      pickActive = false;
      Serial.println(F("ERR,pick: ID khong ton tai"));
      return;
    }
    int ang = (r == PICK_DROP_STEP) ? pickDropAngle : PICK_ANG[r];
    setTarget(i, (float)ang);
  }
}

bool pickStepDone() {
  if (pickIsHomeStep()) return allAtHome();
  for (uint8_t r = 0; r < PICK_N; r++) {
    if (PICK_GRP[r] != (uint8_t)pickStep) continue;
    int i = indexOfId(PICK_ID[r]);
    if (i >= 0 && curAngle[i] != tgtAngle[i]) return false;
  }
  return true;
}

void updatePick() {
  if (!pickActive) return;
  if (!pickSettling) {
    if (!pickStepDone()) return;
    pickSettling = true;
    pickSettleSince = millis();
    return;
  }
  if (millis() - pickSettleSince < PICK_SETTLE_MS) return;
  if (pickStep >= (int8_t)PICK_GROUPS) {
    pickActive = false;
    pickSettling = false;
    Serial.println(F("DONE"));
    return;
  }
  pickStep++;
  pickIssueStep();
}

void cmdPick(const char *args) {
  if (!pcaOk) { Serial.println(F("ERR,khong thay PCA9685")); return; }
  if (pickActive || pxyActive || seq != SEQ_IDLE || anyMoving()) {
    Serial.println(F("ERR,robot dang ban"));
    return;
  }
  while (isSep(*args)) args++;
  int base;
  if (!parseInt(args, base)) { Serial.println(F("ERR,sai cu phap. Dung: pick <goc_de>, vd: pick 155")); return; }
  if (base < MIN_ANGLE[0] || base > MAX_ANGLE[0]) {
    Serial.println(F("ERR,goc de ngoai gioi han"));
    return;
  }
  pickDropAngle = base;
  pickActive = true;
  pickStep = allAtHome() ? 0 : -1;
  Serial.print(F("Pick: bat dau, goc de tha = "));
  Serial.println(base);
  pickIssueStep();
}

bool pickWordIs(const char *s, const char *w, bool allowArgs) {
  while (*w) {
    if ((char)tolower((unsigned char)*s) != *w) return false;
    s++; w++;
  }
  return *s == '\0' || (allowArgs && isSep(*s));
}

bool pickGuard(const char *line) {
  if (!pickActive) return false;
  if (pickWordIs(line, "stop", false) || pickWordIs(line, "allstop", false) || pickWordIs(line, "home", false)) {
    pickCancel();
    return false;
  }
  bool motion = !isalpha((unsigned char)*line)
             || pickWordIs(line, "ik", true)
             || pickWordIs(line, "pick", true)
             || pickWordIs(line, "pickxy", true);
  if (motion) {
    Serial.println(F("ERR,dang chay pick - cho DONE hoac go 'stop'"));
    return true;
  }
  return false;
}

// =====================================================================
//  PHÂN LOẠI VÀ XỬ LÝ MỘT DÒNG LỆNH
// =====================================================================
void handleLine(char* line) {
  while (*line == ' ' || *line == '\t') line++;
  trimTrailing(line);
  if (*line == '\0') return;

  if (systemLocked) {
    Serial.println(F("!! He thong da KHOA - bam Reset de khoi dong lai"));
    return;
  }

  if (pickGuard(line)) return;
  if (pxyGuard(line)) return;

  if (!isalpha((unsigned char)*line)) {
    if (strchr(line, ',') != NULL) handleMoveCommand(line);
    else cmdIk(line);
    return;
  }

  for (char* p = line; *p; p++) *p = (char)tolower((unsigned char)*p);

  if      (strcmp(line, "stop")    == 0) cmdRobotStop();
  else if (strcmp(line, "allstop") == 0) cmdAllStop();
  else if (strcmp(line, "b_tien")  == 0) cmdBeltForward();
  else if (strcmp(line, "b_lui")   == 0) cmdBeltReverse();
  else if (strcmp(line, "b_dung")  == 0) cmdBeltStop();
  else if (strcmp(line, "pos")     == 0) cmdPos();
  else if (strcmp(line, "home")    == 0) cmdHome();
  else if (strcmp(line, "help")    == 0) printHelp();
  else if (line[0] == 'p' && line[1] == 'i' && line[2] == 'c' && line[3] == 'k' && (line[4] == '\0' || isSep(line[4]))) cmdPick(line + 4);
  else if (strncmp(line, "pickxy", 6) == 0 && (line[6] == '\0' || isSep(line[6]))) cmdPickXY(line + 6);
  else if (line[0] == 'i' && line[1] == 'k' && (line[2] == '\0' || isSep(line[2]))) cmdIk(line + 2);
  else {
    Serial.print(F("!! Lenh khong hop le: "));
    Serial.println(line);
    Serial.println(F("   Go 'help' de xem huong dan."));
  }
}

void readSerial() {
  while (Serial.available() > 0) {
    char c = (char)Serial.read();

    if (c == '\r') continue;
    if (c == '\n') {
      if (lineOverflow) {
        Serial.println(F("!! Dong lenh qua dai, bo qua."));
      } else {
        lineBuf[lineLen] = '\0';
        handleLine(lineBuf);
      }
      lineLen = 0;
      lineOverflow = false;
      continue;
    }

    if (lineLen < sizeof(lineBuf) - 1) lineBuf[lineLen++] = c;
    else lineOverflow = true;
  }
}

// =====================================================================
//  XỬ LÝ HỆ THỐNG PHÂN LOẠI NON-BLOCKING
//  >>> PHẦN E <<<
// =====================================================================
void updateSortingSystem() {
  int trangThai1 = digitalRead(camBien1);
  int trangThai2 = digitalRead(camBien2);
  unsigned long currentMillis = millis();

  if (stateHat1 == 0 && trangThai1 == LOW) {
    Serial.println(F("Phat hien vat o vi tri 1 -> Hat!"));
    servo1.write(85);
    stateHat1 = 1;
    timerHat1 = currentMillis;
  }
  else if (stateHat1 == 1 && (currentMillis - timerHat1 >= 4000)) {
    servo1.write(0);
    stateHat1 = 2;
    timerHat1 = currentMillis;
  }
  else if (stateHat1 == 2 && (currentMillis - timerHat1 >= 500)) {
    stateHat1 = 0;
  }

  if (stateHat2 == 0 && trangThai2 == LOW) {
    Serial.println(F("Phat hien vat o vi tri 2 -> Hat!"));
    servo2.write(85);
    stateHat2 = 1;
    timerHat2 = currentMillis;
  }
  else if (stateHat2 == 1 && (currentMillis - timerHat2 >= 4000)) {
    servo2.write(0);
    stateHat2 = 2;
    timerHat2 = currentMillis;
  }
  else if (stateHat2 == 2 && (currentMillis - timerHat2 >= 500)) {
    stateHat2 = 0;
  }
}

// =====================================================================
//  SETUP
// =====================================================================
void setup() {
  Serial.begin(SERIAL_BAUD);
  Wire.begin();
#ifdef WIRE_HAS_TIMEOUT
  Wire.setWireTimeout(3000, true);
#endif

  pinMode(camBien1, INPUT);
  pinMode(camBien2, INPUT);
  servo1.attach(chanServo1);
  servo2.attach(chanServo2);
  servo1.write(0);
  servo2.write(0);
  Serial.println(F("He thong phan loai san sang!"));

  pinMode(MOTOR_IN1, OUTPUT);
  pinMode(MOTOR_IN2, OUTPUT);
  motorStop();

  pinMode(IR_END_PIN, INPUT_PULLUP);

  lastRawReading = digitalRead(IR_END_PIN);
  lastRawChange = millis();
  objectAtEnd = (lastRawReading == SENSOR_ACTIVE);

  Wire.beginTransmission(PCA_ADDR);
  pcaOk = (Wire.endTransmission() == 0);

  if (pcaOk) {
    pwm.begin();
    pwm.setOscillatorFrequency(PCA_OSC_HZ);
    pwm.setPWMFreq(PWM_FREQ_HZ);
    delay(10);
  } else {
    Serial.println(F("!! KHONG THAY PCA9685 o dia chi 0x40."));
    Serial.println(F("   Kiem tra: SDA->A4, SCL->A5, VCC->5V, GND chung."));
  }

  for (uint8_t i = 0; i < NUM_MOTORS; i++) {
    curAngle[i] = HOME_ANGLE[i];
    tgtAngle[i] = HOME_ANGLE[i];
    moving[i] = false;
    lastUs[i] = 0;
    setSpeed(i, SPEED_DEFAULT_PCT);
    writeServo(i);
  }
  lastTick = millis();

  printHelp();
  if (objectAtEnd) {
    Serial.println(F("Canh bao: dang co vat o cuoi bang tai."));
  }
}

// =====================================================================
//  LOOP
// =====================================================================
void loop() {
  readSerial();

  updateServos();
  updateSequence();
  updatePick();
  updatePickXY();

  updateSensor();
  checkEndStop();
  updateAutoResume();
  updateMotor();

  updateSortingSystem();
}