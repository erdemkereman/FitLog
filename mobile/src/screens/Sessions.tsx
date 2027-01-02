import { useState } from 'react';
import { Text, View } from 'react-native';
import type { Exercise, FitLogApi, PreviousPerformance, Session, SessionDetail, SessionExercise } from '../api/fitlog';
import { formatTime, setInput } from '../api/validation';
import { Button, Card, Empty, ErrorText, Loading, confirm, s, useAction } from '../components/ui';
import { ExercisePicker, SetForm, nextSet } from './Programs';
import { useQuery } from './queries';

export function SessionList({ api, history, onOpen }: { api: FitLogApi; history: boolean; onOpen: (id: number) => void }) {
  const query = useQuery(() => history ? api.history() : api.active(), [] as Session[]);
  return <View style={{ gap: 14 }}>
    <View style={s.spread}><Text style={s.title}>{history ? 'Geçmiş' : 'Aktif antrenman'}</Text><Button label="Yenile" variant="outline" disabled={query.loading} onPress={() => void query.refresh()} /></View>
    <ErrorText message={query.error} />
    {query.loading ? <Loading /> : !query.error && query.value.length === 0 ? <Empty text={history ? 'Henüz tamamlanmış antrenmanın yok.' : 'Aktif antrenmanın yok. Programlar sekmesinden bir antrenman başlat.'} /> : null}
    {!query.error && query.value.map(session => <Card key={session.id}>
      <Text style={s.h2}>{session.workoutName}</Text><Text style={s.muted}>{formatTime(session.startedAt)}</Text>
      {session.durationMinutes != null && <Text style={s.muted}>{Math.round(session.durationMinutes)} dk</Text>}
      <Button label={history ? 'Detayı gör' : 'Devam et'} variant="outline" onPress={() => onOpen(session.id)} />
    </Card>)}
  </View>;
}

export function SessionScreen({ api, id, onBack, onCompleted }: { api: FitLogApi; id: number; onBack: () => void; onCompleted: () => void }) {
  const query = useQuery(async () => {
    const session = await api.session(id);
    const exercises = session.completedAt ? [] : await api.exercises();
    return { session, exercises };
  }, null as { session: SessionDetail; exercises: Exercise[] } | null);
  const action = useAction();
  const [adding, setAdding] = useState(false);
  const [picked, setPicked] = useState<number | undefined>();
  const [setExercise, setSetExercise] = useState<number | null>(null);
  const data = query.value;
  const session = data?.session;
  const active = session && !session.completedAt;
  const sets = session?.exercises.reduce((sum, e) => sum + e.sets.length, 0) ?? 0;
  const volume = session?.exercises.reduce((sum, e) => sum + e.sets.reduce((v, set) => v + set.weight * set.repetitionCount, 0), 0) ?? 0;
  return <View style={{ gap: 14 }}>
    <View style={s.spread}><Button label="← Geri" variant="outline" disabled={action.busy} onPress={onBack} /><Button label="Yenile" variant="outline" disabled={query.loading || action.busy} onPress={() => void query.refresh()} /></View>
    <ErrorText message={action.error || query.error} />
    {query.loading && <Loading />}
    {session && !query.error && <>
      <Text style={s.title}>{session.workoutName}</Text>
      <Text style={s.muted}>{active ? 'Devam ediyor' : 'Tamamlandı'} · {formatTime(session.startedAt)}</Text>
      <Card><Text style={s.h2}>{sets} set · {session.exercises.length} egzersiz</Text><Text style={s.body}>Toplam yük: {Number(volume.toFixed(2))} kg</Text>{session.durationMinutes != null && <Text style={s.muted}>{Math.round(session.durationMinutes)} dakika</Text>}</Card>
      {session.exercises.map(exercise => <Card key={exercise.id}>
        <Text style={s.h2}>{exercise.exerciseName}</Text>
        {exercise.sets.length === 0 && <Text style={s.muted}>Henüz set yok.</Text>}
        {exercise.sets.map(set => <View style={s.spread} key={set.id}><Text style={s.muted}>Set {set.setNumber}</Text><Text style={s.body}>{set.weight} kg × {set.repetitionCount}</Text></View>)}
        {active && <Previous api={api} exercise={exercise} />}
        {active && <Button label={setExercise === exercise.id ? 'İptal' : '+ Set kaydet'} variant="outline" disabled={action.busy || nextSet(exercise.sets) > 100} onPress={() => setSetExercise(setExercise === exercise.id ? null : exercise.id)} />}
        {active && setExercise === exercise.id && <SetForm key={exercise.id + ':' + exercise.sets.length} initial={undefined} next={nextSet(exercise.sets)} busy={action.busy} onSave={(n, w, r) => void action.run(async () => {
          await api.addSessionSet(exercise.id, setInput(n, w, r)); setSetExercise(null); await query.refresh();
        })} />}
      </Card>)}
      {active && data && <>
        <Button label={adding ? 'İptal' : '+ Egzersiz ekle'} variant="outline" disabled={action.busy} onPress={() => { setAdding(!adding); setPicked(undefined); }} />
        {adding && <Card><ExercisePicker exercises={data.exercises} excluded={session.exercises.map(e => e.exerciseId)} selected={picked} onSelect={setPicked} /><Button label="Antrenmana ekle" disabled={picked === undefined} busy={action.busy} onPress={() => void action.run(async () => {
          if (picked === undefined) return;
          await api.addSessionExercise(id, picked); setAdding(false); setPicked(undefined); await query.refresh();
        })} /></Card>}
        <Button label="Antrenmanı tamamla" disabled={query.loading || action.busy} onPress={() => confirm('Antrenmanı tamamla?', 'Tamamladıktan sonra yeni egzersiz veya set eklenemez.', () => void action.run(async () => { await api.complete(id); onCompleted(); }))} />
      </>}
    </>}
  </View>;
}

function Previous({ api, exercise }: { api: FitLogApi; exercise: SessionExercise }) {
  const [open, setOpen] = useState(false);
  const [previous, setPrevious] = useState<PreviousPerformance | null>(null);
  const action = useAction();
  function toggle() {
    if (open) { setOpen(false); return; }
    void action.run(async () => { setPrevious(await api.previous(exercise.exerciseId)); setOpen(true); });
  }
  return <View style={{ gap: 6 }}>
    <Button label={open ? 'Önceki performansı gizle' : 'Önceki performans'} variant="outline" busy={action.busy} onPress={toggle} />
    <ErrorText message={action.error} />
    {open && (previous ? <View style={{ gap: 6 }}><Text style={s.muted}>{formatTime(previous.lastWorkoutDate)}</Text>{previous.sessionSetDetails.map(set => <Text style={s.muted} key={set.id}>Set {set.setNumber}: {set.weight} kg × {set.repetitionCount}</Text>)}</View> : <Text style={s.muted}>Önceki tamamlanmış performans bulunamadı.</Text>)}
  </View>;
}
