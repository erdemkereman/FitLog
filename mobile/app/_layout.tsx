import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';

export default function RootLayout() {
  return (
    <>
      <StatusBar style="light" />
      <Stack screenOptions={{
        headerStyle: { backgroundColor: '#111711' },
        headerTintColor: '#F4F6F1',
        headerShadowVisible: false,
        contentStyle: { backgroundColor: '#111711' },
      }}>
        <Stack.Screen name="index" options={{ title: 'FitLog', headerShown: false }} />
        <Stack.Screen name="diagnostics" options={{ title: 'Bağlantı ayarları' }} />
      </Stack>
    </>
  );
}
