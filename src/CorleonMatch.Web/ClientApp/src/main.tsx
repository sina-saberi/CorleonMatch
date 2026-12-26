import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClientProvider } from '@tanstack/react-query'
import App from './App'
import { queryClient } from '@/lib/query-client'
import './index.css'
import { localizationReady } from '@/localization/i18n'
import { ApplicationErrorBoundary } from '@/components/templates/application-error-boundary'

void localizationReady.then(() => createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <ApplicationErrorBoundary><App /></ApplicationErrorBoundary>
    </QueryClientProvider>
  </StrictMode>,
))
