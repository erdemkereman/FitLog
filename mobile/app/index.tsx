import { Link } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { ConnectionStatus } from '../src/components/ConnectionStatus';

export default function Home() {
  return (
    <SafeAreaView style={styles.screen}>
      <ScrollView contentContainerStyle={styles.content}>
        <View style={styles.header}>
          <Text style={styles.brand}>FITLOG</Text>
          <Text style={styles.heading}>Antrenmanların{ '\n' }tek yerde.</Text>
          <Text style={styles.subtitle}>Mobil uygulama altyapısı hazır. Başlamak için API bağlantını doğrula.</Text>
        </View>
        <ConnectionStatus />
        <Link href="/diagnostics" asChild>
          <Pressable accessibilityRole="link" style={styles.settings}>
            <Text style={styles.settingsText}>Bağlantı ayarları</Text>
            <Text style={styles.settingsText}>→</Text>
          </Pressable>
        </Link>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: '#111711' },
  content: { padding: 24, gap: 24, paddingTop: 44, paddingBottom: 40 },
  header: { gap: 14 },
  brand: { letterSpacing: 3, color: '#B6ED82', fontSize: 15, fontWeight: '800' },
  heading: { color: '#F4F6F1', fontSize: 40, fontWeight: '800', letterSpacing: -1.5 },
  subtitle: { color: '#B9C3B8', fontSize: 16, lineHeight: 24 },
  settings: { paddingVertical: 18, borderBottomWidth: 1, borderColor: '#30392F', flexDirection: 'row', justifyContent: 'space-between' },
  settingsText: { color: '#D6DAD5', fontWeight: '600', fontSize: 16 },
});
