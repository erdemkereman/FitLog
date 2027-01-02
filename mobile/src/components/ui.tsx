import { useRef, useState, type ReactNode } from 'react';
import { ActivityIndicator, Alert, Pressable, StyleSheet, Text, TextInput, View, type TextInputProps } from 'react-native';
import { ApiError } from '../api/client';
import { errorMessage } from '../api/fitlog';

export const colors = { bg: '#111711', card: '#1B241C', line: '#344233', text: '#F4F6F1', muted: '#B9C3B8', green: '#B6ED82', ink: '#172115', danger: '#FCA5A5' };
export const s = StyleSheet.create({
  container: { flex: 1, backgroundColor: colors.bg },
  page: { padding: 20, gap: 16, paddingBottom: 40 },
  title: { fontSize: 30, fontWeight: '800', color: colors.text, letterSpacing: -0.8 },
  h2: { fontSize: 19, fontWeight: '700', color: colors.text },
  body: { fontSize: 16, lineHeight: 23, color: colors.text },
  muted: { fontSize: 14, lineHeight: 20, color: colors.muted },
  card: { backgroundColor: colors.card, borderColor: colors.line, borderWidth: 1, borderRadius: 18, padding: 16, gap: 12 },
  row: { flexDirection: 'row', alignItems: 'center', gap: 8, flexWrap: 'wrap' },
  spread: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 10 },
  label: { fontSize: 14, color: colors.muted, fontWeight: '600' },
  input: { minHeight: 48, color: colors.text, fontSize: 16, backgroundColor: colors.bg, borderColor: colors.line, borderWidth: 1, borderRadius: 12, paddingVertical: 11, paddingHorizontal: 12 },
  error: { color: colors.danger, fontSize: 14, lineHeight: 21 },
  button: { paddingHorizontal: 15, paddingVertical: 12, borderRadius: 12, minHeight: 46, alignItems: 'center', justifyContent: 'center', backgroundColor: colors.green },
  outline: { backgroundColor: 'transparent', borderWidth: 1, borderColor: colors.line },
  buttonText: { color: colors.ink, fontWeight: '800', fontSize: 15, textAlign: 'center' },
});
export function Button({ label, onPress, disabled, busy, variant = 'primary' }: { label: string; onPress: () => void; disabled?: boolean; busy?: boolean; variant?: 'primary' | 'outline' | 'danger' }) {
  return <Pressable accessibilityRole="button" accessibilityState={{ disabled: !!(disabled || busy), busy: !!busy }} disabled={disabled || busy} onPress={onPress}
    style={({ pressed }) => [s.button, variant !== 'primary' && s.outline, (pressed || disabled || busy) && { opacity: 0.55 }]}>
    {busy ? <ActivityIndicator color={variant === 'primary' ? colors.ink : colors.green} /> :
      <Text style={[s.buttonText, variant !== 'primary' && { color: variant === 'danger' ? colors.danger : colors.green }]}>{label}</Text>}
  </Pressable>;
}
export function Field({ label, ...props }: TextInputProps & { label: string }) {
  return <View style={{ gap: 6 }}><Text style={s.label}>{label}</Text><TextInput accessibilityLabel={label} placeholderTextColor="#899787" style={[s.input, props.multiline && { minHeight: 84, textAlignVertical: 'top' }]} {...props} /></View>;
}
export function Card({ children }: { children: ReactNode }) { return <View style={s.card}>{children}</View>; }
export function ErrorText({ message }: { message: string }) { return message ? <Text accessibilityLiveRegion="polite" style={s.error}>{message}</Text> : null; }
export function Empty({ text }: { text: string }) { return <Card><Text style={s.muted}>{text}</Text></Card>; }
export function Loading() { return <ActivityIndicator style={{ margin: 24 }} color={colors.green} />; }
export function confirm(title: string, detail: string, action: () => void, destructive = false) {
  Alert.alert(title, detail, [{ text: 'Vazgeç', style: 'cancel' }, { text: 'Onayla', style: destructive ? 'destructive' : 'default', onPress: action }]);
}
export function useAction() {
  const locked = useRef(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function run(fn: () => Promise<void>) {
    if (locked.current) return;
    locked.current = true;
    setBusy(true); setError('');
    try { await fn(); }
    catch (e) {
      setError(e instanceof ApiError ? errorMessage(e) + (e.kind === 'network' || e.kind === 'timeout' ? ' Tekrar işlem yapmadan önce yenile.' : '') : e instanceof Error ? e.message : errorMessage(e));
    }
    finally { locked.current = false; setBusy(false); }
  }
  return { run, busy, error, setError };
}
