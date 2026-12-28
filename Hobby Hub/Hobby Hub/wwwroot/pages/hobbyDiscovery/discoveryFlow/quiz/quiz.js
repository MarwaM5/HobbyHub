/* Discovery quiz UI. The member quiz saves answers to its server session. */
(() => {
  'use strict';
  function mount(app, config = HobbyDiscoveryService.forCatalog(hobbies), session = null, preview = false) {
    const answers = {};
    const savedHobbies = session ? new Set(session.savedHobbyIds) : profilePreview.saved;
    for (const [questionId, values] of Object.entries(session?.attempt?.answers ?? {})) {
      const question = config.questions.find(item => item.id === questionId);
      if (question) answers[questionId] = question.type === 'multi' ? values : values[0];
    }

    // The analyst writes in the language of the page.
    const arabic = document.documentElement.lang === 'ar';
    let step = session?.attempt?.step ?? -1;
    async function saveProgress(nextStep) {
      if (!session) return;
      const selected = Object.fromEntries(Object.entries(answers).map(([id, value]) =>
        [id, Array.isArray(value) ? value : [value]]));
      await session.post('answers', { step: nextStep, answers: selected, bankVersion: session.bankVersion });
    }
    const escape = (value) =>
      String(value ?? '').replace(
        /[&<>"']/g,
        (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c],
      );
    const interests = config.questions.filter((q) => q.role === 'interest');
    const contexts = config.questions.filter((q) => q.role === 'context');
    const pages = [];
    for (let i = 0; i < interests.length; i += 2) pages.push(interests.slice(i, i + 2));
    contexts.forEach((q) => pages.push([q]));
    app.tabIndex = -1;
    function focus() {
      app.focus({ preventScroll: true });
      app.scrollIntoView({ block: 'start', behavior: 'auto' });
    }
    function actions() {
      const step = (title, text, button, route) => `<li><h3>${title}</h3><p>${text}</p>${route ? `<a class="hhBtn hhBtnOutline" href="${escape(buildUrl(route))}">${button}</a>` : ''}</li>`;
      return `<section class="quizNextBlock"><h2>What to do next</h2><ol class="nextSteps">
        ${step('Save what you like', 'Press “Save hobby” on a card above. You will find it on your dashboard.')}
        ${step('Book a class or event', 'Check the level, schedule and price before booking a class.', 'Browse classes', 'classesBrowse')}
        ${step('Meet people', 'Join a community, ask questions and share photos.', 'See communities', 'groups')}
        ${step('Come back any time', 'Your dashboard shows your hobbies, bookings and next steps.', 'Go to my dashboard', 'dashboard')}
      </ol></section>`;
    }
    function renderStart() {
      app.innerHTML = `<section class="quizPanel"><h1>Find a hobby worth trying.</h1><p>You do not need experience. Imagine you have suitable tools and guidance, then tell us what you would enjoy.</p><ol class="quizStages"><li><strong>Your interests</strong><span>${interests.length} short prompts, two at a time.</span></li><li><strong>Your preferences</strong><span>${contexts.length} questions about making a start.</span></li></ol><p>You can go back and change an answer. There is no time limit.</p><button class="quizNext" id="quizStart">Start discovery →</button></section>`;
      document.getElementById('quizStart').onclick = () => {
        step = 0;
        renderQuestion();
        focus();
      };
    }
    function choiceHint(question) {
      if (question.type !== 'multi') return 'Choose one answer.';
      return question.role === 'interest'
        ? 'Choose any activities you would try. Choose None or Not sure on its own.'
        : 'Choose any that apply. Choose an undecided answer on its own.';
    }
    function question(q) {
      const selected = Array.isArray(answers[q.id]) ? answers[q.id] : [answers[q.id]];
      return `<fieldset class="discoveryQuestion"><legend>${escape(q.prompt)}</legend>${q.help ? `<p>${escape(q.help)}</p>` : ''}<p class="discoveryHint">${choiceHint(q)}</p><div class="discoveryOptions ${q.type === 'rating' ? 'discoveryRatings' : ''}">${q.options.map((o) => `<label class="discoveryChoice"><input type="${q.type === 'multi' ? 'checkbox' : 'radio'}" name="${escape(q.id)}" value="${escape(o.id)}" ${selected.includes(o.id) ? 'checked' : ''}><span>${escape(o.label)}</span></label>`).join('')}</div></fieldset>`;
    }
    function renderQuestion() {
      const batch = pages[step];
      const stage = pages.filter((p) => p[0].role === batch[0].role);
      const progress = Math.round((step / pages.length) * 100);
      app.innerHTML = `<div class="quizTopline"><span>${batch[0].role === 'interest' ? 'Your interests' : 'Your preferences'} · ${stage.indexOf(batch) + 1} of ${stage.length}</span><span>${progress}% complete</span></div><div class="quizProgress" role="progressbar" aria-label="Discovery progress" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${progress}"><div class="quizProgressFill" style="width:${progress}%"></div><img src="/animation/assets/home/fly-compass.webp" alt="" style="--at:${progress}%"></div><section class="quizPanel"><h1>${batch[0].role === 'interest' ? 'What would you enjoy trying?' : 'Make it work for you.'}</h1><p>${batch[0].role === 'interest' ? 'You do not need any experience.' : 'Tell us about a possible first try.'}</p><form id="discoveryForm" novalidate>${batch.map(question).join('')}<p id="discoveryError" role="alert" hidden></p><div class="quizActions"><button type="button" class="quizBack" id="quizBack">← Back</button><button class="quizNext" type="submit">${step === pages.length - 1 ? 'See suggestions →' : 'Continue →'}</button></div></form></section>`;
      app.querySelectorAll('input').forEach((input) =>
        input.addEventListener('change', () => {
          const q = config.questions.find((q) => q.id === input.name);
          if (q.type !== 'multi') answers[q.id] = input.value;
          else {
            let values = Array.isArray(answers[q.id]) ? [...answers[q.id]] : [];
            values = input.checked
              ? (q.exclusiveOptionIds || []).includes(input.value)
                ? [input.value]
                : values.filter((v) => !(q.exclusiveOptionIds || []).includes(v)).concat(input.value)
              : values.filter((v) => v !== input.value);
            if (values.length) answers[q.id] = values;
            else delete answers[q.id];
            app.querySelectorAll('input').forEach((n) => {
              if (n.name === q.id) n.checked = values.includes(n.value);
            });
          }
          document.getElementById('discoveryError').hidden = true;
        }),
      );
      document.getElementById('quizBack').onclick = () => {
        step--;
        step < 0 ? renderStart() : renderQuestion();
        focus();
      };
      document.getElementById('discoveryForm').onsubmit = async (event) => {
        event.preventDefault();
        const missing = batch.find((q) => q.required && answers[q.id] === undefined);
        if (missing) {
          const error = document.getElementById('discoveryError');
          error.textContent = 'Please answer each prompt. You can choose “Not sure yet”.';
          error.hidden = false;
          app.querySelector(`[name="${missing.id}"]`).focus();
          return;
        }
        const controls = event.currentTarget.querySelectorAll("button, input");
        controls.forEach(control => control.disabled = true);
        const nextStep = step + 1;
        try {
          HHDiscoveryEngine.validateAnswers(config, answers);
          await saveProgress(nextStep);
        } catch {
          const error = document.getElementById('discoveryError');
          error.textContent = 'Your answers could not be saved. Please try again.';
          error.hidden = false;
          controls.forEach(control => control.disabled = false);
          return;
        }
        if (step === pages.length - 1) showResults();
        else {
          step++;
          renderQuestion();
        }
        focus();
      };
    }
    const list = (rows) =>
      rows.length ? `<ul>${rows.map((r) => `<li>${escape(r.text || r)}</li>`).join('')}</ul>` : '';
    async function showResults(submission) {
      if (preview) {
        app.innerHTML = '<section class="quizPanel"><h1>Preview complete</h1><p>Members receive hobby suggestions after submitting their answers.</p></section>';
        focus();
        return;
      }
      if (!session) {
        renderResults(HHDiscoveryEngine.rank(config, answers));
        return;
      }

      app.innerHTML = '<section class="quizPanel" role="status"><h1>Finding your hobby suggestions…</h1><p>We are reading all your answers together. This can take up to 20 seconds.</p></section>';
      focus();
      try {
        const result = await session.post('analyze', { language: arabic ? 'ar' : 'en', ...submission });
        if (result.followUp) {
          renderFollowUp(result.followUp);
          return;
        }
        renderResults({
          budget: answers.C03,
          results: result.recommendations.map(row => ({
            hobbyId: row.hobby_id, reason: row.why_this_suggestion,
            firstStep: row.possible_first_step, requirements: row.what_you_may_need,
            noSpendGuidance: row.before_a_no_spend_first_try,
            supportReasons: [], matches: [], conflicts: [], notes: [],
          })),
        });
      } catch (error) {
        app.innerHTML = `<section class="quizPanel"><h1>Suggestions aren’t available right now.</h1><p role="alert">${escape(error.message)}</p><div class="quizActions"><button class="quizBack" id="quizReview">Review my answers</button><button class="quizNext" id="quizRetry">Try again →</button></div></section>`;
        document.getElementById('quizReview').onclick = reviewAnswers;
        document.getElementById('quizRetry').onclick = () => showResults(submission);
        focus();
      }
    }
    function renderFollowUp(followUp) {
      const text = arabic ? followUp.arabic : followUp.english;
      const options = text.options.map((label, index) => ({ id: index, label }));
      options.push({ id: -1, label: 'Not sure yet' });
      // There are two of these questions at most, so only the second one is surely the last.
      const title = followUp.number === 1 ? 'A question about your answers' : 'One last question';
      app.innerHTML = `<section class="quizPanel"><h1>${title}</h1><form id="followUpForm">${question({
        id: 'followUp', type: 'multi', role: 'context', prompt: text.prompt, options,
      })}<div class="quizActions"><button type="button" class="quizBack" id="quizReview">Review my answers</button><button type="submit" class="quizNext">${followUp.number === 1 ? 'Continue →' : 'See suggestions →'}</button></div><p id="discoveryError" role="alert" hidden></p></form></section>`;
      document.getElementById('quizReview').onclick = reviewAnswers;
      const inputs = [...app.querySelectorAll('#followUpForm input')];
      const isNotSure = input => input.value === '-1';
      // "Not sure yet" stands alone: choosing it clears the others, and choosing another one clears it.
      inputs.forEach(input => input.addEventListener('change', () => {
        if (input.checked) inputs.forEach(other => { if (isNotSure(other) !== isNotSure(input)) other.checked = false; });
        document.getElementById('discoveryError').hidden = true;
      }));
      document.getElementById('followUpForm').onsubmit = event => {
        event.preventDefault();
        const selected = inputs.filter(input => input.checked);
        if (!selected.length) {
          const error = document.getElementById('discoveryError');
          error.textContent = 'Choose an answer to continue.';
          error.hidden = false;
          inputs[0].focus();
          return;
        }

        showResults({ followUpId: followUp.id, options: selected.map(input => Number(input.value)) });
      };
      focus();
    }
    function reviewAnswers() {
      step = 0;
      renderQuestion();
      focus();
    }
    function renderResults(output) {
      app.innerHTML = `<div class="quizResultsHead"><h1>Your hobby suggestions</h1><p>Up to three ideas based on your answers. Save any you want to explore.</p></div>${output.evidence === 'tentative-interest' && output.results.length ? '<p class="discoveryNotice">You chose “Might enjoy it” for these interests. These are ideas to explore, rather than strong preferences.</p>' : ''}${output.tied ? '<p class="discoveryNotice">Your answers support some hobbies equally. The first card is not necessarily a better fit than the next.</p>' : ''}${output.budgetNote ? `<p class="discoveryNotice">${escape(output.budgetNote)}</p>` : ''}<div class="quizResultGrid">${output.results
        .map((row) => {
          const h = (session?.hobbies ?? config.hobbies).find(hobby => hobby.id === row.hobbyId);
          if (!h) return "";
          const category = categories.find((c) => c.id === h.categoryId);
          return `<article class="quizMatchCard discoveryResult" data-hobby-id="${escape(h.id)}"><img class="quizMatchPicture featCardCover" src="${escape(ActivityMedia.resolveCatalogCover({ hobbyId: h.id }))}" alt=""><h2>${escape(h.displayName || h.name)}</h2><span class="quizCategory">${escape(h.categoryName || category?.name || 'Hobby')}</span><p>${escape(h.definition)}</p><h3>Why this suggestion?</h3><p>${escape(row.reason)}</p>${row.supportReasons.length ? `<p>You also showed interest in:</p>${list(row.supportReasons)}` : ''}${list(row.matches)}${row.conflicts.length ? `<aside class="discoveryNotice"><strong>Does this fit your start?</strong>${list(row.conflicts)}</aside>` : ''}${output.budget === 'zero' ? `<aside class="discoveryNotice"><strong>Before a no-spend first try</strong><p>${escape(row.noSpendGuidance || h.needs)}</p></aside>` : ''}${list(row.notes)}<details><summary>A possible first step</summary><p>${escape(row.firstStep || h.starter)}</p><p><strong>What you may need:</strong> ${escape(row.requirements || h.needs)}</p></details><div class="discoveryResultActions"><button type="button" class="quizSave ${savedHobbies.has(h.id) ? 'isSaved' : ''}" aria-pressed="${savedHobbies.has(h.id)}" data-save-hobby="${escape(h.id)}">${savedHobbies.has(h.id) ? '✓ Saved' : '♡ Save hobby'}</button>${session ? `<a class="quizBack" href="${escape(buildUrl('classesBrowse', '?hobby=' + encodeURIComponent(h.id)))}">See classes for ${escape(h.displayName || h.name)}</a>` : ''}</div></article>`;
        })
        .join(
          '',
        )}</div>${!output.results.length ? `<section class="quizPanel"><h2>${output.status === 'insufficient' ? 'We need a little more information.' : 'No clear interests yet.'}</h2><p>Review your answers or explore the hobby catalog. We will not suggest hobbies you rejected just to fill three cards.</p></section>` : ''}<p class="discoveryHint">Suggestions help you choose a first experience; they are not a personality test or a guarantee.</p><p id="quizToast" role="status" hidden></p><div class="quizActions"><button class="quizBack" id="quizReview">Review my answers</button><button class="quizBack" id="quizRestart">Start again</button></div>${actions()}`;
      ActivityMedia.bind(app);
      app.querySelectorAll('[data-save-hobby]').forEach(
        (button) =>
          (button.onclick = async () => {
            const id = button.dataset.saveHobby;
            const saved = !savedHobbies.has(id);
            const notice = document.getElementById('quizToast');
            button.disabled = true;
            try {
              if (session) await session.post('saved-hobby', { hobbyId: id, saved });
              if (saved) savedHobbies.add(id);
              else savedHobbies.delete(id);
              button.classList.toggle('isSaved', saved);
              button.setAttribute('aria-pressed', String(saved));
              button.textContent = saved ? '✓ Saved' : '♡ Save hobby';
              if (saved && session) notice.innerHTML = `<span>Hobby saved.</span> <a href="/Member/Hobby/${encodeURIComponent(id)}">See what to do next</a>`;
              else notice.textContent = saved ? 'Hobby saved. Open your profile to see it.' : 'Hobby removed from your saved hobbies.';
            } catch (error) {
              notice.textContent = error.message || 'Could not update your saved hobbies.';
            } finally {
              notice.hidden = false;
              button.disabled = false;
            }
          }),
      );
      document.getElementById('quizReview').onclick = reviewAnswers;
      document.getElementById('quizRestart').onclick = async (event) => {
        const button = event.currentTarget;
        button.disabled = true;
        try {
          if (session) await session.post('restart');
        } catch {
          const notice = document.getElementById('quizToast');
          notice.textContent = 'Could not restart Discovery. Please try again.';
          notice.hidden = false;
          button.disabled = false;
          return;
        }
        Object.keys(answers).forEach((key) => delete answers[key]);
        step = -1;
        renderStart();
        focus();
      };
    }
    try {
      HHDiscoveryEngine.check(config);
      if (step < 0 || !pages.length) renderStart();
      else if (step >= pages.length) showResults();
      else renderQuestion();
    } catch {
      app.innerHTML =
        '<section class="quizPanel"><h1>Discovery is temporarily unavailable.</h1><p>Please return to discovery and try again.</p></section>';
    }
  }
  window.HobbyDiscoveryQuiz = Object.freeze({ mount });
  const app = document.getElementById('quizApp');
  if (app) {
    if (!isLoggedIn()) {
      window.location.replace(buildUrl('login'));
      return;
    }
    mountSharedUi({
      userApp: true,
      active: 'discover',
      hideHeading: true,
    });
    const catalog = JSON.parse(document.getElementById("discoveryCatalog").textContent);
    if (!catalog.questions.length) {
      app.innerHTML = '<section class="quizPanel"><h1>Discovery is temporarily unavailable.</h1><p>Please try again later.</p></section>';
      return;
    }
    const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]').value;
    async function post(action, body) {
      const response = await fetch('/pages/hobbyDiscovery/discoveryFlow/quiz/' + action, {
        method: 'POST',
        headers: { RequestVerificationToken: token, 'Content-Type': 'application/json' },
        body: body ? JSON.stringify(body) : undefined,
      });
      if (!response.ok || response.redirected) {
        const failure = await response.json().catch(() => null);
        throw Error(failure?.message || 'Your answers are still here. Please try again.');
      }
      if (response.status !== 204) return response.json();
    }
    mount(app, HobbyDiscoveryService.forCatalog(catalog.hobbies, catalog.questions),
      { attempt: catalog.attempt, hobbies: catalog.hobbies, savedHobbyIds: catalog.savedHobbyIds, bankVersion: catalog.bankVersion, post });
  }
})();
