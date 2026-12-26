/* communityFeed.js | One community: write a post with a photo, react, chat in the replies, delete your own words.
   The server sends the whole conversation as JSON. draw() changes only the parts that are different,
   so a new message never touches what the member is writing. */
(() => {
  const get = id => document.getElementById(id);
  const data = JSON.parse(get('communityData').textContent);
  const community = data?.community;
  document.body.classList.add('hasUserSession');
  mountSharedUi({ userApp: true, active: 'groups', hideHeading: true });
  if (!community) {
    document.querySelector('.communityFeedPage').innerHTML =
      '<section class="myPanel myEmpty"><img src="/animation/assets/home/fly-compass.webp" alt=""><h1>Community unavailable</h1><p>This community is not currently active.</p><a class="hhBtn hhBtnOutline" href="' +
      buildUrl('communitiesBrowse') + '">All communities</a></section>';
    return;
  }

  const e = escapeHtml;
  const slug = encodeURIComponent(community.hobbySlug);
  const endpoint = '/communities/' + slug;
  const joinButton = get('feedJoinButton'), form = get('communityPostForm'), list = get('communityPostList');

  // The names are the same as in ReactionKinds.cs.
  const REACTIONS = {
    Love: ['❤️', 'Love it'], Clap: ['👏', 'Bravo'], Laugh: ['😂', 'Funny'], Helpful: ['💡', 'Helpful'], Fire: ['🔥', 'On fire'],
  };
  const QUESTIONS = {
    creative: 'What did your hands make this week?',
    musicDance: 'What are you practising this week?',
    outdoorAdventure: 'Where did you go this week?',
    sportsFitness: 'What did you train this week?',
    foodHome: 'What did you make at home this week?',
    gamesMind: 'What was your best move this week?',
  };
  const ICONS = {
    photo: '<path d="M4 8.5A1.5 1.5 0 0 1 5.5 7h2l1.3-2h6.4l1.3 2h2A1.5 1.5 0 0 1 20 8.5v9a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 17.5z"/><circle cx="12" cy="13" r="3.4"/>',
    smile: '<circle cx="12" cy="12" r="8.5"/><path d="M8.5 14.2a4.2 4.2 0 0 0 7 0M9 9.8h.01M15 9.8h.01"/>',
    send: '<path d="M4.5 12 20 4.5 15.5 20l-3.7-6.3z"/><path d="M11.8 13.7 20 4.5"/>',
    bin: '<path d="M5 7.5h14M10 7.5V5h4v2.5M7 7.5l.8 11.5h8.4L17 7.5M10.5 11v5M13.5 11v5"/>',
  };
  const icon = name => `<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${ICONS[name]}</svg>`;

  // ---------- The top of the page ----------
  document.title = community.name + ' — HobbyHub';
  get('feedHobbyIcon').src = ActivityMedia.resolveCatalogCover({ hobbyId: community.hobbySlug });
  ActivityMedia.bind(document);
  get('feedCategory').textContent = community.category;
  get('feedCommunityTitle').textContent = community.name;
  get('feedCommunityDescription').textContent = community.description ||
    'A place to share what you’re learning, ask questions, and celebrate the little wins in ' + community.hobby.toLowerCase() + '.';
  get('feedMemberCount').textContent = community.members === 1 ? '1 member' : community.members + ' members';
  get('feedAboutText').textContent = 'Share your questions, tips, and small wins with people who enjoy ' + community.hobby.toLowerCase() + ' just as much as you do.';
  get('backToCommunities').href = buildUrl('communitiesBrowse');
  get('relatedClassesLink').href = buildUrl('classesBrowse', '?hobby=' + slug);
  get('relatedJourneyLink').href = buildUrl('journeyApp');
  get('composerQuestion').textContent = QUESTIONS[community.categorySlug] || 'What is new with your hobby?';
  document.querySelector('.composerAvatar').textContent = signedInMemberName().charAt(0).toUpperCase();
  joinButton.classList.toggle('hhBtnPrimary', !community.joined);
  joinButton.classList.toggle('hhBtnOutline', community.joined);
  joinButton.innerHTML = community.joined ? '✓ Joined' : 'Join community';
  joinButton.setAttribute('aria-pressed', String(community.joined));

  joinButton.addEventListener('click', async () => {
    joinButton.disabled = true;
    try {
      await sendCommunityRequest(endpoint + '/membership', { joined: !community.joined });
      location.reload();
    } catch (error) {
      tell(error.message);
      joinButton.disabled = false;
    }
  });

  if (!community.joined) {
    document.querySelector('.communityFeedPage').classList.add('isOutside');
    get('communityPostText').readOnly = true;
    get('feedPostCount').hidden = true;
    form.querySelector('.composerNote').textContent =
      'Join this community to read posts and take part in the conversation.';
    form.noValidate = true;
    form.addEventListener('submit', event => {
      event.preventDefault();
      tell('Join this community before sharing a post.');
    });
    return;
  }

  // ---------- Small pieces ----------
  function avatar(name, authorId) {
    const image = authorId ? `<img alt="" src="${endpoint}/avatars/${authorId}" loading="lazy">` : '';
    return `<span class="postAvatar"><span aria-hidden="true" translate="no">${e(name.charAt(0).toUpperCase() || 'M')}</span>${image}</span>`;
  }
  const time = value => `<time datetime="${e(value)}"></time>`;
  const photo = (path, name) =>
    `<button type="button" class="feedPhoto" data-photo="${endpoint + path}/photo" aria-label="Open the photo"><img src="${endpoint + path}/photo" alt=""></button>`;
  const removeButton = path =>
    `<button type="button" class="feedIconButton feedRemove" data-remove="${path}" aria-label="Delete" title="Delete">${icon('bin')}</button>`;

  // The chosen reactions with their numbers, then a button that opens the five choices.
  function reactions(item, path) {
    const chips = Object.keys(REACTIONS).filter(kind => item.reactions.includes(kind)).map(kind => {
      const count = item.reactions.filter(name => name === kind).length, mine = item.myReaction === kind;
      return `<button type="button" class="reactionChip ${mine ? 'isMine' : ''}" data-react="${path}" data-kind="${mine ? '' : kind}" aria-pressed="${mine}" aria-label="${REACTIONS[kind][1]}" title="${REACTIONS[kind][1]}"><span aria-hidden="true">${REACTIONS[kind][0]}</span> <b>${count}</b></button>`;
    }).join('');
    return `<div class="reactionRow">${chips}<button type="button" class="reactionAdd" data-choose="${path}" data-mine="${item.myReaction || ''}" aria-haspopup="true" aria-expanded="false" aria-label="React" title="React">${icon('smile')}</button></div>`;
  }

  function postTop(post) {
    const path = '/posts/' + post.id;
    return `<div class="communityPostHead">${avatar(post.author, post.avatarAuthorId)}
        <div class="postAuthor"><strong translate="no">${e(post.author)}</strong><small>${time(post.createdAt)}</small></div>
        ${post.isMine ? removeButton(path) : ''}</div>
      <p class="postText" dir="auto" translate="no">${e(post.body)}</p>
      ${post.hasPhoto ? photo(path) : ''}
      <div class="communityPostFoot">${reactions(post, path)}<span class="postReplyCount">${post.replies.length} ${post.replies.length === 1 ? 'reply' : 'replies'}</span></div>`;
  }

  // The member's own replies stand on the other side, like in a chat.
  function bubble(reply, postId) {
    const path = `/posts/${postId}/replies/${reply.id}`;
    return `<li class="chatLine ${reply.isMine ? 'isMine' : ''}">
      ${reply.isMine ? '' : avatar(reply.author, reply.avatarAuthorId)}
      <div class="chatWords"><div class="chatBubble">${reply.isMine ? '' : `<strong translate="no">${e(reply.author)}</strong>`}
        ${reply.hasPhoto ? photo(path) : ''}<p dir="auto" translate="no">${e(reply.body)}</p></div>
        <div class="chatFoot"><small>${time(reply.createdAt)}</small>${reactions(reply, path)}${reply.isMine ? removeButton(path) : ''}</div></div></li>`;
  }

  const SHOWN = 3;           // A long talk starts with its last three replies.
  const opened = new Set();  // Posts whose earlier replies the member asked for.
  function chat(post) {
    const hidden = opened.has(post.id) ? 0 : Math.max(0, post.replies.length - SHOWN);
    return (hidden ? `<li class="chatMore"><button type="button" data-earlier="${post.id}">${hidden === 1 ? 'Show 1 earlier reply' : `Show ${hidden} earlier replies`}</button></li>` : '') +
      post.replies.slice(hidden).map(reply => bubble(reply, post.id)).join('');
  }

  // ---------- Drawing ----------
  const lastHtml = new WeakMap();
  function put(element, html) {
    if (lastHtml.get(element) === html) return false;
    lastHtml.set(element, html);
    element.innerHTML = html;
    return true;
  }

  function newPost(post) {
    const article = document.createElement('article');
    article.id = 'post-' + post.id;
    article.className = 'communityPost myPanel';
    article.innerHTML = `<div class="postTop"></div><ul class="chat"></ul>
      <form class="chatForm" data-post="${post.id}">
        <div class="photoPreview" hidden></div>
        <label class="feedIconButton" title="Add a photo">${icon('photo')}<span class="visually-hidden">Add a photo</span><input type="file" class="visually-hidden" accept="image/*"></label>
        <textarea name="body" rows="1" maxlength="500" placeholder="Write a reply" aria-label="Write a reply" dir="auto"></textarea>
        <button type="submit" class="feedIconButton chatSend" aria-label="Send" title="Send">${icon('send')}</button>
      </form>`;
    preparePhoto(article.querySelector('form'));
    return article;
  }

  let posts = [];
  function draw(latest) {
    posts = latest;
    const ids = new Set(posts.map(post => 'post-' + post.id));
    [...list.children].forEach(article => { if (!ids.has(article.id)) article.remove(); });
    posts.forEach((post, index) => {
      const article = get('post-' + post.id) || newPost(post);
      if (list.children[index] !== article) list.insertBefore(article, list.children[index] || null);
      put(article.querySelector('.postTop'), postTop(post));
      put(article.querySelector('.chat'), chat(post));
    });
    get('feedPostCount').textContent = posts.length + (posts.length === 1 ? ' post' : ' posts');
    get('communityFeedEmpty').hidden = posts.length > 0;
    drawTimes();
  }

  function drawPeople(people) {
    put(get('feedFaces'), people.map(person => avatar(person.name, person.avatarAuthorId)).join(''));
  }

  const fullTime = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman' });
  const dayOnly = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeZone: 'Asia/Amman' });
  function ago(date) {
    const minutes = Math.floor((Date.now() - date) / 60000);
    if (minutes < 1) return 'Just now';
    if (minutes < 60) return minutes + ' min ago';
    if (minutes < 24 * 60) return Math.floor(minutes / 60) + ' h ago';
    if (minutes < 48 * 60) return 'Yesterday';
    return dayOnly.format(date);
  }
  function drawTimes() {
    for (const element of list.querySelectorAll('time')) {
      const value = element.getAttribute('datetime');
      const date = new Date(value.endsWith('Z') ? value : value + 'Z');
      const words = ago(date);
      if (element.dataset.words === words) continue;
      element.dataset.words = words;
      element.textContent = words;
      element.title = fullTime.format(date);
    }
  }

  // ---------- Reading from the server ----------
  // A slow answer that was asked for before a newer one is ignored.
  let asked = 0;
  async function refresh() {
    const turn = ++asked;
    const response = await fetch(endpoint + '/feed');
    if (turn !== asked) return;
    if (response.status === 403 || response.redirected) {
      clearInterval(timer);
      throw Error('Your membership or your login ended. Reload the page to continue.');
    }
    if (!response.ok) throw Error('Please reload to see the latest conversation.');
    const feed = await response.json();
    if (turn !== asked) return;
    drawPeople(feed.people);
    draw(feed.posts);
  }

  // New messages arrive without a reload: the page asks again every five seconds while it is on the screen.
  const timer = setInterval(() => { if (!document.hidden) refresh().catch(() => {}); }, 5000);
  document.addEventListener('visibilitychange', () => { if (!document.hidden) refresh().catch(() => {}); });

  async function save(button, path, body, onSuccess) {
    button.disabled = true;
    try {
      await sendCommunityRequest(endpoint + path, body);
      onSuccess?.();
      await refresh();
    } catch (error) {
      tell(error.message);
    } finally {
      button.disabled = false;
    }
  }

  // ---------- Photos ----------
  // Makes the picture smaller before it is sent. Drawing it again also leaves out the place where it was taken.
  async function smallerPhoto(file) {
    const picture = await createImageBitmap(file).catch(() => null);
    if (!picture) throw Error('This picture can’t be opened. Choose a JPG, PNG or WebP picture.');
    const scale = Math.min(1, 1600 / Math.max(picture.width, picture.height));
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(picture.width * scale));
    canvas.height = Math.max(1, Math.round(picture.height * scale));
    const pen = canvas.getContext('2d');
    pen.fillStyle = '#fff';
    pen.fillRect(0, 0, canvas.width, canvas.height);
    pen.drawImage(picture, 0, 0, canvas.width, canvas.height);
    return new Promise(done => canvas.toBlob(done, 'image/jpeg', 0.85));
  }

  const chosen = new WeakMap(); // form -> the photo that waits to be sent
  function clearPhoto(target) {
    const preview = target.querySelector('.photoPreview'), image = preview.querySelector('img');
    if (image) URL.revokeObjectURL(image.src);
    chosen.delete(target);
    preview.replaceChildren();
    preview.hidden = true;
    target.querySelector('input[type="file"]').value = '';
  }
  function preparePhoto(target) {
    const input = target.querySelector('input[type="file"]'), preview = target.querySelector('.photoPreview');
    input.addEventListener('change', async () => {
      const file = input.files[0];
      if (!file) return;
      try {
        const small = await smallerPhoto(file);
        clearPhoto(target);
        chosen.set(target, small);
        preview.innerHTML = `<img src="${URL.createObjectURL(small)}" alt="The photo you chose"><button type="button" class="feedIconButton" aria-label="Remove the photo" title="Remove the photo">×</button>`;
        preview.hidden = false;
        preview.querySelector('button').addEventListener('click', () => clearPhoto(target));
        target.elements.body.focus();
      } catch (error) {
        clearPhoto(target);
        tell(error.message);
      }
    });
  }

  function message(target) {
    const body = new FormData();
    body.append('body', target.elements.body.value);
    if (chosen.has(target)) body.append('photo', chosen.get(target), 'photo.jpg');
    return body;
  }
  function sendMessage(target, path, button, onSuccess) {
    if (button.disabled) return;
    if (!target.elements.body.value.trim()) {
      target.elements.body.focus();
      if (chosen.has(target)) tell('Write a few words with your photo.');
      return;
    }
    save(button, path, message(target), () => {
      target.elements.body.value = '';
      fit(target.elements.body);
      clearPhoto(target);
      onSuccess?.();
    });
  }
  // The box grows with the words.
  function fit(box) {
    box.style.height = 'auto';
    box.style.height = Math.min(box.scrollHeight + 2, 180) + 'px';
  }

  // ---------- What the member presses ----------
  preparePhoto(form);
  form.addEventListener('submit', event => {
    event.preventDefault();
    sendMessage(form, '/posts', get('communityPostButton'));
  });
  get('composerStarters').addEventListener('click', event => {
    const starter = event.target.closest('button');
    if (!starter) return;
    const box = form.elements.body;
    box.value = starter.textContent.trim().replace(/…$/, '') + ' ' + box.value;
    box.focus();
    box.setSelectionRange(box.value.length, box.value.length);
  });

  list.addEventListener('submit', event => {
    const reply = event.target.closest('.chatForm');
    if (!reply) return;
    event.preventDefault();
    sendMessage(reply, '/posts/' + reply.dataset.post + '/replies', reply.querySelector('.chatSend'));
  });
  list.addEventListener('input', event => { if (event.target.matches('.chatForm textarea')) fit(event.target); });
  // Enter sends on a computer. On a phone it starts a new line, and the button sends.
  list.addEventListener('keydown', event => {
    if (event.key !== 'Enter' || event.shiftKey || event.isComposing || !event.target.matches('.chatForm textarea')) return;
    if (!matchMedia('(pointer: fine)').matches) return;
    event.preventDefault();
    event.target.form.requestSubmit();
  });

  list.addEventListener('click', async event => {
    const button = event.target.closest('button');
    if (!button) return;
    const { react, choose, remove, earlier } = button.dataset;
    if (react) save(button, react + '/reaction', { kind: button.dataset.kind || null });
    else if (choose) openChoices(button);
    else if (button.dataset.photo) showPhoto(button.dataset.photo);
    else if (earlier) {
      opened.add(Number(earlier));
      draw(posts);
    } else if (remove) {
      const isReply = remove.includes('/replies/');
      if (await ask(isReply ? 'Delete this reply?' : 'Delete this post?', isReply
        ? 'Everyone in the community will stop seeing it. You can’t undo this.'
        : 'The post, its photo and its replies will disappear for everyone. You can’t undo this.'))
        save(button, remove + '/remove', {});
    }
  });

  // The five choices open beside the button that asked for them.
  const choices = document.createElement('div');
  choices.className = 'reactionChoices';
  choices.setAttribute('role', 'group');
  choices.setAttribute('aria-label', 'Choose a reaction');
  choices.hidden = true;
  choices.innerHTML = Object.entries(REACTIONS).map(([kind, [face, name]], index) =>
    `<button type="button" data-kind="${kind}" style="--i:${index}" aria-label="${name}" title="${name}"><span aria-hidden="true">${face}</span></button>`).join('');
  document.querySelector('.communityFeedPage').append(choices);
  let opener = null;
  function openChoices(button) {
    if (opener === button) return closeChoices();
    closeChoices();
    opener = button;
    button.setAttribute('aria-expanded', 'true');
    choices.hidden = false;
    for (const choice of choices.children) choice.setAttribute('aria-pressed', String(choice.dataset.kind === button.dataset.mine));
    const place = button.getBoundingClientRect(), page = choices.offsetParent.getBoundingClientRect();
    const isArabic = document.documentElement.dir === 'rtl';
    const left = isArabic ? place.right - choices.offsetWidth + 6 : place.left - 6;
    const widest = document.documentElement.clientWidth - choices.offsetWidth - 12;
    // Above the button, or under it when the menu of the site is in the way.
    const above = place.top - choices.offsetHeight - 8;
    choices.style.left = Math.max(12, Math.min(left, widest)) - page.left + 'px';
    choices.style.top = (above > 90 ? above : place.bottom + 8) - page.top + 'px';
    choices.querySelector('[aria-pressed="true"], button').focus({ preventScroll: true });
  }
  function closeChoices() {
    opener?.setAttribute('aria-expanded', 'false');
    opener = null;
    choices.hidden = true;
  }
  choices.addEventListener('click', event => {
    const choice = event.target.closest('button');
    if (!choice || !opener) return;
    const target = opener, kind = choice.dataset.kind;
    closeChoices();
    save(target, target.dataset.choose + '/reaction', { kind: target.dataset.mine === kind ? null : kind });
  });
  document.addEventListener('click', event => {
    if (opener && !choices.contains(event.target) && !opener.contains(event.target)) closeChoices();
  });
  document.addEventListener('keydown', event => {
    if (event.key !== 'Escape' || !opener) return;
    const back = opener;
    closeChoices();
    back.focus();
  });

  // A picture that can't be loaded leaves its place: the letter for a face, nothing for a photo.
  document.querySelector('.communityFeedPage').addEventListener('error', event => {
    if (event.target.matches?.('.postAvatar img')) event.target.remove();
    if (event.target.matches?.('.feedPhoto img')) event.target.parentElement.remove();
  }, true);

  // ---------- Windows ----------
  function showPhoto(address) {
    const box = get('communityPhoto');
    box.querySelector('img').src = address;
    box.showModal();
  }
  get('communityPhoto').addEventListener('click', event => event.currentTarget.close());

  // Resolves to true when the member agrees.
  function ask(title, text) {
    const box = get('communityAsk');
    box.querySelector('h2').textContent = title;
    box.querySelector('p').textContent = text;
    box.returnValue = '';
    box.showModal();
    return new Promise(done => box.addEventListener('close', () => done(box.returnValue === 'yes'), { once: true }));
  }

  // ---------- Start ----------
  drawPeople(data.people);
  draw(data.posts);
  if (/^#post-[0-9]+$/.test(location.hash)) {
    const id = Number(location.hash.slice(6)), post = get('post-' + id);
    if (post) {
      opened.add(id);
      draw(posts);
      post.scrollIntoView({ block: 'center' });
      post.classList.add('isWanted');
    }
  }

  function tell(text) {
    const box = get('communityNotice');
    box.querySelector('p').textContent = text;
    if (!box.open) box.showModal();
  }
})();
