import { Fragment, type ReactNode } from 'react'
import { summaryLink, type PulseSummary } from './pulse-summary'

// Render only supported nodes/marks as React elements; never insert stored HTML.
function renderNode(node: PulseSummary): ReactNode {
  const children = node.content?.map((child, index) => <Fragment key={index}>{renderNode(child)}</Fragment>)
  switch (node.type) {
    case 'doc': return children
    case 'paragraph': return <p className="my-2 whitespace-pre-wrap first:mt-0 last:mb-0">{children ?? <br />}</p>
    case 'bulletList': return <ul className="my-2 list-disc ps-6">{children}</ul>
    case 'orderedList': return <ol start={typeof node.attrs?.start === 'number' && Number.isSafeInteger(node.attrs.start) && node.attrs.start > 0 ? node.attrs.start : undefined} className="my-2 list-decimal ps-6">{children}</ol>
    case 'listItem': return <li className="my-1">{children}</li>
    case 'hardBreak': return <br />
    case 'text': return (node.marks ?? []).reduce<ReactNode>((text, mark) => {
      switch (mark.type) {
        case 'bold': return <strong>{text}</strong>
        case 'italic': return <em>{text}</em>
        case 'underline': return <u>{text}</u>
        case 'strike': return <s>{text}</s>
        case 'link': {
          const href = summaryLink(mark.attrs?.href)
          return href ? <a href={href} target="_blank" rel="noopener noreferrer" className="rounded-sm text-primary underline underline-offset-2 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring">{text}</a> : text
        }
        default: return text
      }
    }, node.text ?? '')
    default: return null
  }
}

export function PulseSummaryView({ value }: { value: PulseSummary }) {
  return <div dir="auto" className="text-sm leading-relaxed text-muted-foreground wrap-break-word">{renderNode(value)}</div>
}
