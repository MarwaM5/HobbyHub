(() => {
  mountSharedUi({ userApp: true, active: "profile", title: "My Profile", subtitle: "Your space, your story." });

  const form = document.getElementById("profileEditForm");
  const editButton = document.getElementById("btnEditProfile");
  const nameInput = document.getElementById("editProfileName");
  const phoneInput = document.getElementById("editProfilePhone");
  const phoneError = document.getElementById("profilePhoneError");
  editButton.hidden = !form.hidden;

  form.addEventListener("submit", (event) => {
    const phone = phoneInput.value.trim();
    if (phone === "" || isJordanianMobile(phone)) return;

    event.preventDefault();
    phoneError.textContent = jordanianMobileError;
    phoneInput.setAttribute("aria-invalid", "true");
    phoneInput.focus();
  });

  function clearPhoneError() {
    phoneError.textContent = "";
    phoneInput.setAttribute("aria-invalid", "false");
  }

  bindJordanianMobile(phoneInput, clearPhoneError);

  if (phoneInput.getAttribute("aria-invalid") === "true") phoneInput.focus();

  editButton.addEventListener("click", () => {
    form.hidden = false;
    editButton.hidden = true;
    nameInput.focus();
  });

  document.getElementById("btnCancelEdit").addEventListener("click", () => {
    form.reset();
    clearPhoneError();
    form.hidden = true;
    editButton.hidden = false;
    editButton.focus();
  });

  initReveal();
})();
