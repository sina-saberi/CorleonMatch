import { useQuery } from '@tanstack/react-query'
import { getHistoricalResults, getGetHistoricalResultsQueryKey } from '@/api/generated/reports/reports'
import type { HistoricalMapResult } from '@/api/generated/models'
import { reportMatches } from './report-data'

// Public historical report interface shared by the report pages and player catalog.
export function useHistoricalReports() {
  return useQuery({
    queryKey: [...getGetHistoricalResultsQueryKey(), 'all-pages'],
    queryFn: async ({ signal }) => {
      const rows: HistoricalMapResult[] = []
      let skip: number | null = 0
      while (skip != null) {
        const page = await getHistoricalResults({ skip }, { signal })
        rows.push(...page.matches)
        skip = page.nextSkip == null ? null : Number(page.nextSkip)
      }
      return reportMatches(rows)
    },
    staleTime: 30_000,
    refetchOnMount: 'always',
  })
}
