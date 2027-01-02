import { useEffect, useRef, useState } from 'react';
import { Link } from 'expo-router';
import * as SecureStore from 'expo-secure-store';
import { Platform, ScrollView, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ApiError } from '../api/client';
import { authApi, errorMessage, type User } from '../api/fitlog';
import { getApiClient } from '../config/api';
import { Button, Card, ErrorText, Field, Loading, colors, s } from '../components/ui';
import { Dashboard } from './Dashboard';

const key = 'fitlog.session.v1';
const options = { keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY };
type Session = { origin: string; token: string; user: User };
type Saved = { origin: string; token: string };
async function readSaved(): Promise<Saved | null> {
  if (Platform.OS === 'web') return null; // Browser session stays only in memory.
  const raw = await SecureStore.getItemAsync(key, options);
  if (!raw) return null;
  try {
    const value = JSON.parse(raw) as Saved;
    if (typeof value.origin === 'string' && typeof value.token === 'string' && value.token) return value;
  } catch { /* discard malformed local state */ }
  await SecureStore.deleteItemAsync(key, options);
  return null;
}
async function clearSaved() {
  if (Platform.OS !== 'web') await SecureStore.deleteItemAsync(key, options);
}
async function saveSession(value: Saved) {
  if (Platform.OS !== 'web') await SecureStore.setItemAsync(key, JSON.stringify(value), options);
}

export function AuthGate() {
  const [session, setSession] = useState<Session | null>(null);
  const [checking, setChecking] = useState(true);
  const [restoreError, setRestoreError] = useState('');
  const [notice, setNotice] = useState('');
  const revision = useRef(0);
  const currentToken = useRef<string | null>(null);
  async function restore() {
    const current = ++revision.current;
    setChecking(true); setRestoreError('');
    try {
      const saved = await readSaved();
      if (!saved) return;
      const client = getApiClient();
      if (client.baseUrl !== saved.origin) { await clearSaved(); return; }
      const user = await authApi(client).me(saved.token);
      if (current === revision.current) { currentToken.current = saved.token; setSession({ ...saved, user }); }
    } catch (error) {
      if (current !== revision.current) return;
      if (error instanceof ApiError && error.status === 401) {
        try { await clearSaved(); setNotice('Oturumun sona erdi. Tekrar giriş yap.'); }
        catch { setRestoreError('Eski oturum silinemedi. Tekrar dene.'); }
      } else setRestoreError(error instanceof ApiError ? errorMessage(error) : 'Güvenli oturum okunamadı. Tekrar dene.');
    } finally { if (current === revision.current) setChecking(false); }
  }
  useEffect(() => { void restore(); return () => { revision.current++; }; }, []);
  async function logout(expectedToken?: string) {
    if (expectedToken && currentToken.current !== expectedToken) return;
    currentToken.current = null;
    const current = ++revision.current;
    setSession(null); setChecking(true); setRestoreError('');
    try { await clearSaved(); setNotice(expectedToken ? 'Oturumun sona erdi. Tekrar giriş yap.' : 'Çıkış yapıldı.'); }
    catch { setRestoreError('Oturum cihazdan silinemedi. Aşağıdan tekrar silmeyi dene.'); }
    finally { if (current === revision.current) setChecking(false); }
  }
  async function login(identifier: string, password: string) {
    const client = getApiClient();
    const api = authApi(client);
    const token = await api.login(identifier, password);
    const user = await api.me(token);
    await saveSession({ origin: client.baseUrl, token });
    currentToken.current = token; setNotice(''); setSession({ origin: client.baseUrl, token, user });
  }
  if (checking) return <SafeAreaView style={s.container}><View style={s.page}>
    <Loading /><Text style={s.muted}>Oturum ve sunucu kontrol ediliyor. İlk bağlantı biraz sürebilir.</Text>
  </View></SafeAreaView>;
  if (restoreError) return <SafeAreaView style={s.container}><View style={s.page}>
    <Text style={s.title}>Oturum kontrolü</Text><ErrorText message={restoreError} />
    <Button label="Tekrar dene" onPress={() => void restore()} /><Button label="Oturumu sil" variant="outline" onPress={() => void logout()} />
    <Link href="/diagnostics" style={s.body}>Bağlantı ayarları</Link>
  </View></SafeAreaView>;
  return session ? <Dashboard key={session.user.userId + ':' + session.origin} user={session.user} token={session.token} onLogout={() => void logout()} onUnauthorized={() => void logout(session.token)} /> :
    <LoginForm onLogin={login} notice={notice} />;
}

