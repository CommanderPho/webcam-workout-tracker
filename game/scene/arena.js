import * as THREE from 'three';

/**
 * Procedurally builds the dark rune arena: circular floor, 3 dashed emissive
 * rune rings, center platform + player Lumos crystal, 8 ruined pillars with
 * dim violet lights, moonlight, and dark exponential fog.
 */
export class ArenaBuilder {
  constructor(scene) {
    this.scene = scene;
    this.group = new THREE.Group();
    this.group.name = 'Arena';
    this.arenaRadius = 12;
    this.pillarCount = 8;
    this.pillarHeight = 4.2;
    this.pillarRadius = 0.32;
    this.playerCrystal = null;
    this.runeMaterials = [];

    this._buildFloor();
    this._buildPillars();
    this._buildPlayerBeacon();
    this._setupLighting();

    this.scene.add(this.group);
  }

  _buildFloor() {
    // Extended outer ground so nothing floats in void when fog retreats to 20m
    const outerGeo = new THREE.CircleGeometry(34, 64);
    const outerMat = new THREE.MeshStandardMaterial({
      color: 0x09070f,
      roughness: 0.92,
      metalness: 0.1,
    });
    const outerFloor = new THREE.Mesh(outerGeo, outerMat);
    outerFloor.rotation.x = -Math.PI / 2;
    outerFloor.position.y = -0.06;
    outerFloor.receiveShadow = true;
    this.group.add(outerFloor);

    // Main circular arena stone disc
    const floorGeo = new THREE.CylinderGeometry(this.arenaRadius, this.arenaRadius + 0.3, 0.1, 64);
    const floorMat = new THREE.MeshStandardMaterial({
      color: 0x140f1f,
      roughness: 0.35,
      metalness: 0.3,
    });
    const floor = new THREE.Mesh(floorGeo, floorMat);
    floor.position.y = -0.05;
    floor.receiveShadow = true;
    this.group.add(floor);

    // 3 concentric dashed emissive rune rings
    const runeColor = new THREE.Color(0x5a2ca0);
    for (let ringIdx = 0; ringIdx < 3; ringIdx++) {
      const ringRadius = this.arenaRadius * (0.3 + ringIdx * 0.22);
      const width = 0.06 + ringIdx * 0.025;
      this._createRuneRing(ringRadius, width, runeColor);
    }

    // Center rune platform
    const centerGeo = new THREE.CylinderGeometry(1.05, 1.15, 0.05, 32);
    const centerMat = new THREE.MeshStandardMaterial({
      color: 0x2a1647,
      emissive: 0x4c1d95,
      emissiveIntensity: 0.55,
      roughness: 0.4,
      metalness: 0.4,
    });
    const centerPlatform = new THREE.Mesh(centerGeo, centerMat);
    centerPlatform.position.y = 0.025;
    this.group.add(centerPlatform);
    this.runeMaterials.push(centerMat);
  }

  _createRuneRing(radius, width, color) {
    const segments = 32;
    const angleStep = (Math.PI * 2) / segments;
    const segLen = radius * angleStep * 0.72;
    const geo = new THREE.BoxGeometry(width, 0.015, segLen);
    const mat = new THREE.MeshStandardMaterial({
      color,
      emissive: color,
      emissiveIntensity: 0.8,
      roughness: 0.3,
    });
    this.runeMaterials.push(mat);

    for (let i = 0; i < segments; i += 2) {
      const angle = i * angleStep;
      const mesh = new THREE.Mesh(geo, mat);
      mesh.position.set(Math.cos(angle) * radius, 0.015, Math.sin(angle) * radius);
      mesh.rotation.y = -angle;
      this.group.add(mesh);
    }
  }

