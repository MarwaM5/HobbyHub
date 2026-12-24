/* chapter-sky.js | Last section of Home: loose stars gather into hobbies, one constellation after another.
   The pointer pushes the stars, a click calls the next hobby. Decoration only. */
(() => {
  'use strict';
  // Each drawing fits a 100 x 100 box.
  const DRAWINGS = [
    'M45 30C45 42 36 47 30 57C18 77 28 97 50 97C72 97 82 77 70 57C64 47 55 42 55 30 M45 30L45 9L55 9L55 30 M45 9L27 3 M55 9L40 1 M47.5 9L47.5 84 M52.5 9L52.5 84 M37 84L63 84 M41 63a9 9 0 1 0 18 0a9 9 0 1 0 -18 0',
    'M10 32L31 32L37 21L63 21L69 32L90 32L90 80L10 80Z M33 56a17 17 0 1 0 34 0a17 17 0 1 0 -34 0 M42 56a8 8 0 1 0 16 0a8 8 0 1 0 -16 0 M75 41L83 41',
    'M6 84L46 24L86 84Z M46 24L34 84 M46 24L58 84 M46 24L46 14 M78 18a8 8 0 1 0 16 0a8 8 0 1 0 -16 0',
    'M6 68a18 18 0 1 0 36 0a18 18 0 1 0 -36 0 M58 68a18 18 0 1 0 36 0a18 18 0 1 0 -36 0 M24 68L40 42L67 42L51 68L24 68 M51 68L37 33 M30 33L44 33 M76 68L64 30L75 27',
    'M37 12L63 12 M40 12C40 28 23 34 23 55C23 74 38 82 40 92L60 92C62 82 77 74 77 55C77 34 60 28 60 12 M25 46L75 46 M24 62L76 62 M39 20C26 16 18 26 26 38 M61 20C74 16 82 26 74 38',
    'M28 92L74 92L74 83L28 83Z M34 83C36 66 49 60 49 46C41 50 35 55 28 52C23 48 26 42 32 36C36 26 42 20 52 18L55 8L61 19C76 28 77 56 68 83 M45 33a2.4 2.4 0 1 0 4.8 0a2.4 2.4 0 1 0 -4.8 0'
  ];
  const COUNT = 210, HOLD = 5.2, TRAVEL = 1.9;
  const mix = (a, b, t) => a + (b - a) * t;
  const ease = (t) => t * t * (3 - 2 * t);

  // Spread COUNT stars along the lines. "start" marks a star that has no line to the star before it.
  function starsOf(drawing) {
    const lines = drawing.split(/(?=M)/).map((d) => {
      const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
      path.setAttribute('d', d);
      return { path, length: path.getTotalLength() };
    });
    const total = lines.reduce((sum, line) => sum + line.length, 0);
    const stars = [];
    lines.forEach((line, index) => {
      const last = index === lines.length - 1;
      const share = last ? COUNT - stars.length : Math.max(3, Math.round(COUNT * line.length / total));
      for (let i = 0; i < share; i++) {
        const point = line.path.getPointAtLength(line.length * i / Math.max(1, share - 1));
        stars.push({ x: point.x / 100 - 0.5, y: point.y / 100 - 0.5, start: i === 0 });
      }
    });
    return stars.slice(0, COUNT);
  }

  function mount(section, still) {
    const canvas = section.querySelector('canvas'), pen = canvas.getContext('2d');
    const shapes = DRAWINGS.map(starsOf);
    const stars = Array.from({ length: COUNT }, () => ({ turn: Math.random() * 6.28, late: Math.random() * 0.35, size: 0.8 + Math.random() ** 3 * 2, dx: 0, dy: 0 }));
    const far = Array.from({ length: 240 }, () => ({ x: Math.random(), y: Math.random() ** 1.3, size: 0.4 + Math.random() * 1.1, turn: Math.random() * 6.28 }));
    const pointer = { x: -9999, y: -9999 };
    let width = 0, height = 0, shape = 0, before = 0, clock = still ? TRAVEL : 0, time = 0, last = 0, frame = 0;

    function resize() {
      const ratio = Math.min(devicePixelRatio || 1, 2);
      width = canvas.clientWidth; height = canvas.clientHeight;
      canvas.width = width * ratio; canvas.height = height * ratio;
      pen.setTransform(ratio, 0, 0, ratio, 0, 0);
      if (still) draw();
    }
    function next() { before = shape; shape = (shape + 1) % shapes.length; clock = 0; }

    function draw() {
      pen.clearRect(0, 0, width, height);
      const tall = width < 768;
      const size = tall ? Math.min(width * 0.68, 330) : Math.min(height * 0.56, width * 0.36);
      const cx = tall ? width / 2 : width * (document.dir === 'rtl' ? 0.27 : 0.73), cy = tall ? height - size * 0.5 - 170 : height * 0.41;
      pen.fillStyle = '#fff';
      for (const star of far) {
        pen.globalAlpha = 0.35 + 0.3 * Math.sin(time * 1.3 + star.turn);
        pen.fillRect(star.x * width, star.y * height * 0.86, star.size, star.size);
      }
      const from = shapes[before], to = shapes[shape];
      const places = stars.map((star, i) => {
        const t = ease(Math.max(0, Math.min(1, (clock / TRAVEL - star.late) / 0.65)));
        const loose = Math.sin(t * Math.PI) * 0.22;
        const x = cx + (mix(from[i].x, to[i].x, t) + Math.cos(star.turn + t * 3) * loose) * size + Math.sin(time * 0.7 + star.turn) * 1.2;
        const y = cy + (mix(from[i].y, to[i].y, t) + Math.sin(star.turn + t * 3) * loose) * size + Math.cos(time * 0.6 + star.turn) * 1.2;
        const px = x - pointer.x, py = y - pointer.y, distance = Math.hypot(px, py) || 1;
        const push = Math.max(0, 1 - distance / 120) * 46;
        star.dx = mix(star.dx, px / distance * push, 0.14);
        star.dy = mix(star.dy, py / distance * push, 0.14);
        return [x + star.dx, y + star.dy];
      });
      const joined = ease(Math.max(0, Math.min(1, (clock - TRAVEL * 0.8) / 0.8)));
      if (joined > 0) {
        pen.globalAlpha = joined * 0.55;
        pen.strokeStyle = '#ffdf9e';
        pen.lineWidth = 1.1;
        pen.beginPath();
        places.forEach(([x, y], i) => { if (to[i].start) pen.moveTo(x, y); else pen.lineTo(x, y); });
        pen.stroke();
      }
      places.forEach(([x, y], i) => {
        const star = stars[i], shine = 0.72 + 0.28 * Math.sin(time * 2 + star.turn);
        pen.fillStyle = '#ffcf7a';
        pen.globalAlpha = 0.13 * shine;
        pen.beginPath(); pen.arc(x, y, star.size * 4.2, 0, 6.29); pen.fill();
        pen.fillStyle = '#fff8e6';
        pen.globalAlpha = shine;
        pen.beginPath(); pen.arc(x, y, star.size, 0, 6.29); pen.fill();
      });
      pen.globalAlpha = 1;
    }
    function tick(now) {
      const step = Math.min(0.05, (now - last) / 1000 || 0);
      last = now; time += step; clock += step;
      if (clock > TRAVEL + HOLD) next();
      draw();
      frame = requestAnimationFrame(tick);
    }

    new ResizeObserver(resize).observe(canvas);
    resize();
    if (still) { clock = TRAVEL * 2; return draw(); }
    section.addEventListener('pointermove', (event) => {
      const box = canvas.getBoundingClientRect();
      pointer.x = event.clientX - box.left; pointer.y = event.clientY - box.top;
    });
    section.addEventListener('pointerleave', () => { pointer.x = pointer.y = -9999; });
    canvas.addEventListener('click', next);
    // Draw only while the section is on screen.
    new IntersectionObserver(([entry]) => {
      cancelAnimationFrame(frame);
      if (entry.isIntersecting) { last = performance.now(); frame = requestAnimationFrame(tick); }
    }).observe(section);
  }
  window.ChapterSky = Object.freeze({ mount });
})();
