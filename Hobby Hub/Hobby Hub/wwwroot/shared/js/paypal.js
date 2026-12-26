/* paypal.js | The PayPal button for members and organizers. The server creates the order, takes the money and checks it.
   The browser only opens PayPal's window. */
(() => {
  'use strict';
  const till = document.querySelector('#till'), part = document.querySelector('#payPal');
  if (!part) return;
  const { clientId, url, paidUrl } = part.dataset;
  const note = part.querySelector('#payPalNote');

  // state: ready, wait or slow. The lamp says in words what the colour shows.
  function show(state, lamp, message = '') {
    part.className = `byPayPal is-${state}`;
    part.querySelector('.tillLamp').textContent = lamp;
    note.hidden = !message;
    note.classList.toggle('isCalm', state !== 'slow');
    note.textContent = message;
  }

  async function ask(finish) {
    const address = new URL(url, location.origin);
    if (finish) address.pathname += '/finish';
    const response = await fetch(address, {
      method: 'POST', redirect: 'manual',
      headers: { RequestVerificationToken: document.querySelector('input[name="__RequestVerificationToken"]').value }
    });
    if (!response.ok) throw Error('We couldn’t reach HobbyHub. Press PayPal again to check this payment. You won’t pay twice.');
    return response.json();
  }

  // The words for an answer that is not a new order.
  function answer(step) {
    if (step.state === 'confirmed') { show('wait', 'Paid. Opening your receipt…'); location.replace(paidUrl); }
    else show('slow', step.state === 'pending' ? 'Your payment is being checked' : 'Not paid', step.message);
  }

  let told = false;
  const problem = (error) => {
    console.error(error);
    if (!told) show('slow', 'Not finished', 'PayPal didn’t open. Check your internet connection, then try again.');
    told = false;
  };

  function draw() {
    window.paypal.Buttons({
      fundingSource: window.paypal.FUNDING.PAYPAL,
      style: { color: 'gold', shape: 'rect', label: 'pay', height: 52 },
      async createOrder() {
        show('wait', 'Opening PayPal…', 'Finish the payment in the PayPal window.');
        try {
          const step = await ask(false);
          if (step.state === 'approve') return step.orderId;
          answer(step);
        } catch (error) {
          show('slow', 'Not finished', error.message);
        }
        told = true;
        throw Error('There is no order to open.');
      },
      async onApprove(data, actions) {
        show('wait', 'Confirming your payment…', 'Keep this page open. It takes a few seconds.');
        try {
          const step = await ask(true);
          if (step.state === 'declined') { show('slow', 'Not paid', step.message); return actions.restart(); }
          answer(step);
        } catch (error) {
          show('slow', 'Your payment is being checked', error.message);
        }
      },
      onCancel: () => show('ready', 'Ready when you are', 'You closed PayPal. Nothing was paid.'),
      onError: problem
    }).render('#payPalButton').catch(problem);
  }

  // PayPal's file is loaded only when someone chooses PayPal.
  let loading = false;
  function load() {
    if (loading) return;
    loading = true;
    const script = document.createElement('script');
    const options = { 'client-id': clientId, currency: 'USD', intent: 'capture', components: 'buttons', locale: document.documentElement.lang === 'ar' ? 'ar_EG' : 'en_US' };
    script.src = 'https://www.paypal.com/sdk/js?' + new URLSearchParams(options);
    script.onload = draw;
    script.onerror = () => {
      loading = false;
      script.remove();
      show('slow', 'PayPal didn’t open', 'Check your internet connection, then choose PayPal again.');
    };
    document.head.append(script);
  }

  function choose() {
    till.dataset.way = till.querySelector('[name="payWay"]:checked').value;
    if (till.dataset.way === 'paypal') load();
  }
  till.querySelectorAll('[name="payWay"]').forEach((input) => input.addEventListener('click', choose));
  choose();
})();
