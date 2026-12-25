/* settings.js | The site settings, and the two simple tabs: common questions and contact details.
   The texts and the colours are in website-editor.js. */
const SiteSettings = (() => {
  'use strict';
  const { find, icon, send, read, sheet, ask, say, put, field, checkBox } = Workspace;
  const url = '/admin/site-settings', tab = find('#website').dataset.tab, box = find('#list');

  async function save(path, body, method) {
    await send(`${url}/${path}`, body, method);
    const settings = await read(url);
    applySiteSettings(settings.site);
    return settings;
  }

  function questions(settings) {
    const faqs = settings.site.faqs;
    box.innerHTML = `<section class="myPanel isPadded"><div class="panelHead"><div><h2>Common questions</h2><p>Visitors see them on the home page.</p></div>
      <button type="button" class="hhBtn hhBtnPrimary" data-faq="">${icon('plus')}<span>Add question</span></button></div><div class="review">${faqs.map((faq) =>
      `<div><span><strong>${escapeHtml(faq.question)}</strong><small>${escapeHtml(faq.answer)}</small></span><span class="pair">
        <button type="button" class="hhBtn isSoft" data-faq="${escapeHtml(faq.id)}" aria-label="Edit: ${escapeHtml(faq.question)}">Edit</button>
        <button type="button" class="hhBtn isDanger" data-delete="${escapeHtml(faq.id)}" aria-label="Delete: ${escapeHtml(faq.question)}">Delete</button></span></div>`).join('')}</div></section>`;
    box.onclick = (event) => {
      const opener = event.target.closest('[data-faq]'), remover = event.target.closest('[data-delete]');
      if (remover) {
        ask('Delete this question?', 'Visitors won’t see it any more.', 'Delete question', async () => {
          questions(await save('faq/' + encodeURIComponent(remover.dataset.delete), null, 'DELETE'));
          say('Deleted.');
        });
      }
      if (!opener) return;
      const faq = faqs.find((item) => item.id === opener.dataset.faq);
      sheet({
        title: faq ? 'Edit question' : 'Add a question',
        body: field('question', 'Question', faq?.question || '', { extra: 'maxlength="500"' }) + field('answer', 'Answer', faq?.answer || '', { area: true, extra: 'maxlength="4000"' }),
        action: faq ? 'Save changes' : 'Add',
        async save(form) {
          questions(await save(faq ? 'faq/' + encodeURIComponent(faq.id) : 'faq', { question: form.elements.question.value, answer: form.elements.answer.value }));
          say('Saved. Visitors see it on the home page.');
        }
      });
    };
  }

  function contact(settings) {
    const now = settings.site.contact;
    box.innerHTML = `<form class="myPanel isPadded formBox isNarrow" novalidate><h2>Contact details</h2><p>Shown on the Contact page.</p>
      ${field('email', 'Email', now.email, { type: 'email', check: 'email', extra: 'maxlength="256"' })}
      ${field('phone', 'WhatsApp number', now.phone, { check: 'phone', help: '10 digits, starting with 077, 078 or 079.', extra: 'inputmode="numeric" maxlength="10"' })}
      <small class="err" data-error></small><div class="formEnd"><button class="hhBtn hhBtnPrimary">Save changes</button></div></form>`;
    find('form', box).addEventListener('submit', async (event) => {
      event.preventDefault();
      const form = event.target, button = find('.hhBtn', form);
      if (button.disabled || !checkBox(form)) return;
      button.disabled = true;
      put(find('[data-error]', form), '');
      try {
        await save('contact', { email: form.elements.email.value.trim(), phone: form.elements.phone.value.trim() });
        say('Saved. Visitors see the new details.');
      } catch (error) {
        put(find('[data-error]', form), error.message);
      }
      button.disabled = false;
    });
  }

  const loaded = Records.load(url).then((settings) => {
    if (!settings) return null;
    applySiteSettings(settings.site);
    if (tab === 'questions') questions(settings);
    if (tab === 'contact') contact(settings);
    return settings;
  });
  return { loaded, save, box, tab };
})();
