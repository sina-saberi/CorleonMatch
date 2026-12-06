import { createContext, useContext } from 'react'

export const MobilePageActionsContext = createContext<HTMLElement | null>(null)

export function useMobilePageActions() {
  return useContext(MobilePageActionsContext)
}
