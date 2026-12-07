/**
 * Webcam exercise detector using TensorFlow.js + MoveNet (SINGLEPOSE_THUNDER).
 * Supports bicep-curl angle FSM and shakeweight-style wrist oscillation reps,
 * with a Spacebar fallback for camera-less play.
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

export function calcAngle(A, B, C) {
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

/**
 * Advance a one-dimensional oscillation tracker.
 * Counts a half-cycle when a peak follows an opposite peak with enough
 * amplitude and a period inside the shake band.
 *
 * @returns {{ counted: boolean, phase: string|null, state: object }}
 */
export function advanceShakeOscillator(state, sample, nowMs, opts) {
  const {
    amplitude = 0.05,
    minPeriodMs = 120,
    maxPeriodMs = 450,
  } = opts || {};

  const next = {
    prevSample: sample,
    prevDir: state.prevDir || 0,
    lastExtreme: state.lastExtreme ?? null,
    lastExtremeAt: state.lastExtremeAt ?? 0,
    lastExtremeKind: state.lastExtremeKind || null,
  };

  if (state.prevSample == null || !Number.isFinite(sample)) {
    return { counted: false, phase: null, state: next };
  }

  const delta = sample - state.prevSample;
  let dir = next.prevDir;
  if (delta > 1e-5) dir = 1;
  else if (delta < -1e-5) dir = -1;

  let counted = false;
  let phase = null;

  if (dir !== 0 && state.prevDir !== 0 && dir !== state.prevDir) {
    // Direction flipped → previous sample was a local extreme
    const extreme = state.prevSample;
    const kind = state.prevDir > 0 ? 'peak' : 'trough';

    if (
      next.lastExtreme != null &&
      next.lastExtremeKind &&
      next.lastExtremeKind !== kind
    ) {
      const amp = Math.abs(extreme - next.lastExtreme);
      const period = nowMs - next.lastExtremeAt;
      if (amp >= amplitude && period >= minPeriodMs && period <= maxPeriodMs) {
        counted = true;
        phase = 'shake';
      }
    }

    next.lastExtreme = extreme;
    next.lastExtremeAt = nowMs;
    next.lastExtremeKind = kind;
    if (!counted) phase = kind;
  }

  next.prevDir = dir;
  return { counted, phase, state: next };
}

function createShakeArmState() {
  return {
    prevSample: null,
    prevDir: 0,
    lastExtreme: null,
    lastExtremeAt: 0,
    lastExtremeKind: null,
  };
}

export class ExerciseDetector {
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
      mode: 'both', // 'curl' | 'shake' | 'both'
      curlTop: 55,
      extendMin: 145,
      arm: 'both', // 'both' | 'left' | 'right'
      minConfidence: 0.35,
      cooldownMs: 350,
      shakeAmplitude: 0.05,
      shakeMinPeriodMs: 120,
      shakeMaxPeriodMs: 450,
      shakeCooldownMs: 200,
      shakeExtendMin: 100,
    };

    this.leftStage = 'down';
    this.rightStage = 'down';
    this.lastCurlRepAt = -Infinity;
    this.lastShakeRepAt = -Infinity;
    this.lastRepAt = -Infinity;
    this.leftShake = createShakeArmState();
    this.rightShake = createShakeArmState();
  }

  includesCurl() {
    return this.settings.mode === 'curl' || this.settings.mode === 'both';
  }

  includesShake() {
    return this.settings.mode === 'shake' || this.settings.mode === 'both';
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
      this._resetRepState();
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

  triggerManualRep(exerciseType = 'curl') {
    const now = performance.now();
    if (now - this.lastRepAt < 180) return;
    this.lastRepAt = now;
    const type =
      exerciseType === 'shake'
        ? 'shake'
        : this.includesCurl()
          ? 'curl'
          : 'shake';
    this.onRep('keyboard', type);
  }

  _resetRepState() {
    this.leftStage = 'down';
    this.rightStage = 'down';
    this.leftShake = createShakeArmState();
    this.rightShake = createShakeArmState();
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

          let phase = null;
          if (this.includesCurl()) {
            phase = this._processAngles(lAngle, rAngle) || phase;
          }
          if (this.includesShake()) {
            phase = this._processShake(kps, lAngle, rAngle) || phase;
          }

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
      if (now - this.lastCurlRepAt >= cooldownMs) {
        this.lastCurlRepAt = now;
        this.lastRepAt = now;
        this.onRep('webcam', 'curl');
      }
    }
    return phase;
  }

  _wristSignal(shoulder, wrist, frameHeight) {
    if (!shoulder || !wrist || !frameHeight) return null;
    // Primary shake axis in a front-facing webcam: vertical wrist motion
    // relative to the shoulder, normalized by frame height.
    return (wrist.y - shoulder.y) / frameHeight;
  }

  _processShake(keypoints, leftAngle, rightAngle) {
    const {
      arm,
      minConfidence,
      shakeAmplitude,
      shakeMinPeriodMs,
      shakeMaxPeriodMs,
      shakeCooldownMs,
      shakeExtendMin,
    } = this.settings;

    const now = performance.now();
    const frameHeight = this.video.videoHeight || 480;
    let phase = null;
    let repCounted = false;

    const handleArm = (side, angle) => {
      const shoulder = keypoints[side === 'left' ? KP.leftShoulder : KP.rightShoulder];
      const wrist = keypoints[side === 'left' ? KP.leftWrist : KP.rightWrist];
      const stateKey = side === 'left' ? 'leftShake' : 'rightShake';

      if (
        !shoulder ||
        !wrist ||
        shoulder.score < minConfidence ||
        wrist.score < minConfidence
      ) {
        return;
      }

      // Keep elbows mostly extended so slow curls are not counted as shakes.
      if (angle != null && angle < shakeExtendMin) {
        this[stateKey] = createShakeArmState();
        return;
      }

      const sample = this._wristSignal(shoulder, wrist, frameHeight);
      if (sample == null) return;

      const result = advanceShakeOscillator(this[stateKey], sample, now, {
        amplitude: shakeAmplitude,
        minPeriodMs: shakeMinPeriodMs,
        maxPeriodMs: shakeMaxPeriodMs,
      });
      this[stateKey] = result.state;
      if (result.phase) phase = result.phase;
      if (result.counted) repCounted = true;
    };

    if (arm === 'both' || arm === 'left') handleArm('left', leftAngle);
    if (arm === 'both' || arm === 'right') handleArm('right', rightAngle);

    if (repCounted && now - this.lastShakeRepAt >= shakeCooldownMs) {
      this.lastShakeRepAt = now;
      this.lastRepAt = now;
      this.onRep('webcam', 'shake');
      phase = 'shake';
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

/** Alias kept for older imports. */
export { ExerciseDetector as CurlDetector };
