/* The dashboard is filled by the server. This file adds the shared navigation and the greeting for this time of day. */
function dashboardGreetingWord() {
  const hour = new Date().getHours();
  if (hour < 12) return "Good morning,";
  if (hour < 17) return "Good afternoon,";
  return "Good evening,";
}

function initDashboard() {
  if (!isLoggedIn()) {
    window.location.href = buildUrl("login");
    return;
  }
  mountSharedUi({ userApp: true, active: "dashboard", hideHeading: true });
  document.getElementById("dashboardGreetingWord").textContent = dashboardGreetingWord();
}

initDashboard();
