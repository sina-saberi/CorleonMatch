import type { ReactNode } from 'react'

/** Shared top-level controls for settings forms. */
export function SettingsActionBar({ children, actions }: { children?: ReactNode; actions: ReactNode }) {
  return <div className="flex min-w-0 flex-wrap items-center justify-between gap-3 rounded-xl border bg-card p-3">
    <div className="flex min-w-0 flex-wrap items-center gap-3">{children}</div>
    <div className="ms-auto flex flex-wrap items-center justify-end gap-3">{actions}</div>
  </div>
}
