/**
 * Webcam bicep-curl detector using TensorFlow.js + MoveNet (SINGLEPOSE_THUNDER),
 * adapted from bicep-tracker.html, with a Spacebar fallback for camera-less play.
 */

const KP = {
  leftShoulder: 5,
  rightShoulder: 6,
  leftElbow: 7,
  rightElbow: 8,
  leftWrist: 9,
  rightWrist: 10,
};

const SKELETON_PAIRS = [
  [5, 7],
  [7, 9],
  [6, 8],
  [8, 10],
  [5, 6],
];

function calcAngle(A, B, C) {
  const baX = A.x - B.x;
  const baY = A.y - B.y;
  const bcX = C.x - B.x;
  const bcY = C.y - B.y;
  const dot = baX * bcX + baY * bcY;
  const mag = Math.hypot(baX, baY) * Math.hypot(bcX, bcY);
  if (mag === 0) return null;
  const cos = Math.min(1, Math.max(-1, dot / mag));
  return Math.round((Math.acos(cos) * 180) / Math.PI);
}

export class CurlDetector {
  constructor({ videoEl, canvasEl, onRep, onAngles, onStatus }) {
    this.video = videoEl;
    this.canvas = canvasEl;
    this.ctx = canvasEl ? canvasEl.getContext('2d') : null;
    this.onRep = onRep || (() => {});
    this.onAngles = onAngles || (() => {});
    this.onStatus = onStatus || (() => {});

    this.detector = null;
    this.stream = null;
    this.running = false;
    this.rafId = null;

    this.settings = {
      curlTop: 55,
      extendMin: 145,
      arm: 'both', // 'both' | 'left' | 'right'
      minConfidence: 0.35,
      cooldownMs: 350,
    };

    this.leftStage = 'down';
    this.rightStage = 'down';
    this.lastRepAt = 0;
  }

  async startWebcam() {
    if (this.running) return true;
    this.onStatus('Loading AI model…', false);

    try {
      this.stream = await navigator.mediaDevices.getUserMedia({
        video: { width: 640, height: 480, facingMode: 'user' },
        audio: false,
      });
      this.video.srcObject = this.stream;
      await new Promise((resolve) => {
        this.video.onloadedmetadata = resolve;
      });
      await this.video.play();

      if (!this.detector) {
        if (!window.poseDetection) {
          throw new Error('MoveNet library did not load.');
        }
        const model = window.poseDetection.SupportedModels.MoveNet;
        this.detector = await window.poseDetection.createDetector(model, {
          modelType: window.poseDetection.movenet.modelType.SINGLEPOSE_THUNDER,
        });
      }

      this.running = true;
      this.leftStage = 'down';
      this.rightStage = 'down';
      this.onStatus('Tracking', true);
      this._loop();
      return true;
    } catch (err) {
      this.stopWebcam();
      const msg =
        err.name === 'NotAllowedError'
          ? 'Camera permission denied'
          : `Camera error: ${err.message}`;
      this.onStatus(msg, false);
      return false;
    }
  }

  stopWebcam() {
    this.running = false;
    if (this.rafId) {
      cancelAnimationFrame(this.rafId);
      this.rafId = null;
    }
    if (this.stream) {
      for (const track of this.stream.getTracks()) track.stop();
      this.stream = null;
    }
    if (this.video) this.video.srcObject = null;
    if (this.ctx && this.canvas) {
      this.ctx.clearRect(0, 0, this.canvas.width, this.canvas.height);
    }
    this.onAngles(null, null, null);
    this.onStatus('Camera Off', false);
  }

  triggerManualRep() {
    const now = performance.now();
    if (now - this.lastRepAt < 180) return;
    this.lastRepAt = now;
    this.onRep('keyboard');
  }

  async _loop() {
    if (!this.running) return;
    if (this.video.readyState >= 2) {
      this.canvas.width = this.video.videoWidth;
      this.canvas.height = this.video.videoHeight;
      try {
        const poses = await this.detector.estimatePoses(this.video, {
          flipHorizontal: false,
        });
        this._drawSkeleton(poses);

        if (poses.length > 0) {
          const kps = poses[0].keypoints;
          const minC = this.settings.minConfidence;
          const ls = kps[KP.leftShoulder];
          const le = kps[KP.leftElbow];
          const lw = kps[KP.leftWrist];
          const rs = kps[KP.rightShoulder];
          const re = kps[KP.rightElbow];
          const rw = kps[KP.rightWrist];

          const lAngle =
            ls.score > minC && le.score > minC && lw.score > minC
              ? calcAngle(ls, le, lw)
              : null;
          const rAngle =
            rs.score > minC && re.score > minC && rw.score > minC
              ? calcAngle(rs, re, rw)
              : null;

          const phase = this._processAngles(lAngle, rAngle);
          this.onAngles(lAngle, rAngle, phase);
          this.onStatus('Tracking', true);
        } else {
          this.onAngles(null, null, null);
          this.onStatus('No Pose', false);
        }
      } catch {
        // Ignore transient estimation frame errors
      }
    }
    this.rafId = requestAnimationFrame(() => this._loop());
  }

  _processAngles(leftAngle, rightAngle) {
    const { curlTop, extendMin, arm, cooldownMs } = this.settings;
    let repCounted = false;
    let phase = null;

    const handleArm = (angle, side) => {
      if (angle == null) return;
      const key = side === 'left' ? 'leftStage' : 'rightStage';
      if (angle <= curlTop && this[key] === 'down') {
        this[key] = 'up';
        phase = 'up';
      } else if (angle >= extendMin && this[key] === 'up') {
        this[key] = 'down';
        repCounted = true;
        phase = 'rep';
      }
    };

    if (arm === 'both' || arm === 'left') handleArm(leftAngle, 'left');
    if (arm === 'both' || arm === 'right') handleArm(rightAngle, 'right');

    if (repCounted) {
      const now = performance.now();
      if (now - this.lastRepAt >= cooldownMs) {
        this.lastRepAt = now;
        this.onRep('webcam');
      }
    }
    return phase;
  }

  _drawSkeleton(poses) {
    if (!this.ctx || !this.canvas) return;
    const w = this.canvas.width;
    const h = this.canvas.height;
    this.ctx.clearRect(0, 0, w, h);
    if (!poses || !poses.length) return;

    const kps = poses[0].keypoints;
    const minC = this.settings.minConfidence;

    this.ctx.lineWidth = 3;
    this.ctx.strokeStyle = 'rgba(255, 224, 102, 0.85)';
    for (const [i, j] of SKELETON_PAIRS) {
      if (kps[i].score < minC || kps[j].score < minC) continue;
      this.ctx.beginPath();
      this.ctx.moveTo((kps[i].x / this.video.videoWidth) * w, (kps[i].y / this.video.videoHeight) * h);
      this.ctx.lineTo((kps[j].x / this.video.videoWidth) * w, (kps[j].y / this.video.videoHeight) * h);
      this.ctx.stroke();
    }

    for (const idx of Object.values(KP)) {
      const kp = kps[idx];
      if (!kp || kp.score < minC) continue;
      const cx = (kp.x / this.video.videoWidth) * w;
      const cy = (kp.y / this.video.videoHeight) * h;
      this.ctx.beginPath();
      this.ctx.arc(cx, cy, 5, 0, Math.PI * 2);
      this.ctx.fillStyle = '#ffe066';
      this.ctx.fill();
      this.ctx.strokeStyle = '#140f1f';
      this.ctx.lineWidth = 2;
      this.ctx.stroke();
    }
  }
}
