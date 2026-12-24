/* Login form feedback. The server checks the credentials. */
document.addEventListener("DOMContentLoaded", () => {
  mountSharedUi();

  const form = document.getElementById("loginForm");
  const email = document.getElementById("loginEmail");
  const password = document.getElementById("loginPassword");
  const emailError = document.getElementById("emailError");
  const passwordError = document.getElementById("passwordError");
  const notice = document.getElementById("loginNotice");
  const togglePassword = document.getElementById("btnTogglePassword");
  const forgotDialog = document.getElementById("forgotDialog");
  const forgotEmail = document.getElementById("forgotEmail");
  const forgotForm = document.getElementById("forgotForm");
  const forgotError = document.getElementById("forgotError");

  const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

  function setFieldError(input, errorElement, message) {
    errorElement.textContent = message;
    const wrap = input.closest(".loginInputWrap");
    if (wrap) wrap.classList.toggle("hasError", Boolean(message));
    input.setAttribute("aria-invalid", message ? "true" : "false");
  }

  function hideNotice(element) {
    element.hidden = true;
    element.textContent = "";
    element.classList.remove("isError");
  }

  [email, password].forEach((input) => {
    input.addEventListener("input", () => {
      hideNotice(notice);
      if (input === email && email.getAttribute("aria-invalid") === "true") checkEmail();
      if (input === password) setFieldError(password, passwordError, "");
    });
  });
  // The visitor finishes writing first. A mistake is shown when they leave the field.
  function checkEmail() {
    setFieldError(email, emailError, email.value && !emailPattern.test(email.value.trim()) ? "Enter a valid email address." : "");
  }
  email.addEventListener("blur", checkEmail);

  togglePassword.addEventListener("click", () => {
    const isHidden = password.type === "password";
    password.type = isHidden ? "text" : "password";
    togglePassword.setAttribute("aria-label", isHidden ? "Hide password" : "Show password");
    togglePassword.setAttribute("aria-pressed", String(isHidden));
    togglePassword.innerHTML = isHidden
      ? '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 3 21 21"/><path d="M10.6 6.1A10.9 10.9 0 0 1 12 6c6.1 0 9.5 6 9.5 6a16 16 0 0 1-3.1 3.7"/><path d="M6.2 6.3C3.8 8 2.5 12 2.5 12s3.4 6 9.5 6c1.3 0 2.4-.3 3.4-.7"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/></svg>'
      : '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M2.5 12s3.4-6 9.5-6 9.5 6 9.5 6-3.4 6-9.5 6-9.5-6-9.5-6Z"/><circle cx="12" cy="12" r="2.5"/></svg>';
  });

  form.addEventListener("submit", (event) => {
    hideNotice(notice);

    const emailValue = email.value.trim();
    const passwordValue = password.value;
    const emailMessage = !emailValue ? "Please enter your email address." : (!emailPattern.test(emailValue) ? "Enter a valid email address." : "");
    const passwordMessage = !passwordValue ? "Please enter your password." : "";

    setFieldError(email, emailError, emailMessage);
    setFieldError(password, passwordError, passwordMessage);

    if (emailMessage) {
      event.preventDefault();
      email.focus();
      return;
    }
    if (passwordMessage) {
      event.preventDefault();
      password.focus();
      return;
    }

  });

  const forgotDone = document.getElementById("btnForgotDone");
  const forgotStatus = document.getElementById("forgotStatus");

  function openForgotDialog() {
    if (forgotDone) {
      forgotDone.hidden = true;
      forgotStatus.hidden = true;
      forgotForm.hidden = false;
      document.getElementById("forgotInstructions").hidden = false;
      document.getElementById("forgotTitle").textContent = "Forgot your password?";
    }
    forgotDialog.hidden = false;
    document.body.classList.add("loginDialogOpen");
    forgotEmail.value = email.value.trim();
    forgotError.textContent = "";
    window.setTimeout(() => forgotEmail.focus(), 0);
  }

  function closeForgotDialog() {
    forgotDialog.hidden = true;
    document.body.classList.remove("loginDialogOpen");
    document.getElementById("btnForgotPassword").focus();
  }

  document.getElementById("btnForgotPassword").addEventListener("click", openForgotDialog);
  document.getElementById("btnCloseForgot").addEventListener("click", closeForgotDialog);
  forgotDone?.addEventListener("click", closeForgotDialog);
  forgotDialog.addEventListener("click", (event) => {
    if (event.target === forgotDialog) closeForgotDialog();
  });
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape" && !forgotDialog.hidden) closeForgotDialog();
  });

  forgotForm.addEventListener("submit", (event) => {
    const value = forgotEmail.value.trim();
    if (!value) {
      event.preventDefault();
      forgotError.textContent = "Please enter your email address.";
      forgotEmail.setAttribute("aria-invalid", "true");
      forgotEmail.focus();
      return;
    }
    if (!emailPattern.test(value)) {
      event.preventDefault();
      forgotError.textContent = "Enter a valid email address.";
      forgotEmail.setAttribute("aria-invalid", "true");
      forgotEmail.focus();
      return;
    }
    forgotError.textContent = "";
    forgotEmail.setAttribute("aria-invalid", "false");
  });

  if (!forgotDialog.hidden) {
    document.body.classList.add("loginDialogOpen");
    (forgotDone || forgotEmail).focus();
  }

  const resetDialog = document.getElementById("resetDialog");
  if (resetDialog) {
    document.body.classList.add("loginDialogOpen");
    resetDialog.querySelector("[autofocus], .loginDialogClose")?.focus();
    document.addEventListener("keydown", (event) => {
      if (event.key === "Escape") window.location.assign("/pages/login/login.html");
    });
  }

  applyRoutes(document);
});
