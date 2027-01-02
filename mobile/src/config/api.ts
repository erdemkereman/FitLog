import { createApiClient, type ApiClient } from '../api/client';

let client: ApiClient | undefined;
export function getApiClient() {
  // The public API origin is fixed for this bundle; share readiness across screens.
  return client ??= createApiClient(process.env.EXPO_PUBLIC_API_URL, {
    allowInsecureHttp: __DEV__,
    readiness: { maxWaitMs: 90000, retryDelayMs: 2500, cacheMs: 60000 },
  });
}
