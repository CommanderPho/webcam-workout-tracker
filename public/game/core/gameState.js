/**
 * Core simulation layer for Lumos (browser 3D port).
 * Ports GameManager, ScoreManager, LumosManager, DifficultyManager, and PlayerHealth
 * from the Unity Quest 2 project with a lightweight event emitter.
 */

export const GameState = Object.freeze({
  MainMenu: 'MainMenu',
  Countdown: 'Countdown',
  Playing: 'Playing',
  Paused: 'Paused',
  GameOver: 'GameOver',
});

export class EventBus {
  constructor() {
    this._listeners = new Map();
  }

  on(event, fn) {
    if (!this._listeners.has(event)) this._listeners.set(event, new Set());
    this._listeners.get(event).add(fn);
    return () => this.off(event, fn);
  }

  off(event, fn) {
    const set = this._listeners.get(event);
    if (set) set.delete(fn);
  }

  emit(event, payload) {
    const set = this._listeners.get(event);
    if (!set) return;
    for (const fn of set) {
      fn(payload);
    }
  }
}

export class DifficultyManager {
  constructor(bus) {
    this.bus = bus;
    this.gentlePhaseSeconds = 120;
    this.decayRateScaling = 1.5;
    this.spawnRateScaling = 2.0;
    this.enemySpeedScaling = 1.3;
    this.enemyDamageScaling = 1.5;
    this.difficultyLevel = 0;
  }

  get decayRateMultiplier() {
    return 1 + this.difficultyLevel * this.decayRateScaling;
  }

  get spawnRateMultiplier() {
    return 1 + this.difficultyLevel * this.spawnRateScaling;
  }

  get enemySpeedMultiplier() {
    return 1 + this.difficultyLevel * this.enemySpeedScaling;
  }

  get enemyDamageMultiplier() {
    return 1 + this.difficultyLevel * this.enemyDamageScaling;
  }

  reset() {
    this.difficultyLevel = 0;
    this.bus.emit('difficultyChanged', this.difficultyLevel);
  }

  update(sessionTime) {
    const prev = this.difficultyLevel;
    if (sessionTime < this.gentlePhaseSeconds) {
      this.difficultyLevel = (sessionTime / this.gentlePhaseSeconds) * 0.3;
    } else {
      const excess = sessionTime - this.gentlePhaseSeconds;
      const steepFactor = 1 - Math.exp(-excess / 300);
      this.difficultyLevel = 0.3 + steepFactor * 0.7;
    }
    this.difficultyLevel = Math.max(0, Math.min(1, this.difficultyLevel));
    if (Math.abs(this.difficultyLevel - prev) > 0.01) {
      this.bus.emit('difficultyChanged', this.difficultyLevel);
    }
  }
}

export class ScoreManager {
  constructor(bus) {
    this.bus = bus;
    this.comboDecayTime = 3.0;
    this.comboThresholds = [3, 6, 10, 15];
    this.comboMultipliers = [1, 2, 3, 5, 8];

    this.totalScore = 0;
    this.currentCombo = 0;
    this.maxCombo = 0;
    this.comboMultiplier = 1;
    this.totalReps = 0;
    this.timeSinceLastRep = 0;
    this.wraithsBanished = 0;
  }

  get comboDecayProgress() {
    if (this.currentCombo <= 0) return 0;
    return Math.max(0, 1 - this.timeSinceLastRep / this.comboDecayTime);
  }

  reset() {
    this.totalScore = 0;
    this.totalReps = 0;
    this.maxCombo = 0;
    this.wraithsBanished = 0;
    this._resetCombo();
    this.bus.emit('scoreChanged', this.totalScore);
  }

  update(dt) {
    if (this.currentCombo > 0) {
      this.timeSinceLastRep += dt;
      if (this.timeSinceLastRep >= this.comboDecayTime) {
        this._resetCombo();
      }
    }
  }

