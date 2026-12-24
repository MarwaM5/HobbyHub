/* stitch-picture.js | Small cross-stitch pictures used across the redesign.
   Every letter is one stitch: a = main thread, b = second thread. */
(() => {
  'use strict';

  const PICTURES = {
    heart: ['..aaa...aaa..', '.aaaaa.aaaaa.', 'aaabaaaaabaaa', 'aabbbaaabbbaa', 'aaabaaaaabaaa', 'aaaaaabaaaaaa', '.aaaabbbaaaa.', '..aaaabaaaa..', '...aaaaaaa...', '....aaaaa....', '.....aaa.....', '......a......'],
    clock: ['....aaaaa....', '..aa.....aa..', '.a....b....a.', '.a....b....a.', 'a.....b.....a', 'a.....b.....a', 'a.....bbbb..a', 'a...........a', 'a...........a', '.a.........a.', '.a.........a.', '..aa.....aa..', '....aaaaa....'],
    hands: ['.a.a.a...b...', '.a.a.a..bbb..', '.a.a.a...b...', '.a.a.a.a.....', '.aaaaa.aa....', '.aaaaaaaa....', '.aaaaaaa.....', '..aaaaa......', '..aaaaa...b..', '..bbbbb..bbb.', '..aaaaa...b..'],
    star: ['.....a.a.....', '..a..aaa..a..', '.aaa.aba.aaa.', '..aaaabaaaa..', '...aabbbaa...', 'aaaabbabbaaaa', '.abbbaaabbba.', 'aaaabbabbaaaa', '...aabbbaa...', '..aaaabaaaa..', '.aaa.aba.aaa.', '..a..aaa..a..', '.....a.a.....'],
    search: ['...aaaa......', '..a....a.....', '.a..bb..a....', '.a.b....a....', '.a.b....a....', '.a......a....', '..a....a.....', '...aaaaaa....', '.......aaa...', '........aaa..', '.........aaa.', '..........aa.'],
    calendar: ['..a......a...', '..a......a...', 'aaaaaaaaaaaa.', 'aaaaaaaaaaaa.', 'a..........a.', 'a.b.b.b.b..a.', 'a..........a.', 'a.b.bb.b.b.a.', 'a...bb.....a.', 'a.b.b.b.b..a.', 'aaaaaaaaaaaa.'],
    speech: ['.aaaaaaaaaaa.', 'a...........a', 'a.bbbbbbb...a', 'a...........a', 'a.bbbbb.....a', 'a...........a', '.aaaaaaaaaaa.', '...aa........', '...a.........', '..a..........'],
    idea: ['......b......', '.b...aaa...b.', '....aaaaa....', '...aaabaaa...', 'b..aabbbaa..b', '...aaabaaa...', '....aaaaa....', '.....aaa.....', '.....bbb.....', '.....bbb.....', '......b......'],
    people: ['..aa.....aa..', '.aaaa...aaaa.', '.aaaa...aaaa.', '..aa..b..aa..', '.....bbb.....', '.aaaabbbaaaa.', 'aaaaa.b.aaaaa', 'aaaabbbbbaaaa', 'aaabbbbbbbaaa', 'aaabbbbbbbaaa'],
    target: ['....aaaaa....', '..aa.....aa..', '.a..bbbbb..a.', '.a.b.....b.a.', 'a.b..aaa..b.a', 'a.b.aabaa.b.a', 'a.b.abbba.b.a', 'a.b.aabaa.b.a', 'a.b..aaa..b.a', '.a.b.....b.a.', '.a..bbbbb..a.', '..aa.....aa..', '....aaaaa....'],
    stairs: ['..........b..', '.........bbb.', '.........aaaa', '.........a..a', '......aaaa..a', '......a.....a', '...aaaa.....a', '...a........a', 'aaaa........a', 'a...........a', 'aaaaaaaaaaaaa'],
    sprout: ['.aaa.....aaa.', 'aabaa...aabaa', 'aabbaa.aabbaa', '.aabba.abbaa.', '..aaabababa..', '....aaaaa....', '......a......', '......a......', '......a......', '..bbbbbbbbb..', '...bbbbbbb...', '....bbbbb....'],
    letter: ['aaaaaaaaaaaaa', 'aa.........aa', 'a.a.......a.a', 'a..a.....a..a', 'a...a.b.a...a', 'a....bbb....a', 'a...a.b.a...a', 'a..a.....a..a', 'a.a.......a.a', 'aaaaaaaaaaaaa'],
    pot: ['...aaaaaaa...', '....aaaaa....', '....aaaaa....', '..aaaaaaaaa..', '.aaaaaaaaaaa.', 'abababababbaa', 'aabababababaa', 'abababababbaa', '.aaaaaaaaaaa.', '..aaaaaaaaa..', '...aaaaaaa...', '....aaaaa....'],
    ball: ['....aaaaa....', '..aabaaabaa..', '.aaabaaabaaa.', '.aabaaaaabaa.', 'aaabaaaaabaaa', 'aaabaaaaabaaa', 'aaabaaaaabaaa', '.aabaaaaabaa.', '.aaabaaabaaa.', '..aabaaabaa..', '....aaaaa....'],
    tent: ['......a......', '......a......', '.....aaa.....', '.....aba.....', '....aabaa....', '....abbba....', '...aabbbaa...', '...abbbbba...', '..aabbbbbaa..', '..abbbbbbba..', '.aaabbbbbaaa.', '.aaaaaaaaaaa.'],
  };

  function draw(rows) {
    const crosses = rows.flatMap((row, y) => [...row].map((thread, x) => thread === '.' ? ''
      : `<path class="stitch${thread === 'b' ? ' stitchSecond' : ''}" style="--i:${x + y}" d="M${x * 6 + 1} ${y * 6 + 1}l4 4m0-4l-4 4"/>`));
    return `<svg viewBox="0 0 78 ${rows.length * 6}" aria-hidden="true">${crosses.join('')}</svg>`;
  }

  // Fills every <span data-stitch="heart">. It is sewn when it comes into view.
  function mount(scope = document) {
    const slots = scope.querySelectorAll('[data-stitch]');
    const watcher = new IntersectionObserver((entries) => entries.forEach((entry) => {
      if (!entry.isIntersecting) return;
      entry.target.classList.add('isOn');
      watcher.unobserve(entry.target);
    }), { threshold: 0.35 });
    slots.forEach((slot) => {
      const rows = PICTURES[slot.dataset.stitch];
      if (!rows) return;
      slot.innerHTML = draw(rows);
      watcher.observe(slot);
    });
  }

  window.StitchPicture = Object.freeze({ draw, mount });
})();
