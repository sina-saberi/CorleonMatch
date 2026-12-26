import { Component, type ReactNode } from 'react'

/** Contain map/layer render failures so the surrounding report remains usable. */
export class TacticalMapBoundary extends Component<{ children: ReactNode; fallback: ReactNode }, { failed: boolean }> {
  state = { failed: false }

  static getDerivedStateFromError() { return { failed: true } }

  render() { return this.state.failed ? this.props.fallback : this.props.children }
}
