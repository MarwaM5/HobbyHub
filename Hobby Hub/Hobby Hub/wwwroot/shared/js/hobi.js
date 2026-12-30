/* hobi.js | Hobi, the assistant: his moods, the chat window and the messages.
   He starts only on pages that include _Hobi.cshtml. The server decides what each person may see or do. */
(() => {
  'use strict';
  const hobi = document.querySelector('#hobi');
  if (!hobi) return;
  const find = (selector) => hobi.querySelector(selector);
  const body = find('.hobiBody'), chat = find('.hobiChat'), talk = find('.hobiTalk'), form = find('.hobiWrite');
  const field = find('textarea'), send = find('.hobiWrite button'), status = find('.hobiTop p');
  const pictures = [...body.querySelectorAll('img')];
  const calm = matchMedia('(prefers-reduced-motion: reduce)');
  const remember = (name, value) => { try { localStorage.setItem(name, value); } catch { /* Private browsing. */ } };
  const recall = (name) => { try { return localStorage.getItem(name); } catch { return null; } };

  /* ---------- Moods ---------- */
  // The text people see under his name for each mood.
  const SAYS = { listening: 'Listening', thinking: 'Thinking', working: 'Looking it up', celebrate: 'Done', confused: 'Not sure I understood', sorry: 'Something went wrong', sleepy: 'Resting' };
  let mood = 'idle', front = 0, timer = 0, sleepTimer = 0;

  const address = (name) => `${hobi.dataset.pictures}hobi-${name}-${document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light'}.webp`;

  // The new picture is loaded first and then the two change places, so he never disappears.
  function draw(name) {
    const next = pictures[1 - front], src = address(name);
    if (pictures[front].getAttribute('src') === src) return;
    next.setAttribute('src', src);
    next.decode().catch(() => {}).then(() => {
      if (next.getAttribute('src') !== src || !next.naturalWidth) return;
      pictures[front].classList.remove('isOn');
      next.classList.add('isOn');
      front = 1 - front;
    });
  }

  function feel(name, forMs = 0, then = 'idle') {
    clearTimeout(timer);
    mood = name;
    body.classList.toggle('isThinking', name === 'thinking' || name === 'working');
    body.classList.toggle('isHappy', name === 'celebrate' || name === 'excited');
    status.textContent = SAYS[name] || 'Ready to help';
    draw(name);
    if (forMs) timer = setTimeout(() => feel(then), forMs);
    clearTimeout(sleepTimer);
    if (name === 'idle') sleepTimer = setTimeout(() => { if (mood === 'idle') feel('sleepy'); }, 90000);
  }

  // A blink every few seconds, only while he rests.
  (function blink() {
    setTimeout(() => {
      if (mood === 'idle' && !calm.matches && !document.hidden) {
        draw('blink');
        setTimeout(() => { if (mood === 'idle') draw('idle'); }, 190);
      }
      blink();
    }, 4200 + Math.random() * 4200);
  })();

  document.addEventListener('hh:theme', () => draw(mood));
  body.addEventListener('pointerenter', () => { if (!isOpen()) feel(mood === 'sleepy' ? 'excited' : 'curious'); });
  body.addEventListener('pointerleave', () => { if (!isOpen()) feel('idle'); });

  /* ---------- Opening and closing ---------- */
  const isOpen = () => !chat.hidden;

  function open() {
    hobi.classList.remove('isSmall');
    remember('hhHobi', 'here');
    hobi.classList.add('isOpen');
    chat.hidden = false;
    body.setAttribute('aria-expanded', 'true');
    if (!talk.children.length) greet();
    feel('happy', 1800);
    field.focus();
  }
  function close() {
    chat.hidden = true;
    hobi.classList.remove('isOpen');
    body.setAttribute('aria-expanded', 'false');
    feel('bye', 1500);
    body.focus();
  }
  body.addEventListener('click', () => isOpen() ? close() : open());
  find('[data-hobi-close]').addEventListener('click', close);
  find('[data-hobi-small]').addEventListener('click', () => { close(); hobi.classList.add('isSmall'); remember('hhHobi', 'small'); feel('mischief', 1600); });
  hobi.addEventListener('keydown', (event) => { if (event.key === 'Escape' && isOpen()) { event.stopPropagation(); close(); } });
  if (recall('hhHobi') === 'small') hobi.classList.add('isSmall');

  /* ---------- Messages ---------- */
  let history = [], waiting = false;

  // textContent only: an answer is text, never HTML. translate="no" keeps language.js away from it.
  function say(text, mine = false) {
    const line = document.createElement('p');
    line.className = mine ? 'fromMe' : 'fromHobi';
    line.setAttribute('translate', 'no');
    line.dir = /[\u0600-\u06FF]/.test(text) ? 'rtl' : 'ltr';          // An Arabic answer may start with an English class name.
    line.textContent = text;
    talk.append(line);
    talk.scrollTop = talk.scrollHeight;
    return line;
  }
  function showCards(cards = [], arabic = false, changed = false) {
    for (const card of cards) {
      // Links stay inside HobbyHub.
      if (typeof card.href !== 'string' || !/^\/(?![\/\\])/.test(card.href)) continue;
      const link = document.createElement('a');
      link.className = 'hobiCard';
      if (!card.siteText) link.dir = arabic ? 'rtl' : 'ltr';          // An Arabic answer reads from the right, also on the English page.
      if (!card.siteText) link.setAttribute('translate', 'no');   // Names of pages and hobbies are in ar.js. Class titles are not.
      link.href = card.href;
      // The open page still shows what was there before, so its own link loads it again.
      if (changed && link.pathname === location.pathname) link.addEventListener('click', () => setTimeout(() => location.reload()));
      const title = document.createElement('strong'), more = document.createElement('span');
      title.textContent = card.title;
      title.dir = 'auto';
      more.textContent = card.more || '';
      if (card.kind) {
        const kind = document.createElement('em');
        kind.textContent = card.kind;
        link.append(kind);
      }
      link.append(title, more);
      talk.append(link);
    }
  }
  function showQuestions(questions = []) {
    talk.querySelector('.hobiAsk')?.remove();
    if (!questions.length) return;
    const row = document.createElement('div');
    row.className = 'hobiAsk';
    for (const question of questions.slice(0, 6)) {
      const button = document.createElement('button');
      button.type = 'button';
      button.textContent = question;
      button.addEventListener('click', () => ask(button.textContent));
      row.append(button);
    }
    talk.append(row);
    talk.scrollTop = talk.scrollHeight;
  }
  function greet() {
    const hello = document.createElement('p');
    hello.className = 'fromHobi';
    hello.textContent = hobi.dataset.hello;
    talk.append(hello);
    showQuestions(hobi.dataset.questions.split('|').filter(Boolean));
  }

  async function ask(text) {
    text = text.trim();
    if (!text || waiting) return;
    waiting = send.disabled = true;
    talk.querySelector('.hobiAsk')?.remove();
    talk.querySelectorAll('.hobiCard').forEach((card) => { card.dataset.old = ''; });
    say(text, true);
    field.value = '';
    feel('thinking');
    const slow = setTimeout(() => feel('working'), 2500);
    let first = null;
    try {
      const answer = await request(text);
      if (answer.theme && typeof applySiteTheme === 'function') {
        applySiteTheme(answer.theme);
        document.dispatchEvent(new CustomEvent('hh:colours', { detail: answer.theme }));
      }
      first = say(answer.reply);
      showCards(answer.cards, /[ء-ي]/.test(answer.reply), answer.changed);
      showQuestions(answer.questions);
      // Data of an account is not kept in the history, because the history goes to the model with the next question.
      history = [...history, { fromMe: true, text }, { fromMe: false, text: answer.remember ? answer.remember : answer.isPrivate ? '(HobbyHub showed the data of this account.)' : answer.reply.slice(0, 1500), about: answer.about }].slice(-8);
      if (answer.open) follow();
      clearTimeout(slow);
      feel(answer.understood === false ? 'confused' : answer.changed || answer.cards?.length ? 'celebrate' : 'happy', 2600);
    } catch (problem) {
      clearTimeout(slow);
      const line = document.createElement('p');
      line.className = 'fromHobi';
      line.textContent = problem.message === '429' ? 'I need a short break. Please try again in a minute.' : 'I couldn’t answer this time. Your question is still here, so you can send it again.';
      talk.append(line);
      field.value = text;
      feel('sorry', 4000);
    } finally {
      waiting = send.disabled = false;
      talk.scrollTop = talk.scrollHeight;
      // A long answer starts at its first line, not at its last card.
      if (first) talk.scrollTop += Math.min(0, first.getBoundingClientRect().top - talk.getBoundingClientRect().top - 18);
    }
  }

  // "Open the payment page": the first card opens by itself, after the answer can be read. Writing or pressing something stops it.
  function follow() {
    const card = talk.querySelector('.hobiCard:not([data-old])');
    if (!card) return;
    const opening = setTimeout(() => card.click(), 1600), stop = () => clearTimeout(opening);
    card.addEventListener('click', stop, { once: true });
    field.addEventListener('input', stop, { once: true });
    chat.addEventListener('pointerdown', stop, { once: true });
  }

  async function request(message) {
    if (window.HobiDemo) return window.HobiDemo(message);          // used only by demo.html
    const response = await fetch('/hobi/messages', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', RequestVerificationToken: find('input[name="__RequestVerificationToken"]').value },
      body: JSON.stringify({ message, history, language: document.documentElement.lang === 'ar' ? 'ar' : 'en' })
    });
    if (!response.ok) throw new Error(String(response.status));
    return response.json();
  }

  form.addEventListener('submit', (event) => { event.preventDefault(); ask(field.value); });
  field.addEventListener('keydown', (event) => {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) { event.preventDefault(); ask(field.value); }
  });
  field.addEventListener('input', () => { if (!waiting) feel(field.value ? 'listening' : 'idle'); });

  feel('idle');
})();
