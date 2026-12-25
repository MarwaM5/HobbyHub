/* living-sky.js | The life in the sky at the top of the member pages. Day: a flock of birds and petals in the wind.
   Night: stars, fireflies and sometimes a shooting star. The flock turns away from the pointer, the fireflies come to it.
   It only draws. It stops when the sky is out of view, and it does not start for people who asked for less motion. */
function mountLivingSky(sky) {
  const canvas = sky.querySelector('canvas');
  const pen = canvas.getContext('2d');
  const calm = matchMedia('(prefers-reduced-motion: reduce)');
  if (!pen || calm.matches) return;

  const random = (from, to) => from + Math.random() * (to - from);
  const isNight = () => document.documentElement.dataset.theme === 'dark';
  const pointer = { x: -999, y: -999, wind: 0 };
  let width = 0, height = 0, frame = 0, last = 0, visible = true;
  let words = { left: 0, right: 0, top: 0, bottom: 0 };
  let birds = [], petals = [], stars = [], fireflies = [], shooting = null, nextShooting = 5;

  // One soft glow, drawn once and used for every firefly.
  const glow = document.createElement('canvas');
  glow.width = glow.height = 48;
  const glowPen = glow.getContext('2d'), light = glowPen.createRadialGradient(24, 24, 0, 24, 24, 24);
  light.addColorStop(0, 'rgba(255, 244, 200, 1)');
  light.addColorStop(.12, 'rgba(255, 217, 128, .85)');
  light.addColorStop(.4, 'rgba(255, 200, 100, .2)');
  light.addColorStop(1, 'rgba(255, 200, 100, 0)');
  glowPen.fillStyle = light;
  glowPen.fillRect(0, 0, 48, 48);

  function fill() {
    width = sky.clientWidth;
    height = sky.clientHeight;
    const sharp = Math.min(devicePixelRatio || 1, 2);
    canvas.width = width * sharp;
    canvas.height = height * sharp;
    pen.setTransform(sharp, 0, 0, sharp, 0, 0);
    const box = sky.getBoundingClientRect(), text = sky.querySelector('.mySkyWords').getBoundingClientRect();
    words = { left: text.left - box.left, right: text.right - box.left, top: text.top - box.top, bottom: text.bottom - box.top };
    const small = width < 768;
    const flockY = random(.16, .3) * height;
    birds = Array.from({ length: small ? 4 : 7 }, (_, i) => ({ x: width * .3 - i * 34 - random(0, 14), y: flockY + (i % 2 ? 1 : -1) * i * 9, push: 0, beat: random(0, 6), size: random(7, 11) }));
    petals = Array.from({ length: small ? 8 : 16 }, () => ({ x: random(0, width), y: random(0, height), size: random(4, 8), turn: random(0, 6), speed: random(14, 32), red: Math.random() < .5 }));
    stars = Array.from({ length: small ? 30 : 70 }, () => ({ x: random(0, width), y: random(0, height * .6), size: random(.6, 1.7), beat: random(0, 6) }));
    fireflies = Array.from({ length: small ? 10 : 20 }, () => ({ x: random(width * .35, width), y: random(height * .25, height * .85), beat: random(0, 6), way: random(0, 6) }));
  }

  // Petals almost disappear behind the words, so the text stays easy to read.
  function clearOfWords(x, y) {
    const away = Math.max(words.left - x, x - words.right, words.top - y, y - words.bottom);
    return Math.min(1, Math.max(.12, away / 70));
  }

  function drawBird(bird) {
    const wing = Math.sin(bird.beat) * bird.size * .7;
    pen.beginPath();
    pen.moveTo(bird.x - bird.size, bird.y - wing);
    pen.quadraticCurveTo(bird.x - bird.size * .4, bird.y - wing * .4 - 2, bird.x, bird.y);
    pen.quadraticCurveTo(bird.x + bird.size * .4, bird.y - wing * .4 - 2, bird.x + bird.size, bird.y - wing);
    pen.stroke();
  }

  function drawDay(step) {
    pen.strokeStyle = 'rgba(92, 62, 48, .62)';
    pen.lineWidth = 1.7;
    pen.lineCap = 'round';
    for (const bird of birds) {
      pen.globalAlpha = clearOfWords(bird.x, bird.y);
      const near = Math.hypot(bird.x - pointer.x, bird.y - pointer.y) < 130;
      if (near) bird.push = (bird.y < pointer.y ? -1 : 1) * 90;
      bird.push *= 1 - step * 1.4;
      bird.x += (38 + Math.abs(bird.push)) * step;
      bird.y += (bird.push + Math.sin(bird.beat * .12) * 5) * step;
      bird.beat += (near ? 15 : 7) * step;
      if (bird.x > width + 60) { bird.x = -random(60, 320); bird.y = random(.14, .36) * height; }
      drawBird(bird);
    }
    pen.globalAlpha = 1;
    for (const petal of petals) {
      petal.turn += step * 1.3;
      petal.x += (petal.speed + pointer.wind) * step;
      petal.y += (petal.speed * .5 + Math.sin(petal.turn) * 14) * step;
      if (petal.y > height + 10 || petal.x > width + 10 || petal.x < -80) { petal.x = random(-60, width * .8); petal.y = -10; }
      pen.save();
      pen.globalAlpha = clearOfWords(petal.x, petal.y);
      pen.translate(petal.x, petal.y);
      pen.rotate(petal.turn);
      pen.scale(1, .35 + Math.abs(Math.sin(petal.turn * 1.4)) * .5);
      pen.fillStyle = petal.red ? 'rgba(217, 97, 62, .72)' : 'rgba(240, 160, 70, .75)';
      pen.beginPath();
      pen.ellipse(0, 0, petal.size, petal.size * .6, 0, 0, 7);
      pen.fill();
      pen.restore();
    }
  }

  function drawNight(step, seconds) {
    for (const star of stars) {
      pen.globalAlpha = .35 + .5 * Math.abs(Math.sin(seconds * .7 + star.beat));
      pen.fillStyle = '#fff6df';
      pen.beginPath();
      pen.arc(star.x, star.y, star.size, 0, 7);
      pen.fill();
    }
    for (const fly of fireflies) {
      fly.way += random(-1.6, 1.6) * step * 3;
      const far = Math.hypot(pointer.x - fly.x, pointer.y - fly.y);
      const pull = far < 260 && far > 26 ? 26 / far : 0;
      fly.x += (Math.cos(fly.way) * 14 + (pointer.x - fly.x) * pull) * step;
      fly.y += (Math.sin(fly.way) * 11 + (pointer.y - fly.y) * pull) * step;
      if (fly.x < 0 || fly.x > width || fly.y < height * .15 || fly.y > height * .92) fly.way += Math.PI * step * 2;
      fly.x = Math.min(width, Math.max(0, fly.x));
      fly.y = Math.min(height * .95, Math.max(height * .1, fly.y));
      pen.globalAlpha = (.3 + .7 * Math.abs(Math.sin(seconds * 1.1 + fly.beat))) * clearOfWords(fly.x, fly.y);
      pen.drawImage(glow, fly.x - 15, fly.y - 15, 30, 30);
    }
    nextShooting -= step;
    if (nextShooting < 0) { shooting = { x: random(.35, .8) * width, y: random(.06, .2) * height, life: 1 }; nextShooting = random(8, 16); }
    if (shooting) {
      shooting.x += 420 * step; shooting.y += 150 * step; shooting.life -= step * 1.3;
      if (shooting.life <= 0) shooting = null;
      else {
        pen.globalAlpha = shooting.life; pen.strokeStyle = '#fff3d0'; pen.lineWidth = 2;
        pen.beginPath(); pen.moveTo(shooting.x, shooting.y); pen.lineTo(shooting.x - 70, shooting.y - 25); pen.stroke();
      }
    }
    pen.globalAlpha = 1;
  }

  function draw(now) {
    const step = Math.min((now - last) / 1000, .05);
    last = now;
    pen.clearRect(0, 0, width, height);
    pointer.wind *= 1 - step * 1.5;
    if (isNight()) drawNight(step, now / 1000); else drawDay(step);
    frame = requestAnimationFrame(draw);
  }
  function run() {
    cancelAnimationFrame(frame);
    if (!visible || document.hidden || calm.matches) return;
    last = performance.now();
    frame = requestAnimationFrame(draw);
  }

  sky.addEventListener('pointermove', (event) => {
    const box = sky.getBoundingClientRect(), x = event.clientX - box.left;
    if (pointer.x > -900) pointer.wind = Math.max(-160, Math.min(160, pointer.wind + (x - pointer.x) * .6));
    pointer.x = x;
    pointer.y = event.clientY - box.top;
    if (event.pointerType !== 'mouse') return;
    sky.style.setProperty('--mx', (x / width - .5).toFixed(3));
    sky.style.setProperty('--my', (pointer.y / height - .5).toFixed(3));
  });
  sky.addEventListener('pointerleave', () => { pointer.x = pointer.y = -999; });
  new ResizeObserver(() => { if (sky.clientWidth !== width || sky.clientHeight !== height) fill(); }).observe(sky);
  new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; run(); }).observe(sky);
  document.addEventListener('visibilitychange', run);
  calm.addEventListener('change', run);
  fill();
}

document.querySelectorAll('.mySky').forEach(mountLivingSky);
