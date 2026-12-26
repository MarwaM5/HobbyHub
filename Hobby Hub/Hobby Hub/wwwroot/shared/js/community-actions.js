// Sends one change of a community page. body is a FormData for a message with a photo, or a simple object for the rest.
async function sendCommunityRequest(url, body) {
  const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]');
  const isForm = body instanceof FormData;
  const headers = { RequestVerificationToken: token.value };
  if (!isForm) headers['Content-Type'] = 'application/json';
  const response = await fetch(url, { method: 'POST', headers, body: isForm ? body : JSON.stringify(body) });
  if (!response.ok || response.redirected) {
    const problem = await response.json().catch(() => null);
    throw Error(problem?.message || 'Could not save the change. Please try again.');
  }
  return response.status === 204 ? null : response.json();
}
