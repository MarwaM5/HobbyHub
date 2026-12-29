/* language.js | English and Arabic on the public pages and the redesigned member pages.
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

  const minutes = (n) => count(n, 'دقيقة واحدة', 'دقيقتان', 'دقائق', 'دقيقة');

  const NEXT = { class: 'دورتك القادمة', event: 'فعاليتك القادمة', training: 'تدريبك القادم' };
  const VIEW = { class: 'عرض الدورة', event: 'عرض الفعالية', training: 'عرض التدريب' };

  // Texts with a changing part
  const RULES = [
    [/^(\d+(?:\.\d+)?) JOD$/, (m) => `${m[1]} دينار`],
    [/^JOD (\d+(?:\.\d+)?)$/, (m) => `${m[1]} دينار`],
    [/^(● )?(\d+) spots left$/, (m) => (m[1] || '') + spots(+m[2])],
    [/^(◷ )?(\d+) sessions?$/, (m) => (m[1] || '') + sessions(+m[2])],
    [/^(\d+) min each$/, (m) => `${m[1]} دقيقة لكل جلسة`],
    [/^1 spot left$/, () => spots(1)],
    [/^(\d+) min$/, (m) => minutes(+m[1])],
    [/^(\d+) minutes$/, (m) => minutes(+m[1])],
    [/^(\d+) min \/ session$/, (m) => `${m[1]} دقيقة لكل جلسة`],
    [/^(\d+) goals?$/, (m) => count(+m[1], 'هدف واحد', 'هدفان', 'أهداف', 'هدفًا')],
    [/^(\d+) of (\d+)$/, (m) => `${m[1]} من ${m[2]}`],
    [/^(\d+) of (\d+) milestones complete(\. Your remaining steps are ready for your next session\.)?$/, (m) => `اكتمل ${m[1]} من ${m[2]} من الخطوات${m[3] ? '. الخطوات الباقية تنتظرك في الجلسة القادمة.' : ''}`],
    [/^(\d+) recent sessions?$/, (m) => `${sessions(+m[1])} حديثة`],
    [/^(\d+) min practised$/, (m) => `${m[1]} دقيقة تدريب`],
    [/^Step (\d+)$/, (m) => `الخطوة ${m[1]}`],
    [/^Milestone (\d+)$/, (m) => `الخطوة ${m[1]}`],
    [/^(\d+) members?$/, (m) => count(+m[1], 'عضو واحد', 'عضوان', 'أعضاء', 'عضوًا')],
    [/^(\d+) hobb(?:y|ies)$/, (m) => count(+m[1], 'هواية واحدة', 'هوايتان', 'هوايات', 'هواية')],
    [/^(\d+) bookings?$/, (m) => count(+m[1], 'حجز واحد', 'حجزان', 'حجوزات', 'حجزًا')],
    [/^(\d+) communit(?:y|ies)$/, (m) => count(+m[1], 'مجتمع واحد', 'مجتمعان', 'مجتمعات', 'مجتمعًا')],
    [/^(.+) communities$/, (m) => `مجتمعات ${say(m[1])}`],
    [/^(\d+) posts?$/, (m) => count(+m[1], 'منشور واحد', 'منشوران', 'منشورات', 'منشورًا')],
    [/^(\d+) repl(?:y|ies)$/, (m) => count(+m[1], 'رد واحد', 'ردّان', 'ردود', 'ردًا')],
    [/^Show (\d+) earlier repl(?:y|ies)$/, (m) => +m[1] === 1 ? 'عرض رد سابق' : +m[1] === 2 ? 'عرض ردّين سابقين' : `عرض ${m[1]} ${+m[1] > 10 ? 'ردًا سابقًا' : 'ردود سابقة'}`],
    [/^(\d+) min ago$/, (m) => `قبل ${count(+m[1], 'دقيقة', 'دقيقتين', 'دقائق', 'دقيقة')}`],
    [/^(\d+) h ago$/, (m) => `قبل ${count(+m[1], 'ساعة', 'ساعتين', 'ساعات', 'ساعة')}`],
    [/^(\d+\+?) unread$/, (m) => `${m[1]} غير مقروء`],
    [/^(\d+)% complete$/, (m) => `اكتمل ${m[1]}%`],
    [/^(\d+) short prompts, two at a time\.$/, (m) => `${m[1]} سؤالًا قصيرًا، اثنان في كل مرة.`],
    [/^(\d+) questions about making a start\.$/, (m) => `${m[1]} أسئلة عن بدايتك.`],
    [/^(\d{1,2} [A-Z][a-z]{2,3} \d{4}), (\d\d:\d\d)$/, (m) => `${say(m[1])}، ${m[2]}`],
    [/^Share your questions, tips, and small wins with people who enjoy (.+) just as much as you do\.$/, () => 'شارك أسئلتك ونصائحك وإنجازاتك الصغيرة مع أشخاص يحبون هذه الهواية مثلك.'],
    [/^A place to share what you’re learning, ask questions, and celebrate the little wins in (.+)\.$/, () => 'مكان تشارك فيه ما تتعلّمه، وتسأل، وتحتفل بالإنجازات الصغيرة.'],
    [/^(Mon|Tue|Wed|Thu|Fri|Sat|Sun)(?: (\d{1,2}) ([A-Z][a-z]{2}))?, (\d{1,2}:\d\d) ([ap]m)$/, (m) => `${say(m[1])}${m[2] ? ` ${m[2]} ${MONTHS[m[3]]}` : ''}، ${m[4]} ${m[5] === 'am' ? 'صباحًا' : 'مساءً'}`],
    [/^(\d{1,2}:\d\d) ([ap]m)$/, (m) => `${m[1]} ${m[2] === 'am' ? 'صباحًا' : 'مساءً'}`],
    [/^(\d+) results?$/, (m) => count(+m[1], 'نتيجة واحدة', 'نتيجتان', 'نتائج', 'نتيجة')],
    [/^shows (\d+)$/, (m) => `تعرض ${m[1]}`],
    [/^(\d+) open now$/, (m) => `${m[1]} متاح الآن`],
    [/^(\d+) more open$/, (m) => `${m[1]} غيرها متاح`],
    [/^Booked (\w+day)$/, (m) => `محجوز يوم ${say(m[1])}`],
    [/^No (.+) classes right now$/, (m) => `لا توجد دورات ${say(m[1])} الآن`],
    [/^No free (.+) classes right now$/, (m) => `لا توجد دورات ${say(m[1])} مجانية الآن`],
    [/^No (.+) classes or events right now$/, (m) => `لا توجد دورات أو فعاليات ${say(m[1])} الآن`],
    [/^Nothing for (.+) yet$/, (m) => `لا شيء عن ${say(m[1])} بعد`],
    [/^Showing (.+) only$/, (m) => `نعرض ${say(m[1])} فقط`],
    [/^See (\d+) (.+) classes & events$/, (m) => `شاهد ${m[1]} من دورات وفعاليات ${say(m[2])}`],
    [/^See (.+) classes$/, (m) => `شاهد دورات ${say(m[1])}`],
    [/^(?!All |Search |See |My )(.+) classes & events$/, (m) => `دورات وفعاليات ${say(m[1])}`],
    [/^Your next step with (.+)$/, (m) => `خطوتك التالية مع ${say(m[1])}`],
    [/^See you on (\w{3})$/, (m) => `نراك يوم ${say(m[1])}`],
    [/^(.+) is saved$/, (m) => `تم حفظ ${say(m[1])}`],
    [/^Save (.+)$/, (m) => say(m[1]) === m[1] ? m[0] : `احفظ ${say(m[1])}`],
    [/^(\d+) of (\d+) steps done$/, (m) => `اكتملت ${m[1]} من ${m[2]} خطوات`],
    [/^(\d+) experiences?$/, (m) => count(+m[1], 'تجربة واحدة', 'تجربتان', 'تجارب', 'تجربة')],
    [/^(\d+) goals? growing$/, (m) => count(+m[1], 'هدف واحد ينمو', 'هدفان ينموان', 'أهداف تنمو', 'هدفًا ينمو')],
    [/^Your next (class|event|training) is on (\w+)\.$/, (m) => `${NEXT[m[1]]} يوم ${say(m[2])}.`],
    [/^Your (class|event|training) is booked\.$/, (m) => `تم حجز ${NEXT[m[1]]}.`],
    [/^View your (class|event|training)$/, (m) => VIEW[m[1]]],
    [/^(\d+)% match$/, (m) => `توافق ${m[1]}%`],
    [/^(\d) of 4$/, (m) => `${m[1]} من 4`],
    [/^(\d) of 8 characters$/, (m) => `${m[1]} من 8 أحرف`],
    [/^Still missing: (.+)\.$/, (m) => `ما زال ينقص: ${m[1].split(', ').map(say).join('، ')}.`],
    [/^Category: (.+)$/, (m) => `التصنيف: ${say(m[1])}`],
    [/^Hobby: (.+)$/, (m) => `الهواية: ${say(m[1])}`],
    [/^Level: (.+)$/, (m) => `المستوى: ${say(m[1])}`],
    [/^(.+) Community$/, (m) => `مجتمع ${say(m[1])}`],
    [/^Classes for (.+)$/, (m) => `دورات ${say(m[1])}`],
    [/^See classes for (.+)$/, (m) => `دورات ${say(m[1])}`],
    [/^Explore the (.+) community$/, (m) => `مجتمع ${say(m[1])}`],
    [/^(.+?) (?:\||—) HobbyHub$/, (m) => `${say(m[1])} | HobbyHub`],
    [/^(.+) Hobbies$/, (m) => `هوايات ${say(m[1])}`],
    [/^\d{1,2}(?: [A-Z][a-z]{2,3})? – \d{1,2} [A-Z][a-z]{2,3} \d{4}$/, (m) => m[0].replace(/[A-Z][a-z]{2,3}/g, (month) => MONTHS[month] || month)],
    [/^[A-Z][a-z]{2}$/, (m) => MONTHS[m[0]] || m[0]],
    [/^Starts in (\d+) days$/, (m) => `تبدأ بعد ${count(+m[1], 'يوم', 'يومين', 'أيام', 'يومًا')}`],
    [/^Starts in (\d+) h (\d+) min$/, (m) => `تبدأ بعد ${m[1]} س و${m[2]} د`],
    [/^Starts in (\d+) min$/, (m) => `تبدأ بعد ${count(+m[1], 'دقيقة', 'دقيقتين', 'دقائق', 'دقيقة')}`],
    [/^Ends at (\d\d:\d\d)$/, (m) => `تنتهي الساعة ${m[1]}`],
    [/^\d{1,2} [A-Z][a-z]{2,3} \d{4}(?: – \d{1,2} [A-Z][a-z]{2,3} \d{4})?$/, (m) => m[0].replace(/[A-Z][a-z]{2,3}/g, (month) => MONTHS[month] || month)],
    [/^(\d.*) \(Amman time\)$/, (m) => `${m[1].replace(/ ?am\b/g, ' صباحًا').replace(/ ?pm\b/g, ' مساءً')} (بتوقيت عمّان)`]
  ];

  // The administrator and organizer pages have their own changing texts, and those are tried first.
  if (window.HobbyArabicRules) RULES.unshift(...window.HobbyArabicRules((text) => say(text)));

  function say(text) {
    // The administrator may type ' where ar.js has ’.
    const known = [text, text.replaceAll("'", '’')].find((words) => Object.hasOwn(arabic, words));
    if (known) return arabic[known];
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
    if (!text || /^(SCRIPT|STYLE|TEXTAREA)$/.test(node.parentNode?.nodeName) || node.parentNode?.closest?.('[data-language-toggle], [translate="no"]')) return;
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
    else if (change.type === 'attributes') sayAll(change.target);
    else change.addedNodes.forEach(sayAll);
  }));
  for (const place of [title, document.body]) observer.observe(place, { childList: true, characterData: true, subtree: true, attributeFilter: ['aria-label', 'placeholder', 'title'] });
  root.classList.remove('isTranslating');
})();
