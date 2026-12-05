(() => {
  'use strict';
  const ui = AdminUI;
  const e = ui.esc;
  const url = '/admin/catalog/questions';
  const newOptions = [
    { label: 'Yes, I’d like to try it', meaning: 'Positive', hobbyIds: [] },
    { label: 'No, it doesn’t appeal to me', meaning: 'Negative', hobbyIds: [] },
    { label: 'Not sure yet', meaning: 'Unknown', hobbyIds: [] },
  ];
  let bank;
  let error = '';

  async function load() {
    try {
      const response = await fetch(url);
      if (!response.ok || response.redirected) throw new Error('Could not load the discovery questions.');
      bank = await response.json();
      error = '';
    } catch {
      error = 'Could not load the discovery questions. Refresh the page to try again.';
    }
  }

  async function save(action, data, refresh) {
    const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]');
    data.set('__RequestVerificationToken', token.value);
    const response = await fetch(url + action, { method: 'POST', body: data });
    if (response.redirected) throw new Error('Your session has changed. Please sign in again.');
    if (!response.ok) {
      const result = await response.json().catch(() => null);
      throw new Error(result?.message || 'Could not save the change.');
    }
    await load();
    refresh();
    ui.toast(error ? 'Changes saved. Refresh to see the updated questions.' : 'Discovery questions updated.');
  }

  function render() {
    if (error || !bank) return ui.panel('Discovery questions', '<p role="alert">' + e(error) + '</p>');
    const rows = bank.questions.map((question, index) => {
      const interest = question.role === 'Interest';
      const linkedIds = new Set(question.options.flatMap(option => option.hobbyIds));
      const linked = bank.hobbies.filter(hobby => linkedIds.has(hobby.id)).map(hobby => e(hobby.name)).join(', ');
      return '<tr><td>' + (index + 1) + '</td><td class="adminWrap">' + e(question.prompt) +
        '</td><td>' + (interest ? 'Interest' : 'Starting preferences') + '</td><td>' +
        (interest ? linked || 'No active hobby links' : 'Used with all hobbies') + '</td><td>' +
        '<button class="adminBtn secondary" data-discovery-edit="' + question.id + '">Edit</button>' +
        (interest ? '<button class="adminBtn secondary" data-discovery-move="' + question.id +
          '" data-direction="-1" aria-label="Move question up">↑</button>' +
          '<button class="adminBtn secondary" data-discovery-move="' + question.id +
          '" data-direction="1" aria-label="Move question down">↓</button>' +
          '<button class="adminBtn secondary" data-discovery-delete="' + question.id + '">Delete</button>' : '') +
        '</td></tr>';
    }).join('');
    return ui.panel('Discovery questions',
      '<p><strong>Interest questions</strong> ask what someone might enjoy and are linked to hobbies. ' +
      '<strong>Starting preferences</strong> ask about time, budget, place, company and competition to explain a practical first try.</p>' +
      '<p>Use ↑ and ↓ to change interest-question order. Reassign a hobby before removing its last question link.</p>' +
      '<div class="adminToolbar"><button class="adminBtn" data-discovery-add>Add interest question</button>' +
      '<button class="adminBtn secondary" data-discovery-preview>Preview quiz</button></div>' +
      '<div class="adminTableWrap"><table class="adminTable"><thead><tr><th>Order</th><th>Question</th>' +
      '<th>Purpose</th><th>Linked hobbies</th><th>Actions</th></tr></thead><tbody>' + rows + '</tbody></table></div>');
  }

  function edit(id, refresh) {
    const question = bank.questions.find(item => item.id === id);
    const options = question?.options ?? newOptions;
    const fields = options.map((option, index) => {
      const inputId = 'discovery-option-' + index;
      const links = option.meaning === 'Positive'
        ? '<fieldset><legend>Hobbies linked to answer ' + (index + 1) + '</legend>' +
          bank.hobbies.map(hobby => '<label class="discoveryAdminCheck"><input type="checkbox" name="Options[' +
            index + ']" value="' + hobby.id + '"' + (option.hobbyIds.includes(hobby.id) ? ' checked' : '') +
            '> ' + e(hobby.name) + '</label>').join('') + '</fieldset>' : '';
      return '<div class="adminField"><label for="' + inputId + '">Answer ' + (index + 1) + ' · ' +
        e(option.meaning) + '</label><input id="' + inputId + '" name="Labels" value="' + e(option.label) +
        '" required maxlength="300"></div>' + links;
    }).join('');
    const dialog = ui.dialog(question ? 'Edit discovery question' : 'Add interest question',
      '<form class="adminForm"><input type="hidden" name="Id" value="' + (id || 0) + '">' +
      '<div class="adminField"><label for="discovery-prompt">Question text</label>' +
      '<textarea id="discovery-prompt" name="Prompt" required maxlength="1000">' + e(question?.prompt) + '</textarea></div>' +
      fields + '<p class="adminFormError" role="alert" hidden></p><button class="adminBtn" type="submit">Save changes</button></form>');
    const form = dialog.querySelector('form');
    form.addEventListener('submit', async event => {
      event.preventDefault();
      const button = form.querySelector('[type="submit"]');
      const message = form.querySelector('[role="alert"]');
      button.disabled = true;
      message.hidden = true;
      try {
        await save('', new FormData(form), refresh);
        dialog.close();
      } catch (failure) {
        message.textContent = failure.message;
        message.hidden = false;
        message.scrollIntoView({ block: 'nearest' });
      } finally {
        button.disabled = false;
      }
    });
  }

  async function change(action, id, refresh, direction) {
    const data = new FormData();
    data.set('id', id);
    if (direction) data.set('direction', direction);
    try {
      await save(action, data, refresh);
    } catch (failure) {
      ui.toast(failure.message);
    }
  }

  function bind(host, refresh) {
    host.querySelector('[data-discovery-preview]')?.addEventListener('click', () => {
      const dialog = ui.dialog('Preview Hobby Discovery',
        '<p>Preview the saved questions and choices.</p><section id="adminDiscoveryPreview" class="quizShell"></section>');
      HobbyDiscoveryQuiz.mount(dialog.querySelector('#adminDiscoveryPreview'),
        HobbyDiscoveryService.forCatalog(hobbies, bank.preview), null, true);
    });
    host.querySelector('[data-discovery-add]')?.addEventListener('click', () => edit(0, refresh));
    host.querySelectorAll('[data-discovery-edit]').forEach(button => {
      button.onclick = () => edit(Number(button.dataset.discoveryEdit), refresh);
    });
    host.querySelectorAll('[data-discovery-move]').forEach(button => {
      button.onclick = () => change('/move', button.dataset.discoveryMove, refresh, button.dataset.direction);
    });
    host.querySelectorAll('[data-discovery-delete]').forEach(button => {
      button.onclick = () => ui.dialog('Delete this question?', '<p>This removes the question from new quizzes.</p>',
        () => change('/archive', button.dataset.discoveryDelete, refresh));
    });
  }

  window.DiscoveryEditor = Object.freeze({ render, bind, load });
})();
