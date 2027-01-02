export class ApiError extends Error {
  readonly kind: 'config' | 'network' | 'timeout' | 'http' | 'response';
  readonly status?: number;

  constructor(kind: ApiError['kind'], message: string, status?: number) {
    super(message);
    this.name = 'ApiError';
    this.kind = kind;
    this.status = status;
  }
}

type ClientOptions = {
  allowInsecureHttp?: boolean;
  timeoutMs?: number;
  fetcher?: typeof fetch;
  // Opt in for deployments that may sleep between requests.
  readiness?: { maxWaitMs?: number; retryDelayMs?: number; cacheMs?: number };
};

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  token?: string;
};

export type ApiClient = ReturnType<typeof createApiClient>;

export function normalizeBaseUrl(raw: string | undefined, allowHttp = false): string {
  if (!raw?.trim()) throw new ApiError('config', 'API adresi yapılandırılmadı.');
  let url: URL;
  try {
    url = new URL(raw.trim());
  } catch {
    throw new ApiError('config', 'API adresi geçersiz.');
  }
  if (
    (url.protocol !== 'https:' && !(allowHttp && url.protocol === 'http:')) ||
    !url.hostname || url.username || url.password || url.search || url.hash ||
    url.pathname !== '/'
  ) {
    throw new ApiError('config', 'Geçerli bir HTTPS API adresi kullan.');
  }
  if (url.hostname === 'api.example.com') {
    throw new ApiError('config', 'Örnek API adresini gerçek adresle değiştir.');
  }
  return url.origin;
}

export function createApiClient(rawBaseUrl: string | undefined, options: ClientOptions = {}) {
  const baseUrl = normalizeBaseUrl(rawBaseUrl, options.allowInsecureHttp);
  const fetcher = options.fetcher ?? fetch;
  const timeoutMs = options.timeoutMs ?? 8000;
  let readyAt: number | undefined;
  let warming: Promise<void> | undefined;

  function transient(error: unknown): boolean {
    return error instanceof ApiError && (
      error.kind === 'network' || error.kind === 'timeout' ||
      error.status === 502 || error.status === 503 || error.status === 504
    );
  }

  async function send(path: string, requestOptions: RequestOptions = {}, healthProbe = false, limitMs = timeoutMs): Promise<string> {
    if (!path.startsWith('/') || path.startsWith('//') || path.includes('\\')) {
      throw new ApiError('config', 'API yolu göreli ve güvenli olmalı.');
    }
    const target = new URL(path, baseUrl);
    if (target.origin !== baseUrl) throw new ApiError('config', 'API adresi dışına çıkılamaz.');
    if ((requestOptions.token || requestOptions.body !== undefined || (requestOptions.method && requestOptions.method !== 'GET')) && !baseUrl.startsWith('https:')) {
      throw new ApiError('config', 'Kimlik bilgileri yalnızca HTTPS üzerinden gönderilebilir.');
    }
    // Probe before the business request; never replay a write after a timeout.
    if (options.readiness && !healthProbe) await waitUntilReady();
    const controller = new AbortController();
    let timedOut = false;
    const timer = setTimeout(() => { timedOut = true; controller.abort(); }, limitMs);
    const headers: Record<string, string> = { Accept: 'application/json, text/plain' };
    if (requestOptions.token) headers.Authorization = 'Bearer ' + requestOptions.token;
    if (requestOptions.body !== undefined) headers['Content-Type'] = 'application/json';
    try {
      const response = await fetcher(target.toString(), {
        method: requestOptions.method ?? 'GET',
        headers,
        body: requestOptions.body === undefined ? undefined : JSON.stringify(requestOptions.body),
        signal: controller.signal,
        redirect: 'error',
      });
      if (!response.ok) {
        throw new ApiError('http', 'Sunucu isteği tamamlayamadı (HTTP ' + response.status + ').', response.status);
      }
      return await response.text();
    } catch (error) {
      const failure = timedOut ? new ApiError('timeout', 'Sunucu yanıt vermedi.') :
        error instanceof ApiError ? error : new ApiError('network', 'Sunucuya bağlanılamadı.');
      if (!healthProbe && transient(failure)) readyAt = undefined;
      throw failure;
    } finally {
      clearTimeout(timer);
    }
  }

  function request(path: string, requestOptions?: RequestOptions): Promise<string> {
    return send(path, requestOptions);
  }

  async function getJson<T>(path: string, requestOptions?: RequestOptions): Promise<T> {
    const body = await request(path, requestOptions);
    try {
      return JSON.parse(body) as T;
    } catch {
      throw new ApiError('response', 'Sunucu geçersiz bir yanıt döndürdü.');
    }
  }

  async function probeHealth(kind: 'live' | 'ready', limitMs = timeoutMs): Promise<void> {
    const body = await send('/health/' + kind, {}, true, limitMs);
    if (body.trim() !== 'Healthy') {
      throw new ApiError('response', 'Sağlık kontrolü beklenen yanıtı döndürmedi.');
    }
  }

  function checkHealth(kind: 'live' | 'ready'): Promise<void> {
    return probeHealth(kind);
  }

  async function warmUp(): Promise<void> {
    const deadline = Date.now() + (options.readiness?.maxWaitMs ?? 90000);
    const retryDelayMs = options.readiness?.retryDelayMs ?? 2500;
    while (Date.now() < deadline) {
      try {
        await probeHealth('ready', Math.min(timeoutMs, Math.max(1, deadline - Date.now())));
        readyAt = Date.now();
        return;
      } catch (error) {
        if (!transient(error)) throw error;
        const remaining = deadline - Date.now();
        if (remaining <= 0) break;
        await new Promise<void>(resolve => setTimeout(resolve, Math.min(retryDelayMs, remaining)));
      }
    }
    throw new ApiError('timeout', 'Sunucu hazırlanamadı. Bağlantını kontrol edip tekrar dene.');
  }

  async function waitUntilReady(): Promise<void> {
    if (readyAt !== undefined && Date.now() - readyAt < (options.readiness?.cacheMs ?? 60000)) return;
    if (!warming) warming = warmUp().finally(() => { warming = undefined; });
    await warming;
  }

  return { baseUrl, request, getJson, checkHealth, waitUntilReady };
}
