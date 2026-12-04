/* Dashboard navigation cards use the member counts rendered by the server. */
function dashboardGreetingWord() {
  const hour = new Date().getHours();
  if (hour < 12) return "Good morning";
  if (hour < 17) return "Good afternoon";
  return "Good evening";
}

async function renderDashboardNextSteps() {
  const items = await getDashboardNextSteps();
  const container = document.getElementById("dashboardNextSteps");
  const descriptions = {
    classesBrowse: container.dataset.enrollmentCount === "0"
      ? "Explore classes, events, and training."
      : `Confirmed enrollments: ${container.dataset.enrollmentCount}.`,
    journeyApp: container.dataset.goalCount === "0"
      ? "Set a goal to start your journey."
      : `Saved goals: ${container.dataset.goalCount}.`
  };
  container.innerHTML = items.map((item) => `
    <article class="hhNextStepCard hhTint-${item.tint}" id="${item.id}" data-dashboard-card-id="${item.id}">
      <div class="hhNextStepCardTop"><span class="hhNextStepCardIcon" aria-hidden="true">${item.icon}</span><span class="hhCardArrow" aria-hidden="true">↗</span></div>
      <h3>${escapeHtml(item.title)}</h3><p>${escapeHtml(descriptions[item.route] || item.description)}</p>
      <a class="hhTextAction" id="${item.id}Action" href="${buildUrl(item.route === "discover" ? "discoveryFlow" : item.route, "?u=1")}">${escapeHtml(item.action)} <span aria-hidden="true">→</span></a>
    </article>`).join("");
}

async function initDashboard() {
  if (!isLoggedIn()) {
    window.location.href = buildUrl("login");
    return;
  }
  mountSharedUi({ userApp: true, active: "dashboard", title: "Dashboard", subtitle: "Your HobbyHub overview" });
  const name = document.body.dataset.memberName || "Member";
  document.getElementById("dashboardGreeting").innerHTML = `${dashboardGreetingWord()}, <span id="dashboardUserName">${escapeHtml(name)}</span> <span aria-hidden="true">👋</span>`;
  await renderDashboardNextSteps();
}

initDashboard();
