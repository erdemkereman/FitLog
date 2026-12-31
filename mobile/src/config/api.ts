import { createApiClient } from '../api/client';

export function getApiClient() {
  return createApiClient(process.env.EXPO_PUBLIC_API_URL, {
    allowInsecureHttp: __DEV__,
  });
}
