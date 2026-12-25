/* prices.js | Commission, daily prices and the account that receives the publishing fees. */
(async () => {
  'use strict';
  const { find, fils, send, read, say, put, field, checkBox, RULES } = Workspace;
  const url = '/admin/site-settings';
  let settings = await Records.load(url);
  if (!settings) return;
  const rates = settings.site.rates, account = settings.account;
  const inJod = (value) => (value / 1000).toFixed(3);

  find('#prices').innerHTML = `<form class="myPanel isPadded s6 formBox" id="rates" novalidate><h2>Prices and commission</h2>
      <p>New offers use these prices. Offers you already sent keep theirs.</p>
      ${field('commission', 'Commission on each paid booking, %', rates.defaultCommissionPercent, { check: 'percent', extra: 'inputmode="decimal"' })}
      <div class="two">${field('listing', 'Free activity, JOD a day', inJod(rates.freeListingDailyFils), { check: 'dailyRate', extra: 'inputmode="decimal"' })}
      ${field('homepage', 'Homepage, JOD a day', inJod(rates.homepageDailyFils), { check: 'dailyRate', extra: 'inputmode="decimal"' })}</div>
      <div id="example"></div><small class="err" data-error></small><div class="formEnd"><button class="hhBtn hhBtnPrimary">Save changes</button></div></form>
    <form class="myPanel isPadded s6 formBox" id="account" novalidate><h2>Where organizers pay you</h2>
      <p>Publishing fees arrive in this account by CliQ.</p>
      ${field('holder', 'Account holder', account.holder || '', { check: 'name', extra: 'maxlength="120"' })}
      ${field('provider', 'Bank or wallet', account.provider || '', { check: 'name', extra: 'maxlength="100"' })}
      ${field('identifier', 'IBAN', account.identifier || '', { check: 'iban', help: 'JO and 28 more characters. Spaces are fine.', extra: 'maxlength="45" autocomplete="off"' })}
      <small class="err" data-error></small><div class="formEnd"><button class="hhBtn hhBtnPrimary">Save account</button></div></form>`;

  // One ticket shows what the percentage means.
  const commission = find('[name="commission"]');
  function example() {
    if (RULES.percent(commission.value)) { find('#example').innerHTML = ''; return; }
    const percent = Number(commission.value), split = HobbyHubService.split(20000, percent), rest = Number((100 - percent).toFixed(2));
    find('#example').innerHTML = `<h3>A JOD 20.000 ticket</h3><div class="ticket">
      <div style="--w:${rest}%;--c:var(--c1)"><b>${fils(split.payableFils)}</b><span>Organizer, ${rest}%</span></div>
      <div style="--w:${percent}%;--c:var(--c2)"><b>${fils(split.commissionFils)}</b><span>HobbyHub, ${percent}%</span></div></div>`;
  }
  commission.addEventListener('input', example);
  example();

  async function save(form, work) {
    const button = find('.formEnd .hhBtn', form), error = find('[data-error]', form);
    put(error, '');
    if (button.disabled || !checkBox(form)) return;
    button.disabled = true;
    try {
      // Another page may have saved colours or prices in the meantime, so the latest values are read first.
      settings = await read(url);
      await work();
      say('Saved.');
    } catch (failure) {
      put(error, failure.message);
    } finally {
      button.disabled = false;
    }
  }

  find('#rates').addEventListener('submit', (event) => {
    event.preventDefault();
    const { listing, homepage } = event.target.elements;
    save(event.target, async () => {
      await send(url + '/billing', {
        freeListingDailyFils: HobbyHubService.toFils(listing.value), homepageDailyFils: HobbyHubService.toFils(homepage.value), account: settings.account
      });
      // The commission is saved together with the colours, so the colours go back unchanged.
      await send(url + '/theme', {
        theme: settings.site.theme, defaultCommissionPercent: Number(commission.value),
        categoryTints: Object.fromEntries(settings.categoryTints.map((category) => [category.id, category.tintColor]))
      });
    });
  });
  find('#account').addEventListener('submit', (event) => {
    event.preventDefault();
    const { holder, provider, identifier } = event.target.elements;
    save(event.target, () => send(url + '/billing', {
      freeListingDailyFils: settings.site.rates.freeListingDailyFils, homepageDailyFils: settings.site.rates.homepageDailyFils,
      account: { holder: holder.value.trim(), method: 'cliq', provider: provider.value.trim(), identifier: identifier.value.replaceAll(' ', '').toUpperCase() }
    }));
  });
})();
