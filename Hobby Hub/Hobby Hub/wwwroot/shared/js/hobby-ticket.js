/* hobby-ticket.js | Opens the ticket of a saved hobby. Without this file the same link opens the page of the hobby. */
(() => {
  'use strict';
  window.StitchPicture?.mount(document);
  const links = [...document.querySelectorAll('[data-open-ticket]')];
  const phone = matchMedia('(max-width: 767.98px)');
  // On the dashboard the ticket stands in the sky in place of the greeting, except on a phone.
  const sky = document.querySelector('.mySkyInner[data-tickets]');
  let from = null;

  const ticketOf = (link) => document.getElementById('ticket-' + link.dataset.openTicket);
  const showState = (open) => links.forEach((link) => {
    link.setAttribute('aria-expanded', String(link === open));
    link.classList.toggle('isOpen', link === open);
  });

  function close(ticket) {
    if (ticket.open) ticket.close();
  }

  function open(link) {
    const ticket = ticketOf(link), wasOpen = ticket.open;
    document.querySelectorAll('.hobbyTicket[open]').forEach(close);
    if (wasOpen) return;
    from = link;
    showState(link);
    if (sky && !phone.matches) {
      sky.classList.add('hasTicket');
      ticket.show();
    } else ticket.showModal();
    window.StitchPicture?.mount(ticket);
  }

  links.forEach((link) => {
    link.setAttribute('role', 'button');
    link.setAttribute('aria-expanded', 'false');
    link.setAttribute('aria-controls', 'ticket-' + link.dataset.openTicket);
    link.addEventListener('click', (event) => {
      if (event.ctrlKey || event.metaKey || event.shiftKey) return;
      event.preventDefault();
      open(link);
    });
    link.addEventListener('keydown', (event) => {
      if (event.key !== ' ') return;
      event.preventDefault();
      open(link);
    });
  });

  document.querySelectorAll('.hobbyTicket').forEach((ticket) => {
    // A click beside the ticket closes it.
    ticket.addEventListener('click', (event) => {
      if (event.target === ticket || event.target.closest('[data-ticket-close]')) close(ticket);
    });
    ticket.addEventListener('close', () => {
      sky?.classList.remove('hasTicket');
      showState(null);
      from?.focus({ preventScroll: true });
    });
    ticket.querySelector('[data-remove-hobby]')?.addEventListener('click', (event) => remove(ticket, event.currentTarget));
  });

  // The browser closes a ticket over the page itself. In the sky this line does it.
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') document.querySelectorAll('.hobbyTicket[open]:not(:modal)').forEach(close);
  });

  async function remove(ticket, button) {
    const error = ticket.querySelector('.ticketError');
    error.hidden = true;
    button.disabled = true;
    try {
      const response = await fetch('/pages/hobbyDiscovery/discoveryFlow/quiz/saved-hobby', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]').value },
        body: JSON.stringify({ hobbyId: button.dataset.removeHobby, saved: false }),
      });
      if (!response.ok || response.redirected) throw Error();
      location.reload();
    } catch {
      error.textContent = 'Could not update your saved hobbies.';
      error.hidden = false;
      button.disabled = false;
    }
  }
})();
