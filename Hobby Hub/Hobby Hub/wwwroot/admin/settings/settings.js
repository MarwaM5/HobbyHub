document.addEventListener('DOMContentLoaded', async () => {
  const u = AdminUI, e = u.esc;
  let settings;

  async function loadSettings() {
    const response = await fetch('/admin/site-settings', { redirect: 'manual' });
    if (!response.ok) throw Error('Could not load site settings.');
    settings = await response.json();
    applySiteSettings(settings.site);
  }

  async function saveSettings(path, body, method = 'POST') {
    const response = await fetch('/admin/site-settings/' + path, {
      method, redirect: 'manual',
      headers: {
        'Content-Type': 'application/json',
        RequestVerificationToken: document.querySelector('#accountLogoutForm input[name=__RequestVerificationToken]').value,
      },
      body: body === null ? undefined : JSON.stringify(body),
    });
    if (!response.ok) {
      const error = await response.json().catch(() => null);
      throw Error(error?.message || 'Could not save the site settings.');
    }
    await loadSettings();
  }

  function snapshot() {
    return {
      settings: {
        theme: settings.site.theme,
        requestPricing: settings.site.rates,
        defaultCommissionPercent: settings.site.rates.defaultCommissionPercent,
        categoryTints: Object.fromEntries(settings.categoryTints.map(category => [category.id, category.tintColor])),
        receivingAccount: settings.account,
      },
      categories: settings.categoryTints,
      content: websiteContent,
      faqs: settings.site.faqs,
    };
  }

  let loadError = false;
  try { await loadSettings(); }
  catch { loadError = true; }

  const defaults = {
    primary: '#1E6B52',
    secondary: '#E0A83A',
    background: '#FAF3E8',
    text: '#403A34',
    success: '#2F7D4F',
    warning: '#B7791F',
    error: '#B3363A',
    info: '#0F766E',
  };
  const theme = (s) =>
    billing(s) +
    u.panel(
      'Theme & colors',
      `<form id="themeForm" class="adminSettingsForm"><div class="adminTokenGrid">${Object.entries(
        s.settings.theme,
      )
        .map(
          ([key, value]) =>
            `<div class="adminToken"><label for="theme-${key}"><strong>${e(u.pretty(key))}</strong><code>${e(value)}</code></label><div class="adminColorActions"><input id="theme-${key}" type="color" name="${key}" value="${value}"><button type="button" class="adminBtn secondary" data-reset-color="${key}" aria-label="Reset ${e(u.pretty(key))} color">Reset</button></div></div>`,
        )
        .join(
          '',
        )}</div><h2>Category tints</h2><div class="adminTokenGrid">${s.categories.map((c) => `<div class="adminToken"><label for="tint-${c.id}">${e(c.name)}</label><input type="color" id="tint-${c.id}" name="tint-${c.id}" value="${s.settings.categoryTints[c.id] || '#FBE3DA'}"></div>`).join('')}</div><div class="adminField"><label for="defaultCommission">Default booking commission (%)</label><input id="defaultCommission" name="defaultCommission" type="number" min="0" max="100" step=".01" value="${s.settings.defaultCommissionPercent}" required></div><div class="adminFormActions"><button type="submit" class="adminBtn">Save changes</button><a class="adminBtn secondary" href="${buildUrl('adminDashboard')}">Back to Dashboard</a></div><p id="themeError" role="alert" class="adminFormError" hidden></p></form>`,
    );
  function billing(s) {
    const r = s.settings.requestPricing,
      a = s.settings.receivingAccount;
    return u.panel(
      'Organizer pricing & HobbyHub receiving account',
      `<form id="requestPricingForm" class="adminSettingsForm"><p>A day is 24 hours. Partial days are prorated to actual display hours and rounded to the nearest fils. Existing prepared offers keep their rate snapshot.</p><div class="adminFormGrid"><div class="adminField"><label for="freeDaily">Free-activity listing (JOD / day)</label><input id="freeDaily" type="number" min="0" max="1000" step=".001" value="${r.freeListingDailyFils / 1000}" required></div><div class="adminField"><label for="homeDaily">Additional homepage placement (JOD / day)</label><input id="homeDaily" type="number" min="0" max="1000" step=".001" value="${r.homepageDailyFils / 1000}" required></div></div><p>Paid activities: ${r.defaultCommissionPercent}% per paid booking; no daily listing charge. Homepage fees are additional.</p><h3>Where organizers pay HobbyHub’s publication fees</h3><p>Use the HobbyHub receiving account for publication fees. Enter the HobbyHub test IBAN for CliQ Sandbox checkout.</p><div class="adminFormGrid"><div class="adminField"><label for="platformAccountHolder">HobbyHub account holder</label><input id="platformAccountHolder" maxlength="120" value="${e(a.holder)}"></div><div class="adminField"><label for="platformAccountMethod">Receiving method</label><select id="platformAccountMethod"><option value="cliq">CliQ</option></select></div><div class="adminField"><label for="platformAccountProvider">Bank / wallet provider</label><input id="platformAccountProvider" maxlength="100" value="${e(a.provider)}"></div><div class="adminField"><label for="platformAccountId">HobbyHub receiving IBAN or CliQ identifier</label><input id="platformAccountId" maxlength="80" value="${e(a.identifier)}"></div></div><button class="adminBtn" type="submit">Save pricing & receiving details</button><p id="requestPricingError" role="alert" hidden></p></form>`,
    );
  }
  const content = (s) =>
    u.panel(
      'Website content',
      `<form id="contentForm" class="adminSettingsForm"><div class="adminField"><label for="contentBlock">Page / section</label><select id="contentBlock">${Object.values(
        s.content.blocks || {},
      )
        .map((b) => `<option value="${e(b.id)}">${e(u.pretty(b.page) + ' · ' + b.title)}</option>`)
        .join(
          '',
        )}</select></div><div class="adminField"><label for="contentBody">Content</label><textarea id="contentBody" rows="5" required></textarea></div><div class="adminField"><label for="contentImage">Image reference (supported image sections)</label><input id="contentImage"></div><div class="adminContentPreview" id="contentPreview"></div><button class="adminBtn" type="submit">Save content</button></form>`,
    ) +
    u.panel(
      'Featured activities',
      `<p>Set homepage dates and the agreed fixed fee in the activity editor, so publication and placement stay together.</p><a class="adminBtn secondary" href="${buildUrl('adminActivities')}">Manage activity placements →</a>`,
    ) +
    u.panel(
      'Frequently Asked Questions',
      `<button type="button" class="adminBtn" data-edit-faq="">＋ Add FAQ</button>${s.faqs.map((f) => `<div class="adminModerationPost"><strong>${e(f.question)}</strong><p>${e(f.answer)}</p><button type="button" class="adminBtn link" data-edit-faq="${f.id}">Edit</button><button type="button" class="adminBtn link" data-delete-faq="${f.id}">Delete</button></div>`).join('')}`,
    );
  const renderContent = content;
  function bind(host, state, refresh) {
    if (loadError) return;
    const s = snapshot();
    const contactPhone = host.querySelector('#siteContactPhone');
    if (contactPhone) bindJordanianMobile(contactPhone);
    host.querySelector('#contactSettingsForm')?.addEventListener('submit', async event => {
      event.preventDefault();
      const button = event.currentTarget.querySelector('button');
      button.disabled = true;
      try {
        await saveSettings('contact', {
          email: host.querySelector('#siteContactEmail').value.trim(),
          phone: host.querySelector('#siteContactPhone').value.trim(),
        });
        u.toast('Contact information saved.');
      } catch (error) { u.toast(error.message); }
      finally { button.disabled = false; }
    });
    host.querySelector('#requestPricingForm')?.addEventListener('submit', async event => {
      event.preventDefault();
      const get = id => host.querySelector('#' + id);
      const errorBox = get('requestPricingError');
      const button = event.currentTarget.querySelector('button[type=submit]');
      errorBox.hidden = true;
      button.disabled = true;
      try {
        await saveSettings('billing', {
          freeListingDailyFils: HobbyHubService.toFils(get('freeDaily').value),
          homepageDailyFils: HobbyHubService.toFils(get('homeDaily').value),
          account: {
            holder: get('platformAccountHolder').value.trim(), method: get('platformAccountMethod').value,
            provider: get('platformAccountProvider').value.trim(), identifier: get('platformAccountId').value.trim(),
          },
        });
        u.toast('Pricing and receiving details saved. Existing offers retain their prices.');
      } catch (error) {
        errorBox.textContent = error.message;
        errorBox.hidden = false;
      } finally { button.disabled = false; }
    });
    host.querySelectorAll('[data-reset-color]').forEach((b) =>
      b.addEventListener('click', () => {
        host.querySelector('#theme-' + b.dataset.resetColor).value = defaults[b.dataset.resetColor];
      }),
    );
    host.querySelector('#themeForm')?.addEventListener('submit', async (event) => {
      event.preventDefault();
      const form = event.target;
      if (!form.reportValidity()) return;
      try {
        const values = Object.fromEntries(Object.keys(defaults).map((k) => [k, form.elements[k].value]));
        const commission = Number(form.elements.defaultCommission.value);
        HobbyHubService.split(1000, commission);
        await saveSettings('theme', {
          theme: values,
          defaultCommissionPercent: commission,
          categoryTints: Object.fromEntries(s.categories.map(c => [c.id, form.elements['tint-' + c.id].value])),
        });
        refresh();
        u.toast('Settings saved.');
      } catch (error) {
        const node = host.querySelector('#themeError');
        node.textContent = error.message;
        node.hidden = false;
      }
    });
    const cf = host.querySelector('#contentForm');
    if (cf) {
      const select = host.querySelector('#contentBlock'),
        body = host.querySelector('#contentBody'),
        image = host.querySelector('#contentImage'),
        preview = host.querySelector('#contentPreview');
      const load = () => {
        const b = s.content.blocks[select.value];
        body.value = b.body;
        image.value = b.imageUrl || '';
        image.disabled = !b.imageUrl;
        preview.textContent = b.body;
      };
      load();
      select.addEventListener('change', load);
      body.addEventListener('input', () => {
        preview.textContent = body.value;
      });
      cf.addEventListener('submit', async (event) => {
        event.preventDefault();
        try {
          await saveSettings('content/' + encodeURIComponent(select.value), { body: body.value, imageUrl: image.value });
          u.toast('Content saved.');
        } catch (error) {
          u.toast(error.message);
        }
      });
    }
    host.querySelectorAll('[data-edit-faq]').forEach((button) =>
      button.addEventListener('click', () => {
        const old = s.faqs.find((f) => f.id === button.dataset.editFaq);
        const dialog = u.dialog(
          old ? 'Edit FAQ' : 'Add FAQ',
          `<form id="faqForm" class="adminSettingsForm"><div class="adminField"><label for="faqQuestion">Question</label><input id="faqQuestion" value="${e(old?.question || '')}" required></div><div class="adminField"><label for="faqAnswer">Answer</label><textarea id="faqAnswer" required>${e(old?.answer || '')}</textarea></div><button class="adminBtn">Save FAQ</button></form>`,
        );
        dialog.querySelector('#faqForm').addEventListener('submit', async (event) => {
          event.preventDefault();
          try {
            await saveSettings(old ? 'faq/' + encodeURIComponent(old.id) : 'faq', {
              question: dialog.querySelector('#faqQuestion').value,
              answer: dialog.querySelector('#faqAnswer').value,
            });
            dialog.close();
            refresh();
          } catch (error) {
            u.toast(error.message);
          }
        });
      }),
    );
    host.querySelectorAll('[data-delete-faq]').forEach((button) =>
      button.addEventListener('click', () =>
        u.dialog('Delete FAQ?', '<p>Remove this question from the website?</p>', async () => {
          try {
            await saveSettings('faq/' + encodeURIComponent(button.dataset.deleteFaq), null, 'DELETE');
            refresh();
          } catch (error) { u.toast(error.message); }
        }),
      ),
    );
  }
  u.start({
    page: 'settings',
    bind,
    tabs: [
      { label: 'Theme & colors', render: () => loadError ? u.panel('Unable to load settings', '<p>Refresh this page to try again.</p>') : theme(snapshot()) },
      {
        label: 'Website content',
        render: () => {
          if (loadError) return u.panel('Unable to load settings', '<p>Refresh this page to try again.</p>');
          const s = snapshot();
          return renderContent(s) +
          u.panel(
            'Contact information',
            `<form id="contactSettingsForm" class="adminSettingsForm"><div class="adminField"><label for="siteContactEmail">Email</label><input id="siteContactEmail" type="email" value="${e(s.content.contact.email)}" required></div><div class="adminField"><label for="siteContactPhone">Mobile number</label><input id="siteContactPhone" type="tel" autocomplete="tel-national" value="${e(s.content.contact.phone)}" aria-describedby="siteContactPhoneHint" required><small id="siteContactPhoneHint">${jordanianMobileError}</small></div><button class="adminBtn">Save contact information</button></form>`,
          );
        },
      },
    ],
  });
});
