/* stitch-scenes.js | Four living embroideries for "How HobbyHub Works".
   Each scene is drawn very small (76 x 76 dots) and every dot is then shown as one cross stitch on linen.
   discover: a compass that follows the pointer.   learn: a pot on the wheel, shaped by the pointer.
   connect: a dabke line that jumps when touched.  grow: an olive tree that grows and drops ripe olives. */
(() => {
  'use strict';

  const SIZE = 76, STITCH = 8, MIDDLE = SIZE / 2;
  const TAU = Math.PI * 2;
  const clamp = (v, min = 0, max = 1) => Math.max(min, Math.min(max, v));
  const mix = (a, b, t) => a + (b - a) * t;
  const isNight = () => document.documentElement.dataset.theme === 'dark';

  // Thread colours. The second value is used on the dark night linen.
  const THREADS = {
    red: ['#a82c35', '#e8646a'], wine: ['#741d2a', '#b63a4c'], gold: ['#d99a2b', '#f3c264'], cream: ['#fffaf0', '#fff4e0'],
    green: ['#2f7a55', '#58b98a'], pine: ['#1d5642', '#2f8a6c'], olive: ['#7f9148', '#a9bd6a'], teal: ['#1d7f86', '#4fd0c8'],
    navy: ['#2b3a78', '#8f9ff0'], clay: ['#c0673a', '#e08a58'], clayDark: ['#93472a', '#b3623c'], brown: ['#6d4529', '#b5835a'],
    skin: ['#c68d63', '#dba57c'], ink: ['#3a2a2c', '#e9dff5'], quiet: ['#cbb591', '#5a4f8f'],
  };

  // Hobbies around the compass, one letter per stitch.
  const HOBBIES = [
    { color: 'navy', rows: ['..xxx..', '.x.x.x.', 'xx.x.xx', 'x.xxx.x', 'xx.x.xx', '.x.x.x.', '..xxx..'] },
    { color: 'red', rows: ['...xxxx', '...x..x', '...x..x', '...x..x', '.xxx.xx', 'xxxxxxx', '.xx..x.'] },
    { color: 'pine', rows: ['...x...', '..xxx..', '..xxx..', '.xx.xx.', '.xx.xx.', 'xx...xx', 'xx...xx'] },
    { color: 'clay', rows: ['.x..x..', '..x..x.', 'xxxxxx.', 'xxxxx.x', 'xxxxx.x', 'xxxxxx.', '.xxxx..'] },
    { color: 'wine', rows: ['..xxx..', '..xxx..', '...x...', '..xxx..', '..xxx..', '.xxxxx.', 'xxxxxxx'] },
    { color: 'teal', rows: ['.....xx', '....xxx', '...xxx.', '..xxx..', '.xx....', 'xx.....', 'x......'] },
    { color: 'green', rows: ['....xxx', '..xxxxx', '.xxxxx.', '.xxxx..', 'xxxx...', 'xx.....', 'x......'] },
    { color: 'brown', rows: ['..xxx..', 'xxxxxxx', 'xx...xx', 'xx.x.xx', 'xx...xx', 'xxxxxxx', '.......'] },
  ];

  /* ---------- the four scenes. pen = small drawing tools, now = { time, grown, touch, pointer } ---------- */

  function discover(pen, now, memory) {
    const wanted = now.pointer ? Math.atan2(now.pointer.y, now.pointer.x) : now.time * 0.35 + Math.sin(now.time * 0.9) * 0.7;
    const turn = Math.atan2(Math.sin(wanted - (memory.angle ?? -1)), Math.cos(wanted - (memory.angle ?? -1)));
    memory.speed = ((memory.speed || 0) + turn * 0.16) * 0.72;
    memory.angle = (memory.angle ?? -1) + memory.speed;

    let nearest = 0, best = -2;
    HOBBIES.forEach((_, i) => {
      const near = Math.cos(memory.angle - (i / 8) * TAU);
      if (near > best) { best = near; nearest = i; }
    });
    HOBBIES.forEach((hobby, i) => {
      const angle = (i / 8) * TAU, x = MIDDLE + Math.cos(angle) * 29, y = MIDDLE + Math.sin(angle) * 29;
      if (i === nearest) pen.dot(x - 0.5, y - 0.5, 6.4, 'quiet');
      pen.bitmap(hobby.rows, x, y, hobby.color);
    });
    pen.ring(MIDDLE, MIDDLE, 20.5, 'gold', 1);
    // Eight-pointed star, the oldest star of tatreez.
    for (let i = 0; i < 8; i++) {
      const a = (i / 8) * TAU, long = i % 2 ? 10 : 15, side = 0.36;
      pen.shape([[0, 0], [Math.cos(a - side) * long * 0.45, Math.sin(a - side) * long * 0.45], [Math.cos(a) * long, Math.sin(a) * long]].map(([x, y]) => [MIDDLE + x, MIDDLE + y]), 'pine');
      pen.shape([[0, 0], [Math.cos(a + side) * long * 0.45, Math.sin(a + side) * long * 0.45], [Math.cos(a) * long, Math.sin(a) * long]].map(([x, y]) => [MIDDLE + x, MIDDLE + y]), 'olive');
    }
    const c = Math.cos(memory.angle), s = Math.sin(memory.angle);
    const point = (along, across) => [MIDDLE + c * along - s * across, MIDDLE + s * along + c * across];
    pen.shape([point(19, 0), point(0, 4), point(0, -4)], 'red');
    pen.shape([point(-15, 0), point(0, 4), point(0, -4)], 'cream');
    pen.dot(MIDDLE, MIDDLE, 2.4, 'gold');
  }

  function learn(pen, now, memory) {
    const top = 15, base = 55, rows = base - top;
    // The resting outline goes slowly from a bowl to a tall jar and back.
    const mood = 0.5 + 0.5 * Math.sin(now.time * 0.5);
    memory.shape ||= Array.from({ length: rows + 1 }, () => 11);
    for (let i = 0; i <= rows; i++) {
      const v = i / rows;
      const jar = 6 + 11 * Math.sin(Math.PI * Math.pow(clamp(v * 1.04), 0.72)) + (v < 0.12 ? (0.12 - v) * 30 : 0);
      const vase = 8 + 7 * Math.sin(Math.PI * clamp(v * 1.12 - 0.22)) + (v < 0.2 ? (0.2 - v) * 18 : 0);
      let wanted = mix(vase, jar, mood);
      if (now.pointer) {
        const y = MIDDLE + now.pointer.y * MIDDLE, x = Math.abs(now.pointer.x) * MIDDLE;
        const near = Math.exp(-Math.pow((top + i - y) / 7, 2));
        wanted = mix(wanted, clamp(x, 4, 23), near * 0.95);
      }
      memory.shape[i] = mix(memory.shape[i], wanted, 0.22);
    }
    pen.oval(MIDDLE, base + 5, 25, 5.5, 'brown');
    pen.oval(MIDDLE, base + 3, 25, 5, 'clayDark');
    pen.oval(MIDDLE, base + 2.5, 20, 3.4, 'gold');
    pen.box(MIDDLE - 3, base + 10, 6, 7, 'brown');
    for (let i = 0; i <= rows; i++) {
      const half = memory.shape[i], y = top + i;
      for (let x = Math.ceil(-half); x <= half; x++) {
        const across = clamp(x / half, -0.999, 0.999), around = Math.asin(across) / Math.PI + now.time * 0.55;
        let color = across < -0.62 ? 'clay' : across > 0.45 ? 'clayDark' : 'clay';
        const band = i - 15;
        if (band >= 0 && band < 9) {
          // Diamonds painted on the belly travel round with the wheel.
          const u = ((((around * 5) % 1) + 1) % 1) - 0.5, v = (band - 4) / 9;
          const diamond = Math.abs(u) + Math.abs(v);
          color = band === 0 || band === 8 ? 'wine' : diamond < 0.18 ? 'gold' : diamond < 0.42 ? 'cream' : 'red';
        } else if ((i + Math.floor(around * 6)) % 11 === 0) color = 'clayDark';
        pen.put(MIDDLE + x, y, color);
      }
    }
    pen.oval(MIDDLE, top, memory.shape[0], 2, 'clayDark');
    // Wet clay drops fly off while the wheel is being touched.
    for (let i = 0; i < 6; i++) {
      const life = (now.time * 1.3 + i / 6) % 1, side = i % 2 ? 1 : -1;
      if (now.touch > 0.3) pen.dot(MIDDLE + side * (18 + life * 16), 44 - Math.sin(life * Math.PI) * (12 + i * 2) + life * 8, 0.8, 'clay');
    }
  }

  function connect(pen, now, memory) {
    memory.beat = (memory.beat || 0) + 0.066 * mix(1.35, 2.7, now.touch) * TAU / 2;
    const beat = memory.beat, ground = 58;
    // Lamps on a string above the dance
    for (let x = 8; x <= 68; x++) pen.put(x, 14 + Math.pow((x - MIDDLE) / 30, 2) * -5 + 5, 'brown');
    for (let i = 0; i < 7; i++) {
      const x = 11 + i * 9, y = 20.5 - Math.pow((x - MIDDLE) / 30, 2) * 5;
      pen.dot(x, y, 1.7, (Math.floor(beat * 0.7) + i) % 3 ? 'gold' : 'red');
    }
    const people = [
      { robe: 'red', skirt: true }, { robe: 'pine' }, { robe: 'navy', skirt: true }, { robe: 'wine' }, { robe: 'teal', skirt: true },
    ].map((person, i) => {
      const jump = Math.max(0, Math.sin(beat - i * 0.35)) * mix(2.2, 7, now.touch);
      return { ...person, x: 12 + i * 13, y: ground - jump, kick: Math.sin(beat * 0.5 - i * 0.18) };
    });
    const hand = (a, b) => [(a.x + b.x) / 2, (a.y + b.y) / 2 - 16 + Math.sin(beat) * 1.2];
    people.forEach((person, i) => {
      const next = people[i + 1];
      if (!next) return;
      const [x, y] = hand(person, next);
      pen.line(person.x + 2, person.y - 21, x, y, 'skin', 1.6);
      pen.line(next.x - 2, next.y - 21, x, y, 'skin', 1.6);
    });
    people.forEach((person, i) => {
      const { x, y, kick } = person;
      const step = kick * 4.5;
      if (person.skirt) {
        pen.line(x - 1.5, y - 5, x - 1.5, y, 'skin', 1.4);
        pen.line(x + 1.5, y - 5, x + 1.5 + step * 0.6, y - Math.abs(step) * 0.5, 'skin', 1.4);
        const sway = Math.sin(beat + i) * 1.3;
        pen.shape([[x - 3, y - 22], [x + 3, y - 22], [x + 6 + sway, y - 4], [x - 6 + sway, y - 4]], person.robe);
        pen.line(x - 5.5 + sway, y - 5, x + 5.5 + sway, y - 5, 'gold', 1.1);
        pen.line(x, y - 20, x + sway * 0.5, y - 9, 'gold', 1.1);
      } else {
        pen.line(x - 1.7, y - 11, x - 1.7, y, 'ink', 2.2);
        pen.line(x + 1.7, y - 11, x + 1.7 + step, y - Math.abs(step) * 0.8, 'ink', 2.2);
        pen.shape([[x - 3.6, y - 22], [x + 3.6, y - 22], [x + 3.2, y - 10], [x - 3.2, y - 10]], person.robe);
        pen.line(x - 3, y - 12, x + 3, y - 12, 'gold', 1.4);
      }
      pen.dot(x, y - 25.4, 2.7, 'skin');
      if (person.skirt) {
        pen.shape([[x - 3.4, y - 21], [x - 3, y - 28], [x, y - 29.4], [x + 3, y - 28], [x + 3.4, y - 21], [x + 1.8, y - 25], [x - 1.8, y - 25]], 'cream');
      } else {
        pen.shape([[x - 3.2, y - 26], [x - 2.6, y - 28.6], [x + 2.6, y - 28.6], [x + 3.2, y - 26]], 'red');
        pen.line(x - 3, y - 26.6, x + 3, y - 26.6, 'ink', 1);
      }
    });
    for (let x = 6; x <= 70; x++) {
      pen.put(x, ground + 2, 'olive');
      if (x % 6 < 3) pen.put(x, ground + 4 + Math.abs((x % 6) - 1), 'red');
    }
    if (now.touch > 0.2) for (let i = 0; i < 9; i++) {
      const life = (now.time * 0.8 + i / 9) % 1;
      pen.dot(8 + ((i * 37) % 60), ground - 30 - Math.sin(life * Math.PI) * 14, 0.9, i % 2 ? 'gold' : 'red');
    }
  }

  // One tree is planned once, so its branches stay in place while the leaves move.
  function planTree() {
    let seed = 7;
    const random = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
    const branches = [], leaves = [];
    const branch = (x, y, angle, length, width, depth, start) => {
      const x2 = x + Math.cos(angle) * length, y2 = y + Math.sin(angle) * length;
      branches.push({ x, y, x2, y2, width, start });
      if (depth < 3) for (let i = 0; i < 9 + depth * 2; i++) leaves.push({ x: x2 + (random() - 0.5) * 15, y: y2 + (random() - 0.5) * 11, angle: random() * TAU, tone: random(), start: start + 0.12 + random() * 0.2 });
      if (!depth) return;
      const count = depth === 4 ? 3 : 2;
      for (let i = 0; i < count; i++) {
        const spread = count === 3 ? (i - 1) * 0.75 : (i ? 0.5 : -0.5);
        branch(x2, y2, angle + spread + (random() - 0.5) * 0.3, length * (0.72 + random() * 0.12), width * 0.66, depth - 1, start + 0.13);
      }
    };
    branch(MIDDLE, 62, -Math.PI / 2 - 0.06, 15, 6.2, 4, 0);
    const olives = leaves.filter((_, i) => i % 9 === 0).map((leaf, i) => ({ x: leaf.x + 1, y: leaf.y + 2, ripe: 0, fall: 0, i }));
    return { branches, leaves, olives };
  }

  function grow(pen, now, memory) {
    memory.tree ||= planTree();
    memory.age = Math.min(1.25, (memory.age || 0) + (now.grown > 0.35 ? 0.019 : 0));
    const { branches, leaves, olives } = memory.tree, age = memory.age;
    const wind = (y) => Math.sin(now.time * 1.5 + y * 0.09) * (62 - y) * mix(0.022, 0.055, now.touch);
    pen.ring(57, 17, 7.5 + Math.sin(now.time) * 0.4, 'gold', 1);
    pen.dot(57, 17, 5, 'gold');
    for (let i = 0; i < 8; i++) {
      const a = (i / 8) * TAU + now.time * 0.12;
      pen.line(57 + Math.cos(a) * 9.5, 17 + Math.sin(a) * 9.5, 57 + Math.cos(a) * 11.5, 17 + Math.sin(a) * 11.5, 'gold', 1);
    }
    pen.oval(MIDDLE, 64, 27, 4.5, 'olive');
    pen.oval(MIDDLE, 65.5, 25, 3.6, 'pine');
    branches.forEach((b) => {
      const part = clamp((age - b.start) / 0.22);
      if (!part) return;
      const x2 = mix(b.x, b.x2, part), y2 = mix(b.y, b.y2, part);
      pen.line(b.x + wind(b.y), b.y, x2 + wind(y2), y2, 'brown', Math.max(1.1, b.width * clamp(age * 1.3 - b.start)));
    });
    leaves.forEach((leaf) => {
      const part = clamp((age - leaf.start) / 0.2);
      if (part < 0.1) return;
      const x = leaf.x + wind(leaf.y), angle = leaf.angle + Math.sin(now.time * 2 + leaf.x) * 0.25, long = 2.7 * part;
      pen.line(x - Math.cos(angle) * long, leaf.y - Math.sin(angle) * long * 0.7, x + Math.cos(angle) * long, leaf.y + Math.sin(angle) * long * 0.7, leaf.tone < 0.4 ? 'green' : leaf.tone < 0.72 ? 'olive' : 'pine', 1.9);
    });
    if (age < 1) return;
    olives.forEach((olive) => {
      const near = now.pointer && Math.hypot(MIDDLE + now.pointer.x * MIDDLE - olive.x, MIDDLE + now.pointer.y * MIDDLE - olive.y) < 13;
      olive.ripe = clamp(olive.ripe + (near ? 0.12 : 0.004));
      if (olive.ripe >= 1) olive.fall += near || olive.fall ? 0.09 : 0.02 * (Math.random() < 0.05);
      const y = Math.min(63, olive.y + olive.fall * olive.fall * 24);
      if (olive.fall > 2.4) { olive.fall = 0; olive.ripe = 0; }
      if (olive.ripe > 0.15) pen.dot(olive.x + (olive.fall ? 0 : wind(olive.y)), y, 1.5, olive.ripe > 0.7 ? 'wine' : 'gold');
    });
  }

  const SCENES = { discover, learn, connect, grow };

  /* ---------- drawing small pictures and turning dots into stitches ---------- */

  function createPen(context, colors) {
    const fill = (name) => { context.fillStyle = colors[name]; };
    const pen = {
      put(x, y, color) { fill(color); context.fillRect(Math.round(x), Math.round(y), 1, 1); },
      box(x, y, w, h, color) { fill(color); context.fillRect(Math.round(x), Math.round(y), w, h); },
      oval(x, y, rx, ry, color) { fill(color); context.beginPath(); context.ellipse(x + 0.5, y + 0.5, Math.max(0.1, rx), ry, 0, 0, TAU); context.fill(); },
      dot(x, y, r, color) { pen.oval(x, y, r, r, color); },
      ring(x, y, r, color, width) { context.strokeStyle = colors[color]; context.lineWidth = width; context.beginPath(); context.arc(x + 0.5, y + 0.5, r, 0, TAU); context.stroke(); },
      line(x1, y1, x2, y2, color, width) { context.strokeStyle = colors[color]; context.lineWidth = width; context.lineCap = 'round'; context.beginPath(); context.moveTo(x1 + 0.5, y1 + 0.5); context.lineTo(x2 + 0.5, y2 + 0.5); context.stroke(); },
      shape(points, color) { fill(color); context.beginPath(); points.forEach(([x, y], i) => context[i ? 'lineTo' : 'moveTo'](x + 0.5, y + 0.5)); context.fill(); },
      bitmap(rows, x, y, color) {
        const left = Math.round(x - rows[0].length / 2), top = Math.round(y - rows.length / 2);
        rows.forEach((row, j) => [...row].forEach((letter, i) => { if (letter === 'x') pen.put(left + i, top + j, color); }));
      },
    };
    return pen;
  }

  const sheet = (width, height = width) => Object.assign(document.createElement('canvas'), { width, height });

  // One cross stitch: "cut" is its outline, "light" the shine and shadow of the two threads.
  function stitchTiles() {
    const cut = sheet(STITCH), light = sheet(STITCH);
    for (const [canvas, draws] of [
      [cut, [[1.3, 6.7, 6.7, 1.3, '#000', 3.9], [1.3, 1.3, 6.7, 6.7, '#000', 3.9]]],
      [light, [[1.3, 6.7, 6.7, 1.3, 'rgba(20,8,20,.17)', 3.4], [1.6, 2.3, 5.9, 6.6, 'rgba(20,8,20,.2)', 1], [1.8, 1.2, 6.8, 6.2, 'rgba(255,255,255,.3)', 1.2]]],
    ]) {
      const context = canvas.getContext('2d');
      context.lineCap = 'round';
      draws.forEach(([x1, y1, x2, y2, color, width]) => {
        context.strokeStyle = color; context.lineWidth = width;
        context.beginPath(); context.moveTo(x1, y1); context.lineTo(x2, y2); context.stroke();
      });
    }
    return { cut, light };
  }

  function mount(canvas, options = {}) {
    const scene = SCENES[canvas.dataset.scene];
    canvas.width = canvas.height = SIZE * STITCH;
    const output = canvas.getContext('2d');
    const small = sheet(SIZE), smallContext = small.getContext('2d', { willReadFrequently: true });
    const threads = sheet(canvas.width), threadContext = threads.getContext('2d');
    const tiles = stitchTiles();
    const cut = threadContext.createPattern(tiles.cut, 'repeat'), light = threadContext.createPattern(tiles.light, 'repeat');
    // Stitches appear from the left, where the thread comes in.
    const order = new Float32Array(SIZE * SIZE).map((_, i) => ((i % SIZE) / SIZE) * 0.55 + Math.abs(Math.floor(i / SIZE) / SIZE - 0.5) * 0.3 + Math.random() * 0.16);
    const memory = {};
    const now = { time: 3, grown: options.still ? 1 : 0, touch: 0, pointer: null };
    let colors, palette, awake = !!options.still, visible = false, timer = 0;

    function dress() {
      const night = isNight() ? 1 : 0;
      colors = Object.fromEntries(Object.entries(THREADS).map(([name, pair]) => [name, pair[night]]));
      palette = Object.values(colors).map((hex) => [1, 3, 5].map((at) => parseInt(hex.slice(at, at + 2), 16)));
    }
    function draw() {
      smallContext.clearRect(0, 0, SIZE, SIZE);
      scene(createPen(smallContext, colors), now, memory);
      const picture = smallContext.getImageData(0, 0, SIZE, SIZE), dots = picture.data;
      for (let i = 0; i < order.length; i++) {
        const p = i * 4;
        if (dots[p + 3] < 120) { dots[p + 3] = 0; continue; }
        // A real embroidery has a fixed set of threads, so soft edges go to the nearest one.
        let best = Infinity, thread = palette[0];
        for (const color of palette) {
          const far = (color[0] - dots[p]) ** 2 + (color[1] - dots[p + 1]) ** 2 + (color[2] - dots[p + 2]) ** 2;
          if (far < best) { best = far; thread = color; }
        }
        dots[p] = thread[0]; dots[p + 1] = thread[1]; dots[p + 2] = thread[2];
        dots[p + 3] = order[i] <= now.grown * 1.05 ? 255 : 34; // not stitched yet: the pattern is only printed
      }
      smallContext.putImageData(picture, 0, 0);
      threadContext.globalCompositeOperation = 'source-over';
      threadContext.clearRect(0, 0, threads.width, threads.height);
      threadContext.imageSmoothingEnabled = false;
      threadContext.drawImage(small, 0, 0, threads.width, threads.height);
      threadContext.globalCompositeOperation = 'destination-in';
      threadContext.fillStyle = cut;
      threadContext.fillRect(0, 0, threads.width, threads.height);
      threadContext.globalCompositeOperation = 'source-atop';
      threadContext.fillStyle = light;
      threadContext.fillRect(0, 0, threads.width, threads.height);
      output.clearRect(0, 0, canvas.width, canvas.height);
      output.shadowColor = 'rgba(30,15,25,.4)';
      output.shadowBlur = 3;
      output.shadowOffsetY = 2;
      output.drawImage(threads, 0, 0);
    }
    function tick() {
      timer = 0;
      if (!visible || document.hidden) return;
      now.time += 0.066;
      if (awake) now.grown = Math.min(1, now.grown + 0.034);
      now.touch = mix(now.touch, now.pointer ? 1 : 0, 0.12);
      draw();
      run();
    }
    // About 15 pictures a second, like stop motion made with thread.
    function run() { if (!timer && !options.still) timer = setTimeout(() => requestAnimationFrame(tick), 60); }

    const area = canvas.closest('a') || canvas;
    const follow = (event) => {
      const box = canvas.getBoundingClientRect();
      now.pointer = { x: clamp(((event.clientX - box.left) / box.width) * 2 - 1, -1.6, 1.6), y: clamp(((event.clientY - box.top) / box.height) * 2 - 1, -1.6, 1.6) };
    };
    if (!options.still) {
      area.addEventListener('pointermove', follow, { passive: true });
      area.addEventListener('pointerdown', follow, { passive: true });
      ['pointerleave', 'pointercancel'].forEach((name) => area.addEventListener(name, () => { now.pointer = null; }));
      document.addEventListener('visibilitychange', run);
    }
    document.addEventListener('hh:theme', () => { dress(); draw(); });
    new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; run(); }, { rootMargin: '80px' }).observe(canvas);
    dress();
    if (options.still) memory.age = 1.25;
    draw();
    return { wake() { awake = true; } };
  }

  window.StitchScenes = Object.freeze({ mount });
})();
