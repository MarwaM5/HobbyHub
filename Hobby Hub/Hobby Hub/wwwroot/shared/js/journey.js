async function postJourney(path, payload) {
  const token = document.querySelector('#accountLogoutForm input[name=__RequestVerificationToken]').value;
  const response = await fetch(path, {
    method: "POST",
    redirect: "manual",
    headers: { "Content-Type": "application/json", RequestVerificationToken: token },
    body: JSON.stringify(payload)
  });
  if (response.type === "opaqueredirect" || response.status === 401)
    throw Error("Your sign-in has expired. Sign in again in another tab and retry.");
  if (response.status === 429) throw Error("Please wait a minute before requesting another idea.");
  if (!response.ok) {
    const error = await response.json().catch(() => null);
    throw Error(error?.message || "Could not save this change. Please try again.");
  }
  return response.status === 204 ? null : response.json();
}
