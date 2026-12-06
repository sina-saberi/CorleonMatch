import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import App from './App'
import { useAuthStore } from '@/features/auth/auth-store'
import './index.css'

void useAuthStore.getState().refresh()

createRoot(document.getElementById('root')!).render(
  <StrictMode><App /></StrictMode>,
)
