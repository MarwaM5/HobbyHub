async function sendCommunityRequest(url, body) {
  const token = document.querySelector('#accountLogoutForm input[name="__RequestVerificationToken"]');
  const response = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', RequestVerificationToken: token.value },
    body: JSON.stringify(body),
  });
  if (!response.ok || response.redirected) {
    const problem = await response.json().catch(() => null);
    throw Error(problem?.message || 'Could not save the change. Please try again.');
  }
  return response.status === 204 ? null : response.json();
}
