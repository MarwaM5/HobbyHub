/* quiz-questions.js | The questions of Hobby Discovery. The AI reads the same questions and answers. */
(async () => {
  'use strict';
  const { find, findAll, icon, send, read, sheet, ask, say, put, field } = Workspace;
  const { row, show, load, pill, button, hint } = Records;
  const url = '/admin/catalog/questions';
  const newAnswers = [
    { label: 'Yes, I’d like to try it', meaning: 'Positive', hobbyIds: [] },
    { label: 'No, it doesn’t appeal to me', meaning: 'Negative', hobbyIds: [] },
    { label: 'Not sure yet', meaning: 'Unknown', hobbyIds: [] }
  ];
  let bank = await load(url);
  if (!bank) return;

  // "Interest" questions lead to hobbies. The others ask about time, budget and company, and help with every hobby.
  const isInterest = (question) => question.role === 'Interest';
  function linkedNames(question) {
    const ids = new Set(question.options.flatMap((option) => option.hobbyIds));
    return bank.hobbies.filter((hobby) => ids.has(hobby.id)).map((hobby) => hobby.name).join(', ');
  }

  function draw() {
    const interest = bank.questions.filter(isInterest);
    show(['Question', 'Leads to', 'Asks about', 'Action'], bank.questions.map((question, i) => {
      const place = interest.indexOf(question);
      return row({
        mark: i + 1, title: question.prompt,
        sub: '', info: [isInterest(question) ? escapeHtml(linkedNames(question) || 'no hobby yet') : 'A good first step for any hobby'],
        status: pill(isInterest(question) ? 'What they like' : 'About them'),
        actions: `<span class="moves">${isInterest(question) ? `
          <button type="button" class="round" data-move="${question.id}" data-by="-1" ${place ? '' : 'disabled'} aria-label="Move question ${i + 1} up">${icon('up')}</button>
          <button type="button" class="round" data-move="${question.id}" data-by="1" ${place < interest.length - 1 ? '' : 'disabled'} aria-label="Move question ${i + 1} down">${icon('down')}</button>` : ''}</span>` +
          button('Edit', 'edit', question.id, `Edit question ${i + 1}`)
      });
    }));
  }
  async function saved(message) {
    bank = await read(url);
    draw();
    say(message);
  }
  function data(values) {
    const form = new FormData();
    for (const [name, value] of Object.entries(values)) form.set(name, value);
    return form;
  }

  function answer(option, i) {
    const box = field('Labels', `Answer ${i + 1}`, option.label, { extra: 'maxlength="300"' });
    if (option.meaning !== 'Positive') return box;
    return `<div class="answer">${box}<fieldset class="field" data-hobbies><legend>Hobbies this answer leads to</legend><div class="pick isMany">${bank.hobbies.map((hobby) =>
      `<label><input type="checkbox" name="Options[${i}]" value="${hobby.id}" ${option.hobbyIds.includes(hobby.id) ? 'checked' : ''}><span>${escapeHtml(hobby.name)}</span></label>`).join('')}</div><small class="err"></small></fieldset></div>`;
  }

  function edit(question) {
    const canDelete = question && isInterest(question);
    const form = sheet({
      title: question ? 'Edit question' : 'Add a question',
      body: field('Prompt', 'Question', question?.prompt || '', { area: true, help: 'Write it the way you would ask a friend.', extra: 'maxlength="1000"' }) +
        (question?.options || newAnswers).map(answer).join('') +
        hint('help', 'Members who are in the middle of the quiz start again with the new question.'),
      action: question ? 'Save changes' : 'Add',
      second: canDelete ? '<button type="button" class="hhBtn isDanger" data-delete>Delete question</button>' : '',
      async save(form) {
        // An answer that leads nowhere would never suggest a hobby.
        const empty = findAll('[data-hobbies]', form).filter((group) => {
          const none = !find('input:checked', group);
          put(find('.err', group), none ? 'Choose at least one hobby.' : '');
          return none;
        });
        if (empty.length) { find('input', empty[0]).focus(); return false; }
        const values = new FormData(form);
        values.set('Id', question?.id || 0);
        await send(url, values);
        await saved('Saved. The quiz and the AI use it from now on.');
      }
    });
    find('[data-delete]', form)?.addEventListener('click', () =>
      ask('Delete this question?', 'New quizzes won’t ask it any more.', 'Delete question', async () => {
        await send(url + '/archive', data({ id: question.id }));
        await saved('The question was deleted.');
      }));
  }

  draw();
  find('#add').disabled = false;
  find('#add').addEventListener('click', () => edit(null));
  find('#preview').disabled = false;
  find('#preview').addEventListener('click', () => {
    sheet({ title: 'How members see the quiz', body: '<div id="quizPreview" class="quizShell"></div>' });
    HobbyDiscoveryQuiz.mount(find('#quizPreview'), HobbyDiscoveryService.forCatalog(hobbies, bank.preview), null, true);
  });
  find('#list').addEventListener('click', async (event) => {
    const editing = event.target.closest('[data-edit]'), moving = event.target.closest('[data-move]');
    if (editing) edit(bank.questions.find((question) => question.id === Number(editing.dataset.edit)));
    if (!moving) return;
    const { move, by } = moving.dataset;
    moving.disabled = true;
    try {
      await send(url + '/move', data({ id: move, direction: by }));
      await saved('The new order is saved.');
    } catch (error) {
      say(error.message, 'wrong');
      moving.disabled = false;
    }
    find(`[data-move="${move}"][data-by="${by}"]`)?.focus();
  });
})();
