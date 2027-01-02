import { useMemo, useState } from 'react';
import { Link } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { fitlogApi, type User } from '../api/fitlog';
import { getApiClient } from '../config/api';
import { Button, ErrorText, colors, s, useAction, confirm } from '../components/ui';
import { Programs } from './Programs';
import { SessionList, SessionScreen } from './Sessions';

type Tab = 'programs' | 'active' | 'history';
export function Dashboard({ user, token, onLogout, onUnauthorized }: { user: User; token: string; onLogout: () => void; onUnauthorized: () => void }) {
  const api = useMemo(() => fitlogApi(getApiClient(), token, onUnauthorized), [token, onUnauthorized]);
  const [tab, setTab] = useState<Tab>('programs');
  const [detail, setDetail] = useState<number | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const action = useAction();
  function switchTab(next: Tab) { setTab(next); setDetail(null); setRefreshKey(k => k + 1); }
  function start(id: number) {
    confirm('Antrenmanı başlat?', 'Programındaki egzersizlerden yeni bir antrenman oturumu oluşturulacak.', () => void action.run(async () => {
      const session = await api.start(id);
      if (!session || !Number.isSafeInteger(session.id) || session.id < 1) throw new Error('Oturum oluşturulmuş olabilir. Aktif antrenman listesini kontrol et.');
      setTab('active'); setDetail(session.id);
    }));
  }
  return <SafeAreaView style={s.container}>
    <View style={styles.header}><View style={{ flex: 1 }}><Text style={styles.brand}>FITLOG</Text><Text style={s.muted} numberOfLines={1}>{user.username}</Text></View><Link href="/diagnostics" style={styles.settings}>Bağlantı</Link><Button label="Çıkış" variant="outline" disabled={action.busy} onPress={onLogout} /></View>
    <ScrollView key={tab + ':' + (detail ?? 'list') + ':' + refreshKey} keyboardShouldPersistTaps="handled" contentContainerStyle={s.page}>
      <ErrorText message={action.error} />
      {action.busy && <Text style={s.muted}>Antrenman başlatılıyor…</Text>}
      {detail !== null ? <SessionScreen key={detail} api={api} id={detail} onBack={() => { setDetail(null); setRefreshKey(k => k + 1); }} onCompleted={() => switchTab('history')} /> :
        tab === 'programs' ? <Programs api={api} onStart={start} starting={action.busy} /> : <SessionList key={tab + ':' + refreshKey} api={api} history={tab === 'history'} onOpen={setDetail} />}
    </ScrollView>
    <View style={styles.tabs}>{([{ key: 'programs', title: 'Programlar' }, { key: 'active', title: 'Antrenman' }, { key: 'history', title: 'Geçmiş' }] as const).map(item =>
      <Pressable accessibilityRole="tab" accessibilityState={{ selected: tab === item.key }} key={item.key} disabled={action.busy} onPress={() => switchTab(item.key)} style={[styles.tab, tab === item.key && styles.tabActive]}><Text style={[styles.tabText, tab === item.key && { color: colors.green }]}>{item.title}</Text></Pressable>)}</View>
  </SafeAreaView>;
}
const styles = StyleSheet.create({
  header: { paddingHorizontal: 20, paddingVertical: 12, borderBottomColor: colors.line, borderBottomWidth: 1, flexDirection: 'row', alignItems: 'center', gap: 12 },
  brand: { fontWeight: '900', letterSpacing: 2, color: colors.green, fontSize: 18 },
  settings: { color: colors.muted, fontSize: 13, paddingVertical: 10 },
  tabs: { flexDirection: 'row', padding: 8, gap: 4, borderTopWidth: 1, borderColor: colors.line },
  tab: { flex: 1, alignItems: 'center', paddingVertical: 14, borderRadius: 12 },
  tabActive: { backgroundColor: colors.card },
  tabText: { color: colors.muted, fontSize: 13, fontWeight: '700' },
});
