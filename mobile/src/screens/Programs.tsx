import { useState } from 'react';
import { Text, View } from 'react-native';
import type { Exercise, FitLogApi, LoggedSet, PlanExercise, Workout } from '../api/fitlog';
import { planInput, setInput, today, workoutInput } from '../api/validation';
import { Button, Card, Empty, ErrorText, Field, Loading, confirm, s, useAction } from '../components/ui';
import { useQuery } from './queries';

export function Programs({ api, onStart, starting }: { api: FitLogApi; onStart: (id: number) => void; starting: boolean }) {
  const query = useQuery(() => api.workouts(), [] as Workout[]);
  const action = useAction();
  const [selected, setSelected] = useState<number | null>(null);
  const [form, setForm] = useState(false);
  if (selected !== null) return <ProgramDetail key={selected} api={api} id={selected} onBack={() => { setSelected(null); void query.refresh(); }} onStart={onStart} starting={starting} />;
  return <View style={{ gap: 14 }}>
    <View style={s.spread}><Text style={s.title}>Programlar</Text><Button label="Yenile" variant="outline" disabled={query.loading || action.busy} onPress={() => void query.refresh()} /></View>
    <Button label={form ? 'Vazgeç' : '+ Yeni program'} variant={form ? 'outline' : 'primary'} disabled={action.busy} onPress={() => setForm(!form)} />
    {form && <WorkoutForm busy={action.busy} onSave={(name, description, date) => void action.run(async () => {
      await api.createWorkout(workoutInput(name, description, date)); setForm(false); await query.refresh();
    })} />}
    <ErrorText message={action.error || query.error} />
    {query.loading ? <Loading /> : !query.error && query.value.length === 0 ? <Empty text="Henüz programın yok. İlk antrenman programını oluştur." /> : null}
    {!query.error && query.value.map(w => <Card key={w.id}>
      <Text style={s.h2}>{w.name}</Text><Text style={s.muted}>{w.description}</Text><Text style={s.muted}>{w.workoutDate?.slice(0, 10)}</Text>
      <View style={s.row}><Button label="Programı aç" onPress={() => setSelected(w.id)} variant="outline" disabled={action.busy} /><Button label="Başlat" disabled={action.busy || starting} onPress={() => onStart(w.id)} /></View>
    </Card>)}
  </View>;
}

function WorkoutForm({ initial, busy, onSave }: { initial?: Workout; busy: boolean; onSave: (name: string, description: string, day: string) => void }) {
  const [name, setName] = useState(initial?.name ?? '');
  const [description, setDescription] = useState(initial?.description ?? '');
  const [date, setDate] = useState(initial?.workoutDate?.slice(0, 10) ?? today());
  return <Card>
    <Field label="Program adı" value={name} maxLength={100} onChangeText={setName} editable={!busy} />
    <Field label="Açıklama" value={description} maxLength={100} onChangeText={setDescription} editable={!busy} multiline />
    <Field label="Tarih (YYYY-AA-GG)" value={date} onChangeText={setDate} editable={!busy} maxLength={10} />
    <Button label="Kaydet" busy={busy} onPress={() => onSave(name, description, date)} />
  </Card>;
}

function ExercisePicker({ exercises, excluded, selected, onSelect }: { exercises: Exercise[]; excluded: number[]; selected?: number; onSelect: (id: number) => void }) {
  const [search, setSearch] = useState('');
  const available = exercises.filter(e => !excluded.includes(e.id) && (e.name + ' ' + e.muscleGroup).toLocaleLowerCase('tr').includes(search.trim().toLocaleLowerCase('tr')));
  return <View style={{ gap: 8 }}>
    <Field label="Egzersiz ara" value={search} onChangeText={setSearch} />
    {available.length === 0 && <Text style={s.muted}>{exercises.length === 0 ? 'Egzersiz kataloğu boş. Yönetici tarafından egzersiz eklenmesi gerekiyor.' : 'Uygun egzersiz bulunamadı.'}</Text>}
    {available.map(e => <Button key={e.id} label={(selected === e.id ? '✓ ' : '') + e.name + ' · ' + e.muscleGroup} variant={selected === e.id ? 'primary' : 'outline'} onPress={() => onSelect(e.id)} />)}
  </View>;
}
export { ExercisePicker };

