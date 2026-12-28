import type { ReactNode } from 'react'

type Props = {
  back?: ReactNode
  header: ReactNode
  controls?: ReactNode
  connection?: ReactNode
  summary: ReactNode
  navigation: ReactNode
  children: ReactNode
}

export function MatchDetailsTemplate({ back, header, controls, connection, summary, navigation, children }: Props) {
  return <div className="flex min-w-0 flex-col gap-4">
    {back}
    <div className={controls ? 'grid min-w-0 gap-4 lg:grid-cols-2 2xl:grid-cols-4' : 'min-w-0'}>
      {header}
      {controls}
    </div>
    {connection}
    {summary}
    {navigation}
    {children}
  </div>
}
