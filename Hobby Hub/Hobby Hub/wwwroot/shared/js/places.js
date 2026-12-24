/* places.js | Life for the openings of the public pages (see .openArt in places.css), and stitched pictures.
   Every page still works without it. */
(() => {
  'use strict';
  const still = matchMedia('(prefers-reduced-motion: reduce)').matches;

  // Discover: the wheel turns slowly. Dragging turns it by hand.
  function turnWheel(wheel) {
    const ring = wheel.querySelector('.wheelRing');
    let angle = 0, speed = still ? 0 : 7, held = null, last = 0, shown = true;
    const show = () => ring.style.setProperty('--turn', angle + 'deg');
    wheel.addEventListener('pointerdown', (event) => { held = event.clientX; wheel.setPointerCapture(event.pointerId); });
    wheel.addEventListener('pointermove', (event) => {
      if (held === null) return;
      speed = (event.clientX - held) * 14;
      angle += (event.clientX - held) * 0.28;
      held = event.clientX;
      show();
    });
    ['pointerup', 'pointercancel'].forEach((name) => wheel.addEventListener(name, () => { held = null; }));
    if (still) return;
    new IntersectionObserver(([entry]) => { shown = entry.isIntersecting; }).observe(wheel);
    requestAnimationFrame(function tick(now) {
      const step = Math.min(0.05, (now - last) / 1000);
      last = now;
      if (shown && held === null) {
        speed += ((speed < 0 ? -7 : 7) - speed) * Math.min(1, step * 1.6);
        angle += speed * step;
        show();
      }
      requestAnimationFrame(tick);
    });
  }

  // AI: write one wish, show its picture, then write the next one.
  function writeWishes(idea) {
    const line = idea.querySelector('.ideaWish'), pictures = [...idea.querySelectorAll('img')];
    const wishes = line.dataset.wishes.split('|');
    pictures[0].classList.add('isShown');
    if (still) return;
    const wait = (time) => new Promise((done) => setTimeout(done, time));
    (async () => {
      for (let turn = 1; ; turn++) {
        await wait(3600);
        if (document.hidden) continue;
        const wish = wishes[turn % wishes.length];
        for (let end = 1; end <= wish.length; end++) { line.textContent = wish.slice(0, end); await wait(38); }
        const shown = idea.querySelector('.isShown');
        pictures.forEach((picture) => picture.classList.remove('isBehind'));
        shown.classList.replace('isShown', 'isBehind');
        pictures[turn % pictures.length].classList.remove('isBehind');
        pictures[turn % pictures.length].classList.add('isShown');
      }
    })();
  }

  // Category: the front picture goes to the back of the deck.
  function dealDeck(deck) {
    let cards = [...deck.children];
    const place = () => cards.forEach((card, index) => {
      card.style.setProperty('--at', Math.min(index, 3));
      card.classList.toggle('isDeep', index > 2);
    });
    place();
    if (still || cards.length < 2) return;
    setInterval(() => {
      if (document.hidden) return;
      const front = cards[0];
      front.classList.add('isLeaving');
      setTimeout(() => {
        cards = [...cards.slice(1), front];
        front.classList.remove('isLeaving');
        place();
      }, 480);
    }, 3400);
  }

  document.addEventListener('hh:deck-ready', () => dealDeck(document.querySelector('.deck')), { once: true });
  const start = () => {
    window.StitchPicture?.mount();
    document.querySelectorAll('.wheel').forEach(turnWheel);
    document.querySelectorAll('.idea').forEach(writeWishes);
  };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
  else start();
})();
