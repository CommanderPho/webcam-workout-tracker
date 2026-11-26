import * as THREE from 'three';

/**
 * Ports LumosAura, LumosBlastVFX, and ComboStreakVFX.
 * Drives the central dynamic Lumos point light, ambient floating aura motes,
 * and rep-triggered radial particle blasts scaled by combo multiplier.
 */
export class LumosVFX {
  constructor(scene, simulation) {
    this.scene = scene;
    this.sim = simulation;

    this.highColor = new THREE.Color(0xffe066);
    this.medColor = new THREE.Color(0x66a3ff);
    this.lowColor = new THREE.Color(0xd92626);
    this.currentColor = this.highColor.clone();

    this.repPulseTimer = 0;
    this.repPulseDuration = 0.35;
    this.repPulsePeak = 0;

    // Central Lumos PointLight
    this.lumosLight = new THREE.PointLight(0xffe066, 4.0, 22, 1.3);
    this.lumosLight.position.set(0, 2.0, 0);
    this.scene.add(this.lumosLight);

    // Expanding shockwave ring mesh on rep
    const waveGeo = new THREE.RingGeometry(0.85, 1.0, 48);
    waveGeo.rotateX(-Math.PI / 2);
    this.waveMat = new THREE.MeshBasicMaterial({
      color: 0xffe066,
      transparent: true,
      opacity: 0,
      side: THREE.DoubleSide,
      depthWrite: false,
      blending: THREE.AdditiveBlending,
    });
    this.shockwave = new THREE.Mesh(waveGeo, this.waveMat);
    this.shockwave.position.y = 0.08;
    this.scene.add(this.shockwave);
    this.waveProgress = 1;

    this._initParticles();

    // Subscribe to rep & combo events
    this.sim.bus.on('repCompleted', ({ multiplier }) => this._onRep(multiplier));
    this.sim.bus.on('enemyDeath', ({ position }) => this._burstAt(position, 18, 0xffe066));
  }

  _initParticles() {
    this.maxParticles = 260;
    this.particles = [];
    this.positions = new Float32Array(this.maxParticles * 3);
    this.colors = new Float32Array(this.maxParticles * 3);

    for (let i = 0; i < this.maxParticles; i++) {
      this.particles.push({
        alive: false,
        x: 0,
        y: -100,
        z: 0,
        vx: 0,
        vy: 0,
        vz: 0,
        life: 0,
        maxLife: 1,
        r: 1,
        g: 0.9,
        b: 0.4,
      });
      this.positions[i * 3 + 1] = -100;
    }

    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(this.positions, 3));
    geo.setAttribute('color', new THREE.BufferAttribute(this.colors, 3));

    const mat = new THREE.PointsMaterial({
      size: 0.22,
      vertexColors: true,
      transparent: true,
      opacity: 0.9,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
    });

