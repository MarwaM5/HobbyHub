/* till.js | The CliQ till while the server talks to CliQ. A form with data-till reloads the page with the answer. */
const Till = (() => {
  'use strict';
  const box = document.querySelector('#till');

  // state: ready, wait, slow or paid. The lamp and the note say the same thing in words.
  function show(state, lamp, note = '', buttonText = '') {
    box.className = `till is-${state}`;
    box.querySelector('.tillLamp').textContent = lamp;
    box.querySelectorAll('.tillNote').forEach((node) => node.remove());
    if (note) {
      const line = document.createElement('p');
      line.className = `tillNote ${state === 'slow' ? '' : 'isCalm'}`;
      line.textContent = note;
      box.querySelector('.tillScreen').after(line);
    }
    const button = box.querySelector('.tillPay');
    if (!button) return;
    button.disabled = state === 'wait';
    button.textContent = state === 'wait' ? 'Checking' : buttonText || button.textContent;
    if (state === 'wait') button.insertAdjacentHTML('afterbegin', '<i class="spin"></i>');
  }
  const wait = (name = 'CliQ') => show('wait', `Waiting for ${name}…`, name === 'PayPal' ? 'PayPal checks every payout before it sends the money. This takes about 20 seconds. Keep this page open.' : 'Keep this page open. It takes a few seconds.');

  document.querySelector('form[data-till]')?.addEventListener('submit', () => wait());
  // The browser may bring back the waiting picture from its memory.
  addEventListener('pageshow', (event) => { if (event.persisted) location.reload(); });
  return { show, wait };
})();
