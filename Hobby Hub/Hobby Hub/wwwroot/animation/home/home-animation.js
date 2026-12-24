/* home-animation.js | Movement for the home page after home.js has filled it.
   The hero has its own file (city-hero.js). Everything here is decoration, except the four community links. */
(() => {
  'use strict';

  const VILLAGES = { drawing: 'watercolor', guitar: 'guitar', homeGardening: 'homegardening', reading: 'reading' };

  // Four real communities. Guests see the introduction first; members open the community itself.
  function showVillages() {
    document.getElementById('hhIslandGrid').innerHTML = Object.keys(VILLAGES).map((id, index) => {
      const hobby = hobbies.find((item) => item.id === id);
      if (!hobby) return '';
      const link = isMember() ? buildUrl('communityFeed', '?id=' + encodeURIComponent(id) + '&u=1') : buildUrl('groupsIntro');
      return `<a class="villageHouse reveal" style="--delay:${index * 90}ms" href="${link}">
        <span class="villageWindow" aria-hidden="true"><img src="${getRoot()}animation/assets/home/village-${VILLAGES[id]}.webp" alt="" width="600" height="760" loading="lazy" decoding="async"></span>
        <strong>${escapeHtml(hobby.name)} Community</strong>
        <small>Explore this little world <span aria-hidden="true">↗</span></small>
      </a>`;
    }).join('');
    initReveal();
  }

  // The thread is sewn with the scroll, and each step wakes up when the thread reaches it.
  function sewThread(still) {
    const road = document.querySelector('.stepsRoad');
    const steps = [...road.querySelectorAll('.stepCard')];
    const scenes = steps.map((step) => StitchScenes.mount(step.querySelector('canvas'), { still }));
    const sew = (amount) => {
      road.style.setProperty('--sewn', amount);
      steps.forEach((step, index) => {
        const reached = amount > 0.1 + index * 0.23;
        step.classList.toggle('isAwake', reached);
        if (reached) scenes[index].wake();
      });
    };
    if (still) return sew(1);
    let waiting = false;
    const update = () => {
      waiting = false;
      const box = road.getBoundingClientRect();
      if (box.bottom < -200 || box.top > innerHeight + 200) return;
      const start = innerHeight * 0.88, distance = innerHeight * 0.45 + box.height * 0.55;
      sew(Math.max(0, Math.min(1, (start - box.top) / distance)));
    };
    const queue = () => { if (!waiting) { waiting = true; requestAnimationFrame(update); } };
    addEventListener('scroll', queue, { passive: true });
    addEventListener('resize', queue, { passive: true });
    update();
  }

  // Golden dust in the world behind the portal
  function scatterMotes() {
    document.querySelector('.worldMotes').innerHTML = Array.from({ length: innerWidth < 768 ? 14 : 34 }, () => {
      const value = (from, to) => (from + Math.random() * (to - from)).toFixed(1);
      return `<i style="left:${value(0, 100)}%;top:${value(0, 100)}%;--size:${value(3, 8)}px;--time:${value(9, 20)}s;--late:-${value(0, 20)}s;--sway:${value(-90, 90)}px"></i>`;
    }).join('');
  }

  let started = false;
  function init() {
    if (started) return;
    started = true;
    const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    showVillages();
    StitchPicture.mount();
    sewThread(still);
    ChapterSky.mount(document.getElementById('nextChapter'), still);
    if (!still) scatterMotes();
    CityHero.mount(document.getElementById('hero'));
  }
  document.addEventListener('hh:home-ready', init, { once: true });
  if (document.getElementById('categoryGrid')?.children.length) init();
})();
