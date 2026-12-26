document.body.classList.toggle('hasUserSession', isLoggedIn());
mountSharedUi({
  userApp: true,
  active: 'classesBrowse',
  hideHeading: true,
});
ActivityMedia.bind(document);

// The button asks CliQ to start, check or confirm one payment. The server never starts a second one for the same seat.
const cliqButton = document.getElementById('btnPayEnroll');
cliqButton?.addEventListener('click', async () => {
  const { cliqUrl: url, localDemo, paidUrl } = document.getElementById('checkoutForm').dataset;
  const action = cliqButton.dataset.action;
  const starting = action === 'start';
  const simulating = action === 'simulate';
  // What the till shows, and what the button does next.
  const show = (state, lamp, note, buttonText, nextAction) => {
    Till.show(state, lamp, note, buttonText);
    cliqButton.dataset.action = nextAction;
  };
  Till.wait();
  try {
    const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]').value;
    const request = async (method) => {
      const response = await fetch(simulating ? url + '/simulate' : url, {
        method,
        headers: { RequestVerificationToken: token },
        redirect: 'manual',
        signal: AbortSignal.timeout(18000),
      });
      if (!response.ok) throw Error('We couldn’t reach the checkout. Check this payment before you try again.');
      return await response.json();
    };

    let result = await request(starting || simulating ? 'POST' : 'GET');
    if (starting && result.state === 'pending') {
      if (localDemo === 'true') await new Promise(resolve => setTimeout(resolve, 4500));
      result = await request('GET');
    }
    if (result.state === 'confirmed' || result.state === 'simulatedConfirmed') {
      window.location.replace(paidUrl);
      return;
    }
    if (result.state === 'unavailable') {
      show('slow', 'Not available', result.message, 'Not available', 'status');
      cliqButton.disabled = true;
    } else if (result.state === 'simulationAvailable') {
      show('ready', 'CliQ is ready. Confirm the payment', 'CliQ accepted the test request. Confirm it to finish your booking.', 'Confirm the test payment', 'simulate');
    } else if (result.state === 'retry') {
      show('slow', 'CliQ hasn’t answered yet', result.message, 'Continue this payment', 'start');
    } else {
      show('slow', 'Your payment is being checked', result.message, 'Check this payment', 'status');
    }
  } catch (error) {
    const late = error.name === 'TimeoutError' || error.name === 'AbortError';
    show('slow', 'CliQ hasn’t answered yet', late ? 'It’s taking longer than usual. Check this payment before you try again.' : error.message, 'Check this payment', 'status');
  }
});
