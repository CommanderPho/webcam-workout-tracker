import * as THREE from 'three';

const FOG_VERTEX_SHADER = /* glsl */ `
  varying vec2 vUv;
  void main() {
    vUv = uv;
    gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
  }
`;

// Direct GLSL port of Assets/Shaders/FogVolumetric.shader
const FOG_FRAGMENT_SHADER = /* glsl */ `
  uniform vec3 uBaseColor;
  uniform float uBaseAlpha;
  uniform vec3 uEdgeColor;
  uniform float uTime;
  uniform float uScrollSpeed;
  uniform float uNoiseScale;
  uniform float uDensity;
  uniform float uEdgeGlowWidth;
  uniform float uPulseSpeed;
  uniform float uPhaseOffset;

  varying vec2 vUv;

  float hash(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
  }

  float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash(i);
    float b = hash(i + vec2(1.0, 0.0));
    float c = hash(i + vec2(0.0, 1.0));
    float d = hash(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
  }

  float fbm(vec2 p) {
    float val = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 3; i++) {
      val += noise(p) * amp;
      p *= 2.0;
      amp *= 0.5;
    }
    return val;
  }

  void main() {
    vec2 uv = vUv;
    float t = uTime + uPhaseOffset;

    vec2 noiseUV1 = uv * uNoiseScale + vec2(t * uScrollSpeed, 0.0);
    vec2 noiseUV2 = uv * uNoiseScale * 1.5 + vec2(0.0, t * uScrollSpeed * 0.7);

    float combinedNoise = (fbm(noiseUV1) + fbm(noiseUV2)) * 0.5;

    // Thicker at bottom, wispier at top, soft horizontal seam feathering
    float vertGrad = (1.0 - uv.y * 0.65) * smoothstep(1.0, 0.72, uv.y);
    float horizFeather = smoothstep(0.0, 0.14, uv.x) * smoothstep(1.0, 0.86, uv.x);

    float density = combinedNoise * vertGrad * horizFeather * uDensity;
    float pulse = 0.88 + 0.12 * sin(t * uPulseSpeed);
    density *= pulse;

    float edgeFactor = smoothstep(0.0, uEdgeGlowWidth, uv.y);
    vec3 edgeGlow = uEdgeColor * (1.0 - edgeFactor) * 0.65;

    vec3 color = uBaseColor + edgeGlow;
    float alpha = clamp(density * uBaseAlpha, 0.0, 0.92);
    gl_FragColor = vec4(color, alpha);
  }
`;

/**
 * Ports FogController + FogWall + FogVolumetric.shader.
 * Renders a 16-segment cylindrical fog wall ring plus a glowing ground perimeter
 * whose radius smoothly follows LumosManager.lumosRadius.
 */
export class FogRing {
  constructor(scene) {
    this.scene = scene;
    this.segmentCount = 16;
    this.fogHeight = 6.2;
    this.maxFogRadius = 22.0;
    this.minFogRadius = 0.8;
    this.smoothing = 2.4;

    this.baseColor = new THREE.Color(0x28103d);
    this.dangerColor = new THREE.Color(0x8a0f20);
    this.baseEdgeColor = new THREE.Color(0x7c2ae8);
    this.dangerEdgeColor = new THREE.Color(0xff2a3c);

    this.currentRadius = 8.0;
    this.targetRadius = 8.0;

    this.group = new THREE.Group();
    this.group.name = 'FogRing';
    this.walls = [];
    this.materials = [];

    this._createWalls();
    this._createPerimeterRing();

    this.scene.add(this.group);
  }