    this.points = new THREE.Points(geo, mat);
    this.points.frustumCulled = false;
    this.scene.add(this.points);
    this._ambientAccumulator = 0;
  }

  _spawnParticle(x, y, z, vx, vy, vz, maxLife, color) {
    const p = this.particles.find((pt) => !pt.alive);
    if (!p) return;
    p.alive = true;
    p.x = x;
    p.y = y;
    p.z = z;
    p.vx = vx;
    p.vy = vy;
    p.vz = vz;
    p.life = 0;
    p.maxLife = maxLife;
    p.r = color.r;
    p.g = color.g;
    p.b = color.b;
  }

  _onRep(multiplier) {
    this.repPulseTimer = this.repPulseDuration;
    this.repPulsePeak = 4.5 * Math.min(multiplier, 3.5);
    this.waveProgress = 0;

    // Radial Lumos blast particles
    const burstCount = Math.min(70, Math.round(22 * Math.min(multiplier, 3.5)));
    const c = multiplier >= 3 ? this.highColor : new THREE.Color(0xfff1a8);
    for (let i = 0; i < burstCount; i++) {
      const theta = Math.random() * Math.PI * 2;
      const phi = (Math.random() - 0.25) * Math.PI * 0.55;
      const speed = 2.4 + Math.random() * (3.5 + multiplier * 0.6);
      this._spawnParticle(
        (Math.random() - 0.5) * 0.3,
        1.1 + (Math.random() - 0.5) * 0.3,
        (Math.random() - 0.5) * 0.3,
        Math.cos(theta) * Math.cos(phi) * speed,
        Math.sin(phi) * speed + 1.2,
        Math.sin(theta) * Math.cos(phi) * speed,
        0.7 + Math.random() * 0.45,
        c
      );
    }
  }

  _burstAt(pos, count, hex) {
    const c = new THREE.Color(hex);
    for (let i = 0; i < count; i++) {
      const theta = Math.random() * Math.PI * 2;
      const speed = 1.2 + Math.random() * 2.2;
      this._spawnParticle(
        pos.x,
        1.0 + Math.random() * 0.6,
        pos.z,
        Math.cos(theta) * speed,
        1.0 + Math.random() * 1.8,
        Math.sin(theta) * speed,
        0.6 + Math.random() * 0.4,
        c
      );
    }
  }

  update(dt, elapsed) {
    const lumosNorm = this.sim.lumos.lumosNormalized;
    const radius = this.sim.lumos.lumosRadius;

    // Color shift: high gold -> med blue -> low red
    if (lumosNorm > 0.5) {
      this.currentColor.copy(this.medColor).lerp(this.highColor, (lumosNorm - 0.5) * 2);
    } else if (lumosNorm > 0.2) {
      this.currentColor.copy(this.lowColor).lerp(this.medColor, (lumosNorm - 0.2) / 0.3);
    } else {
      this.currentColor.copy(this.lowColor);
    }

    // Pulse decay
    let pulse = 0;
    if (this.repPulseTimer > 0) {
      this.repPulseTimer = Math.max(0, this.repPulseTimer - dt);
      pulse = this.repPulsePeak * (this.repPulseTimer / this.repPulseDuration);
    }

    const flicker = Math.sin(elapsed * 3.4) * 0.22;
    this.lumosLight.color.copy(this.currentColor);
    this.lumosLight.intensity = 1.6 + lumosNorm * 5.0 + pulse + flicker;
    this.lumosLight.distance = Math.max(4, radius * 2.2);

    // Shockwave ring expansion
    if (this.waveProgress < 1) {
      this.waveProgress = Math.min(1, this.waveProgress + dt * 1.8);
      const scale = 0.8 + this.waveProgress * Math.max(4, radius * 0.95);
      this.shockwave.scale.set(scale, 1, scale);
      this.waveMat.color.copy(this.currentColor);
      this.waveMat.opacity = (1 - this.waveProgress) * 0.65;
    } else {
      this.waveMat.opacity = 0;
    }

    // Ambient aura motes
    const emitRate = 10 + lumosNorm * 35 + (this.sim.score.currentCombo >= 3 ? 20 : 0);
    this._ambientAccumulator += emitRate * dt;
    while (this._ambientAccumulator >= 1) {
      this._ambientAccumulator -= 1;
      const a = Math.random() * Math.PI * 2;
      const r = Math.random() * 0.7;
      this._spawnParticle(
        Math.cos(a) * r,
        0.5 + Math.random() * 0.9,
        Math.sin(a) * r,
        (Math.random() - 0.5) * 0.4,
        0.55 + Math.random() * 0.7,
        (Math.random() - 0.5) * 0.4,
        1.1 + Math.random() * 0.6,
        this.currentColor
      );
    }

    // Update particle buffer
    for (let i = 0; i < this.maxParticles; i++) {
      const p = this.particles[i];
      if (!p.alive) {
        this.positions[i * 3 + 1] = -100;
        continue;
      }
      p.life += dt;
      if (p.life >= p.maxLife) {
        p.alive = false;
        this.positions[i * 3 + 1] = -100;
        continue;
      }
      p.x += p.vx * dt;
      p.y += p.vy * dt;
      p.z += p.vz * dt;
      p.vx *= 0.97;
      p.vz *= 0.97;

      const fade = 1 - p.life / p.maxLife;
      this.positions[i * 3] = p.x;
      this.positions[i * 3 + 1] = p.y;
      this.positions[i * 3 + 2] = p.z;
      this.colors[i * 3] = p.r * fade;
      this.colors[i * 3 + 1] = p.g * fade;
      this.colors[i * 3 + 2] = p.b * fade;
    }

    this.points.geometry.attributes.position.needsUpdate = true;
    this.points.geometry.attributes.color.needsUpdate = true;
  }
}
