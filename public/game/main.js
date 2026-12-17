import * as THREE from 'three';
import { GameSimulation, GameState } from './core/gameState.js';
import { ArenaBuilder } from './scene/arena.js';
import { FogRing } from './scene/fogRing.js';
import { EnemySystem } from './scene/enemies.js';
import { LumosVFX } from './scene/vfx.js';
import { ExerciseDetector } from './input/curlDetector.js';
import { AudioSystem } from './audio/audioSystem.js';

const HISTORY_STORAGE_KEY = 'lumos_workout_sessions_v1';
const REP_REWARDS = {
  curl: { points: 100, lumos: 0.5 },
  shake: { points: 40, lumos: 0.2 },
};

// === DOM ===
const canvas = document.getElementById('game-canvas');
const hud = document.getElementById('hud');
const damageVignette = document.getElementById('damage-vignette');
const repPopups = document.getElementById('rep-popups');

const menuOverlay = document.getElementById('menu-overlay');
const countdownOverlay = document.getElementById('countdown-overlay');
const countdownNumber = document.getElementById('countdown-number');
const pauseOverlay = document.getElementById('pause-overlay');
const gameoverOverlay = document.getElementById('gameover-overlay');

const hudHpVal = document.getElementById('hud-hp-val');
const hudHpBar = document.getElementById('hud-hp-bar');
const hudLumosVal = document.getElementById('hud-lumos-val');
const hudLumosBar = document.getElementById('hud-lumos-bar');
const hudBanished = document.getElementById('hud-banished');
const hudDifficulty = document.getElementById('hud-difficulty');
const hudScore = document.getElementById('hud-score');
const comboContainer = document.getElementById('combo-container');
const hudComboCount = document.getElementById('hud-combo-count');
const hudComboMult = document.getElementById('hud-combo-mult');
const hudComboBar = document.getElementById('hud-combo-bar');
const hudTime = document.getElementById('hud-time');
const hudReps = document.getElementById('hud-reps');

const btnView = document.getElementById('btn-view');
const btnMute = document.getElementById('btn-mute');
const btnPause = document.getElementById('btn-pause');
const btnToggleCam = document.getElementById('btn-toggle-cam');

const camStatusDot = document.getElementById('cam-status-dot');
const camStatusText = document.getElementById('cam-status-text');
const pipPlaceholder = document.getElementById('pip-placeholder');
const angleLeftEl = document.getElementById('angle-left');
const angleRightEl = document.getElementById('angle-right');

const settingMode = document.getElementById('setting-mode');
const settingArm = document.getElementById('setting-arm');
const settingCurl = document.getElementById('setting-curl');
const settingExtend = document.getElementById('setting-extend');
const settingShakeAmp = document.getElementById('setting-shake-amp');
const curlSettingItems = document.querySelectorAll('.setting-curl');
const shakeSettingItems = document.querySelectorAll('.setting-shake');
const countdownSub = document.getElementById('countdown-sub');
const sessionHistoryEl = document.getElementById('session-history');

// === THREE.JS SETUP ===
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.15;

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(60, window.innerWidth / window.innerHeight, 0.1, 100);

// === CORE SIMULATION & SYSTEMS ===
const sim = new GameSimulation();
const arena = new ArenaBuilder(scene);
const fogRing = new FogRing(scene);
const enemies = new EnemySystem(scene, sim, fogRing);
const vfx = new LumosVFX(scene, sim);
const audio = new AudioSystem(sim);

const exerciseDetector = new ExerciseDetector({
  videoEl: document.getElementById('webcam'),
  canvasEl: document.getElementById('skeleton-canvas'),
  onRep: (_source, exerciseType = 'curl') => {
    const reward = REP_REWARDS[exerciseType] || REP_REWARDS.curl;
    sim.registerRep(reward.points, reward.lumos);
  },
  onAngles: (l, r) => {
    angleLeftEl.textContent = l != null ? `${l}°` : '—°';
    angleRightEl.textContent = r != null ? `${r}°` : '—°';
  },
  onStatus: (label, active) => {
    camStatusText.textContent = label;
    camStatusDot.classList.toggle('active', active);
    pipPlaceholder.classList.toggle('hidden', exerciseDetector.running);
    btnToggleCam.textContent = exerciseDetector.running ? 'Disable Cam' : 'Enable Cam';
  },
});

