import { useCallback, useEffect, useRef, useState } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, View } from 'react-native';
import { ApiError } from '../api/client';
import { getApiClient } from '../config/api';

type State = {
  live: 'waiting' | 'ok' | 'error';
  ready: 'waiting' | 'ok' | 'error';
  detail: string;
};

export function ConnectionStatus() {
  const [state, setState] = useState<State>({ live: 'waiting', ready: 'waiting', detail: 'API kontrol ediliyor…' });
  const [busy, setBusy] = useState(true);
  const requestId = useRef(0);

  const verify = useCallback(async () => {
    const id = ++requestId.current;
    const update = (value: State) => { if (requestId.current === id) setState(value); };
    setBusy(true);
    update({ live: 'waiting', ready: 'waiting', detail: 'API kontrol ediliyor…' });
    let current: State = { live: 'error', ready: 'waiting', detail: '' };
    try {
      const client = getApiClient();
      await client.checkHealth('live');
      current = { live: 'ok', ready: 'waiting', detail: 'Veritabanı kontrol ediliyor…' };
      update(current);
      await client.checkHealth('ready');
      update({ live: 'ok', ready: 'ok', detail: 'FitLog API ve veritabanı hazır.' });
    } catch (error) {
      update({
        live: current.live,
        ready: current.live === 'ok' ? 'error' : 'waiting',
        detail: error instanceof ApiError ? error.message : 'Bağlantı kontrolü başarısız.',
      });
    } finally {
      if (requestId.current === id) setBusy(false);
    }
  }, []);

  useEffect(() => {
    void verify();
    return () => { requestId.current++; };
  }, [verify]);

  const label = (value: State['live']) => value === 'ok' ? 'Hazır' : value === 'error' ? 'Erişilemiyor' : 'Bekliyor';
  return (
    <View style={styles.card}>
      <Text style={styles.section}>Sunucu bağlantısı</Text>
      {([{ name: 'API', value: state.live }, { name: 'Veritabanı', value: state.ready }] as const).map(item =>
        <View key={item.name} style={styles.row}>
          <Text style={styles.label}>{item.name}</Text>
          <Text style={[styles.value, { color: item.value === 'ok' ? '#A8E86D' : item.value === 'error' ? '#FCA5A5' : '#A1A1AA' }]}>{label(item.value)}</Text>
        </View>
      )}
      <Text accessibilityLiveRegion="polite" style={styles.detail}>{state.detail}</Text>
      <Pressable accessibilityRole="button" disabled={busy} onPress={() => void verify()} style={[styles.button, busy && styles.disabled]}>
        {busy ? <ActivityIndicator color="#101510" /> : <Text style={styles.buttonText}>Tekrar kontrol et</Text>}
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  card: { borderRadius: 20, padding: 20, backgroundColor: '#1B211C', borderWidth: 1, borderColor: '#30392F', gap: 16 },
  section: { fontWeight: '700', fontSize: 20, color: '#F4F6F1' },
  row: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  label: { color: '#D6DAD5', fontSize: 16 },
  value: { fontSize: 15, fontWeight: '600' },
  detail: { color: '#B9C3B8', fontSize: 14, lineHeight: 20 },
  button: { borderRadius: 12, minHeight: 48, backgroundColor: '#B6ED82', alignItems: 'center', justifyContent: 'center' },
  disabled: { opacity: 0.7 },
  buttonText: { color: '#182216', fontSize: 15, fontWeight: '700' },
});
