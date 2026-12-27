/* new-password.js | "Reset password" and "Choose your password". It helps while writing; the server checks everything again. */
document.addEventListener("DOMContentLoaded", () => {
  mountSharedUi();
  applyRoutes(document);

  const form = document.getElementById("newPasswordForm");
  if (!form) return;                                      // the page of a link that no longer works
  const temporary = document.getElementById("temporaryPassword");   // only on the first login
  const password = document.getElementById("signupPassword");
  const confirm = document.getElementById("signupConfirmPassword");

  function setError(input, message) {
    document.getElementById(input.getAttribute("aria-describedby").split(" ").pop()).textContent = message;
    input.setAttribute("aria-invalid", String(Boolean(message)));
    input.closest(".signupInputWrap").classList.toggle("hasError", Boolean(message));
  }

  // The same four rules as on Sign up
  const rules = {
    length: (value) => value.length >= 8,
    number: (value) => /[0-9]/.test(value),
    case: (value) => /[a-z]/.test(value) && /[A-Z]/.test(value),
    special: (value) => /[^A-Za-z0-9\s]/.test(value)
  };
  const metRules = () => Object.values(rules).filter((rule) => rule(password.value)).length;

  function showRules() {
    form.querySelectorAll("[data-rule]").forEach((item) => {
      const met = rules[item.dataset.rule](password.value);
      item.classList.toggle("isMet", met);
      item.querySelector(".ruleMark").textContent = met ? "✓" : "○";
    });
    document.getElementById("passwordRuleCount").textContent = metRules() === 4 ? "All set" : `${metRules()} of 4`;
  }

  function checkAll() {
    if (temporary) setError(temporary, temporary.value ? "" : "Enter the temporary password from your email.");
    setError(password, !password.value ? "Please create a password."
      : metRules() < 4 ? "This password still misses a rule below."
      : temporary && temporary.value === password.value ? "Choose a different password from your temporary password." : "");
    setError(confirm, !confirm.value ? "Please confirm your password."
      : confirm.value !== password.value ? "These passwords don't match yet." : "");
  }

  password.addEventListener("input", showRules);
  confirm.addEventListener("blur", () => { if (confirm.value && confirm.value !== password.value) setError(confirm, "These passwords don't match yet."); });
  form.addEventListener("input", (event) => { if (event.target.closest(".signupInputWrap")) setError(event.target, ""); });

  form.querySelectorAll("[data-toggle-password]").forEach((button) => {
    button.addEventListener("click", () => {
      const input = document.getElementById(button.dataset.togglePassword);
      const show = input.type === "password";
      input.type = show ? "text" : "password";
      button.setAttribute("aria-pressed", String(show));
    });
  });

  form.addEventListener("submit", (event) => {
    checkAll();
    const wrong = form.querySelector('[aria-invalid="true"]');
    if (!wrong) return;
    event.preventDefault();
    wrong.focus();
  });
});
