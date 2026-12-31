import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ApiError, createApiClient, normalizeBaseUrl } from '../src/api/client.ts';

test('requires a real configured HTTPS origin by default', () => {
  for (const input of [undefined, '', 'not-url', 'http://fitlog.example.net', 'https://api.example.com', 'https://user:pw@example.net', 'https://example.net/api', 'https://example.net?token=1']) {
    assert.throws(() => normalizeBaseUrl(input), ApiError);
  }
  assert.equal(normalizeBaseUrl('https://fitlog.example.net/'), 'https://fitlog.example.net');
});

test('health uses the exact configured endpoint and checks body', async () => {
  const calls = [];
  const client = createApiClient('https://fitlog.example.net', { fetcher: async (url, opts) => {
    calls.push([url, opts.method]);
    return new Response('Healthy');
  } });
  await client.checkHealth('live');
  await client.checkHealth('ready');
  assert.deepEqual(calls, [['https://fitlog.example.net/health/live', 'GET'], ['https://fitlog.example.net/health/ready', 'GET']]);
});

test('503 readiness and incorrect 200 body are errors', async () => {
  const failed = createApiClient('https://fitlog.example.net', { fetcher: async () => new Response('Unhealthy', { status: 503 }) });
  await assert.rejects(failed.checkHealth('ready'), { kind: 'http', status: 503 });
  const fake = createApiClient('https://fitlog.example.net', { fetcher: async () => new Response('<html>') });
  await assert.rejects(fake.checkHealth('ready'), { kind: 'response' });
});

test('supports typed JSON request with bearer header over HTTPS', async () => {
  const client = createApiClient('https://fitlog.example.net', { fetcher: async (_, opts) => {
    assert.equal(opts.headers.Authorization, 'Bearer sample-token');
    assert.equal(opts.headers['Content-Type'], 'application/json');
    assert.equal(opts.method, 'POST');
    assert.equal(opts.body, '{"name":"Test"}');
    return Response.json({ success: true });
  } });
  assert.deepEqual(await client.getJson('/api/test', { method: 'POST', token: 'sample-token', body: { name: 'Test' } }), { success: true });
});

test('blocks absolute URLs, cross-origin paths and HTTP bearer credentials', async () => {
  const client = createApiClient('http://192.168.1.10:5108', { allowInsecureHttp: true, fetcher: async () => { throw new Error('should never fetch'); } });
  for (const path of ['https://other.example.net', '//other.example.net', '/\\other.example.net']) {
    await assert.rejects(client.getJson(path), { kind: 'config' });
  }
  await assert.rejects(client.getJson('/api/auth/me', { token: 'sample-token' }), { kind: 'config' });
});

test('network and timeouts are reported without exposing raw errors', async () => {
  const client = createApiClient('https://fitlog.example.net', { fetcher: async () => { throw new Error('secret'); } });
  await assert.rejects(client.checkHealth('live'), { kind: 'network' });
  const hanging = createApiClient('https://fitlog.example.net', { timeoutMs: 5, fetcher: async (_, options) => {
    return new Promise((_, reject) => options.signal.addEventListener('abort', () => reject(new Error('aborted'))));
  } });
  await assert.rejects(hanging.checkHealth('live'), { kind: 'timeout' });
});
