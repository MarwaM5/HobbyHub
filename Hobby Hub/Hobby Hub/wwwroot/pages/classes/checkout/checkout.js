document.body.classList.toggle('hasUserSession', isLoggedIn());
mountSharedUi({
  userApp: true,
  active: 'classesBrowse',
  title: 'Checkout',
  subtitle: 'Complete your activity enrollment',
});

const cliqButton = document.getElementById('btnPayEnroll');
cliqButton?.addEventListener('click', async () => {
  const message = document.getElementById('cliqMessage');
  const { cliqUrl: url, localDemo } = document.getElementById('checkoutForm').dataset;
  const action = cliqButton.dataset.action;
  if (action === 'enrollments') {
    window.location.assign('/pages/profile/profile.html#myEnrollments');
    return;
  }
  const starting = action === 'start';
  const simulating = action === 'simulate';
  cliqButton.disabled = true;
  message.textContent = starting ? 'Contacting CliQ…' : simulating ? 'Confirming test booking…' : 'Checking payment status…';
  try {
    const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]').value;
    const request = (method) => fetch(simulating ? url + '/simulate' : url, {
      method,
      headers: { RequestVerificationToken: token },
      redirect: 'manual',
    });
    let response = await request(starting || simulating ? 'POST' : 'GET');
    if (!response.ok) throw Error('Could not reach checkout. Reload the page to check your payment.');

    let result = await response.json();
    if (starting && result.state === 'pending') {
      message.textContent = 'Checking payment status…';
      if (localDemo === 'true') await new Promise(resolve => setTimeout(resolve, 4500));
      response = await request('GET');
      if (!response.ok) throw Error('Could not check payment status. Try again.');
      result = await response.json();
    }
    message.textContent = result.message;
    if (result.state === 'unavailable') {
      cliqButton.textContent = 'Booking unavailable';
      return;
    }
    cliqButton.dataset.action = 'status';
    cliqButton.textContent = 'Check payment status →';
    if (result.state === 'simulationAvailable') {
      message.textContent = 'CliQ accepted the test request.';
      cliqButton.dataset.action = 'simulate';
      cliqButton.textContent = 'Simulate payment approval';
    }
    if (result.state === 'simulatedConfirmed') {
      message.textContent = 'Test payment approved. Booking confirmed.';
      cliqButton.dataset.action = 'enrollments';
      cliqButton.textContent = 'View My Enrollments →';
    }
    if (result.state === 'confirmed') {
      window.location.assign('/pages/profile/profile.html#myEnrollments');
      return;
    }

  } catch (error) {
    message.textContent = error.message;
    cliqButton.dataset.action = 'status';
    cliqButton.textContent = 'Check payment status →';
  }
  cliqButton.disabled = false;
});
