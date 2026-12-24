/* language.js | English and Arabic on the public pages.
   The pages are written in English. When the visitor chooses Arabic, this file swaps every text that shared/lang/ar.js
   knows, also the texts that other scripts add later. Class titles and names written by people stay as they are. */
(() => {
  'use strict';
  const root = document.documentElement;

  document.addEventListener('click', (event) => {
    if (!event.target.closest('[data-language-toggle]')) return;
    try { localStorage.setItem('hhLang', root.lang === 'ar' ? 'en' : 'ar'); } catch { return; }
    location.reload();
  });
  if (root.lang !== 'ar') return;

  const arabic = window.HobbyArabic || {};
  const MONTHS = { Jan: 'كانون الثاني', Feb: 'شباط', Mar: 'آذار', Apr: 'نيسان', May: 'أيار', Jun: 'حزيران', Jul: 'تموز', Aug: 'آب', Sep: 'أيلول', Sept: 'أيلول', Oct: 'تشرين الأول', Nov: 'تشرين الثاني', Dec: 'كانون الأول' };
  // Arabic counts change the word: 1, 2, 3 to 10, and more.
  const count = (n, one, two, few, many) => n === 1 ? one : n === 2 ? two : `${n} ${n === 0 || n > 10 ? many : few}`;
  const spots = (n) => n === 0 ? 'لا توجد مقاعد متبقية' : count(n, 'مقعد واحد متبقٍ', 'مقعدان متبقيان', 'مقاعد متبقية', 'مقعدًا متبقيًا');
  const sessions = (n) => count(n, 'جلسة واحدة', 'جلستان', 'جلسات', 'جلسة');

  // Texts with a changing part
  const RULES = [
    [/^(\d+(?:\.\d+)?) JOD$/, (m) => `${m[1]} دينار`],
    [/^JOD (\d+(?:\.\d+)?)$/, (m) => `${m[1]} دينار`],
    [/^(● )?(\d+) spots left$/, (m) => (m[1] || '') + spots(+m[2])],
    [/^(◷ )?(\d+) sessions?$/, (m) => (m[1] || '') + sessions(+m[2])],
    [/^(\d+) min each$/, (m) => `${m[1]} دقيقة لكل جلسة`],
    [/^(\d+) experiences?$/, (m) => count(+m[1], 'تجربة واحدة', 'تجربتان', 'تجارب', 'تجربة')],
    [/^(\d+)% match$/, (m) => `توافق ${m[1]}%`],
    [/^(\d) of 4$/, (m) => `${m[1]} من 4`],
    [/^(\d) of 8 characters$/, (m) => `${m[1]} من 8 أحرف`],
    [/^Still missing: (.+)\.$/, (m) => `ما زال ينقص: ${m[1].split(', ').map(say).join('، ')}.`],
    [/^Category: (.+)$/, (m) => `التصنيف: ${say(m[1])}`],
    [/^Hobby: (.+)$/, (m) => `الهواية: ${say(m[1])}`],
    [/^Level: (.+)$/, (m) => `المستوى: ${say(m[1])}`],
    [/^(.+) Community$/, (m) => `مجتمع ${say(m[1])}`],
    [/^See classes for (.+)$/, (m) => `دورات ${say(m[1])}`],
    [/^Explore the (.+) community$/, (m) => `مجتمع ${say(m[1])}`],
    [/^(.+?) (?:\||—) HobbyHub$/, (m) => `${say(m[1])} | HobbyHub`],
    [/^(.+) Hobbies$/, (m) => `هوايات ${say(m[1])}`],
    [/^\d{1,2} [A-Z][a-z]{2,3} \d{4}(?: – \d{1,2} [A-Z][a-z]{2,3} \d{4})?$/, (m) => m[0].replace(/[A-Z][a-z]{2,3}/g, (month) => MONTHS[month] || month)],
    [/^(\d.*) \(Amman time\)$/, (m) => `${m[1].replace(/ ?am\b/g, ' صباحًا').replace(/ ?pm\b/g, ' مساءً')} (بتوقيت عمّان)`]
  ];

  function say(text) {
    if (Object.hasOwn(arabic, text)) return arabic[text];
    for (const [pattern, write] of RULES) {
      const match = text.match(pattern);
      if (match) return write(match);
    }
    // Lists such as "Guitar • Oud • Singing"
    for (const mark of [' • ', ' · ', ', ']) {
      if (!text.includes(mark)) continue;
      const parts = text.split(mark), said = parts.map(say);
      if (mark !== ', ' || said.every((part, i) => part !== parts[i])) return said.join(mark === ', ' ? '، ' : mark);
    }
    return text;
  }

  // What this file wrote, so a changed text is not translated a second time (an arrow would turn back and forth).
  const written = new WeakMap();
  function sayNode(node) {
    if (written.get(node) === node.data) return;
    const text = node.data.replace(/\s+/g, ' ').trim();
    if (!text || /^(SCRIPT|STYLE|TEXTAREA)$/.test(node.parentNode?.nodeName) || node.parentNode?.closest?.('[data-language-toggle]')) return;
    const said = say(text);
    if (said !== text) node.data = node.data.replace(/^(\s*)[\s\S]*?(\s*)$/, (all, before, after) => before + said + after);
    written.set(node, node.data);
  }
  function sayAll(place) {
    if (place.nodeType === Node.TEXT_NODE) return sayNode(place);
    if (place.nodeType !== Node.ELEMENT_NODE) return;
    const walker = document.createTreeWalker(place, NodeFilter.SHOW_TEXT);
    while (walker.nextNode()) sayNode(walker.currentNode);
    [place, ...place.querySelectorAll('[placeholder], [aria-label], [title], [data-wishes]')].forEach((element) => {
      if (element.closest('[data-language-toggle]')) return;
      for (const name of ['placeholder', 'aria-label', 'title', 'data-wishes']) {
        const value = element.getAttribute(name);
        if (!value) continue;
        const said = value.split('|').map(say).join('|');
        if (said !== value) element.setAttribute(name, said);
      }
    });
  }

  const title = document.querySelector('title');
  sayAll(title);
  sayAll(document.body);
  const observer = new MutationObserver((changes) => changes.forEach((change) => {
    if (change.type === 'characterData') sayNode(change.target);
    else change.addedNodes.forEach(sayAll);
  }));
  for (const place of [title, document.body]) observer.observe(place, { childList: true, characterData: true, subtree: true });
  root.classList.remove('isTranslating');
})();
