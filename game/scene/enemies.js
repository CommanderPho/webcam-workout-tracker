import * as THREE from 'three';

/**
 * Ports EnemyPool, EnemySpawner, EnemyBase, and ShadowWraith.
 * Procedural dark humanoid silhouettes with glowing red eyes emerge from the fog,
 * shuffle toward the center, take Lumos dissolve damage inside the safe zone,
 * and deal cooldown-gated contact damage when reaching the player.
 */
class ShadowWraith {
  constructor() {
    this.group = new THREE.Group();
    this.group.visible = false;

    this.bodyMat = new THREE.MeshStandardMaterial({
      color: 0x12081c,
      emissive: 0x000000,
      roughness: 0.7,
      transparent: true,
      opacity: 1,
    });
    this.eyeMat = new THREE.MeshBasicMaterial({
      color: 0xff2233,
      transparent: true,
      opacity: 1,
    });

    // Body (capsule)
    const body = new THREE.Mesh(new THREE.CapsuleGeometry(0.28, 0.9, 6, 12), this.bodyMat);
    body.position.y = 0.95;
    this.group.add(body);

    // Head (sphere)
    const head = new THREE.Mesh(new THREE.SphereGeometry(0.22, 12, 10), this.bodyMat);
    head.position.y = 1.78;
    this.group.add(head);

    // Glowing red eyes
    const eyeGeo = new THREE.SphereGeometry(0.045, 8, 8);
    const leftEye = new THREE.Mesh(eyeGeo, this.eyeMat);
    leftEye.position.set(-0.08, 1.82, 0.18);
    const rightEye = new THREE.Mesh(eyeGeo, this.eyeMat);
    rightEye.position.set(0.08, 1.82, 0.18);
    this.group.add(leftEye, rightEye);

    this.active = false;
    this.isDying = false;
    this.maxHealth = 80;
    this.currentHealth = 80;
    this.moveSpeed = 1.25;
    this.contactDamage = 8;
    this.contactCooldown = 1.5;
    this.lumosDamagePerSec = 55;
    this.dissolveSpeed = 2.2;
    this.dissolveProgress = 0;
    this.lastContactTime = -10;
    this.spawnTime = 0;
    this.bobPhase = Math.random() * Math.PI * 2;
  }

  activate(spawnPos, elapsed) {
    this.group.position.copy(spawnPos);
    this.group.rotation.set(0, 0, 0);
    this.group.scale.set(1, 1, 1);
    this.group.visible = true;

    this.active = true;
    this.isDying = false;
    this.currentHealth = this.maxHealth;
    this.dissolveProgress = 0;
    this.lastContactTime = -this.contactCooldown;
    this.spawnTime = elapsed;

    this.bodyMat.opacity = 1;
    this.bodyMat.emissive.setHex(0x000000);
    this.eyeMat.opacity = 1;
  }

  deactivate() {
    this.active = false;
    this.isDying = false;
    this.group.visible = false;
  }
}

export class EnemySystem {
  constructor(scene, simulation, fogRing) {
    this.scene = scene;
    this.sim = simulation;
    this.fogRing = fogRing;

    this.baseSpawnInterval = 4.6;
    this.minSpawnInterval = 1.1;
    this.maxActiveEnemies = 15;
    this.poolSize = 24;
    this.playerContactRadius = 1.05;

    this.group = new THREE.Group();
    this.group.name = 'Enemies';
    this.pool = [];
    this.nextSpawnAt = 0;

    for (let i = 0; i < this.poolSize; i++) {
      const wraith = new ShadowWraith();
      this.pool.push(wraith);
      this.group.add(wraith.group);
    }

    this.scene.add(this.group);
  }

  get activeCount() {
    let count = 0;
    for (const w of this.pool) {
      if (w.active) count++;
    }
    return count;
  }

  reset(elapsed = 0) {
    for (const w of this.pool) {
      w.deactivate();
    }
    this.nextSpawnAt = elapsed + 2.5; // initial grace period
  }

  update(dt, elapsed) {
    // Spawning
    if (elapsed >= this.nextSpawnAt && this.activeCount < this.maxActiveEnemies) {
      this._spawnOne(elapsed);
      const interval = Math.max(
        this.minSpawnInterval,
        this.baseSpawnInterval / this.sim.difficulty.spawnRateMultiplier
      );
      this.nextSpawnAt = elapsed + interval;
    }

    const speedMult = this.sim.difficulty.enemySpeedMultiplier;
    const dmgMult = this.sim.difficulty.enemyDamageMultiplier;

    for (const w of this.pool) {
      if (!w.active) continue;

      if (w.isDying) {
        w.dissolveProgress += w.dissolveSpeed * dt;
        const alpha = Math.max(0, 1 - w.dissolveProgress);
        w.bodyMat.opacity = alpha;
        w.eyeMat.opacity = alpha;
        w.bodyMat.emissive.setHex(0xffc94a);
        w.bodyMat.emissiveIntensity = 1.5;
        w.group.position.y += 0.6 * dt;
        w.group.scale.setScalar(1 + w.dissolveProgress * 0.25);

        if (w.dissolveProgress >= 1) {
          w.deactivate();
        }
        continue;
      }

      // Lumos light damage if inside safe zone
      const dist = Math.hypot(w.group.position.x, w.group.position.z);
      if (dist < this.fogRing.currentRadius) {
        const distFromEdge = this.fogRing.currentRadius - dist;
        const dmgFactor = Math.min(1, distFromEdge / 3.0) + 0.5;
        w.currentHealth -= w.lumosDamagePerSec * dmgFactor * dt;

        // Visual burn feedback
        const burn = 1 - Math.max(0, w.currentHealth / w.maxHealth);
        w.bodyMat.emissive.setRGB(burn * 1.0, burn * 0.75, burn * 0.2);

        if (w.currentHealth <= 0) {
          w.isDying = true;
          w.dissolveProgress = 0;
          this.sim.score.registerWraithBanished();
          this.sim.bus.emit('enemyDeath', { position: w.group.position.clone() });
          continue;
        }
      } else {
        w.bodyMat.emissive.setHex(0x000000);
      }

      // Move toward center (0, 0, 0)
      if (dist > 0.35) {
        const step = w.moveSpeed * speedMult * dt;
        w.group.position.x -= (w.group.position.x / dist) * step;
        w.group.position.z -= (w.group.position.z / dist) * step;
      }

      // Eerie bob & sway facing player
      const age = elapsed - w.spawnTime;
      w.group.position.y = Math.sin(age * 2.4 + w.bobPhase) * 0.1;
      w.group.lookAt(0, w.group.position.y, 0);
      w.group.rotation.z = Math.sin(age * 1.8 + w.bobPhase) * 0.08;

      // Contact damage check
      if (dist <= this.playerContactRadius) {
        if (elapsed - w.lastContactTime >= w.contactCooldown) {
          w.lastContactTime = elapsed;
          this.sim.health.takeDamage(w.contactDamage * dmgMult, () => {
            this.sim.triggerGameOver('Shadow Wraiths overwhelmed you.');
          });
        }
      }
    }
  }

  _spawnOne(elapsed) {
    const wraith = this.pool.find((w) => !w.active);
    if (!wraith) return;
    const pos = this.fogRing.getRandomEdgePosition();
    wraith.activate(pos, elapsed);
  }
}