  _buildPillars() {
    const angleStep = (Math.PI * 2) / this.pillarCount;
    const pillarMat = new THREE.MeshStandardMaterial({
      color: 0x1b1526,
      roughness: 0.85,
      metalness: 0.15,
    });

    // Deterministic subtle ruin tilts
    const tilts = [
      [0.04, -0.03],
      [-0.05, 0.02],
      [0.02, 0.05],
      [-0.03, -0.04],
      [0.05, 0.01],
      [-0.02, 0.04],
      [0.03, -0.05],
      [-0.04, -0.02],
    ];

    for (let i = 0; i < this.pillarCount; i++) {
      const angle = i * angleStep;
      const radius = this.arenaRadius * 0.85;
      const height = this.pillarHeight * (i % 3 === 0 ? 0.82 : 1.0);

      const pillarGroup = new THREE.Group();
      pillarGroup.position.set(Math.cos(angle) * radius, 0, Math.sin(angle) * radius);
      pillarGroup.rotation.set(tilts[i][0], angle, tilts[i][1]);

      const shaft = new THREE.Mesh(
        new THREE.CylinderGeometry(this.pillarRadius * 0.9, this.pillarRadius * 1.1, height, 10),
        pillarMat
      );
      shaft.position.y = height * 0.5;
      shaft.castShadow = true;
      shaft.receiveShadow = true;
      pillarGroup.add(shaft);

      // Base plinth
      const plinth = new THREE.Mesh(
        new THREE.BoxGeometry(this.pillarRadius * 2.8, 0.35, this.pillarRadius * 2.8),
        pillarMat
      );
      plinth.position.y = 0.175;
      pillarGroup.add(plinth);

      // Glowing rune band + dim point light on every other pillar
      if (i % 2 === 0) {
        const band = new THREE.Mesh(
          new THREE.CylinderGeometry(this.pillarRadius * 0.98, this.pillarRadius * 0.98, 0.12, 10),
          new THREE.MeshBasicMaterial({ color: 0x8b5cf6 })
        );
        band.position.y = height * 0.72;
        pillarGroup.add(band);

        const light = new THREE.PointLight(0x7c3aed, 1.2, 6.5, 2);
        light.position.set(0, height * 0.75, 0);
        pillarGroup.add(light);
      }

      this.group.add(pillarGroup);
    }
  }

  _buildPlayerBeacon() {
    // Translucent floating Lumos crystal at center so player position reads clearly in 3rd-person
    const beaconGroup = new THREE.Group();
    beaconGroup.position.set(0, 1.15, 0);

    const crystalGeo = new THREE.OctahedronGeometry(0.28, 0);
    const crystalMat = new THREE.MeshStandardMaterial({
      color: 0xffdf6b,
      emissive: 0xffcc33,
      emissiveIntensity: 1.4,
      roughness: 0.15,
      metalness: 0.2,
    });
    this.playerCrystal = new THREE.Mesh(crystalGeo, crystalMat);
    beaconGroup.add(this.playerCrystal);

    // Subtle orbiting ring around crystal
    const haloGeo = new THREE.TorusGeometry(0.46, 0.025, 8, 32);
    const haloMat = new THREE.MeshBasicMaterial({
      color: 0xffe58f,
      transparent: true,
      opacity: 0.65,
    });
    this.playerHalo = new THREE.Mesh(haloGeo, haloMat);
    this.playerHalo.rotation.x = Math.PI / 2.3;
    beaconGroup.add(this.playerHalo);

    this.beaconGroup = beaconGroup;
    this.group.add(beaconGroup);
  }

  _setupLighting() {
    this.scene.background = new THREE.Color(0x05030b);
    this.scene.fog = new THREE.FogExp2(0x0b0514, 0.026);

    const ambient = new THREE.AmbientLight(0x231738, 0.85);
    this.scene.add(ambient);

    const moonLight = new THREE.DirectionalLight(0x6357a6, 0.55);
    moonLight.position.set(10, 18, -10);
    this.scene.add(moonLight);
  }

  setFirstPersonMode(isFirstPerson) {
    if (this.beaconGroup) {
      this.beaconGroup.visible = !isFirstPerson;
    }
  }

  update(elapsed, lumosNormalized, lumosColor) {
    if (this.playerCrystal) {
      this.playerCrystal.rotation.y = elapsed * 1.1;
      this.playerCrystal.position.y = Math.sin(elapsed * 2.2) * 0.08;
      this.playerCrystal.material.color.copy(lumosColor);
      this.playerCrystal.material.emissive.copy(lumosColor);
      this.playerCrystal.material.emissiveIntensity = 0.6 + lumosNormalized * 1.4;
    }
    if (this.playerHalo) {
      this.playerHalo.rotation.z = elapsed * 0.9;
      this.playerHalo.material.color.copy(lumosColor);
    }
  }
}