  registerRep(basePoints = 100, lumosGain = 0.5, lumosManager = null) {
    const prevMult = this.comboMultiplier;
    this.currentCombo += 1;
    if (this.currentCombo > this.maxCombo) this.maxCombo = this.currentCombo;
    this.timeSinceLastRep = 0;
    this._updateComboMultiplier();

    const pointsEarned = Math.round(basePoints * this.comboMultiplier);
    this.totalScore += pointsEarned;
    this.totalReps += 1;

    this.bus.emit('comboChanged', {
      combo: this.currentCombo,
      multiplier: this.comboMultiplier,
      tierUp: this.comboMultiplier > prevMult,
    });
    this.bus.emit('scoreChanged', this.totalScore);
    this.bus.emit('repCompleted', {
      points: pointsEarned,
      multiplier: this.comboMultiplier,
      combo: this.currentCombo,
      totalReps: this.totalReps,
    });

    if (lumosManager) {
      lumosManager.addLumosEnergy(lumosGain * this.comboMultiplier);
    }
  }

  registerWraithBanished() {
    this.wraithsBanished += 1;
    const bonus = Math.round(50 * this.comboMultiplier);
    this.totalScore += bonus;
    this.bus.emit('scoreChanged', this.totalScore);
    this.bus.emit('wraithBanished', { count: this.wraithsBanished, bonus });
  }

  _resetCombo() {
    this.currentCombo = 0;
    this.comboMultiplier = 1;
    this.timeSinceLastRep = 0;
    this.bus.emit('comboChanged', { combo: 0, multiplier: 1, tierUp: false });
  }

  _updateComboMultiplier() {
    let idx = 0;
    for (let i = 0; i < this.comboThresholds.length; i++) {
      if (this.currentCombo >= this.comboThresholds[i]) idx = i + 1;
    }
    idx = Math.min(idx, this.comboMultipliers.length - 1);
    this.comboMultiplier = this.comboMultipliers[idx];
  }
}

export class LumosManager {
  constructor(bus) {
    this.bus = bus;
    this.initialRadius = 8.0;
    this.maxRadius = 20.0;
    this.minRadius = 0.0;
    this.baseDecayRate = 0.15;

    this.lumosRadius = this.initialRadius;
    this.currentDecayRate = this.baseDecayRate;
  }

  get lumosNormalized() {
    return Math.max(
      0,
      Math.min(1, (this.lumosRadius - this.minRadius) / (this.maxRadius - this.minRadius))
    );
  }

  reset() {
    this.lumosRadius = this.initialRadius;
    this.currentDecayRate = this.baseDecayRate;
    this.bus.emit('lumosChanged', {
      radius: this.lumosRadius,
      normalized: this.lumosNormalized,
    });
  }

  update(dt, difficultyManager, onDepleted) {
    const mult = difficultyManager ? difficultyManager.decayRateMultiplier : 1;
    this.lumosRadius -= this.currentDecayRate * mult * dt;
    this.lumosRadius = Math.max(this.minRadius, Math.min(this.maxRadius, this.lumosRadius));

    this.bus.emit('lumosChanged', {
      radius: this.lumosRadius,
      normalized: this.lumosNormalized,
    });

    if (this.lumosRadius <= this.minRadius) {
      this.bus.emit('lumosDepleted');
      if (onDepleted) onDepleted();
    }
  }

  addLumosEnergy(energy) {
    this.lumosRadius = Math.max(
      this.minRadius,
      Math.min(this.maxRadius, this.lumosRadius + energy)
    );
    this.bus.emit('lumosEnergyAdded', { energy, radius: this.lumosRadius });
    this.bus.emit('lumosChanged', {
      radius: this.lumosRadius,
      normalized: this.lumosNormalized,
    });
  }
}

export class PlayerHealth {
  constructor(bus) {
    this.bus = bus;
    this.maxHealth = 100;
    this.comboHealRate = 2.0; // HP/sec while combo active
    this.fogDamagePerSecond = 5.0;
    this.damageVignetteIntensity = 0.65;
    this.damageVignetteFadeSpeed = 2.0;

    this.currentHealth = this.maxHealth;
    this.vignetteIntensity = 0;
  }

  get healthNormalized() {
    return this.currentHealth / this.maxHealth;
  }

  get isAlive() {
    return this.currentHealth > 0;
  }

