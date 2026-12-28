/* hobby-machine-form.js | Connects the log in and sign up forms to the hobby machine.
   login.js, signup.js and the server still check everything. This file watches the fields, sends the form
   and tells the machine what the server answered.
   On log in it looks at how long the password is, never at what it says. */
document.addEventListener('DOMContentLoaded', () => {
  'use strict';
  const scene = document.querySelector('.machineScene');
  if (!scene) return;
  const page = document.body.dataset.page, signup = page === 'signup';
  // Reset password uses the page of Sign up, with only the two password fields.
  const form = document.getElementById(page + 'Form') || document.getElementById('newPasswordForm');
  const field = (name) => document.getElementById(page + name);
  const root = document.documentElement, calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
  let machine = null;

  /* ---------- Fields are strings: they move while the visitor writes and hang loose after a mistake ---------- */
  const strings = [];
  function addString(wrap) {
    wrap.insertAdjacentHTML('beforeend', '<svg class="fieldString" viewBox="0 0 400 28" preserveAspectRatio="none" aria-hidden="true"><path d="M0 12L400 12"/></svg><i class="fieldPeg"></i><i class="fieldPeg isEnd"></i><i class="fieldBead"></i>');
    const error = wrap.parentElement.querySelector('.loginError, .signupError');
    if (error?.textContent.trim()) wrap.classList.add('hasError');
    const string = { wrap, path: wrap.querySelector('.fieldString path'), power: 0, sag: 0, still: false };
    strings.push(string);
    wrap.querySelector('input').addEventListener('input', () => { string.power = 8; });
  }
  function moveStrings(time) {
    for (const string of strings) {
      const loose = string.wrap.classList.contains('hasError') ? 6 : 0;
      if (loose && !string.wasLoose) string.power = 14;
      string.wasLoose = loose;
      string.power *= 0.93;
      string.sag += (loose - string.sag) * 0.12;
      const resting = string.power < 0.05 && Math.abs(loose - string.sag) < 0.05;
      if (!(resting && string.still)) string.path.setAttribute('d', `M0 12Q200 ${12 + 2 * (string.sag + (calm ? 0 : Math.sin(time * 0.075) * string.power))} 400 12`);
      string.still = resting;
    }
    requestAnimationFrame(moveStrings);
  }
  form?.querySelectorAll('.loginInputWrap, .signupInputWrap').forEach(addString);
  requestAnimationFrame(moveStrings);

  // The lens at the end of the button
  form?.querySelector('[type="submit"] span:last-child').insertAdjacentHTML('beforeend', '<svg class="lens" viewBox="0 0 64 64">' + [0, 1, 2, 3, 4, 5].map((i) => `<path style="--i:${i}" d="M32 32L80 5V65z"/>`).join('') + '</svg>');

  /* ---------- Sound, off until the visitor asks for it ---------- */
  let audio = null;
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'hhThemeToggle machineSound';
  button.setAttribute('aria-label', 'Sound');
  button.setAttribute('aria-pressed', 'false');
  button.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.500v5h3.500L12 18.500v-13L7.500 9.500z"/><path class="soundOn" d="M15.500 9a4.200 4.200 0 0 1 0 6M18 6.500a8 8 0 0 1 0 11"/><path class="soundOff" d="m16 9.500 5 5m0-5-5 5"/></svg>';
  if (form && !calm && window.AudioContext) document.getElementById('authTools')?.append(button);
  button.addEventListener('click', () => {
    if (audio) { audio.close(); audio = null; } else audio = new AudioContext();
    button.setAttribute('aria-pressed', String(Boolean(audio)));
  });
  function tone(frequency, seconds, type, volume) {
    const source = audio.createOscillator(), gain = audio.createGain();
    source.type = type;
    source.frequency.value = frequency;
    gain.gain.setValueAtTime(volume, audio.currentTime);
    gain.gain.exponentialRampToValueAtTime(0.0001, audio.currentTime + seconds);
    source.connect(gain).connect(audio.destination);
    source.start();
    source.stop(audio.currentTime + seconds);
  }
  // One string of the oud: a short noise that runs in a circle and gets softer (Karplus-Strong)
  function pluckSound(frequency) {
    const rate = audio.sampleRate, length = Math.round(rate / frequency), buffer = audio.createBuffer(1, rate * 1.3, rate), wave = buffer.getChannelData(0);
    for (let i = 0; i < wave.length; i++) wave[i] = i < length ? Math.random() * 2 - 1 : (wave[i - length] + wave[Math.max(0, i - length - 1)]) * 0.4972;
    const source = audio.createBufferSource(), gain = audio.createGain();
    source.buffer = buffer;
    gain.gain.value = 0.15;
    source.connect(gain).connect(audio.destination);
    source.start();
  }
  function onSound(kind, value) {
    if (!audio) return;
    if (kind === 'string') pluckSound([146.8, 155.6, 185, 196, 220][value]);
    if (kind === 'wood') { tone(420 * value, 0.07, 'triangle', 0.25); tone(190 * value, 0.12, 'sine', 0.25); }
    if (kind === 'shutter') { tone(1900, 0.03, 'square', 0.06); setTimeout(() => audio && tone(1300, 0.05, 'square', 0.06), 70); }
    if (kind === 'clay') tone(180 + 240 * value, 0.22, 'sine', 0.16);          // higher while the vase grows
    if (kind === 'wheel') tone(520, 0.05, 'triangle', 0.14);
    if (kind === 'wrong') tone(120, 0.35, 'sawtooth', 0.05);
  }

  /* ---------- The photograph of the machine ---------- */
  const photo = scene.querySelector('.machinePhoto');
  let caption = '', afterPhoto = null;
  function showPhoto(source, area) {
    const picture = document.createElement('canvas'), pen = picture.getContext('2d'), size = source.width / area.width;
    picture.width = 640;
    picture.height = 560;
    pen.fillStyle = getComputedStyle(document.body).backgroundColor;
    pen.fillRect(0, 0, 640, 560);
    const zoom = Math.max(640 / area.w, 560 / area.h), w = 640 / zoom, h = 560 / zoom;
    pen.drawImage(source, (area.x + (area.w - w) / 2) * size, (area.y + (area.h - h) / 2) * size, w * size, h * size, 0, 0, 640, 560);
    photo.querySelector('canvas')?.remove();
    photo.prepend(picture);
    photo.querySelector('span').textContent = caption;
    photo.classList.add('isOut');
    afterPhoto?.();
  }

  /* ---------- What the fields say ---------- */
  const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
  const emailDone = () => !field('Email') || emailPattern.test(field('Email').value.trim());
  const nameDone = () => !field('Name') || field('Name').value.trim().length >= 2;
  const termsDone = () => !field('Terms') || field('Terms').checked;
  const rules = () => signup
    ? [...form.querySelectorAll('[data-rule]')].map((rule) => rule.classList.contains('isMet'))   // signup.js marks them
    : [1, 3, 5, 8].map((length) => field('Password').value.length >= length);
  const passwordDone = () => rules().every(Boolean);
  const confirmState = () => !field('ConfirmPassword').value ? '' : field('ConfirmPassword').value === field('Password').value ? 'match' : 'miss';
  const bead = (name, on) => field(name).closest('.loginInputWrap, .signupInputWrap').classList.toggle('isGood', on);

  function look(view) {
    machine?.focus(view);
    scene.classList.toggle('isDusk', view === 'chess');
  }
  function countLamps() {
    form.classList.toggle('isReady', emailDone() && passwordDone() && (!signup || (nameDone() && confirmState() === 'match' && termsDone())));
    if (signup) machine?.setLamps((nameDone() ? 2 : 0) + (emailDone() ? 3 : 0) + (passwordDone() ? 3 : 0) + (confirmState() === 'match' ? 2 : 0) + (termsDone() ? 2 : 0));
  }
  let emailTimer, passwordTimer;
  function emailIsGood() {
    clearTimeout(emailTimer);
    if (!emailDone() || field('Email').closest('.isGood')) return;
    bead('Email', true);                                   // the small ball runs over the field first, then the big one starts
    setTimeout(() => machine?.setEmail(emailDone()), calm ? 0 : 600);
  }
  const written = {
    Name(typed) { const length = field('Name').value.trim().length; bead('Name', nameDone()); machine?.setName(Math.min(1, length / 8), nameDone(), typed === true); },
    BusinessName(typed) { const length = field('BusinessName').value.trim().length; bead('BusinessName', length >= 2); if (typed) machine?.setName(Math.min(1, length / 8), nameDone(), true); },
    OrganizerPhone(typed) { bead('OrganizerPhone', isJordanianMobile(field('OrganizerPhone').value)); if (typed) machine?.spinWheels(); },
    Email() {
      machine?.pluck(0.07);
      clearTimeout(emailTimer);
      if (emailDone()) { emailTimer = setTimeout(emailIsGood, 650); return; }
      bead('Email', false);
      machine?.setEmail(false);
    },
    Password() {
      clearTimeout(passwordTimer);
      if (!passwordDone()) machine?.setPassword(false);
      machine?.setRules(rules());
      if (passwordDone()) passwordTimer = setTimeout(() => machine?.setPassword(passwordDone()), 800);   // a pause: writing is finished
      if (signup) written.ConfirmPassword();
    },
    ConfirmPassword(typed) { const state = confirmState(); bead('ConfirmPassword', state === 'match' && passwordDone()); machine?.setConfirm(state, typed === true); },
  };
  const VIEWS = !field('Email') ? { Password: 'chess', ConfirmPassword: 'wheels' } : signup ? { BusinessName: 'vase', OrganizerPhone: 'wheels', Name: 'vase', Email: 'oud', Password: 'chess', ConfirmPassword: 'wheels' } : { Email: 'oud', Password: 'chess' };

  function listen() {
    for (const [name, view] of Object.entries(VIEWS)) {
      const input = field(name);
      input.addEventListener('focus', () => look(view));
      input.addEventListener('input', () => { photo.classList.remove('isOut'); look(view); written[name](true); countLamps(); });
      input.addEventListener('change', () => { written[name](); countLamps(); });      // also saved passwords filled by the browser
      input.addEventListener('blur', () => setTimeout(() => { if (!sending && !Object.keys(VIEWS).some((other) => field(other) === document.activeElement)) look('all'); }, 60));
    }
    field('Email')?.addEventListener('blur', () => {
      if (emailDone()) emailIsGood();
      else if (field('Email').value.trim()) machine?.dropBall();
    });
    form.addEventListener('change', countLamps);
    field('Terms')?.addEventListener('change', () => field('Terms').checked && onSound('wood', 1.7));
  }

  /* ---------- Sending: the server answers first. The ball takes the photograph only when the answer is yes ---------- */
  // Returns the next page after a yes, or null after a no. The mistakes are then shown on this page.
  async function askServer() {
    // After sign up the next page shows a message once, so it is not opened here. It is the same address again.
    const response = await fetch(form.action, { method: 'POST', body: new FormData(form), redirect: signup ? 'manual' : 'follow' });
    if (response.type === 'opaqueredirect') return form.querySelector('[name="RegisterAsOrganizer"]:checked').value === 'true' ? '/Account/Signup?registerAsOrganizer=true' : '/Account/Signup';
    if (response.redirected) return response.url;
    if (!response.ok) throw Error('No answer');
    showMistakes(new DOMParser().parseFromString(await response.text(), 'text/html'));
    return null;
  }
  function showMistakes(answer) {
    for (const place of form.querySelectorAll('.loginError, .signupError, #loginNotice, #signupAlert')) {
      const said = answer.getElementById(place.id);
      if (!said) continue;
      place.textContent = said.textContent.trim();
      place.hidden = said.hidden;
      place.classList.toggle('isError', said.classList.contains('isError'));
      const input = place.parentElement.querySelector('.loginInputWrap input, .signupInputWrap input');
      if (!input || place.matches('#loginNotice, #signupAlert')) continue;
      input.closest('.loginInputWrap, .signupInputWrap').classList.toggle('hasError', Boolean(place.textContent));
      input.setAttribute('aria-invalid', String(Boolean(place.textContent)));
    }
  }
  function refuse() {
    sending = false;
    form.classList.remove('isSending');
    machine.refuse();
    if (!signup) field('Password').value = '';
    readFields();
    written.Password();
    (signup ? form.querySelector('[aria-invalid="true"]') : field('Password'))?.focus();
  }

  let sending = false;
  form?.addEventListener('submit', async (event) => {
    if (event.defaultPrevented) return;                   // login.js or signup.js found a mistake
    if (!machine || calm) return;                         // no machine: a normal form
    event.preventDefault();
    if (sending) return;
    sending = true;
    form.classList.add('isSending');
    let nextPage = '';
    if (field('Email')) {                                 // the new password pages send their form after the photograph
      look('camera');
      try { nextPage = await askServer(); } catch { form.submit(); return; }
      if (nextPage === null) { refuse(); return; }
    }
    let sent = false;
    const send = () => { if (!sent) { sent = true; if (nextPage) location.assign(nextPage); else form.submit(); } };
    caption = !field('Email') ? 'All set' : signup ? 'Nice to meet you' : 'Good to see you';
    // The photograph needs a moment to get its colours. Without a photograph the form does not wait longer than this.
    let photoIsOut = false;
    afterPhoto = () => { photoIsOut = true; setTimeout(send, 900); };
    setTimeout(() => { if (!photoIsOut) send(); }, 2300);
    scene.classList.remove('isDusk');
    try { machine.submit(); } catch { send(); }
  });
  // Back button: the browser can show this page again exactly as it was left
  window.addEventListener('pageshow', (event) => {
    if (!event.persisted || !sending) return;
    sending = false;
    afterPhoto = null;
    form.classList.remove('isSending');
    photo.classList.remove('isOut');
    machine?.reset();
    readFields();
  });

  function readFields() {
    if (field('Name')) written.Name();
    if (emailDone()) { if (field('Email')) bead('Email', true); machine?.setEmail(true); }
    if (field('Password').value) written.Password();
    countLamps();
  }

  /* ---------- Start: after the page is ready, so the form never waits for the drawing ---------- */
  // Between two pieces of the machine the page can answer. While someone writes, the machine waits (3 seconds at most).
  let lastKey = 0;
  document.addEventListener('keydown', () => { lastKey = performance.now(); });
  const rest = async () => {
    const from = performance.now();
    do await new Promise((next) => setTimeout(next, 16)); while (performance.now() - lastKey < 400 && lastKey && performance.now() - from < 3000);
  };
  async function start() {
    const canvas = scene.querySelector('.machineCanvas'), flash = scene.querySelector('.machineFlash');
    try {
      machine = await createHobbyMachine(canvas, {
        calm, withSignup: signup, onSound, rest, onPhoto: showPhoto,
        dark: () => root.dataset.theme === 'dark',
        onFlash() { flash.classList.remove('isOn'); void flash.offsetWidth; flash.classList.add('isOn'); }
      });
    } catch {
      showPicture();
      return;
    }
    canvas.addEventListener('webglcontextlost', showPicture);
    scene.classList.add('isReady');
    if (!form) {                                          // the pages behind the link in the email
      if (document.querySelector('[data-email-confirmed]')) { caption = 'Welcome to HobbyHub'; machine.open('done'); }
      return;
    }
    const message = document.getElementById(signup ? 'signupAlert' : 'loginNotice');
    const refused = !message.hidden && message.classList.contains('isError'), accepted = signup && !message.hidden && !refused;
    if (accepted) { caption = 'Check your email'; machine.open('done'); return; }
    if (refused && !signup) { bead('Email', emailDone()); machine.open('refused'); }
    readFields();
    const active = Object.keys(VIEWS).find((name) => field(name) === document.activeElement);
    if (active) look(VIEWS[active]);
  }
  function showPicture() {
    machine = null;
    scene.classList.remove('isReady', 'isDusk');
  }
  if (form) listen();
  // After the first painting of the page
  requestAnimationFrame(() => setTimeout(start, 60));
});