function PlanForm({ initial, busy, onSave }: { initial?: PlanExercise; busy: boolean; onSave: (weight: string, reps: string, count: string) => void }) {
  const [weight, setWeight] = useState(String(initial?.weight ?? 0));
  const [reps, setReps] = useState(String(initial?.repetitionCount ?? 10));
  const [count, setCount] = useState(String(initial?.setCount ?? 3));
  return <View style={{ gap: 10 }}>
    <Field label="Ağırlık (kg)" value={weight} onChangeText={setWeight} keyboardType="decimal-pad" editable={!busy} />
    <Field label="Tekrar" value={reps} onChangeText={setReps} keyboardType="number-pad" editable={!busy} />
    <Field label="Set sayısı" value={count} onChangeText={setCount} keyboardType="number-pad" editable={!busy} />
    <Button label="Egzersizi kaydet" busy={busy} onPress={() => onSave(weight, reps, count)} />
  </View>;
}

function ProgramDetail({ api, id, onBack, onStart, starting }: { api: FitLogApi; id: number; onBack: () => void; onStart: (id: number) => void; starting: boolean }) {
  const query = useQuery(async () => {
    const [workout, plan, exercises] = await Promise.all([api.workout(id), api.plan(id), api.exercises()]);
    return { workout, plan, exercises };
  }, null as { workout: Workout; plan: PlanExercise[]; exercises: Exercise[] } | null);
  const action = useAction();
  const [edit, setEdit] = useState(false);
  const [adding, setAdding] = useState(false);
  const [picked, setPicked] = useState<number | undefined>();
  const [editExercise, setEditExercise] = useState<number | null>(null);
  const [setsExercise, setSetsExercise] = useState<number | null>(null);
  const data = query.value;
  if (setsExercise !== null) return <TemplateSets key={setsExercise} api={api} workoutId={id} exercise={data?.plan.find(e => e.exerciseId === setsExercise)} exerciseId={setsExercise} onBack={() => setSetsExercise(null)} />;
  return <View style={{ gap: 14 }}>
    <View style={s.spread}><Button label="← Programlar" variant="outline" disabled={action.busy} onPress={onBack} /><Button label="Yenile" variant="outline" disabled={query.loading || action.busy} onPress={() => void query.refresh()} /></View>
    <ErrorText message={query.error || action.error} />
    {query.loading && <Loading />}
    {data && !query.error && <>
      <Text style={s.title}>{data.workout.name}</Text><Text style={s.muted}>{data.workout.description}</Text>
      <Button label="Antrenmanı başlat" disabled={action.busy || starting} onPress={() => onStart(id)} />
      <View style={s.row}><Button label={edit ? 'İptal' : 'Programı düzenle'} variant="outline" disabled={action.busy} onPress={() => setEdit(!edit)} />
      <Button label="Programı sil" variant="danger" disabled={action.busy} onPress={() => confirm('Program silinsin mi?', 'Bu program ve ona bağlı kayıtlar etkilenebilir. Bu işlem geri alınamaz.', () => void action.run(async () => { await api.deleteWorkout(id); onBack(); }), true)} /></View>
      {edit && <WorkoutForm initial={data.workout} busy={action.busy} onSave={(n, d, day) => void action.run(async () => { await api.updateWorkout(id, workoutInput(n, d, day)); setEdit(false); await query.refresh(); })} />}
      <Text style={s.h2}>Egzersiz planı · {data.plan.length}</Text>
      {data.plan.length === 0 && <Empty text="Henüz egzersiz eklenmemiş." />}
      {data.plan.map(e => <Card key={e.exerciseId}>
        <Text style={s.h2}>{e.exerciseName}</Text><Text style={s.body}>{e.setCount} set × {e.repetitionCount} tekrar · {e.weight} kg</Text>
        <View style={s.row}>
          <Button label={editExercise === e.exerciseId ? 'İptal' : 'Düzenle'} variant="outline" disabled={action.busy} onPress={() => setEditExercise(editExercise === e.exerciseId ? null : e.exerciseId)} />
          <Button label="Set planı" variant="outline" disabled={action.busy} onPress={() => setSetsExercise(e.exerciseId)} />
          <Button label="Kaldır" variant="danger" disabled={action.busy} onPress={() => confirm('Egzersizi kaldır?', 'Bu egzersiz programdan kaldırılacak.', () => void action.run(async () => { await api.removeExercise(id, e.exerciseId); await query.refresh(); }), true)} />
        </View>
        {editExercise === e.exerciseId && <PlanForm initial={e} busy={action.busy} onSave={(w, r, c) => void action.run(async () => { await api.updateExercise(id, e.exerciseId, planInput(w, r, c)); setEditExercise(null); await query.refresh(); })} />}
      </Card>)}
      <Button label={adding ? 'İptal' : '+ Egzersiz ekle'} variant="outline" disabled={action.busy} onPress={() => { setAdding(!adding); setPicked(undefined); }} />
      {adding && <Card><ExercisePicker exercises={data.exercises} excluded={data.plan.map(e => e.exerciseId)} selected={picked} onSelect={setPicked} />
        {picked !== undefined && <PlanForm key={picked} busy={action.busy} onSave={(w, r, c) => void action.run(async () => { await api.addExercise(id, picked, planInput(w, r, c)); setAdding(false); setPicked(undefined); await query.refresh(); })} />}
      </Card>}
    </>}
  </View>;
}

