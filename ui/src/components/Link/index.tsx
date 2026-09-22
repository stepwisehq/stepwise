import { ForwardedRef, forwardRef } from 'react'
import { mergeRefs } from 'react-aria'
import { Link as AriaLink, LinkProps as AriaLinkProps } from 'react-aria-components'
import {
    Link as ReactRouterLink,
    LinkProps as ReactRouterLinkProps,
    createPath,
} from 'react-router-dom'

export interface LinkProps
    extends Omit<AriaLinkProps, 'href' | 'render'>,
    Pick<ReactRouterLinkProps, 'to' | 'replace' | 'state' | 'relative' | 'preventScrollReset'> {}

export const Link = forwardRef(({
    to,
    replace,
    state,
    relative,
    preventScrollReset,
    ...props
}: LinkProps, ref: ForwardedRef<HTMLAnchorElement>) => (
    <AriaLink
        {...props}
        href={typeof to === 'string' ? to : createPath(to)}
        render={domProps => <ReactRouterLink
            {...domProps}
            ref={mergeRefs(ref, domProps.ref)}
            to={to}
            replace={replace}
            state={state}
            relative={relative}
            preventScrollReset={preventScrollReset}
        />}
    />
))