function exerciseGoLabel() {
  const mode = exerciseDetector.settings.mode;
  if (mode === 'shake') return 'SHAKE!';
  if (mode === 'both') return 'REP!';
  return 'CURL!';
}

function exercisePrepCopy() {
  const mode = exerciseDetector.settings.mode;
  if (mode === 'shake') return 'Prepare to shake — push back the fog';
  if (mode === 'both') return 'Prepare to curl or shake — push back the fog';
  return 'Prepare to curl — push back the fog';
}

// === CAMERA CONTROLLER ===
let isFirstPerson = false;
let orbitYaw = Math.PI * 0.25;
let orbitPitch = 0.58; // radians elevation for 3rd person
let fpYaw = 0;
let isDragging = false;
let lastMouseX = 0;
let lastMouseY = 0;

function updateCamera(dt) {
  if (sim.state === GameState.MainMenu) {
    orbitYaw += dt * 0.14;
  }

  if (isFirstPerson) {
    camera.position.set(0, 1.65, 0);
    camera.lookAt(Math.sin(fpYaw) * 6, 1.4, Math.cos(fpYaw) * 6);
  } else {
    const dist = 14.5;
    const horiz = Math.cos(orbitPitch) * dist;
    const y = Math.max(2.5, Math.sin(orbitPitch) * dist);
    camera.position.set(Math.cos(orbitYaw) * horiz, y, Math.sin(orbitYaw) * horiz);
    camera.lookAt(0, 0.8, 0);
  }
}

function toggleCameraView() {
  isFirstPerson = !isFirstPerson;
  arena.setFirstPersonMode(isFirstPerson);
  btnView.textContent = isFirstPerson ? '1st Person' : '3rd Person';
}

canvas.addEventListener('pointerdown', (e) => {
  isDragging = true;
  lastMouseX = e.clientX;
  lastMouseY = e.clientY;
});
window.addEventListener('pointerup', () => {
  isDragging = false;
});
window.addEventListener('pointermove', (e) => {
  if (!isDragging) return;
  const dx = e.clientX - lastMouseX;
  const dy = e.clientY - lastMouseY;
  lastMouseX = e.clientX;
  lastMouseY = e.clientY;
  if (isFirstPerson) {
    fpYaw -= dx * 0.006;
  } else {
    orbitYaw += dx * 0.006;
    orbitPitch = Math.max(0.22, Math.min(1.25, orbitPitch + dy * 0.005));
  }
});

// === FORMATTERS & SESSION HISTORY ===
function formatTime(sec) {
  const s = Math.max(0, Math.floor(sec));
  const mins = Math.floor(s / 60);
  const rem = s % 60;
  return `${mins}:${rem.toString().padStart(2, '0')}`;
}

function loadHistory() {
  try {
    return JSON.parse(localStorage.getItem(HISTORY_STORAGE_KEY) || '[]');
  } catch {
    return [];
  }
}

function saveSession() {
  const history = loadHistory();
  history.unshift({
    date: new Date().toLocaleDateString(undefined, { month: 'short', day: 'numeric' }),
    score: sim.score.totalScore,
    reps: sim.score.totalReps,
    time: formatTime(sim.sessionTime),
    maxCombo: sim.score.maxCombo,
  });
  try {
    localStorage.setItem(HISTORY_STORAGE_KEY, JSON.stringify(history.slice(0, 8)));
  } catch {
    // Ignore quota errors
  }
  renderHistory();
}

function renderHistory() {
  const history = loadHistory();
  if (!history.length) {
    sessionHistoryEl.innerHTML = '<li class="history-empty">No sessions recorded yet.</li>';
    return;
  }
  sessionHistoryEl.innerHTML = history
    .map(
      (h) =>
        `<li class="history-item"><span>${h.date} · ${h.reps} reps · ${h.time}</span><strong>${h.score.toLocaleString()} pts</strong></li>`
    )
    .join('');
}