  reset() {
    this.currentHealth = this.maxHealth;
    this.vignetteIntensity = 0;
    this.bus.emit('healthChanged', {
      current: this.currentHealth,
      max: this.maxHealth,
      normalized: this.healthNormalized,
    });
  }

  update(dt, scoreManager, isPlayerInFog, onDeath) {
    if (!this.isAlive) return;

    if (scoreManager && scoreManager.currentCombo > 0 && this.currentHealth < this.maxHealth) {
      this.currentHealth = Math.min(this.maxHealth, this.currentHealth + this.comboHealRate * dt);
      this.bus.emit('healthChanged', {
        current: this.currentHealth,
        max: this.maxHealth,
        normalized: this.healthNormalized,
      });
    }

    if (isPlayerInFog) {
      this.takeDamage(this.fogDamagePerSecond * dt, onDeath, true);
    }

    if (this.vignetteIntensity > 0) {
      this.vignetteIntensity = Math.max(0, this.vignetteIntensity - this.damageVignetteFadeSpeed * dt);
    }
  }

  takeDamage(amount, onDeath, isContinuous = false) {
    if (!this.isAlive || amount <= 0) return;
    this.currentHealth = Math.max(0, this.currentHealth - amount);
    this.vignetteIntensity = isContinuous
      ? Math.max(this.vignetteIntensity, 0.35)
      : this.damageVignetteIntensity;

    if (!isContinuous) {
      this.bus.emit('damageTaken', amount);
    }
    this.bus.emit('healthChanged', {
      current: this.currentHealth,
      max: this.maxHealth,
      normalized: this.healthNormalized,
    });

    if (this.currentHealth <= 0) {
      this.bus.emit('playerDeath');
      if (onDeath) onDeath();
    }
  }
}

export class GameSimulation {
  constructor() {
    this.bus = new EventBus();
    this.difficulty = new DifficultyManager(this.bus);
    this.score = new ScoreManager(this.bus);
    this.lumos = new LumosManager(this.bus);
    this.health = new PlayerHealth(this.bus);

    this.state = GameState.MainMenu;
    this.countdownDuration = 3.0;
    this.countdownTimer = 0;
    this.sessionTime = 0;
    this.gameOverReason = '';
  }

  startGame() {
    this.sessionTime = 0;
    this.countdownTimer = this.countdownDuration;
    this.gameOverReason = '';
    this.score.reset();
    this.lumos.reset();
    this.difficulty.reset();
    this.health.reset();
    this._setState(GameState.Countdown);
  }

  pauseGame() {
    if (this.state !== GameState.Playing) return;
    this._setState(GameState.Paused);
  }

  resumeGame() {
    if (this.state !== GameState.Paused) return;
    this._setState(GameState.Playing);
  }

  returnToMenu() {
    this._setState(GameState.MainMenu);
  }

  triggerGameOver(reason = 'The fog consumed you.') {
    if (this.state !== GameState.Playing) return;
    this.gameOverReason = reason;
    this._setState(GameState.GameOver);
  }

  registerRep(basePoints = 100, lumosGain = 0.5) {
    if (this.state !== GameState.Playing) return;
    this.score.registerRep(basePoints, lumosGain, this.lumos);
  }

  update(dt, isPlayerInFog = false) {
    if (this.state === GameState.Countdown) {
      this.countdownTimer -= dt;
      this.bus.emit('countdownTick', Math.max(0, this.countdownTimer));
      if (this.countdownTimer <= 0) {
        this.countdownTimer = 0;
        this._setState(GameState.Playing);
      }
      return;
    }

    if (this.state !== GameState.Playing) return;

    this.sessionTime += dt;
    this.difficulty.update(this.sessionTime);
    this.score.update(dt);
    this.lumos.update(dt, this.difficulty, () => {
      this.triggerGameOver('Your Lumos light faded completely.');
    });
    this.health.update(dt, this.score, isPlayerInFog, () => {
      this.triggerGameOver('Shadow Wraiths overwhelmed you.');
    });
  }

  _setState(next) {
    if (this.state === next) return;
    this.state = next;
    this.bus.emit('gameStateChanged', next);
  }
}
