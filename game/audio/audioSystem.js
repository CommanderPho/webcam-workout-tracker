/**
 * Procedural Web Audio synthesizer porting AudioManager.cs & MusicController.cs.
 * Zero external audio files required; lazily initializes on first user gesture.
 */
export class AudioSystem {
  constructor(simulation) {
    this.sim = simulation;
    this.ctx = null;
    this.masterGain = null;
    this.bassGain = null;
    this.tensionGain = null;
    this.muted = false;
    this.initialized = false;
    this.currentIntensity = 0;

    this.sim.bus.on('repCompleted', () => this.playRepComplete());
    this.sim.bus.on('comboChanged', ({ combo, tierUp }) => {
      if (combo > 0 && tierUp) this.playComboUp();
    });
    this.sim.bus.on('damageTaken', () => this.playDamage());
    this.sim.bus.on('enemyDeath', () => this.playEnemyDeath());
    this.sim.bus.on('gameStateChanged', (state) => {
      if (state === 'GameOver') this.playGameOver();
    });
  }

  ensureStarted() {
    if (!this.initialized) {
      const AudioCtx = window.AudioContext || window.webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
      this.masterGain = this.ctx.createGain();
      this.masterGain.gain.value = this.muted ? 0 : 0.7;
      this.masterGain.connect(this.ctx.destination);
      this._startAmbientDrone();
      this.initialized = true;
    }
    if (this.ctx && this.ctx.state === 'suspended') {
      this.ctx.resume();
    }
  }

  setMuted(muted) {
    this.muted = muted;
    if (this.masterGain && this.ctx) {
      this.masterGain.gain.setTargetAtTime(muted ? 0 : 0.7, this.ctx.currentTime, 0.05);
    }
  }

  toggleMute() {
    this.setMuted(!this.muted);
    return this.muted;
  }

  _startAmbientDrone() {
    // Bass drone (55 Hz + sub-octave 27.5 Hz)
    this.bassGain = this.ctx.createGain();
    this.bassGain.gain.value = 0.07;
    this.bassGain.connect(this.masterGain);

    const bassOsc = this.ctx.createOscillator();
    bassOsc.type = 'sine';
    bassOsc.frequency.value = 55;
    bassOsc.connect(this.bassGain);
    bassOsc.start();

    const subOsc = this.ctx.createOscillator();
    subOsc.type = 'triangle';
    subOsc.frequency.value = 82.5;
    const subGain = this.ctx.createGain();
    subGain.gain.value = 0.35;
    subOsc.connect(subGain);
    subGain.connect(this.bassGain);
    subOsc.start();

    // Tension layer (330 Hz filtered sine modulated by danger + combo)
    this.tensionGain = this.ctx.createGain();
    this.tensionGain.gain.value = 0.0;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 620;
    filter.connect(this.tensionGain);
    this.tensionGain.connect(this.masterGain);

    const tensionOsc = this.ctx.createOscillator();
    tensionOsc.type = 'sawtooth';
    tensionOsc.frequency.value = 165;
    tensionOsc.connect(filter);
    tensionOsc.start();
  }

  update(dt, isPlaying) {
    if (!this.initialized || !this.ctx || !this.tensionGain) return;
    let target = 0;
    if (isPlaying) {
      target = 0.2;
      target += (1 - this.sim.lumos.lumosNormalized) * 0.45;
      if (this.sim.score.currentCombo > 0) {
        target += Math.min(1, this.sim.score.comboMultiplier / 8) * 0.3;
      }
    }
    this.currentIntensity += (Math.min(1, target) - this.currentIntensity) * Math.min(1, dt * 1.5);
    this.tensionGain.gain.setTargetAtTime(this.currentIntensity * 0.06, this.ctx.currentTime, 0.1);
    this.bassGain.gain.setTargetAtTime(isPlaying ? 0.08 : 0.03, this.ctx.currentTime, 0.15);
  }

  playRepComplete() {
    if (!this.initialized || !this.ctx) return;
    const now = this.ctx.currentTime;
    const dur = 0.18;

    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(0.28, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + dur);
    gain.connect(this.masterGain);

    const osc1 = this.ctx.createOscillator();
    osc1.type = 'sine';
    osc1.frequency.setValueAtTime(880, now);
    osc1.connect(gain);
    osc1.start(now);
    osc1.stop(now + dur);

    const osc2 = this.ctx.createOscillator();
    osc2.type = 'sine';
    osc2.frequency.setValueAtTime(1760, now);
    const hGain = this.ctx.createGain();
    hGain.gain.value = 0.3;
    osc2.connect(hGain);
    hGain.connect(gain);
    osc2.start(now);
    osc2.stop(now + dur);
  }

  playComboUp() {
    this._playChirp(440, 1320, 0.22, 0.24);
  }

  playEnemyDeath() {
    this._playChirp(820, 220, 0.28, 0.18);
  }

  playGameOver() {
    this._playChirp(520, 95, 0.95, 0.3);
  }

  playDamage() {
    if (!this.initialized || !this.ctx) return;
    const now = this.ctx.currentTime;
    const dur = 0.16;
    const bufferSize = Math.floor(this.ctx.sampleRate * dur);
    const buffer = this.ctx.createBuffer(1, bufferSize, this.ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < bufferSize; i++) {
      const env = Math.pow(1 - i / bufferSize, 3);
      data[i] = (Math.random() * 2 - 1) * env;
    }

    const src = this.ctx.createBufferSource();
    src.buffer = buffer;

    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.value = 700;

    const gain = this.ctx.createGain();
    gain.gain.value = 0.38;

    src.connect(filter);
    filter.connect(gain);
    gain.connect(this.masterGain);
    src.start(now);
  }

  _playChirp(startFreq, endFreq, duration, volume) {
    if (!this.initialized || !this.ctx) return;
    const now = this.ctx.currentTime;

    const osc = this.ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(startFreq, now);
    osc.frequency.exponentialRampToValueAtTime(Math.max(20, endFreq), now + duration);

    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(volume, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + duration);

    osc.connect(gain);
    gain.connect(this.masterGain);
    osc.start(now);
    osc.stop(now + duration);
  }
}