function spawnRepPopup(points, multiplier) {
  const el = document.createElement('div');
  el.className = 'rep-popup';
  el.textContent = multiplier > 1 ? `+${points} (x${multiplier})` : `+${points}`;
  const jitterX = (Math.random() - 0.5) * 90;
  el.style.marginLeft = `${jitterX}px`;
  repPopups.appendChild(el);
  setTimeout(() => el.remove(), 1100);
}

// === SIMULATION EVENT BINDINGS ===
sim.bus.on('repCompleted', ({ points, multiplier }) => {
  spawnRepPopup(points, multiplier);
});

sim.bus.on('countdownTick', (remaining) => {
  countdownNumber.textContent =
    remaining > 0.2 ? String(Math.ceil(remaining)) : exerciseGoLabel();
});

sim.bus.on('gameStateChanged', (state) => {
  menuOverlay.classList.toggle('hidden', state !== GameState.MainMenu);
  countdownOverlay.classList.toggle('hidden', state !== GameState.Countdown);
  pauseOverlay.classList.toggle('hidden', state !== GameState.Paused);
  gameoverOverlay.classList.toggle('hidden', state !== GameState.GameOver);
  hud.classList.toggle('hidden', state === GameState.MainMenu);

  if (state === GameState.Countdown) {
    countdownNumber.textContent = '3';
    if (countdownSub) countdownSub.textContent = exercisePrepCopy();
    fogRing.reset(sim.lumos.initialRadius);
    enemies.reset(clockElapsed);
  } else if (state === GameState.GameOver) {
    document.getElementById('gameover-reason').textContent = sim.gameOverReason;
    document.getElementById('go-score').textContent = sim.score.totalScore.toLocaleString();
    document.getElementById('go-time').textContent = formatTime(sim.sessionTime);
    document.getElementById('go-reps').textContent = String(sim.score.totalReps);
    document.getElementById('go-combo').textContent = String(sim.score.maxCombo);
    document.getElementById('go-banished').textContent = String(sim.score.wraithsBanished);
    saveSession();
  }
});

// === SETTINGS & UI CONTROLS ===
function syncSettingVisibility() {
  const mode = settingMode.value;
  const showCurl = mode === 'curl' || mode === 'both';
  const showShake = mode === 'shake' || mode === 'both';
  for (const el of curlSettingItems) el.classList.toggle('hidden', !showCurl);
  for (const el of shakeSettingItems) el.classList.toggle('hidden', !showShake);
}

function applySettings() {
  exerciseDetector.settings.mode = settingMode.value;
  exerciseDetector.settings.arm = settingArm.value;
  exerciseDetector.settings.curlTop = Number(settingCurl.value) || 55;
  exerciseDetector.settings.extendMin = Number(settingExtend.value) || 145;
  exerciseDetector.settings.shakeAmplitude = Number(settingShakeAmp.value) || 0.05;
  syncSettingVisibility();
}

settingMode.addEventListener('change', applySettings);
settingArm.addEventListener('change', applySettings);
settingCurl.addEventListener('change', applySettings);
settingExtend.addEventListener('change', applySettings);
settingShakeAmp.addEventListener('change', applySettings);
applySettings();

document.getElementById('btn-start-webcam').addEventListener('click', async () => {
  applySettings();
  audio.ensureStarted();
  await exerciseDetector.startWebcam();
  sim.startGame();
});

document.getElementById('btn-start-demo').addEventListener('click', () => {
  applySettings();
  audio.ensureStarted();
  sim.startGame();
});

document.getElementById('btn-resume').addEventListener('click', () => sim.resumeGame());
document.getElementById('btn-pause-restart').addEventListener('click', () => {
  audio.ensureStarted();
  sim.startGame();
});
document.getElementById('btn-pause-menu').addEventListener('click', () => {
  enemies.reset(clockElapsed);
  sim.returnToMenu();
});
document.getElementById('btn-retry').addEventListener('click', () => {
  audio.ensureStarted();
  sim.startGame();
});
document.getElementById('btn-go-menu').addEventListener('click', () => {
  enemies.reset(clockElapsed);
  sim.returnToMenu();
});