  _createWalls() {
    const baseWidth = ((2 * Math.PI * 1.0) / this.segmentCount) * 1.45;
    const planeGeo = new THREE.PlaneGeometry(baseWidth, this.fogHeight, 1, 1);
    // Anchor bottom of quad at y = 0
    planeGeo.translate(0, this.fogHeight * 0.5, 0);

    for (let i = 0; i < this.segmentCount; i++) {
      const angle = (i / this.segmentCount) * Math.PI * 2;
      const mat = new THREE.ShaderMaterial({
        vertexShader: FOG_VERTEX_SHADER,
        fragmentShader: FOG_FRAGMENT_SHADER,
        transparent: true,
        depthWrite: false,
        side: THREE.DoubleSide,
        uniforms: {
          uBaseColor: { value: this.baseColor.clone() },
          uBaseAlpha: { value: 0.88 },
          uEdgeColor: { value: this.baseEdgeColor.clone() },
          uTime: { value: 0 },
          uScrollSpeed: { value: 0.14 },
          uNoiseScale: { value: 2.4 },
          uDensity: { value: 1.45 },
          uEdgeGlowWidth: { value: 0.24 },
          uPulseSpeed: { value: 0.8 },
          uPhaseOffset: { value: i * 1.37 },
        },
      });

      const mesh = new THREE.Mesh(planeGeo, mat);
      this.group.add(mesh);
      this.walls.push({ mesh, angle });
      this.materials.push(mat);
    }
  }

  _createPerimeterRing() {
    const ringGeo = new THREE.RingGeometry(0.96, 1.04, 64);
    ringGeo.rotateX(-Math.PI / 2);
    this.perimeterMat = new THREE.MeshBasicMaterial({
      color: 0x9333ea,
      transparent: true,
      opacity: 0.65,
      side: THREE.DoubleSide,
      depthWrite: false,
    });
    this.perimeterRing = new THREE.Mesh(ringGeo, this.perimeterMat);
    this.perimeterRing.position.y = 0.04;
    this.group.add(this.perimeterRing);
  }

  reset(initialRadius = 8.0) {
    this.currentRadius = initialRadius;
    this.targetRadius = initialRadius;
    this._applyPositions(0);
  }

  update(dt, elapsed, targetLumosRadius) {
    this.targetRadius = targetLumosRadius;
    const lerpFactor = Math.min(1, this.smoothing * dt);
    this.currentRadius += (this.targetRadius - this.currentRadius) * lerpFactor;
    this.currentRadius = Math.max(this.minFogRadius, Math.min(this.maxFogRadius, this.currentRadius));

    this._applyPositions(elapsed);
  }

  _applyPositions(elapsed) {
    const dangerFactor = 1 - Math.max(0, Math.min(1, (this.currentRadius - this.minFogRadius) / (this.maxFogRadius * 0.45)));
    const curBase = this.baseColor.clone().lerp(this.dangerColor, dangerFactor);
    const curEdge = this.baseEdgeColor.clone().lerp(this.dangerEdgeColor, dangerFactor);

    for (let i = 0; i < this.walls.length; i++) {
      const { mesh, angle } = this.walls[i];
      mesh.position.set(
        Math.cos(angle) * this.currentRadius,
        0,
        Math.sin(angle) * this.currentRadius
      );
      mesh.lookAt(0, 0, 0);
      // Scale segment width proportionally so ring always stays sealed
      mesh.scale.x = Math.max(1.2, this.currentRadius);

      const mat = this.materials[i];
      mat.uniforms.uTime.value = elapsed;
      mat.uniforms.uBaseColor.value.copy(curBase);
      mat.uniforms.uEdgeColor.value.copy(curEdge);
    }

    this.perimeterRing.scale.set(this.currentRadius, 1, this.currentRadius);
    this.perimeterMat.color.copy(curEdge);
  }

  getRandomEdgePosition() {
    const angle = Math.random() * Math.PI * 2;
    const r = this.currentRadius + 0.6;
    return new THREE.Vector3(Math.cos(angle) * r, 0, Math.sin(angle) * r);
  }

  isInFog(pos) {
    const dist = Math.hypot(pos.x, pos.z);
    return dist > this.currentRadius;
  }

  isPlayerInFog() {
    return this.currentRadius <= this.minFogRadius + 0.35;
  }
}
