/* In-memory discovery repository. No local/session storage, cookies or network calls. */
(() => {
  'use strict';
  const copy = (value) => JSON.parse(JSON.stringify(value));
  let state = copy(window.HobbyDiscoveryData);
  HHDiscoveryEngine.check(state);
  function snapshot() {
    return copy(state);
  }
  function replace(candidate) {
    const next = copy(candidate);
    HHDiscoveryEngine.check(next);
    for (const hobby of next.hobbies) {
      if (['definition', 'starter', 'needs'].some((key) => !String(hobby[key] || '').trim()))
        throw Error('Every hobby needs a description, a first step and its required tools or access.');
    }
    state = next;
    document.dispatchEvent(new Event('hh:discovery-updated'));
    return snapshot();
  }
  function forCatalog(rows, questionBank) {
    const config = snapshot();
    const catalog = new Map(rows.filter(row => row.status !== "archived").map(row => [row.id, row]));
    config.hobbies = config.hobbies
      .filter(hobby => catalog.has(hobby.id))
      .map((h) => {
        const row = catalog.get(h.id);
        return {
          ...h, displayName: row.name || h.displayName, emoji: row.emoji || h.emoji,
          categoryId: row.categoryId, definition: row.definition || h.definition,
          starter: row.starter || h.starter, needs: row.needs || h.needs,
        };
      });
    if (questionBank) {
      const draftQuestions = new Map(config.questions.map(question => [question.id, question]));
      config.questions = questionBank.map(question => {
        const draft = draftQuestions.get(question.id);
        return {
          ...question,
          type: question.type.toLowerCase(),
          role: question.role.toLowerCase(),
          help: draft?.help,
          exclusiveOptionIds: question.options.filter(option => option.isExclusive).map(option => option.id),
          options: question.options.map(option => ({
            ...draft?.options.find(draftOption => draftOption.id === option.id),
            ...option,
          })),
        };
      });
    }
    const questionIds = new Set(config.questions.map(question => question.id));
    config.hobbies = config.hobbies.filter(hobby => questionIds.has(hobby.recommendation.anchor));
    for (const hobby of config.hobbies) {
      hobby.recommendation.support = hobby.recommendation.support.filter(id => questionIds.has(id));
    }
    const ids = new Set(config.hobbies.map((h) => h.id));
    config.groups = config.groups
      .map((g) => ({ ...g, hobbyIds: g.hobbyIds.filter((id) => ids.has(id)) }))
      .filter((g) => g.hobbyIds.length);
    // Unlinked editorial drafts must not become questions with no effect on results.
    const usedQuestions = new Set(config.hobbies.flatMap(h => [h.recommendation.anchor, ...h.recommendation.support]));
    if (!questionBank) config.questions = config.questions.filter(q => q.role !== 'interest' || usedQuestions.has(q.id));
    return config;
  }
  window.HobbyDiscoveryService = Object.freeze({ snapshot, replace, forCatalog });
})();