btnView.addEventListener('click', toggleCameraView);
btnMute.addEventListener('click', () => {
  audio.ensureStarted();
  const muted = audio.toggleMute();
  btnMute.textContent = muted ? 'Muted' : 'Audio On';
});
btnPause.addEventListener('click', () => {
  if (sim.state === GameState.Playing) sim.pauseGame();
  else if (sim.state === GameState.Paused) sim.resumeGame();
});
btnToggleCam.addEventListener('click', async () => {
  if (exerciseDetector.running) {
    exerciseDetector.stopWebcam();
  } else {
    await exerciseDetector.startWebcam();
  }
});

window.addEventListener('keydown', (e) => {
  if (e.code === 'Space') {
    if (sim.state === GameState.Playing) {
      e.preventDefault();
      exerciseDetector.triggerManualRep();
    }
  } else if (e.code === 'Escape') {
    if (sim.state === GameState.Playing) sim.pauseGame();
    else if (sim.state === GameState.Paused) sim.resumeGame();
  } else if (e.code === 'KeyV') {
    toggleCameraView();
  } else if (e.code === 'KeyM') {
    audio.ensureStarted();
    const muted = audio.toggleMute();
    btnMute.textContent = muted ? 'Muted' : 'Audio On';
  }
});

window.addEventListener('resize', () => {
  camera.aspect = window.innerWidth / window.innerHeight;
  camera.updateProjectionMatrix();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

// === HUD UPDATE ===
function updateHUD() {
  const hpPct = Math.round(sim.health.healthNormalized * 100);
  hudHpVal.textContent = String(Math.ceil(sim.health.currentHealth));
  hudHpBar.style.width = `${hpPct}%`;

  const lumosPct = Math.round(sim.lumos.lumosNormalized * 100);
  hudLumosVal.textContent = `${sim.lumos.lumosRadius.toFixed(1)}m`;
  hudLumosBar.style.width = `${lumosPct}%`;

  hudBanished.textContent = String(sim.score.wraithsBanished);
  hudDifficulty.textContent = `${Math.round(sim.difficulty.difficultyLevel * 100)}%`;

  hudScore.textContent = sim.score.totalScore.toLocaleString();
  hudReps.textContent = String(sim.score.totalReps);
  hudTime.textContent = formatTime(sim.sessionTime);

  const hasCombo = sim.score.currentCombo > 0;
  comboContainer.classList.toggle('active', hasCombo);
  hudComboCount.textContent = `${sim.score.currentCombo} REP STREAK`;
  hudComboMult.textContent = `x${sim.score.comboMultiplier}`;
  hudComboBar.style.width = `${Math.round(sim.score.comboDecayProgress * 100)}%`;

  damageVignette.style.opacity = String(sim.health.vignetteIntensity.toFixed(2));
}

// === MAIN LOOP ===
let lastFrame = performance.now();
let clockElapsed = 0;

renderHistory();
fogRing.reset(sim.lumos.initialRadius);

function animate(now) {
  requestAnimationFrame(animate);
  const dt = Math.min(0.05, (now - lastFrame) / 1000);
  lastFrame = now;

  if (sim.state !== GameState.Paused) {
    clockElapsed += dt;
  }

  // Update simulation
  sim.update(dt, fogRing.isPlayerInFog());

  // Update 3D world
  if (sim.state !== GameState.Paused) {
    const targetFogRadius =
      sim.state === GameState.MainMenu ? 8.5 + Math.sin(clockElapsed * 0.5) * 1.2 : sim.lumos.lumosRadius;
    fogRing.update(dt, clockElapsed, targetFogRadius);

    if (sim.state === GameState.Playing) {
      enemies.update(dt, clockElapsed);
    }

    vfx.update(dt, clockElapsed);
    arena.update(clockElapsed, sim.lumos.lumosNormalized, vfx.currentColor);
    updateCamera(dt);
  }

  audio.update(dt, sim.state === GameState.Playing);
  updateHUD();
  renderer.render(scene, camera);
}

requestAnimationFrame(animate);
