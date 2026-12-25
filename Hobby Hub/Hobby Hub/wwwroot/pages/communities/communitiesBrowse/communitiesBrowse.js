/* The database owns the community directory and signed-in membership. */
(() => {
  const loggedIn = isLoggedIn();
  document.body.classList.toggle('hasUserSession', loggedIn);
  if (!loggedIn) {
    document.querySelector('.hhUserApp')?.classList.remove('hhUserApp');
    document.querySelector('.hhUserMain')?.classList.remove('hhUserMain');
    document.getElementById('hhUserHeaderSlot')?.remove();
  }
  mountSharedUi({ userApp: loggedIn, active: 'groups', hideHeading: true });
  const items = JSON.parse(document.getElementById('communityData').textContent);
  const get = id => document.getElementById(id);
  const search = get('communitySearch'), filters = get('communityFilters'), grid = get('communityGrid');
  const feedback = get('communityBrowseFeedback');
  const categories = [...new Map(items.map(item => [item.categorySlug, item.category])).entries()];
  const e = escapeHtml;
  let selected = 'all', showOnlyJoined = false;
  const picture = item => `<img class="featCardCover" src="${e(ActivityMedia.resolveCatalogCover({ hobbyId: item.hobbySlug }))}" alt="" loading="lazy">`;
  const feedLink = item => buildUrl('communityFeed', '?id=' + encodeURIComponent(item.hobbySlug));

  function card(item, index) {
    return `<article class="groupCard myPanel" style="--i:${index}" data-hobby-id="${e(item.hobbySlug)}">
      <div class="groupPicture">${picture(item)}</div>
      <div class="groupWords">
        <h3><a href="${feedLink(item)}">${e(item.name)}</a></h3>
        <p><span>${e(item.category)}</span><span>${item.members === 1 ? '1 member' : item.members + ' members'}</span></p>
        <button class="groupJoin ${item.joined ? 'isJoined' : ''}" type="button" data-join-hobby="${e(item.hobbySlug)}" aria-pressed="${item.joined}">${item.joined ? '✓ Joined' : 'Join'}</button>
      </div>
    </article>`;
  }

  function render() {
    const query = search.value.trim().toLowerCase();
    const results = items.filter(item =>
      (selected === 'all' || item.categorySlug === selected) &&
      (!showOnlyJoined || item.joined) &&
      [item.hobby, item.name, item.category, item.hobbySlug].some(value => value.toLowerCase().includes(query)));
    grid.innerHTML = results.map(card).join('');
    ActivityMedia.bind(grid);
    filters.innerHTML = [['all', 'All hobbies'], ...categories].map(([id, name]) =>
      `<button class="myChip" type="button" data-category="${e(id)}" aria-pressed="${selected === id}">${e(name)}</button>`).join('');
    get('communityResultsCount').textContent = results.length + (results.length === 1 ? ' community' : ' communities');
    get('communityResultsTitle').textContent = showOnlyJoined ? 'My communities' :
      selected === 'all' ? 'Explore communities' :
        (categories.find(([slug]) => slug === selected)?.[1] || 'Hobby') + ' communities';
    get('communityEmpty').hidden = results.length > 0;
    get('showJoined').setAttribute('aria-pressed', String(showOnlyJoined));

    const joined = items.filter(item => item.joined);
    get('joinedCount').textContent = joined.length;
    get('myCommunityList').innerHTML = joined.length > 0
      ? joined.map(item => `<a class="groupMini" href="${feedLink(item)}">${picture(item)}<strong>${e(item.hobby)}</strong></a>`).join('')
      : '<p class="myMuted">Join a community and it will be here the next time you visit.</p>';
    ActivityMedia.bind(get('myCommunityList'));
  }

  filters.addEventListener('click', event => {
    const filter = event.target.closest('[data-category]');
    if (!filter) return;
    selected = filter.dataset.category;
    render();
  });
  search.addEventListener('input', render);
  grid.addEventListener('click', async event => {
    const button = event.target.closest('[data-join-hobby]');
    const slug = event.target.closest('[data-hobby-id]')?.dataset.hobbyId;
    const item = items.find(entry => entry.hobbySlug === slug);
    if (!item) return;
    if (!button) {
      if (!event.target.closest('a')) location.href = feedLink(item);
      return;
    }
    if (!loggedIn) {
      showLoginModal(location.pathname + location.search);
      return;
    }
    button.disabled = true;
    try {
      Object.assign(item, await sendCommunityRequest('/communities/' + encodeURIComponent(slug) + '/membership', {
        joined: !item.joined,
      }));
      feedback.hidden = true;
      render();
    } catch (error) {
      feedback.textContent = error.message;
      feedback.hidden = false;
    } finally {
      button.disabled = false;
    }
  });
  const filterJoined = manage => {
    if (!loggedIn) {
      showLoginModal(location.pathname + location.search);
      return;
    }
    showOnlyJoined = manage || !showOnlyJoined;
    render();
    if (manage) document.querySelector('.communityExplore').scrollIntoView({ behavior: 'smooth', block: 'start' });
  };
  get('showJoined').addEventListener('click', () => filterJoined(false));
  get('manageCommunityJoins').addEventListener('click', () => filterJoined(true));
  get('clearCommunityFilters').addEventListener('click', () => {
    selected = 'all';
    search.value = '';
    showOnlyJoined = false;
    render();
  });
  const initial = new URLSearchParams(location.search).get('hobby');
  search.value = items.find(item => item.hobbySlug === initial)?.hobby || '';
  render();
})();
