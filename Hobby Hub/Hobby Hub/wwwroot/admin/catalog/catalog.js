document.addEventListener('DOMContentLoaded', async () => {
  const ui = AdminUI;
  const escape = ui.esc;
  let catalog = { hobbies: [], categories: [], images: [] };
  let message = '';

  async function loadCatalog() {
    const response = await fetch('/admin/catalog/items');
    if (!response.ok) throw new Error('Could not load the catalog.');
    catalog = await response.json();
  }

  try {
    await loadCatalog();
  } catch (error) {
    message = '<p class="adminFormError">' + escape(error.message) + '</p>';
  }

  await DiscoveryEditor.load();

  const status = { label: 'Status', render: row => row.isActive ? 'Active' : 'Archived' };

  function renderList(kind, title, columns) {
    return ui.panel(title,
      message + '<div class="adminSectionActions"><button type="button" class="adminBtn" data-catalog-add="' + kind +
      '">＋ Add ' + (kind === 'hobbies' ? 'hobby' : 'category') + '</button></div>' +
      ui.table(catalog[kind], [...columns, status, {
        label: 'Actions',
        render: row => '<div class="adminRowActions"><button type="button" class="adminBtn secondary" data-catalog-edit="' + kind +
          '" data-id="' + row.id + '">Edit</button>' +
          '<button type="button" class="adminBtn secondary" data-catalog-status="' + kind +
          '" data-id="' + row.id + '">' + (row.isActive ? 'Archive' : 'Restore') + '</button></div>'
      }], { label: kind, title }));
  }

  function input(name, label, value, attributes = '') {
    return '<div class="adminField"><label>' + label + '<input name="' + name + '" value="' + escape(value ?? '') + '" ' + attributes + '></label></div>';
  }

  function textarea(name, label, value) {
    return '<div class="adminField adminFull"><label>' + label + '<textarea name="' + name + '" required maxlength="2000">' +
      escape(value ?? '') + '</textarea></label></div>';
  }

  function option(value, label, selected) {
    return '<option value="' + escape(value) + '"' + (value === selected ? ' selected' : '') +
      '>' + escape(label) + '</option>';
  }

  function hobbyFields(row) {
    const categories = catalog.categories.filter(item => item.isActive || item.id === row.categoryId);
    const images = [...new Set([row.homeImagePath, ...catalog.images].filter(Boolean))];
    return '<div class="adminField adminFull"><label>Category<select name="categoryId" required>' + option('', 'Choose a category', null) +
      categories.map(item => option(item.id, item.name, row.categoryId)).join('') + '</select></label></div>' +
      textarea('definition', 'Description', row.definition) +
      textarea('starterStep', 'First step', row.starterStep) +
      textarea('startingRequirements', 'Tools or access needed', row.startingRequirements) +
      '<div class="adminField adminFull"><label>Homepage image<select name="homeImagePath"' + (row.id ? '' : ' required') + '>' +
      option('', 'Choose an image', row.homeImagePath || '') +
      images.map(path => option(path, path.split('/').pop(), row.homeImagePath)).join('') + '</select></label></div>';
  }

  function edit(kind, row, render) {
    const isHobby = kind === 'hobbies';
    const title = (row.id ? 'Edit ' : 'Add ') + (isHobby ? 'hobby' : 'category');
    const dialog = ui.dialog(title, '<form class="adminForm catalogEditForm"><div class="adminFormGrid">' +
      input('name', 'Name', row.name, 'required maxlength="100"') +
      input('iconKey', 'Icon / emoji', row.iconKey, 'maxlength="100"') +
      (isHobby ? hobbyFields(row) :
        input('tintColor', 'Category color', row.tintColor || '#f4d6c6', 'type="color" required') +
        input('sortOrder', 'Sort order', row.sortOrder ?? 0, 'type="number" min="0" required')) +
      '</div><p class="adminFormError" role="alert" hidden></p>' +
      '<div class="adminFormActions"><button class="adminBtn" type="submit">Save changes</button></div></form>');
    bindSubmit(dialog, '/admin/catalog/' + kind, render, row.id);
  }

  function changeStatus(kind, row, render) {
    const action = row.isActive ? 'Archive' : 'Restore';
    const description = row.isActive
      ? 'This hides the item from new browsing and keeps its history.'
      : 'This makes the item available in the catalog again.';
    const dialog = ui.dialog(action + ' ' + row.name, '<form class="adminForm">' +
      '<p>' + description + '</p><p class="adminFormError" role="alert" hidden></p>' +
      '<div class="adminFormActions"><button class="adminBtn" type="submit">' + action + '</button></div></form>');
    bindSubmit(dialog, '/admin/catalog/' + kind + '/' + row.id + '/' + action.toLowerCase(), render);
  }

  function bindSubmit(dialog, url, render, id) {
    const form = dialog.querySelector('form');
    const error = form.querySelector('[role="alert"]');
    const button = form.querySelector('[type="submit"]');
    form.addEventListener('submit', async event => {
      event.preventDefault();
      error.hidden = true;
      button.disabled = true;

      try {
        const data = new FormData(form);
        const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]');
        data.set('__RequestVerificationToken', token.value);
        if (id) data.set('id', id);
        const response = await fetch(url, { method: 'POST', body: data });
        if (response.redirected) throw new Error('Your session has changed. Please sign in again.');
        if (!response.ok) {
          const result = await response.json().catch(() => null);
          throw new Error(result?.message || 'Could not save the change.');
        }

        dialog.close();
        try {
          await loadCatalog();
          render();
          ui.toast('Catalog updated.');
        } catch {
          ui.toast('Changes saved. Refresh the page to see the updated catalog.');
        }
      } catch (failure) {
        error.textContent = failure.message;
        error.hidden = false;
      } finally {
        button.disabled = false;
      }
    });
  }

  ui.start({
    page: 'catalog',
    bind: (host, state, render) => {
      DiscoveryEditor.bind(host, render);
      host.querySelectorAll('[data-catalog-add]').forEach(button =>
        button.addEventListener('click', () => edit(button.dataset.catalogAdd, {}, render)));
      host.querySelectorAll('[data-catalog-edit]').forEach(button =>
        button.addEventListener('click', () => {
          const kind = button.dataset.catalogEdit;
          edit(kind, catalog[kind].find(row => row.id === Number(button.dataset.id)), render);
        }));
      host.querySelectorAll('[data-catalog-status]').forEach(button =>
        button.addEventListener('click', () => {
          const kind = button.dataset.catalogStatus;
          changeStatus(kind, catalog[kind].find(row => row.id === Number(button.dataset.id)), render);
        }));
    },
    tabs: [
      { id: 'hobbies', label: 'Hobbies', render: () => renderList('hobbies', 'Hobby catalog', [
        { key: 'emoji', label: 'Icon' }, { key: 'name', label: 'Hobby' }, { key: 'category', label: 'Category' }
      ]) },
      { id: 'categories', label: 'Categories', render: () => renderList('categories', 'Categories', [
        { key: 'name', label: 'Category' }, { key: 'count', label: 'Hobbies' }
      ]) },
      { id: 'quiz', label: 'Quiz questions', render: () => DiscoveryEditor.render() },
    ],
  });
});
