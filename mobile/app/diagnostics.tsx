import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { ConnectionStatus } from '../src/components/ConnectionStatus';
import { getApiClient } from '../src/config/api';

export default function Diagnostics() {
  let address = 'Yapılandırılmadı';
  try { address = getApiClient().baseUrl; } catch { /* ConnectionStatus explains the issue. */ }
  return (
    <ScrollView contentContainerStyle={styles.container}>
      <View style={styles.panel}>
        <Text style={styles.label}>API adresi</Text>
        <Text selectable style={styles.address}>{address}</Text>
        <Text style={styles.info}>Adresi geliştirme ortamındaki EXPO_PUBLIC_API_URL üzerinden ayarla ve Expo sunucusunu yeniden başlat. iPhone için cihazdan erişilebilen HTTPS adresi kullan.</Text>
      </View>
      <ConnectionStatus />
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { padding: 24, gap: 24, backgroundColor: '#111711', flexGrow: 1 },
  panel: { gap: 12 },
  label: { color: '#B6ED82', fontWeight: '700', fontSize: 15 },
  address: { color: '#F4F6F1', fontWeight: '600', fontSize: 18 },
  info: { color: '#B9C3B8', fontSize: 14, lineHeight: 22 },
});