function LoginForm({ onLogin, notice }: { onLogin: (identifier: string, password: string) => Promise<void>; notice: string }) {
  const [register, setRegister] = useState(false);
  const [identifier, setIdentifier] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [info, setInfo] = useState(notice);
  const [busy, setBusy] = useState(false);
  const lock = useRef(false);
  async function submit() {
    if (lock.current) return;
    const name = identifier.trim();
    setError(''); setInfo('');
    if (!name || !password || password.length > 128 || name.length > 254) { setError('Kullanıcı bilgilerini kontrol et.'); return; }
    if (register && (!/^[a-zA-Z0-9_.]{3,50}$/.test(name) || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()) || email.trim().length > 254 || password.length < 8)) {
      setError('Kullanıcı adı 3–50 karakter, e-posta geçerli, şifre en az 8 karakter olmalı.'); return;
    }
    lock.current = true; setBusy(true);
    try {
      if (register) {
        await authApi(getApiClient()).register({ username: name, email: email.trim(), password });
        setPassword(''); setRegister(false); setInfo('Hesap oluşturuldu. Şimdi giriş yapabilirsin.');
      } else await onLogin(name, password);
    } catch (e) {
      setError(register && e instanceof ApiError && e.status === 409 ? 'Kullanıcı adı veya e-posta zaten kayıtlı.' : errorMessage(e, !register));
    } finally { lock.current = false; setBusy(false); }
  }
  return <SafeAreaView style={s.container}><ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={[s.page, { flexGrow: 1, justifyContent: 'center', gap: 24 }]}>
    <View style={{ gap: 9 }}><Text style={{ color: colors.green, fontSize: 17, fontWeight: '800', letterSpacing: 3 }}>FITLOG</Text><Text style={s.title}>{register ? 'Hesap oluştur' : 'Antrenmana hazır mısın?'}</Text></View>
    <Card>
      {info ? <Text style={s.muted}>{info}</Text> : null}
      <Field label={register ? 'Kullanıcı adı' : 'Kullanıcı adı veya e-posta'} value={identifier} onChangeText={setIdentifier} autoCapitalize="none" autoCorrect={false} editable={!busy} />
      {register && <Field label="E-posta" value={email} onChangeText={setEmail} keyboardType="email-address" autoCapitalize="none" autoCorrect={false} editable={!busy} />}
      <Field label="Şifre" secureTextEntry value={password} onChangeText={setPassword} autoCapitalize="none" autoCorrect={false} editable={!busy} />
      <ErrorText message={error} />
      {busy && <Text accessibilityLiveRegion="polite" style={s.muted}>Sunucu hazırlanıyor olabilir. İlk bağlantı 90 saniyeye kadar sürebilir.</Text>}
      <Button label={register ? 'Kayıt ol' : 'Giriş yap'} busy={busy} onPress={() => void submit()} />
      <Button label={register ? 'Giriş ekranına dön' : 'Yeni hesap oluştur'} variant="outline" disabled={busy} onPress={() => { setRegister(!register); setError(''); setInfo(''); setPassword(''); }} />
    </Card>
    <Link href="/diagnostics" style={{ color: colors.muted, textAlign: 'center', padding: 12 }}>Bağlantı ayarları</Link>
  </ScrollView></SafeAreaView>;
}
