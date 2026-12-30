/* catalog.js | Hobbies and categories. The tab in the address decides which list is open. */
(async () => {
  'use strict';
  const { find, findAll, icon, send, sheet, say, field, smallPicture } = Workspace;
  const { row, show, load, pill, count, button, hint, choose } = Records;
  const kind = find('#catalog').dataset.tab;
  const isHobby = kind === 'hobbies';
  const url = '/admin/catalog/';
  const islands = { creative: 'Creative', musicDance: 'Music and dance', outdoorAdventure: 'Outdoor', sportsFitness: 'Sports', foodHome: 'Food and home', gamesMind: 'Games' };
  let catalog = await load(url + 'items');
  if (!catalog) return;

  // The islands are named like the first categories. Another category keeps its choice in iconKey.
  const slugOf = (name) => Object.keys(islands).find((key) => key.toLowerCase() === name.toLowerCase().replace(/[^a-z]/g, ''));
  const islandOf = (category) => islands[category.iconKey] ? category.iconKey : slugOf(category.name) || 'creative';
  const islandPicture = (name) => `/animation/assets/home/island-${name}.webp`;

  function draw() {
    const items = catalog[kind];
    const titles = isHobby ? ['Hobby', 'What it is', 'On the site', 'Action'] : ['Category', 'Hobbies', 'On the site', 'Order and details'];
    show(titles, items.map((item, i) => isHobby ? row({
      picture: smallPicture(item.slug), title: item.name, sub: item.category, info: [escapeHtml(item.definition.split('.')[0])],
      status: item.isActive ? pill('Shown', 'isLive') : pill('Hidden'), actions: button('Edit', 'edit', item.id, `Edit ${item.name}`)
    }) : row({
      picture: islandPicture(islandOf(item)), tint: item.tintColor, title: item.name, sub: '', info: [item.count],
      status: item.isActive ? pill('Shown', 'isLive') : pill('Hidden'),
      actions: `<span class="moves"><button type="button" class="round" data-move="${item.id}" data-by="-1" ${i ? '' : 'disabled'} aria-label="Move ${escapeHtml(item.name)} up">${icon('up')}</button>
        <button type="button" class="round" data-move="${item.id}" data-by="1" ${i < items.length - 1 ? '' : 'disabled'} aria-label="Move ${escapeHtml(item.name)} down">${icon('down')}</button></span>` +
        button('Edit', 'edit', item.id, `Edit ${item.name}`)
    })));
  }
  async function saved(message) {
    catalog = await Workspace.read(url + 'items');
    draw();
    say(message);
  }

  function data(values) {
    const form = new FormData();
    for (const [name, value] of Object.entries(values)) form.set(name, value ?? '');
    return form;
  }
  const pictures = (name, label, options, selected, small) => `<fieldset class="field"><legend>${label}</legend><div class="isles ${small ? 'isHobby' : ''}">${options.map(([value, picture, words]) =>
    `<label><input type="radio" name="${name}" value="${escapeHtml(value)}" ${value === selected ? 'checked' : ''}><img src="${escapeHtml(picture)}" alt="${escapeHtml(words)}" loading="lazy"></label>`).join('')}</div><small class="err" id="pictureError"></small></fieldset>`;

  function hobbyBody(hobby) {
    const categories = catalog.categories.filter((category) => category.isActive || category.id === hobby.categoryId);
    const images = [...new Set([hobby.homeImagePath, ...catalog.images].filter(Boolean))];
    const nameOf = (path) => path.split('/').pop().replace(/^featured-|\.\w+$/g, '');
    return field('name', 'Name', hobby.name || '', { extra: 'maxlength="100"' }) +
      choose('categoryId', 'Category', categories.map((category) => [category.id, category.name]), hobby.categoryId) +
      hint('quiz', 'The AI uses the next three answers to explain why a hobby fits a member.') +
      field('definition', 'What is it?', hobby.definition || '', { area: true, extra: 'maxlength="2000"' }) +
      field('starterStep', 'A good first step', hobby.starterStep || '', { area: true, extra: 'maxlength="2000"' }) +
      field('startingRequirements', 'What a beginner needs', hobby.startingRequirements || '', { area: true, extra: 'maxlength="2000"' }) +
      pictures('homeImagePath', 'Homepage picture', images.map((path) => [path, path, nameOf(path)]), hobby.homeImagePath, true) +
      field('iconKey', 'Small symbol, optional', hobby.iconKey || '', { help: 'One emoji, shown where there is no picture.', extra: 'maxlength="100" data-optional' });
  }
  const categoryBody = (category) => field('name', 'Name', category.name || '', { extra: 'maxlength="100"' }) +
    pictures('iconKey', 'Picture', Object.entries(islands).map(([key, words]) => [key, islandPicture(key), words]), category.id ? islandOf(category) : 'creative') +
    `<div class="field"><label for="tint">Colour</label><input type="color" id="tint" name="tintColor" value="${escapeHtml(category.tintColor || '#F4D6C6')}"><small>Members see it behind the hobbies of this category.</small></div>`;

  function edit(item) {
    const word = isHobby ? 'hobby' : 'category';
    const form = sheet({
      title: item.id ? `Edit ${escapeHtml(item.name)}` : `Add a ${word}`,
      body: (isHobby ? hobbyBody(item) : categoryBody(item)) + (item.canDelete ? `<div class="field"><button type="button" class="hhBtn isDanger" data-delete>Delete ${word}</button><small>Nobody uses it yet, so it can be deleted for good.</small></div>` : ''),
      action: item.id ? 'Save changes' : 'Add',
      second: item.id ? `<button type="button" class="hhBtn ${item.isActive ? 'isDanger' : 'isSoft'}" data-status>${item.isActive ? 'Hide' : 'Show'} ${word}</button>` : '',
      async save(form) {
        const values = Object.fromEntries(new FormData(form));
        if (isHobby && !item.id && !values.homeImagePath) {
          Workspace.put(find('#pictureError'), 'Choose a picture for the homepage.');
          return false;
        }
        if (!isHobby) values.sortOrder = item.sortOrder ?? Math.max(-1, ...catalog.categories.map((category) => category.sortOrder)) + 1;
        await send(url + kind, data({ id: item.id || 0, ...values }));
        await saved('Saved.');
      }
    });
    find('[data-delete]', form)?.addEventListener('click', (event) => remove(item, event.currentTarget, form));
    find('[data-status]', form)?.addEventListener('click', async (event) => {
      event.target.disabled = true;
      try {
        await send(`${url}${kind}/${item.id}/${item.isActive ? 'archive' : 'restore'}`, new FormData());
        Workspace.closeSheet();
        await saved(item.isActive ? 'Hidden. Its history is kept.' : 'Members can see it again.');
      } catch (error) {
        Workspace.put(find('.sheetError', form), error.message);
        event.target.disabled = false;
      }
    });
  }

  // The first press asks, the second one deletes.
  async function remove(item, button, form) {
    if (!button.dataset.sure) {
      button.dataset.sure = 'yes';
      button.textContent = 'Press again to delete it for good';
      return;
    }
    button.disabled = true;
    try {
      await send(`${url}${kind}/${item.id}/delete`, new FormData());
      Workspace.closeSheet();
      await saved('Deleted.');
    } catch (error) {
      Workspace.put(find('.sheetError', form), error.message);
      button.disabled = false;
    }
  }

  async function move(id, by) {
    const order = [...catalog.categories];
    const from = order.findIndex((category) => category.id === id);
    order.splice(from + by, 0, ...order.splice(from, 1));
    findAll('[data-move]').forEach((node) => { node.disabled = true; });
    try {
      for (const [place, category] of order.entries()) {
        if (category.sortOrder === place) continue;
        await send(url + 'categories', data({ id: category.id, name: category.name, iconKey: category.iconKey, tintColor: category.tintColor, sortOrder: place }));
      }
      await saved('The new order is saved.');
    } catch (error) {
      await saved(error.message);
    }
    find(`[data-move="${id}"][data-by="${by}"]`)?.focus();
  }

  draw();
  find('#add').disabled = false;
  find('#add').addEventListener('click', () => edit({}));
  find('#list').addEventListener('click', (event) => {
    const editing = event.target.closest('[data-edit]'), moving = event.target.closest('[data-move]');
    if (editing) edit(catalog[kind].find((item) => item.id === Number(editing.dataset.edit)));
    if (moving) move(Number(moving.dataset.move), Number(moving.dataset.by));
  });
})();
