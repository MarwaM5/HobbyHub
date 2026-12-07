/* General enquiries go to the admin inbox. Organizer requests have their own page. */
document.addEventListener('DOMContentLoaded', () => {
  const form = document.getElementById('contactForm');
  const showMemberLayout = form.dataset.fromMember === 'true';
  if (showMemberLayout) {
    document.getElementById('contactApp').classList.add('hhUserApp');
    document.getElementById('contactMain').classList.add('hhUserMain');
    document.getElementById('hhUserHeaderSlot').hidden = false;
  }
  mountSharedUi({ userApp: showMemberLayout, active: 'contact', title: 'Contact us', subtitle: 'Talk to the HobbyHub team' });
  const get = (id) => document.getElementById(id);
  const fields = [['contactMessage', 'messageError']];
  if (!showMemberLayout) fields.unshift(['contactName', 'nameError'], ['contactEmail', 'emailError']);
  function validate() {
    let valid = true;
    fields.forEach(([id, errorId]) => {
      const input = get(id),
        value = input.value.trim();
      let message = !value ? 'Please complete this field.' : '';
      if (id === 'contactName' && value && value.length < 2)
        message = 'Enter your name using at least 2 characters.';
      if (id === 'contactEmail' && value && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value))
        message = 'Enter a valid email address.';
      if (id === 'contactMessage' && value && value.length < 10)
        message = 'Please add a little more detail (at least 10 characters).';
      input.setCustomValidity(message);
      input.setAttribute('aria-invalid', String(Boolean(message)));
      get(errorId).textContent = message;
      valid = valid && !message;
    });
    return valid;
  }
  fields.forEach(([id, errorId]) =>
    get(id).addEventListener('input', () => {
      get(id).setCustomValidity('');
      get(id).setAttribute('aria-invalid', 'false');
      get(errorId).textContent = '';
      get('contactFeedback').hidden = true;
      get('messageCount').textContent = get('contactMessage').value.length + ' / 1000';
    }),
  );
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const feedback = get('contactFeedback');
    feedback.hidden = true;
    if (!validate() || !form.reportValidity()) {
      form.querySelector('[aria-invalid="true"]')?.focus();
      return;
    }
    const button = form.querySelector('button[type="submit"]');
    if (button.disabled) return;
    button.disabled = true;
    try {
      const inquiry = { message: get('contactMessage').value.trim() };
      if (!showMemberLayout) {
        inquiry.name = get('contactName').value.trim();
        inquiry.email = get('contactEmail').value.trim();
      }
      const response = await fetch(showMemberLayout ? '?from=member' : '/pages/contact/contact.html', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          RequestVerificationToken: form.querySelector('input[name=__RequestVerificationToken]').value,
        },
        body: JSON.stringify(inquiry),
      });
      if (!response.ok) {
        const error = await response.json().catch(() => null);
        throw Error(error?.message || 'Your message could not be sent. Please try again.');
      }
      feedback.textContent = 'Your message was sent to HobbyHub. We’ll reply by email if needed.';
      feedback.classList.remove('isError');
      feedback.setAttribute('role', 'status');
      form.reset();
      get('messageCount').textContent = '0 / 1000';
    } catch (error) {
      feedback.textContent = error instanceof TypeError ? 'Could not reach HobbyHub. Please try again.' : error.message;
      feedback.classList.add('isError');
      feedback.setAttribute('role', 'alert');
    } finally {
      button.disabled = false;
    }
    feedback.hidden = false;
  });
});