export function SetForm({ initial, next, busy, label = 'Seti kaydet', onSave }: { initial?: LoggedSet; next: number; busy: boolean; label?: string; onSave: (n: string, w: string, r: string) => void }) {
  const [index, setIndex] = useState(String(initial?.setNumber ?? next));
  const [weight, setWeight] = useState(String(initial?.weight ?? 0));
  const [reps, setReps] = useState(String(initial?.repetitionCount ?? 10));
  return <View style={{ gap: 8 }}>
    <Field label="Set numarası" value={index} onChangeText={setIndex} keyboardType="number-pad" editable={!busy} />
    <Field label="Ağırlık (kg)" value={weight} onChangeText={setWeight} keyboardType="decimal-pad" editable={!busy} />
    <Field label="Tekrar" value={reps} onChangeText={setReps} keyboardType="number-pad" editable={!busy} />
    <Button label={label} busy={busy} onPress={() => onSave(index, weight, reps)} />
  </View>;
}
export function nextSet(sets: LoggedSet[]) {
  for (let n = 1; n <= 100; n++) if (!sets.some(set => set.setNumber === n)) return n;
  return 101;
}
function TemplateSets({ api, workoutId, exercise, exerciseId, onBack }: { api: FitLogApi; workoutId: number; exercise?: PlanExercise; exerciseId: number; onBack: () => void }) {
  const query = useQuery(() => api.sets(workoutId, exerciseId), [] as LoggedSet[]);
  const action = useAction();
  const [editing, setEditing] = useState<LoggedSet | null>(null);
  const [adding, setAdding] = useState(false);
  return <View style={{ gap: 12 }}>
    <Button label="← Programa dön" disabled={action.busy} variant="outline" onPress={onBack} />
    <Text style={s.title}>{exercise?.exerciseName ?? 'Set planı'}</Text><ErrorText message={action.error || query.error} />
    <Button label="Yenile" variant="outline" disabled={query.loading || action.busy} onPress={() => void query.refresh()} />
    {query.loading ? <Loading /> : !query.error && query.value.length === 0 ? <Empty text="Ayrıntılı set planı yok." /> : null}
    {!query.error && query.value.map(set => <Card key={set.id}>
      <Text style={s.body}>Set {set.setNumber} · {set.weight} kg × {set.repetitionCount}</Text>
      <View style={s.row}><Button label="Düzenle" variant="outline" disabled={action.busy} onPress={() => { setEditing(set); setAdding(false); }} /><Button label="Sil" variant="danger" disabled={action.busy} onPress={() => confirm('Set silinsin mi?', 'Planlanan set kaldırılacak.', () => void action.run(async () => { await api.deletePlanSet(workoutId, exerciseId, set.id); await query.refresh(); }), true)} /></View>
    </Card>)}
    {!query.error && <Button label="+ Set planla" variant="outline" disabled={action.busy || nextSet(query.value) > 100} onPress={() => { setEditing(null); setAdding(!adding); }} />}
    {(editing || adding) && <Card><SetForm key={editing?.id ?? 'new'} initial={editing ?? undefined} next={nextSet(query.value)} busy={action.busy} onSave={(n, w, r) => void action.run(async () => {
      const body = setInput(n, w, r);
      if (editing) await api.updatePlanSet(workoutId, exerciseId, editing.id, body);
      else await api.addPlanSet(workoutId, exerciseId, body);
      setEditing(null); setAdding(false); await query.refresh();
    })}/><Button label="İptal" variant="outline" disabled={action.busy} onPress={() => { setEditing(null); setAdding(false); }} /></Card>}
  </View>;
}
