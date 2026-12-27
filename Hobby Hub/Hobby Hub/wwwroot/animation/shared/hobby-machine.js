/* hobby-machine.js | The hobby machine beside the log in and sign up forms: a 3D chain reaction built from hobbies.
   It never sees the form. hobby-machine-form.js tells it what happened: pluck(), setEmail(), setRules(), setPassword(), ...

   The way of the golden ball:  oud (email)  ->  chess pieces (password)  ->  gate  ->  camera (form sent)
   Beside it: the potter's wheel (name), the two bicycle wheels (confirm password), the lamps (every finished field).

   Order in this file: light, materials, island, books, shelf and chess, oud, rails, camera, wheels, vase, leaves and
   flowers, lamps, then time: "want" is what the form says, "now" is what the ball has done, follow() closes the gap. */
(() => {
'use strict';
// rest() lets the page breathe: the machine is built in pieces, so the fields always take letters.
window.createHobbyMachine = async (canvas, { calm, dark, withSignup, onPhoto, onFlash, onSound, rest }) => {
  const T = THREE, V = (x, y, z) => new T.Vector3(x, y, z), rand = (() => { let s = 7; return () => (s = (s * 16807) % 2147483647) / 2147483647; })();
  const renderer = new T.WebGLRenderer({ canvas, alpha: true, antialias: true });
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = T.PCFSoftShadowMap;
  renderer.toneMapping = T.ACESFilmicToneMapping;
  const scene = new T.Scene(), camera = new T.PerspectiveCamera(28, 1, 1, 80);

  /* ---------- Light ---------- */
  const room = new T.Scene();
  const panel = (w, h, x, y, z, light) => { const m = new T.Mesh(new T.PlaneGeometry(w, h), new T.MeshBasicMaterial({ color: new T.Color(light[0], light[1], light[2]), side: T.DoubleSide })); m.position.set(x, y, z); m.lookAt(0, 0, 0); room.add(m); };
  room.add(new T.Mesh(new T.SphereGeometry(20, 32, 16), new T.MeshBasicMaterial({ color: 0x8f7257, side: T.BackSide })));
  panel(9, 5, -9, 8, 7, [9, 8, 6.6]); panel(3, 10, 11, 3, 5, [5, 5.4, 6.4]); panel(12, 2, 0, 12, -4, [7, 6, 4.6]); panel(14, 5, 0, -9, 4, [1.3, 1, .75]); panel(4, 12, -13, 1, 1, [4, 3.4, 2.7]); panel(10, 3, 2, 3, 14, [3.4, 3, 2.5]);
  const pmrem = new T.PMREMGenerator(renderer);
  scene.environment = pmrem.fromScene(room, .03).texture;
  const key = new T.DirectionalLight(0xffdcae, 3.2);
  key.position.set(-6, 13, 9); key.target.position.set(0, 3.5, 0); key.castShadow = true;
  key.shadow.mapSize.set(1536, 1536); key.shadow.bias = -.0004; key.shadow.normalBias = .025; key.shadow.radius = 5;
  Object.assign(key.shadow.camera, { left: -8, right: 8, top: 8, bottom: -7, near: 2, far: 32 });
  const stageLight = new T.SpotLight(0xffd9a0, 0, 14, .42, .7, 1.4);           // on the chess pieces while a password is written
  stageLight.position.set(1.4, 9.5, 5.5); stageLight.target.position.set(0, 3.6, 0);
  const flashLight = new T.PointLight(0xffffff, 0, 20, 1.2); flashLight.position.set(2.2, 2.6, 3.4);
  const rim = new T.DirectionalLight(0xffb066, 1.5); rim.position.set(9, 7, -7);
  scene.add(rim, key, key.target, stageLight, stageLight.target, flashLight);

  await rest();
  /* ---------- Materials ---------- */
  const materials = [];
  const mat = (options, kind = 'MeshStandardMaterial') => { const m = new T[kind](options); materials.push(m); return m; };
  function picture(w, h, draw) { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h); const t = new T.CanvasTexture(c); t.colorSpace = T.SRGBColorSpace; t.wrapS = t.wrapT = T.RepeatWrapping; t.anisotropy = 8; return t; }
  // Wood: long uneven grain, a few knots, light and dark bands
  function grain(p, w, h, base, line, count = 120) {
    p.fillStyle = base; p.fillRect(0, 0, w, h);
    for (let i = 0; i < 16; i++) { p.globalAlpha = .05 + rand() * .1; p.fillStyle = i % 2 ? line : '#ffe2ad'; p.fillRect(0, rand() * h, w, 8 + rand() * h * .13); }
    const knots = [0, 1, 2].map(() => [rand() * w, rand() * h, 14 + rand() * 22]);
    for (let i = 0; i < count * 2; i++) {
      const y = rand() * h, bend = 3 + rand() * 9, phase = rand() * 6;
      p.globalAlpha = .06 + rand() * .24; p.strokeStyle = line; p.lineWidth = .4 + rand() * 1.9; p.beginPath();
      for (let x = 0; x <= w; x += w / 60) { let v = y + Math.sin(x / w * 6.283 + phase) * bend; for (const [kx, ky, r] of knots) { const near = Math.exp(-(((x - kx) / (r * 2.4)) ** 2 + ((v - ky) / (r * 1.4)) ** 2)); v += (v > ky ? 1 : -1) * near * r; } p.lineTo(x, v); }
      p.stroke();
    }
    p.globalAlpha = 1;
  }
  const bumpOf = (map) => { const b = new T.CanvasTexture(map.image); b.wrapS = b.wrapT = T.RepeatWrapping; b.repeat.copy(map.repeat); b.rotation = map.rotation; return b; };
  const wood = (base, line, rough = .46, turn = 0) => { const map = picture(1024, 512, (p, w, h) => grain(p, w, h, base, line)); map.repeat.set(turn ? 1 : .28, turn ? 1 : .5); map.rotation = turn; return mat({ map, bumpMap: bumpOf(map), bumpScale: 1.4, roughness: rough, clearcoat: .45, clearcoatRoughness: .3 }, 'MeshPhysicalMaterial'); };
  const worn = picture(256, 256, (p, w, h) => { p.fillStyle = '#8a8a8a'; p.fillRect(0, 0, w, h); for (let i = 0; i < 420; i++) { const v = rand() > .5 ? 255 : 40; p.fillStyle = `rgba(${v},${v},${v},${rand() * .12})`; p.beginPath(); p.arc(rand() * w, rand() * h, 2 + rand() * 16, 0, 7); p.fill(); } });
  worn.colorSpace = T.NoColorSpace;
  const brass = mat({ color: 0xc98a35, metalness: 1, roughness: .52, roughnessMap: worn }), gold = mat({ color: 0xffbd45, metalness: 1, roughness: .17 }), steel = mat({ color: 0xcfc4b4, metalness: 1, roughness: .5, roughnessMap: worn });
  const walnut = wood('#7a3f1f', '#2b1005'), maple = wood('#dd9f57', '#7c4316'), ebony = mat({ color: 0x1c1210, roughness: .38 }), felt = mat({ color: 0x96202c, roughness: 1 });
  const carved = (base, line) => { const m = wood(base, line, .34, Math.PI / 2); m.clearcoat = .9; m.clearcoatRoughness = .16; return m; };
  const pieceDark = carved('#5d2410', '#1f0702'), pieceLight = carved('#e2ae68', '#8d5220');

  await rest();
  /* ---------- Small builders ---------- */
  const machine = new T.Group(); scene.add(machine);
  function add(geometry, material, parent = machine, x = 0, y = 0, z = 0) { const m = new T.Mesh(geometry, material); m.position.set(x, y, z); m.castShadow = m.receiveShadow = true; parent.add(m); return m; }
  function block(w, h, d, r = .04) {
    const a = w / 2 - r, b = h / 2 - r, s = new T.Shape();
    s.moveTo(-a, -b); s.lineTo(a, -b); s.lineTo(a, b); s.lineTo(-a, b); s.closePath();
    const g = new T.ExtrudeGeometry(s, { depth: d - r * 2, bevelEnabled: true, bevelSize: r, bevelThickness: r, bevelSegments: 3 });
    g.translate(0, 0, -d / 2 + r); return g;
  }
  const turned = (points, n = 48) => new T.LatheGeometry(new T.SplineCurve(points.map(([x, y]) => new T.Vector2(x, y))).getPoints(points.length * 7), n);
  const sharp = (points, n = 48) => new T.LatheGeometry(points.map(([x, y]) => new T.Vector2(x, y)), n);
  function rod(a, b, r, material, parent = machine) { const d = b.clone().sub(a), m = add(new T.CylinderGeometry(r, r, d.length(), 12), material, parent); m.position.copy(a).addScaledVector(d, .5); m.quaternion.setFromUnitVectors(V(0, 1, 0), d.normalize()); return m; }

  /* ---------- The island ---------- */
  {
    const stone = picture(1024, 1024, (p, w, h) => {
      p.fillStyle = '#6d5b42'; p.fillRect(0, 0, w, h);
      for (let row = 0, y = 0; y < h; row++) { const high = 50 + rand() * 26; for (let x = -rand() * 80; x < w;) { const wide = 80 + rand() * 90, l = 58 + rand() * 16; p.fillStyle = `hsl(${31 + rand() * 9},${30 + rand() * 14}%,${l}%)`; p.beginPath(); p.roundRect(x + 3, y + 3, wide - 6, high - 6, 12); p.fill(); p.strokeStyle = 'rgba(255,240,205,.35)'; p.lineWidth = 2; p.stroke(); x += wide; } y += high; }
      for (let i = 0; i < 5200; i++) { p.fillStyle = rand() > .5 ? `rgba(60,40,20,${rand() * .2})` : `rgba(255,240,210,${rand() * .2})`; p.fillRect(rand() * w, rand() * h, 1 + rand() * 4, 1 + rand() * 3); }
      for (let i = 0; i < 260; i++) { p.fillStyle = `rgba(92,112,48,${rand() * .2})`; const a = rand() * 6.28, r = w * (.36 + rand() * .15); p.beginPath(); p.arc(w / 2 + Math.cos(a) * r, h / 2 + Math.sin(a) * r, 6 + rand() * 24, 0, 7); p.fill(); }
    });
    const ground = add(new T.CircleGeometry(4.85, 80), mat({ map: stone, bumpMap: bumpOf(stone), bumpScale: 2.5, roughness: .88 })); ground.rotation.x = -Math.PI / 2; ground.scale.y = .53; ground.castShadow = false;
    const rock = new T.LatheGeometry([[4.83, .005], [4.95, -.06], [4.93, -.2], [4.72, -.34], [4.5, -.5], [3.7, -.78], [2.4, -1.05], [0, -1.2]].map(([x, y]) => new T.Vector2(x, y)), 90), at = rock.attributes.position, tint = [], earth = new T.Color();
    for (let i = 0; i < at.count; i++) { const x = at.getX(i), y = at.getY(i), z = at.getZ(i), a = Math.atan2(z, x), k = y < -.1 ? 1 + .05 * Math.sin(a * 17) + .04 * Math.sin(a * 31 + y * 9) : 1; at.setXYZ(i, x * k, y * (y < -.3 ? 1 + .22 * Math.sin(a * 13 + x) : 1), z * k * .53); earth.setHSL(.08, .32, .42 + .1 * Math.sin(a * 23 + y * 14) + y * .13); tint.push(earth.r, earth.g, earth.b); }
    rock.setAttribute('color', new T.Float32BufferAttribute(tint, 3)); const plain = rock.toNonIndexed(); plain.computeVertexNormals(); add(plain, mat({ vertexColors: true, roughness: .95, side: T.DoubleSide }));
  }
  // Soft dark spots where things touch the ground
  const softSpot = new T.MeshBasicMaterial({ transparent: true, depthWrite: false, map: picture(128, 128, (p) => { const g = p.createRadialGradient(64, 64, 8, 64, 64, 64); g.addColorStop(0, 'rgba(30,12,4,.62)'); g.addColorStop(.55, 'rgba(30,12,4,.3)'); g.addColorStop(1, 'rgba(30,12,4,0)'); p.fillStyle = g; p.fillRect(0, 0, 128, 128); }) });
  const spot = (x, y, z, w, d) => { const m = new T.Mesh(new T.PlaneGeometry(w, d), softSpot); m.rotation.x = -Math.PI / 2; m.position.set(x, y, z); m.renderOrder = 1; machine.add(m); };
  spot(-2.55, .012, -.4, 3, 2.3); spot(2.7, .012, .3, 3.4, 3.2); spot(-.55, .012, -.2, 1.7, 1.3); spot(.8, .012, -.15, 1.3, 1);

  await rest();
  /* ---------- Books carry the machine ---------- */
  const COVERS = [['#6e1f28', 'OUD'], ['#4d5a34', 'CLAY'], ['#8b4c22', 'CHESS'], ['#1d4c43', 'TRAILS'], ['#b07a2c', 'LIGHT'], ['#4a2439', 'POEMS'], ['#2b3a55', 'STARS'], ['#a24a28', 'BREAD']];
  const cloth = (base) => { const map = picture(256, 256, (p, w, h) => { p.fillStyle = base; p.fillRect(0, 0, w, h); for (let i = 0; i < 5200; i++) { p.fillStyle = rand() > .5 ? `rgba(255,225,180,${rand() * .09})` : `rgba(0,0,0,${rand() * .2})`; p.fillRect(rand() * w, rand() * h, 1 + rand() * 5, 1 + rand() * 2); } }); return mat({ map, bumpMap: bumpOf(map), bumpScale: 1, roughness: .6 }); };
  const covers = COVERS.map(([base]) => cloth(base));
  const spines = COVERS.map(([base, title]) => { const map = picture(1024, 160, (p, w, h) => {
    p.fillStyle = base; p.fillRect(0, 0, w, h); for (let i = 0; i < 2600; i++) { p.fillStyle = rand() > .5 ? `rgba(255,225,180,${rand() * .1})` : `rgba(0,0,0,${rand() * .22})`; p.fillRect(rand() * w, rand() * h, 1 + rand() * 7, 1 + rand() * 2); }
    const shine = p.createLinearGradient(0, 0, 0, h); shine.addColorStop(0, '#f7d58a'); shine.addColorStop(.5, '#d39a3f'); shine.addColorStop(1, '#8f5a1c'); p.fillStyle = p.strokeStyle = shine;
    for (const x of [40, 62, 250, 272, 752, 774, 962, 984]) p.fillRect(x, 0, x % 4 ? 5 : 9, h);
    for (const x of [156, 868]) { p.save(); p.translate(x, h / 2); p.lineWidth = 4; for (let k = 0; k < 4; k++) { p.rotate(Math.PI / 2); p.beginPath(); p.moveTo(0, 0); p.bezierCurveTo(12, -16, 34, -16, 46, 0); p.bezierCurveTo(34, 16, 12, 16, 0, 0); p.stroke(); } p.beginPath(); p.arc(0, 0, 7, 0, 7); p.fill(); p.restore(); }
    p.font = '600 74px Fraunces, Georgia, serif'; p.textAlign = 'center'; p.textBaseline = 'middle'; p.letterSpacing = '10px'; p.fillText(title, w / 2, h / 2 + 5);
  }); return mat({ map, bumpMap: bumpOf(map), bumpScale: 1, roughness: .46, metalness: .12 }); });
  const paper = mat({ map: picture(64, 256, (p, w, h) => { p.fillStyle = '#ead7b0'; p.fillRect(0, 0, w, h); for (let y = 0; y < h; y += 3) { p.fillStyle = `rgba(110,75,35,${.14 + rand() * .3})`; p.fillRect(0, y, w, 1); } }), roughness: .9 });
  function book(x, y, z, w, h, d, turn, which) {
    const g = new T.Group(), cover = covers[which]; g.position.set(x, y + h / 2, z); g.rotation.y = turn; machine.add(g);
    add(block(w - .1, h - .07, d - .08, .01), paper, g, 0, 0, -.04);
    add(block(w, .045, d, .02), cover, g, 0, h / 2 - .022); add(block(w, .045, d, .02), cover, g, 0, -h / 2 + .022);
    const n = 14, pos = [], uv = [], idx = []; for (let i = 0; i <= n; i++) { const a = Math.PI * (i / n - .5); for (const e of [0, 1]) { pos.push((e - .5) * w, Math.sin(a) * h / 2, Math.cos(a) * .13); uv.push(e, i / n); } }
    for (let i = 0; i < n; i++) idx.push(i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3);
    const back = new T.BufferGeometry(); back.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); back.setAttribute('uv', new T.Float32BufferAttribute(uv, 2)); back.setIndex(idx); back.computeVertexNormals(); add(back, spines[which], g, 0, 0, d / 2 - .02);
    for (const e of [-.445, -.245, .245, .445]) { const band = add(new T.TorusGeometry(1, .13, 6, 18, Math.PI), cover, g, e * w, 0, d / 2 - .02); band.scale.set(.14, h / 2, .1); band.rotation.set(0, -Math.PI / 2, 0); band.rotation.order = 'YXZ'; band.rotation.z = -Math.PI / 2; band.scale.set(h / 2, .14, .1); }
    if (which % 3 === 0) { const r = add(new T.BoxGeometry(.05, .008, .34), felt, g, w * .3, -h * .1, d / 2 + .1); r.rotation.x = .9; }
  }
  for (const [x, seed] of [[-2.55, 0], [2.65, 3]]) { let y = 0; for (let i = 0; i < 8; i++) { const h = i === 7 ? 2.55 - y : .27 + rand() * .11; book(x + (rand() - .5) * .16, y, -.45 + (rand() - .5) * .1, 1.75 + rand() * .35, h, 1.3 + rand() * .15, (rand() - .5) * .22, (i * 3 + seed * 2 + (i > 4 ? 1 : 0)) % 8); y += h; } }

  /* ---------- Shelf with a chess board ---------- */
  add(block(7.4, .12, 2.42, .05), walnut, machine, .05, 2.84, -.3); add(block(7.2, .22, 2.24, .05), walnut, machine, .05, 2.69, -.3); add(block(7.36, .06, 2.38, .025), walnut, machine, .05, 2.575, -.3);
  const inlay = picture(2048, 64, (p, w, h) => { grain(p, w, h, '#4a200e', '#1c0803', 30); p.strokeStyle = '#e0ab55'; p.lineWidth = 3; p.strokeRect(-9, 6, w + 18, h - 12); for (let x = 32; x < w; x += 64) { const up = x / 64 % 2 < 1 ? 1 : -1; p.beginPath(); p.moveTo(x - 32, h / 2); p.quadraticCurveTo(x, h / 2 + 22 * up, x + 32, h / 2); p.stroke(); p.fillStyle = '#e8bd6d'; for (const t of [-13, 0, 13]) { p.beginPath(); p.ellipse(x + t, h / 2 - (3 + Math.abs(t) * .1) * up, 8, 3.4, t * .06 * up, 0, 7); p.fill(); } p.fillStyle = '#c4563a'; p.beginPath(); p.arc(x + 32, h / 2, 5, 0, 7); p.fill(); } });
  add(new T.PlaneGeometry(7.05, .16), mat({ map: inlay, roughness: .4, clearcoat: .7 }, 'MeshPhysicalMaterial'), machine, .05, 2.69, .823).castShadow = false;
  const board = picture(1024, 256, (p, w, h) => { for (let x = 0; x < 9; x++) for (let y = 0; y < 2; y++) { p.save(); p.beginPath(); p.rect(x * w / 9, y * h / 2, w / 9, h / 2); p.clip(); grain(p, w, h, (x + y) % 2 ? '#dca45c' : '#5b2410', (x + y) % 2 ? '#9a6431' : '#220d05', 40); p.restore(); } });
  const top = add(new T.BoxGeometry(5.4, .02, 1.2), mat({ map: board, roughness: .3, clearcoat: .8, clearcoatRoughness: .2 }, 'MeshPhysicalMaterial'), machine, -.05, 2.9, 0); top.castShadow = false;
  for (const z of [-.62, .62]) add(new T.BoxGeometry(5.44, .035, .035), brass, machine, -.05, 2.905, z);
  const PIECE_X = [1.75, .6, -.6, -1.8];
  const foot = [[0, 0], [.35, 0], [.375, .02], [.38, .07], [.36, .11], [.33, .12], [.33, .14], [.355, .16], [.35, .2], [.28, .25], [.23, .28], [.245, .3], [.245, .33], [.2, .36], [.17, .44]];
  const brass2 = mat({ color: 0xe0aa45, metalness: 1, roughness: .2 });
  const PIECES = [
    { h: 1.38, light: true, points: [...foot, [.13, .55], [.12, .8], [.2, .87], [.2, .92], [.12, .97]], head: (g, m) => add(new T.SphereGeometry(.23, 32, 20), m, g, 0, 1.15) },
    { h: 1.5, points: [...foot, [.18, .6], [.17, .95], [.26, 1.05], [.27, 1.1], [.27, 1.34], [.2, 1.34], [.2, 1.25], [0, 1.25]], head: (g, m) => { for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3; add(new T.BoxGeometry(.09, .16, .15), m, g, Math.cos(a) * .23, 1.42, Math.sin(a) * .23).rotation.y = -a; } } },
    { h: 1.72, light: true, points: [...foot, [.14, .65], [.12, 1], [.22, 1.07], [.22, 1.11], [.12, 1.16], [.15, 1.22], [.2, 1.34], [.14, 1.5], [.05, 1.6], [0, 1.61]], head: (g, m) => add(new T.SphereGeometry(.065, 20, 14), brass2, g, 0, 1.66) },
    { h: 1.98, points: [...foot, [.16, .65], [.14, 1.08], [.26, 1.16], [.26, 1.2], [.15, 1.25], [.17, 1.33], [.26, 1.62], [.2, 1.69], [0, 1.74]], head: (g, m) => { add(block(.07, .27, .07, .015), brass2, g, 0, 1.86); add(block(.2, .07, .07, .015), brass2, g, 0, 1.88); } },
  ];
  const pieces = PIECES.map((piece, i) => {
    const pivot = new T.Group(), body = new T.Group(); pivot.position.set(PIECE_X[i] - .35, 2.91, 0); body.position.x = .35; pivot.add(body); machine.add(pivot);
    const material = piece.light ? pieceLight : pieceDark;
    add(sharp(piece.points, 56), material, body); piece.head(body, material);
    const ring = add(new T.TorusGeometry(.42, .022, 10, 48), brass, machine, PIECE_X[i], 2.915, 0); ring.rotation.x = Math.PI / 2;
    const hole = add(new T.CircleGeometry(.41, 40), mat({ color: 0x160b07, roughness: 1 }), machine, PIECE_X[i], 2.913, 0); hole.rotation.x = -Math.PI / 2; hole.castShadow = false;
    return { pivot, body, h: piece.h, rise: 0, speed: 0, up: false, fall: 0 };
  });
  // Piano hammer that starts the fall
  const hammer = new T.Group(); hammer.position.set(2.75, 2.92, 0); hammer.rotation.z = -.62; machine.add(hammer);
  add(new T.CylinderGeometry(.035, .045, 1.05, 14), maple, hammer, 0, .52); 
  const head = add(turned([[0, -.24], [.13, -.2], [.17, 0], [.12, .16], [0, .2]], 28), felt, hammer, -.08, 1.07); head.rotation.z = Math.PI / 2;
  add(block(.3, .16, .34, .03), brass, machine, 2.75, 2.97, 0);

  await rest();
  /* ---------- Oud ---------- */
  const oud = new T.Group(); oud.rotation.order = 'ZXY'; oud.rotation.set(.5, 0, -.2); oud.position.set(-.75, 6.05, -.1); machine.add(oud);
  const L = 3.2, X0 = -1.3, half = (u) => .19 * (1 - u) + 1.14 * Math.pow(Math.max(0, Math.sin(Math.PI * Math.pow(u, 1.67))), .56);
  {
    const N = 70, A = 66, pos = [], col = [], idx = [], c1 = new T.Color(0x541c08), c2 = new T.Color(0xb5622a);
    for (let i = 0; i <= N; i++) { const u = 1 - Math.pow(1 - i / N, 1.6), w = half(Math.min(u, .9999)); for (let j = 0; j <= A; j++) { const a = Math.PI * j / A; pos.push(X0 + u * L, -Math.sin(a) * w * .82, Math.cos(a) * w); const c = Math.floor(j / 6) % 2 ? c1 : c2, seam = j % 6 === 0 ? .55 : 1; col.push(c.r * seam, c.g * seam, c.b * seam); } }
    for (let i = 0; i < N; i++) for (let j = 0; j < A; j++) { const a = i * (A + 1) + j, b = a + A + 1; idx.push(a, a + 1, b, b, a + 1, b + 1); }
    const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setAttribute('color', new T.Float32BufferAttribute(col, 3)); g.setIndex(idx); g.computeVertexNormals();
    add(g, mat({ vertexColors: true, roughness: .25, clearcoat: 1, clearcoatRoughness: .1, side: T.DoubleSide }, 'MeshPhysicalMaterial'), oud);
    const face = picture(1024, 768, (p, w, h) => {
      grain(p, w, h, '#e3a652', '#96561c', 170);
      const warm = p.createRadialGradient(w * .55, h / 2, h * .1, w * .55, h / 2, w * .5); warm.addColorStop(0, 'rgba(255,222,150,.42)'); warm.addColorStop(.62, 'rgba(200,110,35,.05)'); warm.addColorStop(1, 'rgba(95,35,8,.72)'); p.fillStyle = warm; p.fillRect(0, 0, w, h);
      const at = (x, z) => [(x - X0) / L * w, h / 2 + z / 1.3 * h / 2], unit = w / L;
      const edge = (inset, colour, width, dash) => { p.strokeStyle = colour; p.lineWidth = width; p.setLineDash(dash || []); p.beginPath(); for (const s of [1, -1]) for (let i = 0; i <= 80; i++) { const u = s > 0 ? i / 80 : 1 - i / 80, [x, y] = at(X0 + u * L * .985, s * Math.max(0, half(Math.min(.9999, u)) - inset)); i || s < 0 ? p.lineTo(x, y) : p.moveTo(x, y); } p.stroke(); p.setLineDash([]); };
      edge(.03, '#4a210e', 14); edge(.075, '#f4dfb4', 7, [16, 9]); edge(.115, '#4a210e', 3);
      const rose = (x, z, r) => {
        const [cx, cy] = at(x, z), R = r * unit; p.save(); p.translate(cx, cy); p.scale(1, h / 2 / 1.3 / unit);
        p.fillStyle = '#241009'; p.beginPath(); p.arc(0, 0, R, 0, 7); p.fill(); p.strokeStyle = '#d79c4e'; p.lineWidth = R * .055;
        for (let k = 0; k < 3; k++) { p.beginPath(); for (let i = 0; i <= 12; i++) { const a = i * Math.PI * 2 * 5 / 12 + k * .175; p.lineTo(Math.cos(a) * R * (.96 - k * .22), Math.sin(a) * R * (.96 - k * .22)); } p.stroke(); }
        p.lineWidth = R * .1; p.strokeStyle = '#f4dfb4'; p.beginPath(); p.arc(0, 0, R * 1.04, 0, 7); p.stroke(); p.lineWidth = R * .05; p.strokeStyle = '#4a210e'; p.beginPath(); p.arc(0, 0, R * 1.14, 0, 7); p.stroke(); p.restore();
      };
      { const [x, y] = at(.98, 0); p.fillStyle = '#3b170a'; p.beginPath(); p.moveTo(x - 95, y); p.bezierCurveTo(x - 60, y - 120, x + 45, y - 105, x + 40, y); p.bezierCurveTo(x + 45, y + 105, x - 60, y + 120, x - 95, y); p.fill(); p.strokeStyle = '#e0ab55'; p.lineWidth = 3; p.stroke(); }
      rose(.05, 0, .4); rose(.62, .6, .17); rose(.62, -.6, .17);
      // A painted garland around the lower half
      const leaf = (x, y, a, r, c) => { p.save(); p.translate(x, y); p.rotate(a); const g = p.createLinearGradient(0, -r * .3, 0, r * .3); g.addColorStop(0, c[0]); g.addColorStop(1, c[1]); p.fillStyle = g; p.beginPath(); p.moveTo(0, 0); p.quadraticCurveTo(r * .5, -r * .5, r, 0); p.quadraticCurveTo(r * .5, r * .5, 0, 0); p.fill(); p.strokeStyle = 'rgba(235,230,160,.6)'; p.lineWidth = 1.3; p.beginPath(); p.moveTo(2, 0); p.lineTo(r * .85, 0); p.stroke(); p.restore(); };
      const bloom = (x, y, r, inner, outer) => { for (let k = 0; k < 5; k++) { p.save(); p.translate(x, y); p.rotate(k * 1.2566 + x); const g = p.createRadialGradient(0, 0, 0, 0, 0, r); g.addColorStop(0, inner); g.addColorStop(.55, outer); g.addColorStop(1, outer); p.fillStyle = g; p.beginPath(); p.moveTo(0, 0); p.bezierCurveTo(r * .35, -r * .72, r * 1.05, -r * .5, r, 0); p.bezierCurveTo(r * 1.05, r * .5, r * .35, r * .72, 0, 0); p.fill(); p.strokeStyle = 'rgba(90,20,10,.28)'; p.lineWidth = 1.2; p.stroke(); p.restore(); } p.fillStyle = '#f0b429'; p.beginPath(); p.arc(x, y, r * .2, 0, 7); p.fill(); };
      for (const side of [1, -1]) for (let i = 0; i <= 15; i++) { const u = .4 + i * .038, [x, y] = at(X0 + u * L, side * (half(Math.min(u, .985)) - .27)); if (u > .965) continue; leaf(x, y, i * 2.1, 40, ['#6d8d3a', '#2e4e1e']); leaf(x, y, i * 2.1 + 2.4, 34, ['#4f7434', '#234018']); if (i % 3 === 0) bloom(x, y, 31, '#ffd9b8', '#d9502f'); else if (i % 3 === 1) bloom(x, y, 20, '#fff2c4', '#fff8ea'); }
    });
    const s = new T.Shape(); for (let i = 0; i <= 90; i++) { const u = i / 90; s.lineTo(X0 + u * L, half(Math.min(u, .9999))); } for (let i = 90; i >= 0; i--) { const u = i / 90; s.lineTo(X0 + u * L, -half(Math.min(u, .9999))); }
    const f = new T.ShapeGeometry(s), uv = f.attributes.uv, q = f.attributes.position; for (let i = 0; i < q.count; i++) uv.setXY(i, (q.getX(i) - X0) / L, .5 + q.getY(i) / 2.6);
    f.rotateX(-Math.PI / 2); const m = add(f, mat({ map: face, bumpMap: bumpOf(face), bumpScale: .8, roughness: .4, clearcoat: .5, clearcoatRoughness: .2 }, 'MeshPhysicalMaterial'), oud, 0, .005); m.castShadow = false;
  }
  add(block(2.0, .16, .4, .04), walnut, oud, -2.25, -.05); add(block(2.5, .03, .36, .01), ebony, oud, -2.0, .035);
  const pegBox = new T.Group(); pegBox.position.set(-3.2, -.02, 0); pegBox.rotation.z = 1.05; oud.add(pegBox);
  add(block(1.35, .2, .34, .05), walnut, pegBox, -.62);
  for (let i = 0; i < 5; i++) for (const side of [1, -1]) { const x = -.2 - i * .21 - (side > 0 ? 0 : .1); rod(V(x, 0, .1 * side), V(x, 0, .46 * side), .028, ebony, pegBox); const k = add(new T.SphereGeometry(.075, 16, 12), ebony, pegBox, x, 0, .5 * side); k.scale.set(1.15, .45, 1); }
  add(block(.12, .1, .9, .03), ebony, oud, 1.22, .06); add(block(.05, .08, .36, .01), paper, oud, -3.2, .06);
  const strings = [], stringMaterial = mat({ color: 0xffe2a0, metalness: .7, roughness: .3, emissive: 0xffa630, emissiveIntensity: .12 });
  for (let i = 0; i < 5; i++) for (const twin of [-.012, .012]) {
    const z0 = (i - 2) * .065 + twin, z1 = (i - 2) * .16 + twin * 1.6, g = new T.CylinderGeometry(.009 + (4 - i) * .0012, .009 + (4 - i) * .0012, 1, 5, 28), base = g.attributes.position.array.slice();
    const m = add(g, stringMaterial, oud); m.frustumCulled = false; strings.push({ mesh: m, g, base, z0, z1, power: 0, speed: 26 + i * 4 });
  }
  function bendString(s, time) {
    const p = s.g.attributes.position; for (let i = 0; i < p.count; i++) { const t = s.base[i * 3 + 1] + .5, bow = Math.sin(Math.PI * t) * s.power * Math.sin(time * s.speed); p.setXYZ(i, -3.18 + t * 4.4, .115 + s.base[i * 3] + bow * .5, s.z0 + (s.z1 - s.z0) * t + s.base[i * 3 + 2] + bow); } p.needsUpdate = true;
  }
  strings.forEach((s) => { bendString(s, 0); s.g.computeVertexNormals(); });
  oud.updateMatrixWorld(true);
  for (const x of [-1.65, .75]) { rod(V(x, 2.9, -.55), V(x, 5.5 - x * .2, -.55), .05, brass); add(turned([[0, 0], [.24, 0], [.24, .05], [.08, .1], [.05, .2]], 28), brass, machine, x, 2.9, -.55); const c = add(new T.TorusGeometry(.34, .045, 10, 30, Math.PI), brass, machine, x, 5.75 - x * .2, -.55); c.rotation.set(0, Math.PI / 2, Math.PI); }

  await rest();
  /* ---------- The way of the ball ---------- */
  const R = .19, onString = (x) => oud.localToWorld(V(x, .115 + R, 0));
  const stringPoints = [-3.0, -2.2, -1.4, -.6, .2, 1.0].map(onString), railStart = onString(1.45).add(V(.05, .06, 0));
  const way1 = new T.CatmullRomCurve3([...stringPoints, railStart, V(1.9, 5.62, .1), V(3.1, 5.2, .15), V(3.95, 4.72, -.25), V(3.8, 4.3, -.95), V(2.8, 4.02, -1.15), V(.4, 3.72, -1.15), V(-2.2, 3.42, -1.15), V(-3.35, 3.28, -.85), V(-3.72, 3.2, -.35), V(-3.45, 3.15, .02)], false, 'centripetal');
  const way2 = new T.CatmullRomCurve3([V(-3.45, 3.15, .02), V(-3.95, 3.06, .35), V(-4.2, 2.7, 1.0), V(-3.5, 2.24, 1.45), V(-1.8, 1.72, 1.5), V(-.1, 1.27, 1.35), V(1.12, 1.03, 1.05)], false, 'centripetal');
  function rail(curve, from, to, posts) {
    const n = 90, left = [], right = [];
    for (let i = 0; i <= n; i++) { const t = from + (to - from) * i / n, p = curve.getPointAt(t), d = curve.getTangentAt(t), side = V(-d.z, 0, d.x).normalize(); left.push(p.clone().addScaledVector(side, .13).add(V(0, -.15, 0))); right.push(p.clone().addScaledVector(side, -.13).add(V(0, -.15, 0))); }
    for (const line of [left, right]) add(new T.TubeGeometry(new T.CatmullRomCurve3(line), 160, .026, 8), brass);
    for (let i = 3; i < n; i += 6) rod(left[i], right[i], .014, brass);
    for (const [t, ground] of posts) { const i = Math.round(t * n), a = left[i].clone().lerp(right[i], .5); rod(V(a.x, ground, a.z), a, .032, brass); add(turned([[0, 0], [.16, 0], [.16, .035], [.05, .08], [.03, .14]], 24), brass, machine, a.x, ground, a.z); }
  }
  const total = way1.getLength(), endOfStrings = (() => { for (let t = .2; t < .8; t += .004) if (way1.getPointAt(t).distanceTo(railStart) < .06) return t; return .42; })();
  rail(way1, endOfStrings - .004, 1, [[.33, 2.9], [.62, 2.9], [.83, 2.9]]); rail(way2, 0, .985, [[.34, 0], [.62, 0], [.88, 0]]);
  // The gate before the camera: opens when the form is sent
  const GATE = .84, gate = new T.Group(); { const p = way2.getPointAt(GATE + .035); gate.position.copy(p); gate.position.z += .3; rod(V(p.x, 0, p.z + .3), V(p.x, p.y + .02, p.z + .3), .035, brass); add(new T.SphereGeometry(.07, 20, 14), brass, gate); add(block(.05, .07, .62, .02), felt, gate, 0, 0, -.3); machine.add(gate); }
  const ball = add(new T.SphereGeometry(R, 48, 32), gold); ball.position.copy(way1.getPointAt(0));

  /* ---------- Camera with its flash ---------- */
  const cam = new T.Group(); cam.position.set(2.62, .36, 1.05); cam.rotation.y = -.16; machine.add(cam);
  book(2.65, 0, 1.0, 2.2, .35, 1.25, .07, 0);
  const leather = mat({ map: picture(256, 256, (p, w, h) => { p.fillStyle = '#241c1a'; p.fillRect(0, 0, w, h); for (let i = 0; i < 2600; i++) { p.fillStyle = rand() > .5 ? 'rgba(255,240,220,.08)' : 'rgba(0,0,0,.3)'; p.fillRect(rand() * w, rand() * h, 2.4, 2.4); } }), roughness: .75 });
  leather.bumpMap = bumpOf(leather.map); leather.bumpScale = 3; leather.roughness = .55;
  const black = mat({ color: 0x1a1414, roughness: .3, metalness: .5, clearcoat: .8, clearcoatRoughness: .25 }, 'MeshPhysicalMaterial');
  add(block(2.1, .92, .72, .09), leather, cam, 0, .5); add(block(2.12, .27, .74, .07), black, cam, 0, 1.07); for (const y of [.94, .1]) add(block(2.14, .035, .76, .015), brass, cam, 0, y); add(block(2.12, .09, .74, .03), black, cam, 0, .04);
  { const strap = new T.CatmullRomCurve3([V(1.06, 1.0, .1), V(1.3, .75, .3), V(1.24, .2, .55), V(.95, -.3, .75), V(.5, -.3, 1.0), V(-.1, -.31, .95)]), g = new T.TubeGeometry(strap, 60, .07, 8); add(g, covers[2], cam); add(new T.TorusGeometry(.08, .02, 8, 20), brass, cam, 1.08, 1.0, .1); }
  { const hump = add(new T.CylinderGeometry(.26, .5, .36, 4, 1), black, cam, .04, 1.36, -.02); hump.rotation.y = Math.PI / 4; hump.scale.set(1.05, 1, .82); add(block(.42, .03, .36, .012), brass, cam, .04, 1.545, -.02); }
  const lens = new T.Group(); lens.position.set(.05, .56, .34); cam.add(lens);
  const tube = (r, d, z, m) => { const c = add(new T.CylinderGeometry(r, r, d, 56), m, lens, 0, 0, z); c.rotation.x = Math.PI / 2; };
  tube(.52, .12, .05, brass); tube(.47, .16, .14, black); tube(.49, .14, .27, steel); tube(.5, .035, .36, brass); tube(.46, .16, .44, black); tube(.475, .03, .52, brass);
  for (let i = 0; i < 40; i++) { const a = i / 40 * 6.2832; add(new T.BoxGeometry(.03, .022, .12), black, lens, Math.cos(a) * .493, Math.sin(a) * .493, .27).rotation.z = a; }
  const sunset = picture(256, 256, (p) => { const g = p.createRadialGradient(118, 150, 4, 128, 128, 128); g.addColorStop(0, '#fff0b8'); g.addColorStop(.16, '#ffb03a'); g.addColorStop(.42, '#c4501a'); g.addColorStop(.72, '#4a1830'); g.addColorStop(1, '#0d0810'); p.fillStyle = g; p.fillRect(0, 0, 256, 256); p.strokeStyle = 'rgba(255,220,160,.35)'; p.lineWidth = 3; for (const r of [40, 66, 92]) { p.beginPath(); p.arc(128, 128, r, 0, 7); p.stroke(); } });
  const amber = mat({ color: 0x120a0c, roughness: .05, clearcoat: 1, metalness: .1 }, 'MeshPhysicalMaterial');
  { const light = add(new T.CircleGeometry(.33, 48), mat({ map: sunset, emissive: 0xffffff, emissiveMap: sunset, emissiveIntensity: .5, roughness: .12, clearcoat: 1 }, 'MeshPhysicalMaterial'), lens, 0, 0, .56); light.castShadow = false; }
  { const ring = add(new T.TorusGeometry(.36, .06, 14, 56), ebony, lens, 0, 0, .55); ring.castShadow = false; const glass = add(new T.SphereGeometry(.52, 40, 20, 0, 6.3, 0, .72), amber, lens, 0, 0, .1); glass.rotation.x = Math.PI / 2; }
  for (const [x, r] of [[-.72, .15], [.7, .19]]) { add(new T.CylinderGeometry(r, r, .13, 32), brass, cam, x, 1.26); add(new T.CylinderGeometry(r * .7, r * .7, .08, 32), steel, cam, x, 1.35); }
  const dish = new T.Group(); dish.position.set(-.98, 1.62, .12); dish.rotation.x = Math.PI / 2 - .12; cam.add(dish); rod(V(-.98, 1.0, .1), V(-.98, 1.55, .1), .045, brass, cam);
  add(sharp([[.02, 0], [.16, .03], [.3, .11], [.4, .24], [.43, .24], [.32, .08], [.17, 0], [0, -.05]], 48), mat({ color: 0xf0cf94, metalness: 1, roughness: .3, side: T.DoubleSide }), dish);
  const flashBulb = mat({ color: 0xffffff, emissive: 0xfff1cf, emissiveIntensity: .25, roughness: .3 }); add(new T.SphereGeometry(.12, 24, 16), flashBulb, dish, 0, .16);
  const plunger = add(new T.CylinderGeometry(.09, .09, .2, 24), brass, cam, -1.13, .66); plunger.rotation.z = Math.PI / 2;

  await rest();
  /* ---------- Bicycle wheel, vase with brushes, yarn ---------- */
  const wheel = new T.Group(); wheel.position.set(3.05, 6.75, -1.55); machine.add(wheel);
  add(new T.TorusGeometry(1.42, .075, 16, 90), mat({ color: 0x241f22, roughness: .85 }), wheel); add(new T.TorusGeometry(1.385, .062, 14, 90), covers[2], wheel); add(new T.TorusGeometry(1.31, .045, 12, 90), brass, wheel);
  for (let i = 0; i < 28; i++) { const a = i / 28 * 6.2832, b = a + (i % 2 ? .5 : -.5), z = i % 4 < 2 ? .1 : -.1; rod(V(Math.cos(b) * .12, Math.sin(b) * .12, z), V(Math.cos(a) * 1.3, Math.sin(a) * 1.3, 0), .008, steel, wheel); }
  { const hub = add(new T.CylinderGeometry(.12, .12, .32, 24), brass, wheel); hub.rotation.x = Math.PI / 2; const cog = add(new T.TorusGeometry(.3, .03, 8, 40), brass, wheel, 0, 0, .14); cog.scale.z = .6; for (let i = 0; i < 18; i++) { const a = i / 18 * 6.2832; add(new T.BoxGeometry(.07, .05, .03), brass, wheel, Math.cos(a) * .34, Math.sin(a) * .34, .14).rotation.z = a; } }
  wheel.traverse((m) => { m.castShadow = false; });
  const small = new T.Group(), chain = new T.Group(), loose = new T.Group(); small.position.set(1.0, 7.5, -1.55); chain.position.set(0, 0, -1.41); machine.add(small, chain, loose); loose.position.copy(chain.position);
  if (withSignup) {
    add(new T.TorusGeometry(.66, .05, 14, 64), mat({ color: 0x241f22, roughness: .85 }), small); add(new T.TorusGeometry(.61, .035, 12, 64), brass, small); add(new T.TorusGeometry(.2, .03, 8, 32), brass, small, 0, 0, .14);
    for (let i = 0; i < 16; i++) { const a = i / 16 * 6.2832; rod(V(0, 0, i % 2 ? .06 : -.06), V(Math.cos(a) * .6, Math.sin(a) * .6, 0), .007, steel, small); }
    { const hub = add(new T.CylinderGeometry(.08, .08, .3, 20), brass, small); hub.rotation.x = Math.PI / 2; }
    rod(V(3.05, 6.75, -1.62), V(1.0, 7.5, -1.62), .045, covers[0]);
    // The chain runs around both cogs. The loose one hangs down: the passwords are not the same yet.
    const a = V(3.05, 6.75, 0), b = V(1.0, 7.5, 0), line = b.clone().sub(a).normalize(), side = V(-line.y, line.x, 0), ring = (centre, r, from) => Array.from({ length: 7 }, (_, i) => { const t = from + Math.PI * i / 6; return centre.clone().addScaledVector(side, Math.cos(t) * r).addScaledVector(line, Math.sin(t) * r); });
    const links = (group, sag) => { const top = ring(b, .22, 0), low = ring(a, .36, Math.PI), middle = (p, r, d) => p.clone().lerp(r, .5).add(V(0, -d, 0)), points = [...top, middle(top[6], low[0], sag), ...low, middle(low[6], top[0], sag * .35)], path = new T.CatmullRomCurve3(points, true, 'centripetal'); for (let i = 0; i < 74; i++) { const p = path.getPointAt(i / 74), d = path.getTangentAt(i / 74), m = add(new T.BoxGeometry(.052, i % 2 ? .05 : .03, i % 2 ? .03 : .05), i % 2 ? brass : steel, group, p.x, p.y, p.z); m.rotation.z = Math.atan2(d.y, d.x); m.castShadow = false; } };
    links(chain, .02); links(loose, .62);
  }
  rod(V(3.05, 2.9, -1.35), V(3.05, 6.75, -1.35), .05, covers[3]); add(new T.SphereGeometry(.09, 20, 14), brass, machine, 3.05, 6.75, -1.33);
  const vase = new T.Group(), brushes = new T.Group(), vaseSkin = { value: null }; vase.position.set(-.55, withSignup ? .2 : 0, -.25); machine.add(vase, brushes);
  if (withSignup) { add(turned([[0, 0], [.5, 0], [.52, .04], [.2, .08], [.2, .1], [.72, .12], [.74, .16], [.72, .2], [0, .2]], 56), walnut, machine, -.55, 0, -.25); }
  add(turned([[0, 0], [.34, 0], [.42, .08], [.62, .5], [.6, .85], [.36, 1.2], [.26, 1.35], [.36, 1.52], [.33, 1.52], [.22, 1.36], [.3, 1.1]], 64), mat({ map: picture(1024, 512, (p, w, h) => {
    { const g = p.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#b9582f'); g.addColorStop(.3, '#efd9b2'); g.addColorStop(.75, '#e6c596'); g.addColorStop(1, '#a04a26'); p.fillStyle = g; p.fillRect(0, 0, w, h); for (let i = 0; i < 3000; i++) { p.fillStyle = `rgba(110,55,20,${rand() * .16})`; p.fillRect(rand() * w, rand() * h, 1 + rand() * 5, 1 + rand() * 2); } } p.fillStyle = '#7a3a1c'; p.fillRect(0, h * .72, w, h * .06); p.fillRect(0, h * .26, w, h * .02);
    for (let i = 0; i < 9; i++) { const x = (i + .5) * w / 9, y = h * .5; p.strokeStyle = '#4b5a28'; p.lineWidth = 3; p.beginPath(); p.moveTo(x - 50, y + 60); p.quadraticCurveTo(x, y + 20, x + 46, y - 74); p.stroke(); for (let k = 0; k < 9; k++) { const t = k / 9, lx = x - 50 + 96 * t, ly = y + 60 - 120 * t; p.save(); p.translate(lx, ly); p.rotate(k % 2 ? -.2 : -2.4); p.fillStyle = k % 3 ? '#5f7a34' : '#3d5a26'; p.beginPath(); p.ellipse(17, 0, 17, 6, 0, 0, 7); p.fill(); p.restore(); } for (let k = 0; k < 5; k++) { p.save(); p.translate(x - 8, y + 14); p.rotate(k * 1.2566); p.fillStyle = '#c9452f'; p.beginPath(); p.ellipse(0, -14, 9, 14, 0, 0, 7); p.fill(); p.restore(); } p.fillStyle = '#f0b429'; p.beginPath(); p.arc(x - 8, y + 14, 6, 0, 7); p.fill(); }
  }), roughness: .5, clearcoat: .5, clearcoatRoughness: .3, side: T.DoubleSide }, 'MeshPhysicalMaterial'), vase);
  vaseSkin.value = vase.children[0].material;
  [[-.16, .1, 0x1e6b52], [.12, .02, 0xc83f4a], [.02, -.14, 0x27396b], [.2, .16, 0xe0a83a]].forEach(([x, z, color], i) => { const b = new T.Group(); b.position.set(-.55 + x * .6, 1.1, -.25 + z * .6); b.rotation.set(z * 1.6, 0, -x * 1.7); brushes.add(b); rod(V(0, 0, 0), V(0, .95, 0), .03, maple, b); add(new T.CylinderGeometry(.045, .035, .16, 16), steel, b, 0, 1.02); add(turned([[0, 0], [.045, 0], [.07, .1], [.04, .22], [0, .3]], 18), mat({ color, roughness: .8 }), b, 0, 1.1); });
  { const yarn = new T.Group(); yarn.position.set(.78, .46, -.2); machine.add(yarn); const wool = mat({ color: 0xb8432c, roughness: 1, bumpMap: worn, bumpScale: 2 }); add(new T.SphereGeometry(.42, 32, 20), wool, yarn); const g = new T.TorusGeometry(.43, .021, 7, 44); for (let i = 0; i < 80; i++) { const m = add(g, wool, yarn); const band = i % 3; m.rotation.set(band * 1.1 + (rand() - .5) * .75, band * 1.9 + (rand() - .5) * .75, 0); m.scale.setScalar(.97 + rand() * .06); } rod(V(-.3, .1, .2), V(.55, .95, .1), .024, steel, yarn); rod(V(.35, .1, .25), V(-.45, .98, 0), .024, steel, yarn); }

  await rest();
  /* ---------- Leaves and flowers: the flowers open with every right step ---------- */
  const leaves = [], blooms = [], away = V(0, 0, 0);
  const upright = new T.Vector3(0, 0, 1);
  function growAt(x, y, z, size, out) { const d = V(out[0] + (rand() - .5) * 1.5, out[1] + (rand() - .5) * 1.2, out[2] + (rand() - .2) * .9).normalize(), turn = new T.Quaternion().setFromUnitVectors(upright, d).multiply(new T.Quaternion().setFromAxisAngle(upright, rand() * 6.283)); leaves.push(new T.Matrix4().compose(V(x, y, z), turn, away.clone().setScalar(size * (.65 + rand() * .7)))); }
  function flowerAt(x, y, z, size, kind, step) { const d = V((rand() - .5) * .9, .15 + rand() * .5, 1).normalize(); blooms.push({ p: V(x, y, z), q: new T.Quaternion().setFromUnitVectors(upright, d).multiply(new T.Quaternion().setFromAxisAngle(upright, rand() * 6)), size, kind, step, open: .3, wait: rand() }); }
  const stem = mat({ color: 0x5b4a22, roughness: .9 });
  function vine(points, count, wide, size, flowers, step, out = [0, .2, 1]) {
    const curve = new T.CatmullRomCurve3(points.map((p) => V(...p))); add(new T.TubeGeometry(curve, points.length * 12, .022, 5), stem);
    for (let i = 0; i < count; i++) { const p = curve.getPoint(rand()); growAt(p.x + (rand() - .5) * wide, p.y + (rand() - .5) * wide, p.z + rand() * wide * .6, size, out); }
    for (let i = 0; i < flowers; i++) { const p = curve.getPoint((i + .3 + rand() * .4) / flowers); flowerAt(p.x + (rand() - .5) * wide * .7, p.y + (rand() - .5) * wide * .6, p.z + wide * .5 + .06, i % 3 === 0 ? .27 : .15, i % 3 === 0 ? 0 : 1, step); }
  }
  const spiral = (x, z, r, from, to, turns) => Array.from({ length: turns * 6 + 1 }, (_, i) => [x + Math.cos(i * 1.047) * r, from + (to - from) * i / (turns * 6), z + Math.sin(i * 1.047) * r]);
  vine(spiral(3.05, -1.35, .1, 2.95, 6.3, 4), 95, .34, .24, 8, 1);                               // up the wheel post
  vine(spiral(.75, -.55, .09, 2.95, 5.1, 3), 46, .26, .2, 5, 1);                                 // up the oud stand
  vine(spiral(-1.65, -.55, .09, 2.95, 5.6, 3), 46, .26, .2, 5, 1);
  vine([[-3.72, 2.95, .6], [-3.5, 2.75, .95], [-2.9, 2.5, 1.0], [-2.3, 2.62, .98], [-1.7, 2.42, .98], [-1.2, 2.6, .95]], 78, .3, .22, 9, 2);   // hanging from the shelf
  vine([[3.75, 2.95, .5], [3.6, 2.6, .92], [3.65, 2.1, .95], [3.5, 1.75, .9]], 60, .32, .22, 6, 2);
  vine([[1.2, 2.55, .95], [1.9, 2.42, 1.0], [2.6, 2.55, .98], [3.3, 2.45, .95]], 52, .26, .2, 6, 2);
  const shore = (from, to) => Array.from({ length: 9 }, (_, i) => { const a = from + (to - from) * i / 8; return [Math.cos(a) * 4.7, .05 + Math.sin(i * 2) * .04, Math.sin(a) * 2.48]; });
  vine(shore(3.35, 1.95), 230, .42, .23, 13, 3, [0, .7, .8]); vine(shore(1.35, -.25), 200, .42, .23, 11, 3, [0, .7, .8]); vine(shore(1.9, 1.4), 40, .26, .2, 4, 3, [0, .6, .9]);
  for (const x of [-4.3, -3.6, -1.1, .6, 3.4, 4.2]) { const z = Math.sqrt(1 - (x / 4.85) ** 2) * 2.52, l = .5 + rand() * .55; vine([[x, .04, z - .05], [x + .1, -.18, z + .12], [x, -.18 - l * .6, z + .05], [x + .12, -.18 - l, z - .08]], 26, .24, .2, 1, 3); }
  {
    const pos = [], uv = [], idx = [], n = 8; for (let i = 0; i <= n; i++) { const t = i / n, w = Math.sin(Math.PI * Math.pow(t, .72)) * .34 * (1 - t * .15); for (const e of [-1, -.5, 0, .5, 1]) { pos.push(e * w, t, Math.abs(e) * w * .55 - t * t * .3); uv.push(e / 2 + .5, t); } }
    for (let i = 0; i < n; i++) for (let j = 0; j < 4; j++) { const a = i * 5 + j; idx.push(a, a + 1, a + 5, a + 5, a + 1, a + 6); }
    const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new T.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals();
    const skin = picture(128, 256, (p, w, h) => { const c = p.createLinearGradient(0, h, 0, 0); c.addColorStop(0, '#2f5a26'); c.addColorStop(.6, '#5d8c36'); c.addColorStop(1, '#95ad48'); p.fillStyle = c; p.fillRect(0, 0, w, h); p.strokeStyle = 'rgba(222,232,150,.75)'; p.lineWidth = 5; p.beginPath(); p.moveTo(w / 2, h); p.lineTo(w / 2, 0); p.stroke(); p.lineWidth = 2; for (let y = 20; y < h; y += 26) for (const e of [-1, 1]) { p.beginPath(); p.moveTo(w / 2, y + 22); p.quadraticCurveTo(w / 2 + e * 30, y + 6, w / 2 + e * 62, y - 14); p.stroke(); } });
    const m = new T.InstancedMesh(g, mat({ map: skin, roughness: .5, side: T.DoubleSide }), leaves.length), c = new T.Color(); leaves.forEach((x, i) => { m.setMatrixAt(i, x); m.setColorAt(i, c.setHSL(.2 + rand() * .09, .28 + rand() * .3, .42 + rand() * .3)); }); m.castShadow = m.receiveShadow = true; machine.add(m);
  }
  const petals = (inner, outer, cup) => {
    const pos = [], col = [], idx = [], a1 = new T.Color(inner), a2 = new T.Color(outer), c = new T.Color(), n = 6;
    for (let k = 0; k < 5; k++) { const turn = k * 1.2566, start = pos.length / 3; for (let i = 0; i <= n; i++) { const t = i / n, w = .5 * Math.pow(Math.sin(Math.PI * Math.min(.985, .08 + t * .84)), .8); for (const e of [-1, -.5, 0, .5, 1]) { const y = t * (1 - Math.abs(e) * .1), x = e * w, z = cup * Math.sin(t * 1.9) - Math.pow(t, 3) * .3 + Math.abs(e) * .1 + k * .006; pos.push(x * Math.cos(turn) - y * Math.sin(turn), x * Math.sin(turn) + y * Math.cos(turn), z); c.copy(a1).lerp(a2, Math.min(1, t * 1.7)).multiplyScalar(1 - .16 * (1 - Math.abs(e)) * t); col.push(c.r, c.g, c.b); } } for (let i = 0; i < n; i++) for (let j = 0; j < 4; j++) { const a = start + i * 5 + j; idx.push(a, a + 1, a + 5, a + 5, a + 1, a + 6); } }
    const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setAttribute('color', new T.Float32BufferAttribute(col, 3)); g.setIndex(idx); g.computeVertexNormals(); return g;
  };
  const petalSkin = mat({ vertexColors: true, roughness: .55, side: T.DoubleSide }), pollen = mat({ color: 0xf2b22c, roughness: .6 });
  const gardens = [petals(0x8f1626, 0xf0644a, .34), petals(0xf3dc8a, 0xfff6e6, .2)].map((g, kind) => { const list = blooms.filter((b) => b.kind === kind), m = new T.InstancedMesh(g, petalSkin, list.length), heart = new T.InstancedMesh(kind ? new T.SphereGeometry(.13, 10, 8) : new T.CylinderGeometry(.05, .035, .75, 8).rotateX(Math.PI / 2).translate(0, 0, .42), pollen, list.length); m.castShadow = true; m.frustumCulled = heart.frustumCulled = false; machine.add(m, heart); return { list, m, heart }; });
  const place = new T.Matrix4(), scaleOf = V(1, 1, 1);
  function openFlowers(step, passed, all) { for (const { list, m, heart } of gardens) { let moved = all; list.forEach((b, i) => { const goal = step >= b.step ? 1 : .34, d = goal - b.open; if (!all && Math.abs(d) < .002) return; if (goal === 1 && b.open < .36 && (b.wait -= passed) > 0) return; b.open += d * Math.min(1, passed * 3.2); if (goal < 1) b.wait = rand(); moved = true; scaleOf.set(b.size * b.open, b.size * b.open, b.size * (1.9 - .9 * b.open) * b.open); place.compose(b.p, b.q, scaleOf); m.setMatrixAt(i, place); heart.setMatrixAt(i, place); }); if (moved) m.instanceMatrix.needsUpdate = heart.instanceMatrix.needsUpdate = true; } }
  openFlowers(0, 0, true);

  /* ---------- A small framed painting and photographs, from the Home pictures ---------- */
  const load = (name, done) => new T.TextureLoader().load(name, (t) => { t.colorSpace = T.SRGBColorSpace; t.anisotropy = 8; done(t); });
  load('/animation/assets/home/village-watercolor.webp', (t) => { t.repeat.set(.9, .62); t.offset.set(.03, .06); const g = new T.Group(); g.position.set(.72, 1.42, -1.05); g.rotation.set(-.1, -.06, 0); machine.add(g); add(block(1.72, 1.52, .1, .04), brass, g); add(new T.PlaneGeometry(1.5, 1.3), mat({ map: t, roughness: .85 }), g, 0, 0, .056); for (const x of [-.55, .55]) rod(V(x, .7, -.02), V(x * 1.25, -1.45, .1), .035, maple, g); add(block(1.8, .07, .2, .02), maple, g, 0, -.8, .06); });

  await rest();
  /* ---------- Lamps: more of them burn with every step ---------- */
  const glow = picture(128, 128, (p) => { const g = p.createRadialGradient(64, 64, 0, 64, 64, 64); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(.25, 'rgba(255,255,255,.45)'); g.addColorStop(1, 'rgba(255,255,255,0)'); p.fillStyle = g; p.fillRect(0, 0, 128, 128); });
  const wire = new T.CatmullRomCurve3([V(-7.5, 9.6, -1), V(-4.2, 8.35, -.9), V(-.6, 7.85, -.8), V(2.6, 8.55, -1), V(6.5, 10, -1.2)]), lamps = [];
  add(new T.TubeGeometry(wire, 80, .014, 6), ebony).castShadow = false;
  for (let i = 0; i < 12; i++) { const p = wire.getPointAt(.12 + i * .069), m = mat({ color: 0xffe3a6, emissive: 0xffb043, emissiveIntensity: .06, roughness: .2, transparent: true, opacity: .92 }); add(new T.CylinderGeometry(.045, .055, .12, 16), brass, machine, p.x, p.y - .07, p.z); const b = add(turned([[0, -.3], [.1, -.24], [.12, -.14], [.05, 0]], 24), m, machine, p.x, p.y - .12, p.z); b.castShadow = false; const halo = new T.Sprite(new T.SpriteMaterial({ map: glow, color: 0xffb648, transparent: true, opacity: 0, depthWrite: false })); halo.scale.setScalar(1.5); halo.position.set(p.x, p.y - .28, p.z + .1); machine.add(halo); lamps.push({ m, halo, now: .06 }); }

  await rest();
  /* ---------- Speed: everything that never moves becomes one piece for each material ---------- */
  function join(root, skip = []) {
    root.updateMatrixWorld(true); const back = root.matrixWorld.clone().invert(), sets = new Map();
    const collect = (o) => { if (skip.includes(o)) return; if (o.isMesh && !o.isInstancedMesh && o.material !== softSpot) { const k = o.material.uuid + o.castShadow; if (!sets.has(k)) sets.set(k, []); sets.get(k).push(o); } [...o.children].forEach(collect); };
    [...root.children].forEach(collect);
    for (const list of sets.values()) {
      if (list.length < 2) continue;
      const parts = list.map((o) => { const g = o.geometry.index ? o.geometry.toNonIndexed() : o.geometry.clone(); return g.applyMatrix4(back.clone().multiply(o.matrixWorld)); }), size = parts.reduce((n, g) => n + g.attributes.position.count, 0), g = new T.BufferGeometry();
      for (const [name, width] of [['position', 3], ['normal', 3], ['uv', 2], ...(list[0].material.vertexColors ? [['color', 3]] : [])]) { const all = new Float32Array(size * width); let at = 0; for (const part of parts) { if (part.attributes[name]) all.set(part.attributes[name].array, at); at += part.attributes.position.count * width; } g.setAttribute(name, new T.BufferAttribute(all, width)); }
      const m = new T.Mesh(g, list[0].material); m.castShadow = list[0].castShadow; m.receiveShadow = true; root.add(m); list.forEach((o) => o.removeFromParent());
    }
  }
  join(wheel); join(small); join(chain); join(loose); join(brushes); join(hammer); join(gate); pieces.forEach((p) => join(p.body));
  join(machine, [wheel, small, chain, loose, vase, brushes, hammer, gate, ball, plunger, ...pieces.map((p) => p.pivot), ...strings.map((x) => x.mesh)]);
  renderer.shadowMap.autoUpdate = false; renderer.shadowMap.needsUpdate = true;
  let detail = 1.5, slow = 0, quick = 0;                             // fewer pixels on a slow computer

  await rest();
  /* ---------- Time ---------- */
  let speed = 1, clock = 0; const moves = new Set();
  const smooth = (t) => t * t * (3 - 2 * t), heavy = (t) => t * t;
  const move = (seconds, step, ease = smooth) => new Promise((done) => { if (calm || !seconds) { step(1); return done(); } moves.add({ age: 0, seconds, step, ease, done }); });
  const wait = (seconds) => move(seconds, () => { });

  function placeBall(curve, t) { const before = ball.position.clone(), p = curve.getPointAt(t); ball.position.copy(p); const d = p.clone().sub(before), n = d.length(); if (n > 1e-5 && n < 1) ball.rotateOnWorldAxis(V(d.z, 0, -d.x).normalize(), n / R); }
  function pluck(power = .06, i = Math.floor(Math.random() * 5)) { strings[i * 2].power = strings[i * 2 + 1].power = power; onSound('string', i); }

  /* ---------- What the form wants, and what the machine has done ---------- */
  const want = { email: false, password: false, sent: false }, now = { ball: 0 };   // ball: 0 on the oud, 1 beside the pieces, 2 before the gate, 3 at the camera
  let busy = false, view = 'all', dim = 0, dimGoal = 0, joy = 0, wheelSpeed = .25, lampsOn = 0;
  const clay = { goal: withSignup ? .3 : 1, now: withSignup ? .3 : 1, done: !withSignup, spin: 0, paint: withSignup ? 0 : 1 }, bike = { state: '', turn: 0 };
  async function rollFromOud() {
    let last = -1; wheelSpeed = 5;
    await move(3.1, (t) => { placeBall(way1, t); const s = Math.floor(t / endOfStrings * 6); if (t < endOfStrings && s !== last) { last = s; pluck(.05, s % 5); } }, (t) => Math.pow(t, 1.35));
    onSound('wood', 1); now.ball = 1;
  }
  async function dominoes() {
    await move(.3, (t) => { hammer.rotation.z = -.62 - .3 * t; }); await move(.13, (t) => { hammer.rotation.z = -.92 + 1.1 * t; }, heavy);
    const rest = [1.13, 1.13, 1.12, 1.3], falls = [];
    for (let i = 0; i < 4; i++) { onSound('wood', 1 + i * .18); falls.push(move(.42, (t) => { pieces[i].fall = rest[i] * t; }, (t) => t < .82 ? heavy(t / .82) : 1 - Math.sin((t - .82) / .18 * Math.PI) * .035)); await wait(.23); }
    move(.7, (t) => { hammer.rotation.z = .18 - .8 * t; });
    await wait(.08); wheelSpeed = 6;
    await move(2, (t) => placeBall(way2, t * GATE), (t) => Math.pow(t, 1.25)); onSound('wood', 1.6); now.ball = 2;
  }
  async function picturesTaken() {
    await move(.18, (t) => { gate.rotation.z = -1.5 * t; gate.rotation.y = -1.2 * t; });
    await move(.42, (t) => placeBall(way2, GATE + (1 - GATE) * t), heavy);
    now.ball = 3; onSound('shutter'); onFlash(); joy = 1; wheelSpeed = 14; setView('all');
    await move(.07, (t) => { plunger.position.x = -1.13 + .08 * t; });
    move(.75, (t) => { const f = Math.pow(1 - t, 2.4); flashLight.intensity = 260 * f; flashBulb.emissiveIntensity = .25 + 14 * f; plunger.position.x = -1.05 - .08 * t; });
    await wait(.9); draw(); onPhoto(canvas, photoArea());
  }
  async function liftPieces() { await move(.55, (t) => { pieces.forEach((p) => { p.fall *= 1 - t; }); }); }
  async function ballBack(curve, from, to, seconds) { await move(seconds, (t) => placeBall(curve, from + (to - from) * t)); }
  async function follow() {
    if (busy) return; busy = true;
    for (let guard = 0; guard < 12; guard++) {
      if (now.ball >= 2 && !(want.email && want.password)) { await Promise.all([ballBack(way2, now.ball === 3 ? 1 : GATE, 0, .9), liftPieces()]); gate.rotation.set(0, 0, 0); joy = 0; now.ball = 1; }
      else if (now.ball === 1 && !want.email) { await ballBack(way1, 1, 0, 1.1); now.ball = 0; }
      else if (now.ball === 0 && want.email) await rollFromOud();
      else if (now.ball === 1 && want.password) await dominoes();
      else if (now.ball === 2 && want.sent) await picturesTaken();
      else break;
    }
    busy = false; speed = 1;
  }
  async function dropBall() {            // the email is not right: the ball leaves the strings
    if (busy || now.ball) return; busy = true;
    await move(.85, (t) => placeBall(way1, endOfStrings * .5 * t), heavy); pluck(.13, 1); pluck(.13, 3); onSound('wrong');
    const v = V(.6, 1.5, 1.75), p = ball.position; let age = 0;
    await move(1.6, (t) => { const step = t * 1.6 - age; age = t * 1.6; v.y -= 15 * step; p.addScaledVector(v, step); if (p.y < R) { p.y = R; if (v.y < -1) onSound('wood', 1.4); v.y *= -.5; v.x *= .8; v.z *= .7; } ball.rotateX(step * 9); }, (t) => t);
    await move(.2, (t) => ball.scale.setScalar(Math.max(.001, 1 - t))); ball.scale.setScalar(1);
    const home = way1.getPointAt(0); await move(.5, (t) => ball.position.set(home.x, home.y + 2.4 * (1 - t), home.z), heavy); pluck(.07, 2); busy = false; follow();
  }

  /* ---------- Views ---------- */
  const VIEWS = { all: [V(0, 3.5, 0), 1], oud: [V(-.5, 5.5, 0), .74], chess: [V(-.35, 4.0, 0), .7], camera: [V(.7, 2.2, .6), .72], vase: [V(-.4, 2.1, 0), .66], wheels: [V(1.3, 6.1, 0), .7] };
  const eye = { target: V(0, 4.15, 0), zoom: 1.12, x: 0, y: 0, px: 0, py: 0 }; let width = 1, height = 1, side = 0;
  function setView(name) { view = name; dimGoal = name === 'chess' ? 1 : 0; }
  function resize() {
    width = canvas.clientWidth; height = canvas.clientHeight; const wide = innerWidth > 900;
    renderer.setPixelRatio(Math.min(devicePixelRatio, detail)); renderer.setSize(width, height, false);
    camera.aspect = width / height; side = wide ? (document.documentElement.dir === 'rtl' ? 1 : -1) * width * (withSignup ? .215 : .2) : 0;
    eye.fit = Math.max(10.3, 11.2 / ((wide ? .6 : 1) * camera.aspect)) / 2 / Math.tan(14 * Math.PI / 180);
    camera.setViewOffset(width, height, side, 0, width, height);
  }
  function photoArea() { const h = height * .86, w = Math.min(width * .58, h * 1.12); return { x: (innerWidth > 900 ? width * .7 : width * .5) - w / 2, y: height * .06, w, h, width, height }; }

  let warmth = 0;
  function draw() { renderer.render(scene, camera); }
  let before = 0;
  function frame(time) {
    requestAnimationFrame(frame); if (time - before < 22 && !moves.size) return;    // calm moments need fewer pictures
    const real = time - before, passed = Math.min(.1, real / 1000 || 0); before = time; if (document.hidden) return; clock += passed;
    for (const m of [...moves]) { m.age += passed * speed; const t = Math.min(1, m.age / m.seconds); m.step(m.ease(t)); if (t === 1) { moves.delete(m); m.done(); } }
    for (const s of strings) if (s.power > .0008) { bendString(s, clock * 2); s.power *= Math.pow(.02, passed); } else if (s.power) { s.power = 0; bendString(s, 0); }
    for (const p of pieces) {                                      // a spring makes every piece grow out of the board
      p.speed += ((p.up ? 1 : 0) - p.rise) * 130 * passed; p.speed *= Math.pow(.0009, passed); p.rise += p.speed * passed;
      p.body.scale.y = Math.max(.01, p.rise); p.body.rotation.y = (1 - p.rise) * 3; p.pivot.rotation.z = p.fall; p.body.visible = p.rise > .01;
    }
    wheelSpeed += ((joy ? 5 : .25) - wheelSpeed) * passed * .8; wheel.rotation.z -= wheelSpeed * passed;
    // Clay rises on the potter's wheel while a name is written, then it gets its painting
    if (withSignup) {
      clay.now += (clay.goal - clay.now) * Math.min(1, passed * 5); clay.paint += ((clay.done ? 1 : 0) - clay.paint) * Math.min(1, passed * 2.5); clay.spin *= Math.pow(.35, passed); vase.rotation.y += clay.spin * passed;
      const wide = 1 + (1 - clay.now) * .35; vase.scale.set(wide, clay.now, wide); vaseSkin.value.color.setRGB(.36 + .64 * clay.paint, .2 + .8 * clay.paint, .12 + .88 * clay.paint); brushes.position.y = .2 - (1 - clay.paint) * .5; brushes.scale.setScalar(Math.max(.001, clay.paint)); brushes.visible = clay.paint > .05;
      brushes.position.x = -.55 * (1 - clay.paint); brushes.position.z = -.25 * (1 - clay.paint);
      const same = bike.state === 'match' || joy; chain.visible = bike.state !== 'miss'; loose.visible = !chain.visible; if (loose.visible) loose.position.y = Math.sin(clock * 9) * .012;
      bike.turn += ((same ? 7 : 0) - bike.turn) * Math.min(1, passed * 2); if (same) wheelSpeed = Math.max(wheelSpeed, bike.turn * .6); small.rotation.z -= (same ? wheelSpeed * 1.64 : bike.turn + (bike.kick || 0)) * passed; bike.kick = (bike.kick || 0) * Math.pow(.2, passed);
      if (Math.abs(clay.goal - clay.now) > .003) renderer.shadowMap.needsUpdate = true;
    }
    dim += (dimGoal * (joy ? 0 : 1) - dim) * Math.min(1, passed * 2.6);
    openFlowers(now.ball, passed, false);
    const base = dark() ? .62 : 1; warmth = base * (1 - dim * .74);
    key.intensity = 3.2 * warmth; rim.intensity = 1.5 * warmth; stageLight.intensity = 420 * dim + (dark() ? 60 : 0); for (const m of materials) m.envMapIntensity = .95 * (base * (1 - dim * .72));
    const lit = joy ? 12 : withSignup ? lampsOn : now.ball * 4 + (busy ? 1 : 0);
    lamps.forEach((lamp, i) => { const goal = i < lit ? 1.9 + Math.sin(clock * 3 + i * 1.7) * .25 : .06; lamp.now += (goal - lamp.now) * Math.min(1, passed * 5); lamp.m.emissiveIntensity = lamp.now; lamp.halo.material.opacity = Math.min(1, (lamp.now - .06) / 2.1); });
    const [target, zoom] = VIEWS[view], k = 1 - Math.pow(.09, passed); eye.target.lerp(target, k); eye.zoom += (zoom - eye.zoom) * k; eye.x += (eye.px - eye.x) * k; eye.y += (eye.py - eye.y) * k;
    const far = eye.fit * eye.zoom, a = -.1 + eye.x * .16, b = .2 + eye.y * .07;
    camera.position.set(eye.target.x + Math.sin(a) * Math.cos(b) * far, eye.target.y + Math.sin(b) * far, Math.cos(a) * Math.cos(b) * far); camera.lookAt(eye.target);
    if (moves.size || pieces.some((p) => Math.abs(p.speed) > .01)) renderer.shadowMap.needsUpdate = true;
    draw();
    if (real < 400) { slow = real > 40 ? slow + 1 : Math.max(0, slow - .5); if (slow > 14 && detail > .8) { detail -= .2; slow = 0; resize(); } }
  }
  new ResizeObserver(resize).observe(canvas); resize();
  // The graphics card prepares its programs beside the page. Without this wait the fields would not take a letter for seconds.
  await renderer.compileAsync(scene, camera); await rest(); requestAnimationFrame(frame);
  addEventListener('pointermove', (e) => { if (!calm && e.pointerType === 'mouse') { eye.px = e.clientX / innerWidth * 2 - 1; eye.py = e.clientY / innerHeight * 2 - 1; } });

  return {
    pluck, focus: setView, resize, dropBall, now, isBusy: () => busy,
    setEmail(ok) { want.email = ok; follow(); }, setPassword(ok) { want.password = ok; follow(); },
    setRules(list) { list.forEach((ok, i) => { if (pieces[i].up === ok) return; pieces[i].up = ok; onSound('wood', 1 + i * .15); }); },
    submit() { Object.assign(want, { email: true, password: true, sent: true }); pieces.forEach((p) => { p.up = true; }); speed = [5.5, 4.5, 2.2, 2.2][now.ball]; setView('camera'); follow(); },
    setName(part, done, typed) { if (typed) onSound('clay', part); if (done && !clay.done && typed) onSound('wood', 1.3); clay.goal = .3 + .7 * part; clay.done = done; clay.spin = Math.max(clay.spin, 7); if (calm) clay.now = clay.goal; },
    setConfirm(state, typed) { if (typed) bike.kick = 5; if (state !== bike.state && state) onSound(state === 'miss' ? 'wrong' : 'wood', 1.5); bike.state = state; },
    spinWheels() { bike.kick = 5; onSound('wheel'); },
    setLamps(count) { lampsOn = count; },
    // How the page opens after an answer from the server: 'refused' or 'done'
    open(state) {
      if (state === 'refused') { want.email = true; now.ball = 1; placeBall(way1, 1); pieces.forEach((p, i) => { p.up = true; p.rise = 1; p.fall = [1.13, 1.13, 1.12, 1.3][i]; }); setTimeout(async () => { await liftPieces(); if (!want.password) pieces.forEach((p) => { p.up = false; }); }, 1500); }
      if (state === 'done') { Object.assign(want, { email: true, password: true, sent: true }); now.ball = 3; placeBall(way2, 1); gate.rotation.set(0, -1.2, -1.5); hammer.rotation.z = -.62; pieces.forEach((p, i) => { p.up = true; p.rise = 1; p.fall = [1.13, 1.13, 1.12, 1.3][i]; }); Object.assign(clay, { goal: 1, now: 1, done: true, paint: 1 }); bike.state = 'match'; joy = 1; setTimeout(() => { draw(); onPhoto(canvas, photoArea()); }, 2600); }
      renderer.shadowMap.needsUpdate = true;
    },
    refuse() { want.sent = false; want.password = false; setView('chess'); follow(); },
    reset() { Object.assign(want, { email: false, password: false, sent: false }); pieces.forEach((p) => { p.up = false; }); setView('all'); follow(); },
  };
};
})();
