import { Component, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { ContentState } from '@/components/organisms/content-state'

function PageFailure() {
  const { t } = useTranslation()
  return <main className="flex min-h-svh items-center justify-center p-4"><ContentState mode="error" page message={t('states.pageError')} onRetry={() => window.location.reload()} /></main>
}

export class ApplicationErrorBoundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false }

  static getDerivedStateFromError() {
    return { failed: true }
  }

  render() {
    if (this.state.failed) return <PageFailure />
    return this.props.children
  }
}
