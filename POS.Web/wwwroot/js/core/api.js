let csrfToken = null;

export async function getCsrfToken(force = false) {
  if (!force && csrfToken) return csrfToken;
  const res = await fetch('/api/antiforgery/token', { credentials: 'same-origin' });
  if (!res.ok) return null;
  const data = await res.json().catch(() => null);
  csrfToken = data?.token || null;
  return csrfToken;
}

export async function apiFetch(url, options = {}) {
  const method = String(options.method || 'GET').toUpperCase();
  const mutating = !['GET', 'HEAD', 'OPTIONS'].includes(method);
  const doFetch = async (refresh) => {
    const headers = { ...(options.headers || {}) };
    let body = options.body;
    if (body !== undefined && typeof body !== 'string' && !(body instanceof FormData)) {
      headers['Content-Type'] = 'application/json';
      body = JSON.stringify(body);
    }
    if (mutating) {
      const token = await getCsrfToken(refresh);
      if (token) headers.RequestVerificationToken = token;
    }
    return fetch(url, { ...options, headers, body, credentials: 'same-origin' });
  };
  let res = await doFetch(false);
  if (res.status === 400) {
    const clone = res.clone();
    const data = await clone.json().catch(() => null);
    if (data?.code === 'antiforgery') {
      csrfToken = null;
      res = await doFetch(true);
    }
  }
  if (res.status === 204) return null;
  const data = await res.json().catch(() => null);
  if (!res.ok) throw new Error(data?.error || `Lỗi ${res.status}`);
  return data;
}
