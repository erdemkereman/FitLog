import { useEffect, useRef, useState } from 'react';
import { errorMessage } from '../api/fitlog';

export function useQuery<T>(load: () => Promise<T>, initial: T) {
  const [value, setValue] = useState(initial);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const revision = useRef(0);
  const loader = useRef(load);
  loader.current = load;
  async function refresh() {
    const id = ++revision.current;
    setLoading(true); setError('');
    try {
      const result = await loader.current();
      if (id === revision.current) setValue(result);
    } catch (e) {
      if (id === revision.current) setError(errorMessage(e));
    } finally { if (id === revision.current) setLoading(false); }
  }
  useEffect(() => { void refresh(); return () => { revision.current++; }; }, []);
  return { value, loading, error, refresh };
}
