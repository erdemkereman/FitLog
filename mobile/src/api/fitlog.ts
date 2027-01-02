import { ApiError, type ApiClient } from './client.ts';

export type User = { userId: number; username: string };
export type WorkoutInput = { name: string; description: string; workoutDate: string };
export type Workout = WorkoutInput & { id: number };
export type Exercise = { id: number; name: string; muscleGroup: string; exerciseType: string; equipmentType: string; tutorialUrl?: string | null };
export type PlanInput = { weight: number; repetitionCount: number; setCount: number };
export type PlanExercise = PlanInput & { exerciseId: number; exerciseName: string };
export type SetInput = { setNumber: number; weight: number; repetitionCount: number };
export type LoggedSet = SetInput & { id: number };
export type Session = { id: number; workoutName: string; startedAt: string; completedAt: string | null; durationMinutes?: number | null };
export type SessionExercise = { id: number; exerciseId: number; exerciseName: string; sets: LoggedSet[] };
export type SessionDetail = Session & { exercises: SessionExercise[] };
export type PreviousPerformance = { exerciseName: string; lastWorkoutDate: string; sessionSetDetails: LoggedSet[] };
export type RegisterInput = { username: string; email: string; password: string };

function id(value: number) {
  if (!Number.isSafeInteger(value) || value < 1 || value > 2147483647) throw new ApiError('config', 'Geçersiz kayıt numarası.');
  return value;
}
export function authApi(client: ApiClient) {
  return {
    register: (body: RegisterInput) => client.request('/api/Auth/register', { method: 'POST', body }),
    async login(identifier: string, password: string) {
      const result = await client.getJson<{ accessToken?: string }>('/api/Auth/login', { method: 'POST', body: { identifier, password } });
      if (!result || typeof result.accessToken !== 'string' || !result.accessToken.trim()) throw new ApiError('response', 'Sunucu geçerli bir oturum anahtarı döndürmedi.');
      return result.accessToken;
    },
    async me(token: string) {
      const user = await client.getJson<User>('/api/Auth/me', { token });
      if (!user || !Number.isSafeInteger(user.userId) || user.userId <= 0 || typeof user.username !== 'string') throw new ApiError('response', 'Kullanıcı bilgisi geçersiz.');
      return user;
    },
  };
}
export function fitlogApi(client: ApiClient, token: string, onUnauthorized: () => void) {
  const guarded = async <T>(fn: () => Promise<T>): Promise<T> => {
    try { return await fn(); }
    catch (error) {
      if (error instanceof ApiError && error.status === 401) onUnauthorized();
      throw error;
    }
  };
  const get = <T>(path: string) => guarded(() => client.getJson<T>(path, { token }));
  const write = (method: 'POST' | 'PUT' | 'DELETE' | 'PATCH', path: string, body?: unknown) =>
    guarded(() => client.request(path, { token, method, body }));
  const workout = (workoutId: number) => '/api/Workout/' + id(workoutId);
  const plan = (workoutId: number, exerciseId?: number) => workout(workoutId) + '/exercises' + (exerciseId === undefined ? '' : '/' + id(exerciseId));
  const sets = (workoutId: number, exerciseId: number) => plan(workoutId, exerciseId) + '/sets';
  const session = (sessionId: number) => '/api/WorkoutSession/' + id(sessionId);
  return {
    async workouts() {
      const rows = await get<Workout[]>('/api/Workout');
      if (!Array.isArray(rows) || rows.some(row => !row || !Number.isSafeInteger(row.id) || row.id < 1)) throw new ApiError('response', 'Workout ID eksik. Mobil uyumlu API sürümünü kullan.');
      return rows;
    },
    workout: (workoutId: number) => get<Workout>(workout(workoutId)),
    createWorkout: (body: WorkoutInput) => write('POST', '/api/Workout', body),
    updateWorkout: (workoutId: number, body: WorkoutInput) => write('PUT', workout(workoutId), body),
    deleteWorkout: (workoutId: number) => write('DELETE', workout(workoutId)),
    exercises: () => get<Exercise[]>('/api/Exercises'),
    plan: (workoutId: number) => get<PlanExercise[]>(plan(workoutId)),
    addExercise: (workoutId: number, exerciseId: number, body: PlanInput) => write('POST', plan(workoutId), { exerciseId: id(exerciseId), ...body }),
    updateExercise: (workoutId: number, exerciseId: number, body: PlanInput) => write('PUT', plan(workoutId, exerciseId), body),
    removeExercise: (workoutId: number, exerciseId: number) => write('DELETE', plan(workoutId, exerciseId)),
    sets: (workoutId: number, exerciseId: number) => get<LoggedSet[]>(sets(workoutId, exerciseId)),
    addPlanSet: (workoutId: number, exerciseId: number, body: SetInput) => write('POST', sets(workoutId, exerciseId), body),
    updatePlanSet: (workoutId: number, exerciseId: number, setId: number, body: SetInput) => write('PUT', sets(workoutId, exerciseId) + '/' + id(setId), body),
    deletePlanSet: (workoutId: number, exerciseId: number, setId: number) => write('DELETE', sets(workoutId, exerciseId) + '/' + id(setId)),
    active: () => get<Session[]>('/api/WorkoutSession/active'),
    history: () => get<Session[]>('/api/WorkoutSession/history'),
    start: (workoutId: number) => guarded(() => client.getJson<Session>('/api/WorkoutSession', { method: 'POST', token, body: { workoutId: id(workoutId) } })),
    session: (sessionId: number) => get<SessionDetail>(session(sessionId)),
    addSessionExercise: (sessionId: number, exerciseId: number) => write('POST', session(sessionId) + '/exercises', { exerciseId: id(exerciseId) }),
    addSessionSet: (sessionExerciseId: number, body: SetInput) => write('POST', '/api/SessionExercise/' + id(sessionExerciseId) + '/sets', body),
    complete: (sessionId: number) => write('PATCH', session(sessionId) + '/complete'),
    async previous(exerciseId: number) {
      try { return await get<PreviousPerformance>('/api/WorkoutSession/exercises/' + id(exerciseId) + '/previous-performance'); }
      catch (error) { if (error instanceof ApiError && error.status === 404) return null; throw error; }
    },
  };
}
export type FitLogApi = ReturnType<typeof fitlogApi>;

export function errorMessage(error: unknown, login = false): string {
  if (!(error instanceof ApiError)) return 'İşlem tamamlanamadı. Tekrar dene.';
  switch (error.status) {
    case 400: return 'Girdiğin bilgileri kontrol et.';
    case 401: return login ? 'Kullanıcı adı/e-posta veya şifre hatalı.' : 'Oturumun sona erdi. Tekrar giriş yap.';
    case 403: return 'Bu işlem için yetkin yok.';
    case 404: return 'Kayıt bulunamadı veya artık erişilemiyor.';
    case 409: return 'Kayıt zaten mevcut veya işlem artık yapılamıyor. Listeyi yenile.';
    case 429: return 'Çok fazla istek gönderdin. Bir dakika bekle.';
    default: return error.status && error.status >= 500 ? 'Sunucuda geçici bir sorun var.' : error.message;
  }
}
