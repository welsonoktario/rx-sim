import { useQuery } from '@tanstack/react-query'
import { fetchMachine } from './fetchMachine'

export function useMachine() {
  return useQuery({
    queryKey: ['machine'],
    queryFn: fetchMachine,
    retry: true,
    retryDelay: 2000,
  })
}
