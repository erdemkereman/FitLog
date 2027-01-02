import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createApiClient } from '../src/api/client.ts';
import { authApi, fitlogApi, errorMessage } from '../src/api/fitlog.ts';
import { planInput, setInput, workoutInput } from '../src/api/validation.ts';

const origin = 'https://fitlog.example.net';
function mock(handler) {
  const calls = [];
  const client = createApiClient(origin, { fetcher: async (url, options) => {
    const call = { path: new URL(url).pathname, method: options.method, auth: options.headers.Authorization, body: options.body ? JSON.parse(options.body) : undefined };
    calls.push(call);
    return handler(call);
  } });
  return { client, calls };
}
test('login and identity call API without leaking token to register/login', async () => {
  const { client, calls } = mock(call => call.path.endsWith('/login') ? Response.json({ accessToken: 'sample' }) : call.path.endsWith('/me') ? Response.json({ userId: 5, username: 'test' }) : new Response(null, { status: 201 }));
  const auth = authApi(client);
  await auth.register({ username: 'test', email: 'test@example.net', password: 'examplepassword' });
  const token = await auth.login('test', 'examplepassword');
  assert.equal(await auth.me(token).then(u => u.userId), 5);
  assert.equal(calls[0].auth, undefined);
  assert.equal(calls[1].auth, undefined);
  assert.equal(calls[2].auth, 'Bearer sample');
});
test('workout CRUD accepts 204 and uses entity ID', async () => {
  const { client, calls } = mock(call => call.method === 'GET' ? Response.json([{ id: 12 }]) : new Response(null, { status: 204 }));
  const api = fitlogApi(client, 'sample', () => assert.fail());
  assert.equal((await api.workouts())[0].id, 12);
  const body = workoutInput('Push', 'Chest', '2026-12-31');
  await api.createWorkout(body);
  await api.updateWorkout(12, body);
  await api.deleteWorkout(12);
  assert.deepEqual(calls.map(c => [c.method,c.path]), [['GET','/api/Workout'],['POST','/api/Workout'],['PUT','/api/Workout/12'],['DELETE','/api/Workout/12']]);
  assert.ok(calls.every(c => c.auth === 'Bearer sample'));
});
test('active session flow uses session exercise ID, not catalog ID', async () => {
  const { client, calls } = mock(call => call.path === '/api/WorkoutSession' ? Response.json({ id: 20 }, { status: 201 }) : call.method === 'GET' ? Response.json([]) : new Response(null, { status: 204 }));
  const api = fitlogApi(client, 'sample', () => assert.fail());
  assert.equal((await api.start(12)).id, 20);
  await api.active();
  await api.addSessionExercise(20, 5);
  await api.addSessionSet(37, setInput('1','10,5','8'));
  await api.complete(20);
  await api.history();
  assert.deepEqual(calls.map(c=>c.path), ['/api/WorkoutSession','/api/WorkoutSession/active','/api/WorkoutSession/20/exercises','/api/SessionExercise/37/sets','/api/WorkoutSession/20/complete','/api/WorkoutSession/history']);
  assert.deepEqual(calls[3].body, { setNumber: 1, weight: 10.5, repetitionCount: 8 });
  assert.equal(calls[4].method, 'PATCH');
});
test('401 expires authenticated session; absence of previous data is not an error', async () => {
  let expired = 0;
  const { client } = mock(call => new Response(null, { status: call.path.endsWith('previous-performance') ? 404 : 401 }));
  const api = fitlogApi(client, 'sample', () => expired++);
  assert.equal(await api.previous(5), null);
  assert.equal(expired, 0);
  await assert.rejects(api.active(), { status: 401 });
  assert.equal(expired, 1);
});
test('rejects missing workout IDs and unsafe route numbers', async () => {
  const { client } = mock(() => Response.json([{ name: 'Old API' }]));
  const api = fitlogApi(client, 'sample', () => {});
  await assert.rejects(api.workouts(), { kind: 'response' });
  assert.throws(() => api.workout(-5), { kind: 'config' });
  assert.throws(() => api.session(1.5), { kind: 'config' });
});
test('validates backend set and workout constraints', () => {
  assert.deepEqual(planInput('0', '10', '3'), { weight: 0, repetitionCount: 10, setCount: 3 });
  for (const args of [['0','0','1'], ['-1','10','3'], ['1','1.5','1'], ['1','10','101'], ['NaN','2','1']]) assert.throws(() => planInput(...args));
  assert.throws(() => setInput('101','0','1'));
  assert.throws(() => setInput('1','', '10'));
  assert.throws(() => workoutInput('A','OK','2026-12-31'));
  assert.throws(() => workoutInput('OK','OK','2026-02-30'));
  assert.equal(workoutInput('  Push  ','Chest','2026-12-31').name, 'Push');
});
