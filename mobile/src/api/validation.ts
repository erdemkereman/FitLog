import type { PlanInput, SetInput, WorkoutInput } from './fitlog.ts';

function number(raw: string, label: string, min: number, max: number, integer: boolean) {
  const value = raw.trim().replace(',', '.');
  if (!/^\d+(?:\.\d+)?$/.test(value)) throw new Error(label + ' geçersiz.');
  const parsed = Number(value);
  if (!Number.isFinite(parsed) || parsed < min || parsed > max || (integer && !Number.isInteger(parsed))) {
    throw new Error(label + ' ' + min + '–' + max + ' arasında ' + (integer ? 'tam sayı' : 'sayı') + ' olmalı.');
  }
  return parsed;
}
export function planInput(weight: string, reps: string, count: string): PlanInput {
  return { weight: number(weight, 'Ağırlık', 0, 2000, false), repetitionCount: number(reps, 'Tekrar', 1, 1000, true), setCount: number(count, 'Set sayısı', 1, 100, true) };
}
export function setInput(index: string, weight: string, reps: string): SetInput {
  return { setNumber: number(index, 'Set numarası', 1, 100, true), weight: number(weight, 'Ağırlık', 0, 2000, false), repetitionCount: number(reps, 'Tekrar', 1, 1000, true) };
}
export function today() {
  const d = new Date();
  return [d.getFullYear(), String(d.getMonth() + 1).padStart(2, '0'), String(d.getDate()).padStart(2, '0')].join('-');
}
export function workoutInput(name: string, description: string, day: string): WorkoutInput {
  name = name.trim(); description = description.trim(); day = day.trim();
  if (name.length < 2 || name.length > 100 || description.length < 2 || description.length > 100) throw new Error('Ad ve açıklama 2–100 karakter olmalı.');
  if (!/^\d{4}-\d{2}-\d{2}$/.test(day) || day.startsWith('0000')) throw new Error('Tarih YYYY-AA-GG biçiminde olmalı.');
  const date = new Date(day + 'T00:00:00Z');
  if (!Number.isFinite(date.getTime()) || date.toISOString().slice(0, 10) !== day) throw new Error('Geçerli bir tarih gir.');
  return { name, description, workoutDate: day + 'T00:00:00' };
}
export function formatTime(value: string) {
  const normalized = /(?:Z|[+-]\d\d:\d\d)$/i.test(value) ? value : value + 'Z';
  const date = new Date(normalized);
  return Number.isFinite(date.getTime()) ? date.toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' }) : 'Tarih yok';
}
