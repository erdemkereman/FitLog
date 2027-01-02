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

  async function request(path: string, requestOptions: RequestOptions = {}): Promise<string> {
    if (!path.startsWith('/') || path.startsWith('//') || path.includes('\\')) {
      throw new ApiError('config', 'API yolu göreli ve güvenli olmalı.');
    }
    const target = new URL(path, baseUrl);
    if (target.origin !== baseUrl) throw new ApiError('config', 'API adresi dışına çıkılamaz.');
    if ((requestOptions.token || requestOptions.body !== undefined || (requestOptions.method && requestOptions.method !== 'GET')) && !baseUrl.startsWith('https:')) {
      throw new ApiError('config', 'Kimlik bilgileri yalnızca HTTPS üzerinden gönderilebilir.');
    }
    const controller = new AbortController();
    let timedOut = false;
    const timer = setTimeout(() => { timedOut = true; controller.abort(); }, options.timeoutMs ?? 8000);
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
      if (timedOut) throw new ApiError('timeout', 'Sunucu yanıt vermedi.');
      if (error instanceof ApiError) throw error;
      throw new ApiError('network', 'Sunucuya bağlanılamadı.');
    } finally {
      clearTimeout(timer);
    }
  }

  async function getJson<T>(path: string, requestOptions?: RequestOptions): Promise<T> {
    const body = await request(path, requestOptions);
    try {
      return JSON.parse(body) as T;
    } catch {
      throw new ApiError('response', 'Sunucu geçersiz bir yanıt döndürdü.');
    }
  }

  async function checkHealth(kind: 'live' | 'ready'): Promise<void> {
    const body = await request('/health/' + kind);
    if (body.trim() !== 'Healthy') {
      throw new ApiError('response', 'Sağlık kontrolü beklenen yanıtı döndürmedi.');
    }
  }

  return { baseUrl, request, getJson, checkHealth };
}
