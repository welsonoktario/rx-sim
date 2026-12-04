import type { ComponentProps } from 'react'

type Variant = 'primary' | 'secondary' | 'danger'

type ButtonProps = ComponentProps<'button'> & { variant?: Variant }

const baseClass =
  'h-8 cursor-pointer rounded-lg border px-3 text-sm font-medium whitespace-nowrap ' +
  'transition-[translate,scale,background-color,border-color] duration-120 ease-[cubic-bezier(.2,.8,.2,1)] ' +
  'enabled:hover:duration-150 enabled:active:duration-90 ' +
  'motion-safe:enabled:hover:-translate-y-px motion-safe:enabled:active:translate-y-px motion-safe:enabled:active:scale-[.985] ' +
  'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action ' +
  'disabled:cursor-not-allowed disabled:opacity-50'

const variantClass: Record<Variant, string> = {
  primary:
    'border-action bg-action text-action-ink enabled:hover:bg-[color-mix(in_oklab,var(--color-action),var(--color-ink)_14%)]',
  secondary: 'border-line bg-transparent text-ink enabled:hover:bg-surface',
  danger:
    'border-danger bg-transparent text-danger enabled:hover:bg-[color-mix(in_oklab,var(--color-danger)_14%,transparent)]',
}

export function Button({ variant = 'secondary', className = '', type = 'button', ...props }: ButtonProps) {
  return <button type={type} className={`${baseClass} ${variantClass[variant]} ${className}`} {...props} />
}
